using Godot;

/// <summary>
/// Cenário determinístico dos tetos e regras de efeitos de combate (decisões 084 a 089): teto de lentidão, teto de escudo,
/// disparo de Caçador atrasado pela lentidão, projétil em voo, ataque póstumo, acerto absorvido e ordem escudo/linha de frente.
/// Os tetos (0,5; 2 instâncias; 30) são hipóteses em <see cref="CombatCaps"/>; os testes leem as constantes sempre que possível.
/// </summary>
internal static class CombatCapsScenario
{
	private const string RecruitId = "tower_recruit";
	private const string ArcherId = "tower_archer";
	private const string MageId = "fire_mage";
	private const double Step = 1.0 / 60;
	private const double Tolerance = 1e-6;

	// Linha de base do disparo de Caçador ANTES da decisão 084 (código com o projétil liberado em t0 e voo de 0,3 s; Arqueiro em
	// (0, 0), alvo parado em (3, 1) com 100 de vida, passos de 1/60 s, sem efeitos): soltura no passo 1, impacto no passo 19.
	private const int BaselineAimTick = 1;
	private const int BaselineImpactTick = 19;
	private const double BaselineImpactSimTime = 0.31666666666666665;
	private const double BaselineDamage = 12.25;

	internal static void Check()
	{
		var rules = CombatManaScenario.ReferenceRules(GD.Load<GameRules>("res://balance/GameRules.tres"));
		var allies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
		var enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
		Require(rules != null && allies != null && enemies != null, "Combat caps scenario could not load the game Resources.");
		var recruit = allies.Species.Single(species => species.SpeciesId == RecruitId);
		var archer = allies.Species.Single(species => species.SpeciesId == ArcherId);
		var mage = allies.Species.Single(species => species.SpeciesId == MageId);
		var hunter = rules.Synergies.Single(synergy => synergy.Id == "hunter");
		var foe = enemies.Species[0];

		CheckSlowCap(rules, recruit, foe);
		CheckShieldCap(rules, recruit);
		CheckHunterShot(rules, archer, hunter, foe);
		CheckProjectileSpeedUnchanged(rules, mage, foe);
		CheckSimultaneousHunterAndFireball(rules, archer, hunter, mage, foe);
		CheckPosthumousSlow(rules, archer, hunter, foe);
		CheckAbsorbedHit(rules, recruit, foe);
		CheckShieldOrderWithFrontline(rules, recruit, foe);
		GD.Print("PASS: Combat caps scenario, slow cap, shield cap, Hunter shot delayed by slow, projectile speed, posthumous slow, absorbed hit, shield order.");
	}

	private static void CheckSlowCap(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		var fixture = new Fixture(rules);
		var unit = fixture.AddAlly(recruit, new Vector2(0, 2));
		Require(unit.SlowFactor == 1 && !unit.SlowAtCap, "A unit without a slow is not at the cap and has the exact factor 1.");
		Require(fixture.Combat.AddSlow(unit, 0.7f, 1) && Near(unit.SlowFactor, 0.7f) && !unit.SlowAtCap,
			"One 0.7 slow must apply in full and not be at the cap.");
		Require(fixture.Combat.AddSlow(unit, 0.7f, 2) && unit.SlowFactor == CombatCaps.MinSlowFactor && unit.SlowAtCap,
			"Two 0.7 slows (0.49) must be limited to the 0.5 floor and report the cap.");
		Require(fixture.Combat.AddSlow(unit, 0.7f, 3) && unit.SlowFactor == CombatCaps.MinSlowFactor && unit.SlowAtCap,
			"A third slow must be accepted but must not reduce the factor below the floor.");

		// Cada instância expira sozinha, sem renovação: o teto some quando o produto volta acima do piso.
		fixture.Tick(60);
		Require(unit.SlowFactor == CombatCaps.MinSlowFactor && unit.SlowAtCap, "Two instances (0.49) still sit at the floor after the first expires.");
		fixture.Tick(60);
		Require(Near(unit.SlowFactor, 0.7f) && !unit.SlowAtCap, "The floor must lift when the product rises above it.");
		fixture.Tick(60);
		Require(unit.SlowFactor == 1 && !unit.SlowAtCap, "All instances expired: factor 1 and no cap.");

		// Sem limite de instâncias, e um fator exatamente igual ao piso já está no teto.
		var many = fixture.AddAlly(recruit, new Vector2(1, 2));
		for (int index = 0; index < 20; index++)
			Require(fixture.Combat.AddSlow(many, 0.9f, 5), "There is no limit on slow instances.");
		Require(many.SlowFactor == CombatCaps.MinSlowFactor && many.SlowAtCap, "Many slows must stay at the floor.");
		var exact = fixture.AddAlly(recruit, new Vector2(2, 2));
		fixture.Combat.AddSlow(exact, (float)CombatCaps.MinSlowFactor, 1);
		Require(exact.SlowFactor == CombatCaps.MinSlowFactor && exact.SlowAtCap, "A single slow equal to the floor is at the cap.");

		// O piso vale para o movimento: três lentidões andam a mesma distância que uma única do fator mínimo.
		float StepLength(params float[] factors)
		{
			var field = new Fixture(rules);
			var walker = field.AddAlly(recruit, new Vector2(1, 3));
			field.AddFoe(foeDefinition, new Vector2(1, 0), 100000, 1000);
			foreach (float factor in factors)
				field.Combat.AddSlow(walker, factor, 10);
			field.Tick(1);
			Require(walker.IsMoving, "The walker must start moving toward the distant foe.");
			return walker.Position.DistanceTo(new Vector2(1, 3));
		}

		float normal = StepLength();
		Require(normal > 0 && Math.Abs(StepLength(0.7f, 0.7f, 0.7f) - CombatCaps.MinSlowFactor * normal) < 1e-5,
			"Movement under the cap must run at exactly the floor factor.");
	}

	private static void CheckShieldCap(GameRules rules, CreatureDefinition recruit)
	{
		Require(CombatCaps.MaxShieldInstances == 2 && CombatCaps.MaxShieldTotal == 30, "The shield cap hypotheses (2 and 30) changed.");
		var fixture = new Fixture(rules);
		var combat = fixture.Combat;
		var target = fixture.AddAlly(recruit, new Vector2(0, 2));

		Require(combat.CanAddShield(target, 10) && combat.CheckShield(target, 10) == ShieldCheck.Allowed && !target.ShieldAtCap,
			"An empty target accepts a shield.");
		Require(combat.CheckShield(target, 0) == ShieldCheck.Invalid && combat.CheckShield(target, float.NaN) == ShieldCheck.Invalid &&
			combat.CheckShield(null, 10) == ShieldCheck.Invalid && !combat.CanAddShield(null, 10), "Invalid inputs must be reported as Invalid.");
		Require(combat.AddShield(target, 10, 2) && combat.AddShield(target, 10, 5) && target.ShieldInstances == 2 &&
			Near(target.ShieldAmount, 20), "Two shields within the caps must be accepted.");

		// Terceira instância: rejeitada sem alterar o estado (nem mesmo uma pequena).
		Require(target.ShieldAtCap && target.ShieldAmount < CombatCaps.MaxShieldTotal, "Two instances are the instance cap even below the total cap.");
		Require(combat.CheckShield(target, 1) == ShieldCheck.AtInstanceCap && !combat.CanAddShield(target, 1) &&
			!combat.AddShield(target, 1, 2) && target.ShieldInstances == 2 && Near(target.ShieldAmount, 20),
			"A third shield instance must be rejected without changing the state.");

		// Teto de total, com uma só instância: 30 cabe, 30,5 não, e 20 + 15 não.
		var single = fixture.AddAlly(recruit, new Vector2(1, 2));
		Require(combat.CheckShield(single, 31) == ShieldCheck.AtTotalCap && !combat.AddShield(single, 31, 2) &&
			single.ShieldInstances == 0 && single.ShieldAmount == 0, "A single shield above the total cap must be rejected.");
		Require(combat.AddShield(single, 20, 2) && combat.CheckShield(single, 15) == ShieldCheck.AtTotalCap &&
			!combat.AddShield(single, 15, 2) && single.ShieldInstances == 1 && Near(single.ShieldAmount, 20) && !single.ShieldAtCap,
			"A second shield that would exceed the total must be rejected without changing the state.");
		Require(combat.AddShield(single, 10, 2) && Near(single.ShieldAmount, CombatCaps.MaxShieldTotal) && single.ShieldAtCap,
			"A shield that reaches exactly the total cap is allowed and puts the target at the cap.");
		Require(!combat.CanAddShield(single, 0.5f), "Nothing more fits at the cap.");

		// O teto é por alvo e libera com o gasto (absorção) ou a expiração do escudo.
		Require(combat.CanAddShield(fixture.AddAlly(recruit, new Vector2(2, 2)), 30), "The cap is per target.");
		Require(combat.ApplyDirectDamage(single, 20) && single.ShieldInstances == 1 && !single.ShieldAtCap &&
			combat.CanAddShield(single, 20) && !combat.CanAddShield(single, 21), "Absorbed shield frees room under the cap.");
		fixture.Tick(120);
		Require(single.ShieldAmount == 0 && !single.ShieldAtCap && combat.CanAddShield(single, 30), "Expired shields free the cap.");

		// Alvo morto ou duração inválida: rejeitados sem alterar o estado.
		var dead = fixture.AddAlly(recruit, new Vector2(3, 2));
		dead.Health = 0;
		Require(combat.CheckShield(dead, 5) == ShieldCheck.Invalid && !combat.AddShield(dead, 5, 1) && dead.ShieldAmount == 0,
			"A dead target must not accept a shield.");
		Require(!combat.AddShield(single, 5, 0) && single.ShieldInstances == 0, "An invalid duration must be rejected.");
	}

	/// <summary>Resultado de um disparo de Caçador medido por passo de 1/60 s.</summary>
	private readonly record struct ShotResult(int ReleaseTick, double ReleaseSimTime, int ImpactTick, double ImpactSimTime, double Damage,
		int DamageVersion, int HitVersion);

	/// <summary>
	/// Dispara o Caçador no passo 1. <paramref name="slowFactors"/> são aplicados antes do disparo; <paramref name="midAimSlow"/> (passo, fator)
	/// aplica uma lentidão depois do passo indicado; <paramref name="killCasterAtTick"/> derruba o atirador no passo indicado.
	/// </summary>
	private static ShotResult RunHunterShot(GameRules rules, CreatureDefinition archer, SynergyDefinition hunter,
		CreatureDefinition foeDefinition, float[] slowFactors, (int Tick, float Factor)? midAimSlow = null, int killCasterAtTick = -1)
	{
		var fixture = new Fixture(rules);
		var shooter = fixture.AddAlly(archer, Vector2.Zero, cooldown: 0);
		var mark = fixture.AddFoe(foeDefinition, new Vector2(3, 1), 100, 1000);
		shooter.Hunter = new HunterShotState(hunter);
		shooter.Hunter.Advance(hunter.Interval);
		foreach (float factor in slowFactors)
			Require(fixture.Combat.AddSlow(shooter, factor, 100), "The fixture slow must apply.");
		int releaseTick = -1, impactTick = -1;
		double releaseTime = double.NaN, impactTime = double.NaN;
		for (int tick = 1; tick <= 200 && impactTick < 0; tick++)
		{
			if (midAimSlow is { } mid && mid.Tick == tick - 1)
				Require(fixture.Combat.AddSlow(shooter, mid.Factor, 100), "The mid-aim slow must apply.");
			if (tick == killCasterAtTick)
				shooter.Health = 0;
			fixture.Tick(1);
			foreach (var e in fixture.Combat.ProjectileEvents)
			{
				if (e.Kind == ProjectileEventKind.Released && releaseTick < 0)
					(releaseTick, releaseTime) = (tick, e.SimTime);
				if (e.Kind == ProjectileEventKind.Impacted)
					(impactTick, impactTime) = (tick, e.SimTime);
			}
			fixture.Combat.ClearProjectileEvents();
		}
		return new ShotResult(releaseTick, releaseTime, impactTick, impactTime, mark.MaxHealth - mark.Health, mark.DamageVersion, mark.HitVersion);
	}

	private static void CheckHunterShot(GameRules rules, CreatureDefinition archer, SynergyDefinition hunter, CreatureDefinition foeDefinition)
	{
		Require(Near(hunter.AimTime, 0.3), "The fixture expects the 0.3 s aim of the Hunter synergy.");

		// Sem lentidão: os mesmos instantes de antes da decisão 084 (valores fixos medidos no código anterior).
		var plain = RunHunterShot(rules, archer, hunter, foeDefinition, []);
		Require(plain.ReleaseTick == BaselineImpactTick && plain.ReleaseSimTime == BaselineImpactSimTime &&
			plain.ImpactTick == BaselineImpactTick && plain.ImpactSimTime == BaselineImpactSimTime &&
			Near(plain.Damage, BaselineDamage) && plain.DamageVersion == 1 && plain.HitVersion == 1,
			"The Hunter shot must release at the end of the aim and preserve the original impact tick.");

		// Com lentidão 0,5: a mira dura o dobro e o dano atrasa junto (impacto 36 passos após a soltura, não 18).
		var slowed = RunHunterShot(rules, archer, hunter, foeDefinition, [0.5f]);
		Require(slowed.ReleaseTick == slowed.ImpactTick && slowed.ReleaseSimTime == slowed.ImpactSimTime &&
			slowed.ImpactTick == BaselineAimTick + 36 && Near(slowed.Damage, BaselineDamage) && slowed.DamageVersion == 1,
			"A 0.5 slow must delay the release and impact together, with the same damage.");
		Require(RunHunterShot(rules, archer, hunter, foeDefinition, [0.7f, 0.7f, 0.7f]).ImpactTick == slowed.ImpactTick,
			"Slows beyond the floor must not delay the shot further.");

		// Lentidão no meio da mira: o restante da mira é que dobra (9 passos normais, 0,15 s restantes a meia velocidade = 18 passos).
		var mid = RunHunterShot(rules, archer, hunter, foeDefinition, [], (10, 0.5f));
		Require(mid.ImpactTick == 10 + 18 && Near(mid.Damage, BaselineDamage), "A slow applied mid-aim must delay only the rest of the aim.");

		// Sem dano antes do fim da mira: o alvo só perde vida no impacto.
		var fixture = new Fixture(rules);
		var shooter = fixture.AddAlly(archer, Vector2.Zero, cooldown: 0);
		var mark = fixture.AddFoe(foeDefinition, new Vector2(3, 1), 100, 1000);
		shooter.Hunter = new HunterShotState(hunter);
		shooter.Hunter.Advance(hunter.Interval);
		fixture.Combat.AddSlow(shooter, 0.5f, 100);
		fixture.Tick(1);
		var shot = fixture.Combat.HunterAims.Single();
		Require(fixture.Combat.Projectiles.Count == 0 && Near(shot.Duration, hunter.AimTime) && shooter.Attack.Kind == AttackKind.HunterShot,
			"The aim must begin without an in-flight projectile.");
		fixture.Tick(30);
		Require(mark.Health == mark.MaxHealth && fixture.Combat.HunterAims.Count == 1 && Near(shot.TimeLeft, hunter.AimTime - 30 * Step * 0.5),
			"The slowed shot must not deal damage before the end of the slowed aim and must count down at the slowed pace.");
		fixture.Tick(10);
		Require(mark.Health < mark.MaxHealth && fixture.Combat.HunterAims.Count == 0, "The shot must land at the end of the slowed aim.");
	}

	/// <summary>Decisão 087: a lentidão não muda a velocidade de um projétil de habilidade já lançado.</summary>
	private static void CheckProjectileSpeedUnchanged(GameRules rules, CreatureDefinition mage, CreatureDefinition foeDefinition)
	{
		double Flight(bool slowAfterRelease)
		{
			var fixture = new Fixture(rules);
			var caster = fixture.AddAlly(mage, new Vector2(0, 2), cooldown: 0);
			caster.Mana = mage.Ability.MaxMana;
			var target = fixture.AddFoe(foeDefinition, new Vector2(1, 2), 100000, 1000);
			for (int tick = 0; tick < 200 && fixture.Combat.Projectiles.Count == 0; tick++)
				fixture.Tick(1);
			Require(fixture.Combat.Projectiles.Count == 1, "The mage must release the projectile.");
			double released = fixture.Combat.SimTime;
			var projectile = fixture.Combat.Projectiles[0];
			if (slowAfterRelease)
			{
				Require(fixture.Combat.AddSlow(caster, 0.5f, 100) && fixture.Combat.AddSlow(target, 0.5f, 100), "The slows must apply.");
				double before = projectile.TimeLeft;
				fixture.Tick(1);
				Require(Near(before - projectile.TimeLeft, Step), "A projectile in flight must keep its full speed under a slow.");
			}
			for (int tick = 0; tick < 100 && fixture.Combat.ProjectileEvents.All(e => e.Kind != ProjectileEventKind.Impacted); tick++)
				fixture.Tick(1);
			var impact = fixture.Combat.ProjectileEvents.Single(e => e.Kind == ProjectileEventKind.Impacted);
			Require(target.Health < target.MaxHealth, "The projectile must land.");
			return impact.SimTime - released;
		}

		double normal = Flight(false);
		double slowed = Flight(true);
		Require(Near(normal, mage.Ability.ProjectileFlight) && Near(slowed, normal), "The flight time must not change with the slow.");
	}

	private static void CheckSimultaneousHunterAndFireball(GameRules rules, CreatureDefinition archer,
		SynergyDefinition hunter, CreatureDefinition mage, CreatureDefinition foe)
	{
		var fixture = new Fixture(rules);
		var shooter = fixture.AddAlly(archer, new Vector2(0, 1), cooldown: 0);
		var mageUnit = fixture.AddAlly(mage, new Vector2(0, 2), cooldown: 1000);
		var target = fixture.AddFoe(foe, new Vector2(1, 2), 5, 1000);
		shooter.Hunter = new HunterShotState(hunter);
		shooter.Hunter.Advance(hunter.Interval);
		mageUnit.Attack = new TimedAttack(target, true, mage);
		mageUnit.Attack.Advance(mage.Ability.Contact - Step / 2, targetValid: true);

		fixture.Tick(1);
		var aim = fixture.Combat.HunterAims.Single();
		var fireball = fixture.Combat.Projectiles.Single();
		Require(aim.Id < fireball.Id && Near(aim.Duration, fireball.Flight),
			"The Hunter must aim just before the Fireball is released in the same tick.");
		fixture.Tick(BaselineImpactTick - 1);

		var resolved = fixture.Combat.ProjectileEvents
			.Where(e => e.Kind is ProjectileEventKind.Impacted or ProjectileEventKind.Dissipated).ToArray();
		Require(resolved.Length == 2 && resolved[0].Id == aim.Id && resolved[0].Kind == ProjectileEventKind.Impacted &&
			resolved[1].Id == fireball.Id && resolved[1].Kind == ProjectileEventKind.Dissipated &&
			resolved[0].SimTime == resolved[1].SimTime && !target.IsAlive,
			"Simultaneous Hunter and Fireball contacts must resolve in creation order.");
	}

	/// <summary>Decisão 088: morto não recebe efeitos novos, mas a lentidão anterior continua valendo no ataque póstumo.</summary>
	private static void CheckPosthumousSlow(GameRules rules, CreatureDefinition archer, SynergyDefinition hunter, CreatureDefinition foeDefinition)
	{
		// Disparo de Caçador: o atirador morre depois da soltura e o dano chega no mesmo instante da mira lentificada.
		var alive = RunHunterShot(rules, archer, hunter, foeDefinition, [0.5f]);
		var dead = RunHunterShot(rules, archer, hunter, foeDefinition, [0.5f], killCasterAtTick: 3);
		Require(dead.ImpactTick == alive.ImpactTick && dead.ImpactTick > BaselineImpactTick && Near(dead.Damage, BaselineDamage),
			"The slow applied before the death must keep delaying the posthumous Hunter shot.");
		var deadPlain = RunHunterShot(rules, archer, hunter, foeDefinition, [], killCasterAtTick: 3);
		Require(deadPlain.ImpactTick == BaselineImpactTick, "A posthumous shot without a slow keeps the baseline instant.");

		// Habilidade que resolve após a morte (Disparo Preciso): mesmo atraso do atirador vivo e lentificado.
		int PreciseTicks(float slow, bool die)
		{
			var fixture = new Fixture(rules);
			var shooter = fixture.AddAlly(archer, Vector2.Zero, cooldown: 0);
			var mark = fixture.AddFoe(foeDefinition, new Vector2(1, 0), 100, 1000);
			shooter.BasicHitsSinceSpecial = archer.Ability.BasicHitsRequired;
			if (slow < 1)
				fixture.Combat.AddSlow(shooter, slow, 100);
			fixture.Tick(1);
			Require(shooter.Attack is { IsSpecial: true, SurvivesDeath: true }, "The Precise Shot must start and survive death.");
			if (die)
			{
				shooter.Health = 0;
				Require(!fixture.Combat.AddSlow(shooter, 0.5f, 100) && !fixture.Combat.AddShield(shooter, 5, 5),
					"A dead creature must not receive new effects.");
			}
			for (int tick = 2; tick <= 200; tick++)
			{
				fixture.Tick(1);
				if (mark.HitVersion > 0)
					return tick;
			}
			return -1;
		}

		int normal = PreciseTicks(1, false);
		int slowed = PreciseTicks(0.5f, false);
		int slowedDead = PreciseTicks(0.5f, true);
		Require(normal > 0 && PreciseTicks(1, true) == normal, "Death alone must not change the posthumous attack timing.");
		Require(slowed == slowedDead && Math.Abs(slowed - (1 + 2 * (normal - 1))) <= 1,
			"A slow applied before the death must delay the posthumous attack as if the creature were alive.");
	}

	/// <summary>Decisão 089: golpe totalmente absorvido é acerto (HitVersion e AbsorbedVersion), sem mexer em DamageVersion.</summary>
	private static void CheckAbsorbedHit(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		CreatureState Strike(float shield, double allyDamage)
		{
			var fixture = new Fixture(rules);
			var attacker = fixture.AddAlly(recruit, new Vector2(0, 2), cooldown: 0);
			attacker.Damage = allyDamage;
			var target = fixture.AddFoe(foeDefinition, new Vector2(1, 2), 100000, 1000);
			if (shield > 0)
				Require(fixture.Combat.AddShield(target, shield, 100), "The fixture shield must apply.");
			for (int tick = 0; tick < 200 && target.HitVersion == 0; tick++)
				fixture.Tick(1);
			Require(target.HitVersion == 1, "The attack must land.");
			return target;
		}

		var open = Strike(0, 5);
		Require(open.HitVersion == 1 && open.DamageVersion == 1 && open.AbsorbedVersion == 0 && Near(open.MaxHealth - open.Health, 5),
			"A strike without a shield is a hit with damage and no absorption.");
		var full = Strike(30, 5);
		Require(full.HitVersion == 1 && full.AbsorbedVersion == 1 && full.DamageVersion == 0 && full.Health == full.MaxHealth &&
			Near(full.ShieldAmount, 25), "A fully absorbed strike must raise HitVersion and AbsorbedVersion, not DamageVersion.");
		var partial = Strike(3, 5);
		Require(partial.HitVersion == 1 && partial.AbsorbedVersion == 1 && partial.DamageVersion == 1 && Near(partial.MaxHealth - partial.Health, 2),
			"A partially absorbed strike raises all three indicators.");

		// Dano direto e golpe em alvo morto.
		var fixture2 = new Fixture(rules);
		var target = fixture2.AddFoe(foeDefinition, new Vector2(1, 2), 100, 1000);
		fixture2.Combat.AddShield(target, 10, 100);
		Require(fixture2.Combat.ApplyDirectDamage(target, 4) && target.HitVersion == 1 && target.AbsorbedVersion == 1 &&
			target.DamageVersion == 0, "Fully absorbed direct damage is a hit and an absorption.");
		Require(fixture2.Combat.ApplyDirectDamage(target, 10) && target.HitVersion == 2 && target.AbsorbedVersion == 2 &&
			target.DamageVersion == 1, "The remainder of the shield absorbs and the rest wounds.");
		Require(fixture2.Combat.ApplyDirectDamage(target, 1) && target.HitVersion == 3 && target.AbsorbedVersion == 2 &&
			target.DamageVersion == 2, "Damage with no shield left is a plain hit.");
		target.Health = 0;
		Require(!fixture2.Combat.ApplyDirectDamage(target, 5) && target.HitVersion == 3 && target.AbsorbedVersion == 2,
			"A rejected strike must not raise any indicator.");
	}

	/// <summary>Decisões 082 e 083: o dano direto ignora a redução de linha de frente e o escudo absorve depois dela.</summary>
	private static void CheckShieldOrderWithFrontline(GameRules rules, CreatureDefinition recruit, CreatureDefinition foeDefinition)
	{
		Require(rules.FrontDamageReduction > 0, "The fixture needs a frontline reduction.");
		int frontRow = new BoardLayout(rules).FrontRow;

		// Golpe normal de um inimigo: o escudo perde o valor JÁ reduzido na linha de frente, e só o reduzido.
		double ShieldLoss(int row)
		{
			var fixture = new Fixture(rules);
			var defender = fixture.AddAlly(recruit, new Vector2(0, row), cooldown: 1000);
			var attacker = fixture.AddFoe(foeDefinition, new Vector2(1, row), 100000, 0);
			attacker.Damage = 10;
			Require(fixture.Combat.IsFrontline(defender, fixture.Army) == (row == frontRow), "The fixture row must match the frontline rule.");
			Require(fixture.Combat.AddShield(defender, 30, 100), "The fixture shield must apply.");
			for (int tick = 0; tick < 200 && defender.HitVersion == 0; tick++)
				fixture.Tick(1);
			Require(defender.HitVersion == 1 && defender.Health == defender.MaxHealth && defender.DamageVersion == 0,
				"The defender's shield must absorb the whole strike.");
			return 30 - defender.ShieldAmount;
		}

		double open = ShieldLoss(frontRow - 1);
		double front = ShieldLoss(frontRow);
		Require(Near(open, 10) && Near(front, 10 * (1 - rules.FrontDamageReduction)),
			"The shield must absorb the damage after the frontline reduction.");

		// Dano direto na linha de frente: valor cheio contra o escudo (sem redução).
		var field = new Fixture(rules);
		var shielded = field.AddAlly(recruit, new Vector2(0, frontRow), cooldown: 1000);
		field.Combat.AddShield(shielded, 30, 100);
		Require(field.Combat.IsFrontline(shielded, field.Army) && field.Combat.ApplyDirectDamage(shielded, 8) &&
			Near(shielded.ShieldAmount, 22) && shielded.Health == shielded.MaxHealth,
			"Direct damage must hit the shield at full value, ignoring the frontline reduction.");
		double remaining = shielded.ShieldAmount + 5;
		Require(field.Combat.ApplyDirectDamage(shielded, (float)remaining) && shielded.ShieldAmount == 0 &&
			Near(shielded.MaxHealth - shielded.Health, 5), "Direct damage beyond the shield wounds at full value.");
	}

	private static bool Near(double left, double right) => Math.Abs(left - right) < Tolerance;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}

	/// <summary>Combate mínimo: aliados e inimigos criados à mão, avançados em passos fixos de 1/60 s.</summary>
	private sealed class Fixture
	{
		private readonly List<CreatureState> foes = [];

		public Fixture(GameRules rules) => Combat = new CombatSimulation(rules, new BoardLayout(rules), rules.MovementSpeed);

		public CombatSimulation Combat { get; }
		public List<CreatureState> Army { get; } = [];
		public List<AttackTrace> Traces { get; } = [];

		public CreatureState AddAlly(CreatureDefinition definition, Vector2 cell, double cooldown = 1000)
		{
			var ally = new CreatureState
			{
				Definition = definition, Home = cell, Position = cell, StepOrigin = cell, MaxHealth = definition.BaseHealth,
				Health = definition.BaseHealth, Damage = definition.BaseDamage, Power = definition.BasePower,
				AttackInterval = definition.AttackInterval, Cooldown = cooldown
			};
			Army.Add(ally);
			return ally;
		}

		/// <summary>Inimigo parado (alcance enorme) que só ataca se a recarga inicial for liberada.</summary>
		public CreatureState AddFoe(CreatureDefinition definition, Vector2 cell, int health, double cooldown)
		{
			var stationary = (CreatureDefinition)definition.Duplicate();
			stationary.AttackRange = 20;
			var foe = new CreatureState
			{
				Definition = stationary, IsEnemy = true, Home = cell, Position = cell, StepOrigin = cell, MaxHealth = health,
				Health = health, Damage = definition.BaseDamage, AttackInterval = 1000, Cooldown = cooldown
			};
			foes.Add(foe);
			return foe;
		}

		public void Tick(int count)
		{
			for (int index = 0; index < count; index++)
				Combat.Tick(Step, Army, foes, Traces);
		}
	}
}
