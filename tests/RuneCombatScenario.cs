using Godot;

/// <summary>
/// Cenário determinístico dos efeitos de combate das Runas (T11a): dano direto, escudo e lentidão, com acúmulo (decisão 074),
/// lentidão sobre o ataque em andamento (decisão 075) e limpeza entre combates. Todos os valores são parâmetros de teste.
/// </summary>
internal static class RuneCombatScenario
{
	private const string RecruitId = "tower_recruit";
	private const double Step = 1.0 / 60;
	private const double Tolerance = 1e-6;

	internal static void Check()
	{
		var rules = CombatManaScenario.ReferenceRules(GD.Load<GameRules>("res://balance/GameRules.tres"));
		var allies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
		var enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
		Require(rules != null && allies != null && enemies != null, "Rune combat scenario could not load the game Resources.");
		var recruit = allies.Species.Single(species => species.SpeciesId == RecruitId);
		var foe = enemies.Species[0];

		CheckDirectDamage(rules, recruit, foe);
		CheckShield(rules, recruit, foe);
		CheckSlowMovementAndCooldown(rules, recruit, foe);
		CheckSlowOnAttackInProgress(rules, recruit, foe);
		CheckSlowStackingAndExpiry(rules, recruit, foe);
		CheckCleanupBetweenCombats(rules, recruit, foe);
		CheckDeterminismAndNoEffectBaseline(rules, recruit, foe);
		GD.Print("PASS: Rune combat scenario, direct damage, shield, slow, stacking, attack in progress, cleanup, determinism.");
	}

	private static void CheckDirectDamage(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		var field = new Field(rules, recruit, foeDefinition);
		var foe = field.Foe;
		foe.MaxHealth = 100;
		foe.Health = 100;
		Require(field.Combat.ApplyDirectDamage(foe, 30) && Near(foe.Health, 70) && foe.DamageVersion == 1 && field.Traces.Count == 0,
			"Direct damage must subtract the amount without an AttackTrace.");

		// Dano direto ignora a redução de linha de frente (hipótese): um aliado na linha de frente recebe o valor cheio.
		var front = field.Ally;
		front.Home = front.Position = new Vector2(0, new BoardLayout(rules).FrontRow);
		double healthBefore = front.Health;
		Require(rules.FrontDamageReduction > 0 && field.Combat.IsFrontline(front, field.Army) &&
			field.Combat.ApplyDirectDamage(front, 5) && Near(healthBefore - front.Health, 5),
			"Direct damage must not apply the frontline reduction.");

		// Morte: a vida para em zero, o ataque em andamento é cancelado e o alvo morto não recebe novo dano.
		foe.Attack = new TimedAttack(field.Ally, false, recruit);
		Require(field.Combat.ApplyDirectDamage(foe, 500) && foe.Health == 0 && !foe.IsAlive && foe.Attack == null,
			"Lethal direct damage must stop at zero and cancel the target's attack.");
		int version = foe.DamageVersion;
		Require(!field.Combat.ApplyDirectDamage(foe, 10) && foe.Health == 0 && foe.DamageVersion == version,
			"Direct damage on a dead target must change nothing.");

		var alive = field.Foe2;
		foreach (float amount in new[] { 0f, -5f, float.NaN, float.PositiveInfinity })
			Require(!field.Combat.ApplyDirectDamage(alive, amount) && alive.Health == alive.MaxHealth && alive.DamageVersion == 0,
				$"Invalid direct damage {amount} must change nothing.");
		Require(!field.Combat.ApplyDirectDamage(null, 10), "A null target must be rejected.");
	}

	private static void CheckShield(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		// Absorção total, parcial e dano direto contra escudo (hipótese: o escudo absorve o dano direto).
		var field = new Field(rules, recruit, foeDefinition);
		var foe = field.Foe;
		// Valores dentro dos tetos de escudo (decisão 086: 30 no total e 2 instâncias; ver CombatCapsScenario).
		Require(field.Combat.AddShield(foe, 30, 2) && Near(foe.ShieldAmount, 30), "A valid shield must be added.");
		Require(field.Combat.ApplyDirectDamage(foe, 20) && foe.Health == foe.MaxHealth && Near(foe.ShieldAmount, 10) &&
			foe.DamageVersion == 0, "A shield must absorb direct damage before the health.");
		Require(field.Combat.ApplyDirectDamage(foe, 30) && Near(foe.MaxHealth - foe.Health, 20) && foe.ShieldAmount == 0 &&
			foe.DamageVersion == 1, "A depleted shield must pass only the remainder to the health.");

		// Expiração por tempo: duração 1 s vale por exatamente 60 passos.
		field = new Field(rules, recruit, foeDefinition);
		field.Combat.AddShield(field.Foe, 30, 1);
		field.Tick(59);
		Require(Near(field.Foe.ShieldAmount, 30), "The shield expired early.");
		field.Tick(1);
		Require(field.Foe.ShieldAmount == 0, "The shield must expire after its duration.");

		// Absorção de golpes reais (ataque do aliado) e de ataques em vida cheia.
		field = new Field(rules, recruit, foeDefinition);
		field.Combat.AddShield(field.Foe, 30, 100);
		field.Ally.Damage = 5;
		field.Ally.Cooldown = 0;
		for (int tick = 0; tick < 240 && field.Foe.HitVersion == 0; tick++)
			field.Tick(1);
		Require(field.Ally.Hits == 1 && field.Foe.HitVersion == 1 && field.Foe.Health == field.Foe.MaxHealth &&
			Near(field.Foe.ShieldAmount, 25), "A shield must absorb exactly the damage of a regular attack.");

		// Acúmulo (decisão 074): somam, expiram por conta própria e absorvem na ordem de aplicação.
		field = new Field(rules, recruit, foeDefinition);
		field.Combat.AddShield(field.Foe, 18, 1);
		field.Combat.AddShield(field.Foe, 12, 2);
		Require(Near(field.Foe.ShieldAmount, 30), "Two shields on one target must add up.");
		field.Tick(60);
		Require(Near(field.Foe.ShieldAmount, 12), "Each shield instance must expire on its own.");
		field.Tick(60);
		Require(field.Foe.ShieldAmount == 0, "The second shield must expire after its own duration.");

		field = new Field(rules, recruit, foeDefinition);
		field.Combat.AddShield(field.Foe, 18, 1);
		field.Combat.AddShield(field.Foe, 12, 2);
		field.Combat.ApplyDirectDamage(field.Foe, 20);
		Require(Near(field.Foe.ShieldAmount, 10) && field.Foe.Health == field.Foe.MaxHealth, "Absorption must consume the oldest shield first.");

		var ordered = new Field(rules, recruit, foeDefinition);
		ordered.Combat.AddShield(ordered.Foe, 18, 1);
		ordered.Combat.AddShield(ordered.Foe, 12, 2);
		ordered.Combat.ApplyDirectDamage(ordered.Foe, 10);
		Require(Near(ordered.Foe.ShieldAmount, 20), "Partial absorption must leave the total reduced by the damage.");
		ordered.Tick(60);
		Require(Near(ordered.Foe.ShieldAmount, 12), "The damaged older shield expires on its own time, leaving the newer one intact.");

		// Entradas inválidas não alteram o estado.
		var dead = field.Foe2;
		dead.Health = 0;
		Require(!field.Combat.AddShield(dead, 10, 1) && !field.Combat.AddShield(null, 10, 1) &&
			!field.Combat.AddShield(field.Foe, 0, 1) && !field.Combat.AddShield(field.Foe, -1, 1) &&
			!field.Combat.AddShield(field.Foe, float.NaN, 1) && !field.Combat.AddShield(field.Foe, 10, 0) &&
			!field.Combat.AddShield(field.Foe, 10, float.PositiveInfinity) && dead.ShieldAmount == 0 && Near(field.Foe.ShieldAmount, 10),
			"Invalid shields must be rejected without changing state.");
	}

	private static void CheckSlowMovementAndCooldown(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		Require(rules.MovementSpeed * Step < 1 && Math.Max(1, recruit.AttackRange) < 3,
			"The movement fixture needs a one-step-per-tick-below-one speed and a short range.");

		// Movimento: o primeiro passo de 1/60 s anda o fator da distância normal.
		float StepLength(float factor)
		{
			var field = new Field(rules, recruit, foeDefinition, new Vector2(1, 3), new Vector2(1, 0));
			if (factor < 1)
				field.Combat.AddSlow(field.Ally, factor, 10);
			field.Tick(1);
			Require(field.Ally.IsMoving, "The ally must start moving toward the distant foe.");
			return field.Ally.Position.DistanceTo(new Vector2(1, 3));
		}

		float normal = StepLength(1);
		Require(normal > 0 && Math.Abs(StepLength(0.7f) - 0.7f * normal) < 1e-5, "A 0.7 slow must reduce the movement speed to 70%.");

		// Intervalo de ataque: a recarga avança na fração do passo, então o ataque começa mais tarde.
		int TicksToAttack(params float[] slows)
		{
			var field = new Field(rules, recruit, foeDefinition);
			foreach (float factor in slows)
				field.Combat.AddSlow(field.Ally, factor, 100);
			field.Ally.Cooldown = 1;
			for (int tick = 1; tick <= 600; tick++)
			{
				field.Tick(1);
				if (field.Ally.Attack != null)
					return tick;
			}
			return -1;
		}

		int fast = TicksToAttack();
		Require(fast is >= 59 and <= 61, "Without a slow the cooldown of 1 s must elapse in about 60 ticks.");
		Require(Math.Abs(TicksToAttack(0.5f) - 2 * fast) <= 1, "A 0.5 slow must double the time until the next attack.");
		// Dois 0,8 compõem 0,64 (acima do piso de 0,5, decisão 085); abaixo do piso o teto vale (ver CombatCapsScenario).
		Require(Math.Abs(TicksToAttack(0.8f, 0.8f) - fast / 0.64) <= 2, "Two 0.8 slows must compose to 64% of the speed.");
	}

	private static void CheckSlowOnAttackInProgress(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		var normal = new Field(rules, recruit, foeDefinition);
		var slowed = new Field(rules, recruit, foeDefinition);
		var attackN = normal.Launch();
		var attackS = slowed.Launch();
		Require(!attackN.IsSpecial && !attackS.IsSpecial, "The fixture must start with a basic attack.");
		normal.Tick(6);
		slowed.Tick(6);
		Require(Near(attackN.Elapsed, 6 * Step) && Near(attackS.Elapsed, 6 * Step), "Both attacks must progress equally before the slow.");

		slowed.Combat.AddSlow(slowed.Ally, 0.5f, 100);
		normal.Tick(12);
		slowed.Tick(12);
		Require(slowed.Ally.Attack == attackS && Near(attackS.Elapsed, 12 * Step) && Near(attackN.Elapsed, 18 * Step),
			"The slow must halve the progress of the attack in progress without restarting or cancelling it.");

		int normalHit = TicksUntilHit(rules, recruit, foeDefinition, slowAfter: -1);
		int slowedHit = TicksUntilHit(rules, recruit, foeDefinition, slowAfter: 6);
		Require(normalHit > 6 && slowedHit > normalHit, "The slow applied mid-attack must delay the contact of the same attack.");
		// O tempo restante do contato dobra: slowedHit = 6 + 2 * (normalHit - 6), com tolerância de um passo.
		Require(Math.Abs(slowedHit - (6 + 2 * (normalHit - 6))) <= 1,
			"The contact of an attack slowed mid-way must take twice the remaining time.");
	}

	private static int TicksUntilHit(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition, int slowAfter)
	{
		var field = new Field(rules, recruit, foeDefinition);
		field.Launch();
		for (int tick = 1; tick <= 600; tick++)
		{
			if (tick == slowAfter + 1)
				field.Combat.AddSlow(field.Ally, 0.5f, 100);
			field.Tick(1);
			if (field.Foe.DamageVersion > 0)
				return tick;
		}
		return -1;
	}

	private static void CheckSlowStackingAndExpiry(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		var field = new Field(rules, recruit, foeDefinition);
		var unit = field.Ally;
		Require(unit.SlowFactor == 1, "A unit without a slow must report the exact factor 1.");
		Require(field.Combat.AddSlow(unit, 0.8f, 1) && field.Combat.AddSlow(unit, 0.7f, 2) && Near(unit.SlowFactor, 0.8f * 0.7f),
			"Slows must compose multiplicatively.");
		field.Tick(59);
		Require(Near(unit.SlowFactor, 0.8f * 0.7f), "The slow expired early.");
		field.Tick(1);
		Require(Near(unit.SlowFactor, 0.7f), "Each slow instance must expire on its own.");
		field.Tick(60);
		Require(unit.SlowFactor == 1, "The slow must be fully gone after the last duration.");

		var dead = field.Foe2;
		dead.Health = 0;
		Require(!field.Combat.AddSlow(null, 0.5f, 1) && !field.Combat.AddSlow(dead, 0.5f, 1) && !field.Combat.AddSlow(unit, 0, 1) &&
			!field.Combat.AddSlow(unit, -0.5f, 1) && !field.Combat.AddSlow(unit, 1.5f, 1) && !field.Combat.AddSlow(unit, float.NaN, 1) &&
			!field.Combat.AddSlow(unit, 0.5f, 0) && !field.Combat.AddSlow(unit, 0.5f, float.NaN) && unit.SlowFactor == 1 && dead.SlowFactor == 1,
			"Invalid slows must be rejected without changing state.");
	}

	private static void CheckCleanupBetweenCombats(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		var field = new Field(rules, recruit, foeDefinition);
		var survivor = field.Ally;
		survivor.Health = survivor.MaxHealth - 10;
		int hits = survivor.Hits;
		field.Combat.AddShield(survivor, 30, 100);
		field.Combat.AddSlow(survivor, 0.5f, 100);
		field.Combat.AddShield(field.Foe, 30, 100);
		field.Combat.Reset();
		Require(survivor.ShieldAmount == 0 && survivor.SlowFactor == 1 && field.Foe.ShieldAmount == 0 &&
			Near(survivor.Health, survivor.MaxHealth - 10) && survivor.Hits == hits,
			"Reset must clear the effects without changing the health or the other state of survivors.");
		field.Tick(60);
		Require(survivor.SlowFactor == 1 && survivor.ShieldAmount == 0, "A cleared effect must not return.");
	}

	/// <summary>Sem efeitos o combate é idêntico entre execuções, e um efeito aplicado no mesmo tick reproduz o mesmo resultado.</summary>
	private static void CheckDeterminismAndNoEffectBaseline(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		string Run(bool effects)
		{
			var field = new Field(rules, recruit, foeDefinition, new Vector2(1, 3), new Vector2(1, 0));
			var log = new System.Text.StringBuilder();
			for (int tick = 0; tick < 600; tick++)
			{
				if (effects && tick == 20)
				{
					field.Combat.AddSlow(field.Ally, 0.7f, 3);
					field.Combat.AddShield(field.Foe, 25, 4);
				}
				if (effects && tick == 200)
					field.Combat.ApplyDirectDamage(field.Foe, 12);
				field.Tick(1);
				log.Append(FormattableString.Invariant(
					$"{field.Ally.Position.X:F5},{field.Ally.Position.Y:F5},{field.Foe.Health:F4},{field.Ally.Hits},{field.Ally.Cooldown:F6},{field.Foe.ShieldAmount:F4},{field.Ally.SlowFactor:F5};"));
			}
			return log.ToString();
		}

		string plain = Run(false);
		Require(plain == Run(false), "Combat without effects must be deterministic.");
		string withEffects = Run(true);
		Require(withEffects == Run(true) && withEffects != plain, "Combat with effects must be deterministic and differ from the plain one.");

		// Um efeito neutro (fator 1) não muda nada: o caminho sem lentidão e o com fator 1 coincidem bit a bit.
		var baseline = new Field(rules, recruit, foeDefinition, new Vector2(1, 3), new Vector2(1, 0));
		var neutral = new Field(rules, recruit, foeDefinition, new Vector2(1, 3), new Vector2(1, 0));
		baseline.Ally.Cooldown = neutral.Ally.Cooldown = 0;
		Require(neutral.Combat.AddSlow(neutral.Ally, 1, 1000) && neutral.Ally.SlowFactor == 1 && !neutral.Ally.SlowAtCap,
			"A neutral slow must be accepted and report the exact factor 1.");
		for (int tick = 0; tick < 600; tick++)
		{
			baseline.Tick(1);
			neutral.Tick(1);
			Require(baseline.Ally.Position == neutral.Ally.Position && baseline.Foe.Health == neutral.Foe.Health &&
				baseline.Ally.Cooldown == neutral.Ally.Cooldown && baseline.Ally.Hits == neutral.Ally.Hits &&
				baseline.Foe.DamageVersion == neutral.Foe.DamageVersion && baseline.Ally.Attack?.Elapsed == neutral.Ally.Attack?.Elapsed &&
				baseline.Ally.IsMoving == neutral.Ally.IsMoving, "A neutral slow must not change the combat.");
		}
		// O cenário precisa exercitar movimento e ataques de verdade, senão a igualdade acima seria trivial.
		Require(baseline.Ally.Hits > 3 && baseline.Foe.Health < baseline.Foe.MaxHealth && baseline.Ally.Position != new Vector2(1, 3),
			"The neutral-slow fixture must include movement and several attacks.");
	}

	private static CreatureState Spawn(CreatureDefinition definition, bool hostile, Vector2 position, double health, double cooldown) => new()
	{
		Definition = definition, IsEnemy = hostile, Home = position, Position = position, StepOrigin = position,
		MaxHealth = (int)health, Health = health, Damage = definition.BaseDamage, Power = definition.BasePower,
		AttackInterval = definition.AttackInterval, Cooldown = cooldown
	};

	private static bool Near(double left, double right, double tolerance = Tolerance) => Math.Abs(left - right) < tolerance;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}

	/// <summary>Um aliado Recruta contra um inimigo imóvel e resistente, avançados em passos fixos de 1/60 s.</summary>
	private sealed class Field
	{
		private readonly List<CreatureState> foes;

		public Field(GameRules rules, CreatureDefinition ally, CreatureDefinition foe, Vector2? allyCell = null, Vector2? foeCell = null)
		{
			Combat = new CombatSimulation(rules, new BoardLayout(rules), rules.MovementSpeed);
			var allyPosition = allyCell ?? new Vector2(0, 2);
			Ally = Spawn(ally, false, allyPosition, ally.BaseHealth, 1000);
			Foe = Spawn(foe, true, foeCell ?? allyPosition + Vector2.Right, 100000, 1000);
			Foe2 = Spawn(foe, true, Foe.Position + Vector2.Right, 100000, 1000);
			Army = [Ally];
			foes = [Foe, Foe2];
		}

		public CombatSimulation Combat { get; }
		public List<AttackTrace> Traces { get; } = [];
		public List<CreatureState> Army { get; }
		public CreatureState Ally { get; }
		public CreatureState Foe { get; }
		/// <summary>Segundo inimigo vivo e parado, para manter o combate ativo e servir de alvo de controle.</summary>
		public CreatureState Foe2 { get; }

		public void Tick(int count)
		{
			for (int index = 0; index < count; index++)
				Combat.Tick(Step, Army, foes, Traces);
		}

		/// <summary>Libera a recarga do aliado e avança um passo para que ele inicie o ataque.</summary>
		public TimedAttack Launch()
		{
			Ally.Cooldown = 0;
			Tick(1);
			Require(Ally.Attack != null, "The attack did not start.");
			return Ally.Attack;
		}
	}
}
