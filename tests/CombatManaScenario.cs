using Godot;

/// <summary>Cenário determinístico de Ataque, Poder, mana de combate e sinergias de Guerreiro e Mago.</summary>
internal static class CombatManaScenario
{
	private const string RecruitId = "tower_recruit";
	private const string MageId = "fire_mage";
	private const int FixtureSeed = 20261210;
	private const double CombatStep = 1.0 / 60;
	private const double Tolerance = 1e-6;

	internal static void Check()
	{
		var liveRules = GD.Load<GameRules>("res://balance/GameRules.tres");
		var rules = ReferenceRules(liveRules);
		var liveAllies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
		var enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
		Require(rules != null && liveAllies != null && enemies != null, "Mana scenario could not load the game Resources.");
		var allies = ReferenceAllies(liveAllies, rules);
		var recruit = allies.Species.Single(species => species.SpeciesId == RecruitId);
		var liveMage = allies.Species.Single(species => species.SpeciesId == MageId);

		CheckMageDefinition(liveRules, liveAllies, liveMage);
		// As regras de combate usam um mago de referência, para que o ajuste fino do balanceamento não quebre os testes.
		var mage = ReferenceMage(liveMage);
		var fixtureAllies = new CreatureRoster { Species = new(allies.Species.Select(species => species == liveMage ? mage : species)) };
		CheckManaCycle(rules, mage, enemies.Species[0]);
		CheckPerCreatureMaximum(rules, mage, enemies.Species[0]);
		CheckCancelledAttacks(rules, mage, enemies.Species[0]);
		CheckFireballProjectile(rules, fixtureAllies, enemies, mage);
		CheckFireballAcceptance(rules, recruit, mage, enemies.Species[0]);
		CheckFrameRateIndependence(rules, fixtureAllies, enemies);
		CheckPhysicalAndMagicDamage(rules, recruit, mage, enemies.Species[0]);
		CheckSynergiesWithoutInterference(rules, fixtureAllies, enemies, recruit, mage);
		CheckSynergyCatalog(rules, fixtureAllies, enemies);
		CheckCatalogValidation(rules, allies, enemies, liveMage);
		GD.Print("PASS: Combat mana scenario, mana cycle, Physical and Magic damage, Warrior and Mage synergies, validation.");
	}

	/// <summary>Cópia das regras vivas com a formação e o baralho iniciais fixos, para os testes não dependerem do ajuste local. Sinergias e demais regras seguem vivas.</summary>
	internal static GameRules ReferenceRules(GameRules live)
	{
		var reference = (GameRules)live.Duplicate();
		reference.OpeningOverrideIds = [RecruitId, MageId];
		reference.StartingDeck = [RecruitId, RecruitId, MageId, MageId];
		reference.DiscoverableIds = [];
		return reference;
	}

	/// <summary>Catálogo vivo restrito às espécies do baralho e da formação de referência, para espécies novas não entrarem nas descobertas dos cenários antigos.</summary>
	internal static CreatureRoster ReferenceAllies(CreatureRoster live, GameRules reference) => new()
	{
		Species = new(live.Species.Where(species => reference.StartingDeck.Contains(species.SpeciesId) ||
			reference.OpeningOverrideIds.Contains(species.SpeciesId)))
	};

	/// <summary>Confere a identidade do Mago vivo e que o GameRules real só referencia aliados do catálogo real, sem fixar a formação.</summary>
	private static void CheckMageDefinition(GameRules liveRules, CreatureRoster allies, CreatureDefinition mage)
	{
		Require(mage.Ability != null && mage.Ability.Name == "Bola de Fogo", "The Fire Mage must keep the Fire Ball ability.");
		CreatureAnimationPlayback.Validate(mage);
		var ids = allies.Species.Select(species => species.SpeciesId).ToHashSet(StringComparer.Ordinal);
		var runeIds = liveRules.Runes.Select(rune => rune.Id).ToHashSet(StringComparer.Ordinal);
		Require(liveRules.OpeningPoolIds.Length > 0 && liveRules.OpeningOverrideIds.Length == 0 &&
			liveRules.OpeningPoolIds.All(ids.Contains) && liveRules.StartingDeck.All(id => ids.Contains(id) || runeIds.Contains(id)),
			"The real opening pool and deck must be non-empty and reference allied species or runes, with no QA override.");
	}

	/// <summary>Cópia do Mago vivo com os atributos de combate fixados nos valores aprovados da regra. Mantém ao vivo a identidade, os visuais e os tempos de clipe.</summary>
	private static CreatureDefinition ReferenceMage(CreatureDefinition live)
	{
		var reference = (CreatureDefinition)live.Duplicate(true);
		reference.Ability = (AbilityDefinition)live.Ability.Duplicate();
		reference.AttackInterval = 1.4;
		reference.AttackRange = 2;
		reference.BaseHealth = 40;
		reference.BaseDamage = 6;
		reference.BasePower = 8;
		var ability = reference.Ability;
		ability.MaxMana = 60;
		ability.ManaPerHit = 15;
		ability.ProjectileRange = 3;
		ability.Ratio = 2;
		ability.FixedDamage = 0;
		ability.Scaling = SpecialScaling.Magic;
		return reference;
	}

	/// <summary>Quatro acertos básicos enchem a mana, o quinto ataque é a Bola de Fogo e o impacto zera a mana.</summary>
	private static void CheckManaCycle(GameRules rules, CreatureDefinition mage, CreatureDefinition enemy)
	{
		var duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		for (int hit = 1; hit <= 4; hit++)
		{
			Require(!duel.Launch().IsSpecial, "The attack before full mana must be basic.");
			Require(duel.Actor.Mana == 15 * (hit - 1), "Mana changed before the basic impact.");
			Require(Near(duel.Resolve(), 6) && duel.Actor.Mana == 15 * hit && duel.Actor.Hits == hit &&
				duel.Actor.BasicHitsSinceSpecial == 0,
				"A valid basic impact must deal the Attack and grant exactly one mana step.");
		}

		Require(duel.Launch().IsSpecial && duel.Actor.Mana == 60, "Full mana must arm the next attack as the special.");
		Require(Near(duel.Resolve(), 16) && duel.Actor.Mana == 0 && duel.Actor.Hits == 5,
			"The Fire Ball must deal 2 x Power (16) and empty the mana on impact.");
		Require(!duel.Launch().IsSpecial && Near(duel.Resolve(), 6) && duel.Actor.Mana == 15,
			"The cycle must restart with a basic attack and 15 mana.");
		duel.Actor.Mana = 45;
		duel.Launch();
		duel.Resolve();
		Require(duel.Actor.Mana == 60 && duel.Launch().IsSpecial, "Mana must reach the maximum exactly.");
	}

	/// <summary>Criaturas diferentes disparam em máximos diferentes, e o ganho nunca passa do máximo da criatura.</summary>
	private static void CheckPerCreatureMaximum(GameRules rules, CreatureDefinition mage, CreatureDefinition enemy)
	{
		var small = (CreatureDefinition)mage.Duplicate();
		small.SpeciesId = "qa_small_pool";
		small.Ability = (AbilityDefinition)mage.Ability.Duplicate();
		small.Ability.MaxMana = 30;
		small.Ability.ManaPerHit = 10;
		var duel = new Duel(rules, Spawn(small, new Vector2(0, 2)), enemy);
		for (int hit = 0; hit < 3; hit++)
		{
			Require(!duel.Launch().IsSpecial, "The small pool fired before reaching its maximum.");
			duel.Resolve();
		}
		Require(duel.Actor.Mana == 30 && duel.Launch().IsSpecial && Near(duel.Resolve(), 16) && duel.Actor.Mana == 0,
			"A creature with a 30 mana maximum must fire after three basic hits.");

		var uneven = (CreatureDefinition)mage.Duplicate();
		uneven.SpeciesId = "qa_uneven_pool";
		uneven.Ability = (AbilityDefinition)mage.Ability.Duplicate();
		uneven.Ability.MaxMana = 50;
		uneven.Ability.ManaPerHit = 20;
		duel = new Duel(rules, Spawn(uneven, new Vector2(0, 2)), enemy);
		for (int hit = 0; hit < 3; hit++)
		{
			Require(!duel.Launch().IsSpecial, "The uneven pool fired before reaching its maximum.");
			duel.Resolve();
		}
		Require(duel.Actor.Mana == 50 && duel.Launch().IsSpecial,
			"Mana gain must be limited to the creature's maximum (20, 40, 50).");
	}

	/// <summary>Alvo invalidado ou conjurador morto antes do contato não gera, consome nem desperdiça mana.</summary>
	private static void CheckCancelledAttacks(GameRules rules, CreatureDefinition mage, CreatureDefinition enemy)
	{
		var duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 30;
		duel.Launch();
		duel.Tick(5);
		duel.Target.Health = 0;
		duel.FinishAttack();
		Require(duel.Actor.Mana == 30 && duel.Actor.Hits == 0 && duel.Target.Health == 0,
			"A basic attack on an invalidated target gained mana.");

		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		Require(duel.Launch().IsSpecial, "The cancelled special must start armed.");
		duel.Tick(10);
		duel.Target.Health = 0;
		duel.FinishAttack();
		Require(duel.Actor.Mana == 60 && duel.Actor.Hits == 0 && duel.Combat.Projectiles.Count == 0 &&
			duel.Combat.ProjectileEvents.Count == 1 && duel.Combat.ProjectileEvents[0].Kind == ProjectileEventKind.Cancelled &&
			duel.Combat.ProjectileEvents[0].Caster == duel.Actor,
			"With no living enemy at the release, the Fire Ball must cancel with an explicit event and keep the mana.");
		duel.Target.Health = duel.Target.MaxHealth;
		Require(duel.Launch().IsSpecial && Near(duel.Resolve(), 16) && duel.Actor.Mana == 0,
			"The special must stay armed after a cancellation and still deal full damage afterwards.");

		// A morte do primeiro alvo durante a carga nao cancela: a Bola sai no inimigo vivo mais proximo da soltura.
		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		var second = duel.AddFoe(Vector2.Right);
		duel.Actor.Mana = 60;
		Require(duel.Launch().IsSpecial && duel.Actor.Attack.Target == duel.Target, "The charge must start on the nearest enemy.");
		duel.Tick(10);
		duel.Target.Health = 0;
		duel.FinishAttack();
		var released = duel.Combat.ProjectileEvents.First(e => e.Kind == ProjectileEventKind.Released);
		Require(released.Target == second && duel.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Impacted &&
			duel.Combat.ProjectileEvents[^1].Target == second && Near(second.MaxHealth - second.Health, 16) &&
			duel.Target.Health == 0 && duel.Actor.Mana == 0 && duel.Actor.Hits == 1,
			"The Fire Ball must release on the second enemy when the first dies during the charge.");

		// Com dois inimigos vivos, a Bola sai no mais proximo da soltura, nao no alvo da carga.
		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		var nearer = duel.AddFoe(Vector2.Right);
		duel.Actor.Mana = 60;
		Require(duel.Launch().IsSpecial && duel.Actor.Attack.Target == duel.Target, "The charge must start on the nearest enemy.");
		duel.Target.Position += Vector2.Right;
		nearer.Position -= Vector2.Right;
		Require(duel.Target.Position.DistanceTo(duel.Actor.Position) > nearer.Position.DistanceTo(duel.Actor.Position),
			"The enemies must have different distances at the release.");
		duel.FinishAttack();
		Require(duel.Combat.ProjectileEvents.First(e => e.Kind == ProjectileEventKind.Released).Target == nearer &&
			nearer.Health < nearer.MaxHealth && duel.Target.Health == duel.Target.MaxHealth,
			"The Fire Ball must hit the nearest living enemy at the release.");

		// Projeteis ainda em voo sao dissipados, sem dano, quando o combate termina.
		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(40);
		duel.Combat.DissipatePending();
		Require(duel.Combat.Projectiles.Count == 0 && duel.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Dissipated &&
			duel.Combat.ProjectileEvents[^1].Id == duel.Combat.ProjectileEvents[0].Id && duel.Target.Health == duel.Target.MaxHealth,
			"Pending projectiles must emit Dissipated when discarded at the end of combat.");

		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 30;
		duel.Launch();
		duel.Tick(5);
		duel.Actor.Health = 0;
		duel.Tick(30);
		Require(duel.Actor.Mana == 30 && duel.Actor.Hits == 0 && duel.Target.Health == duel.Target.MaxHealth,
			"A caster defeated before contact resolved its impact.");
	}

	/// <summary>Soltura aos 0,48 s, impacto após 0,30 s de voo, dissipação, mago morto e determinismo.</summary>
	private static void CheckFireballProjectile(GameRules rules, CreatureRoster allies, EnemyRoster enemies,
		CreatureDefinition mage)
	{
		var enemy = enemies.Species[0];
		Require(Near(mage.Ability.ProjectileFlight, 0.3), "The Fire Ball must have a 0.30 s flight.");

		var duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(40);
		var events = duel.Combat.ProjectileEvents;
		Require(events.Count == 1 && events[0].Kind == ProjectileEventKind.Released && Near(events[0].SimTime - 1.0 / 60, 0.48, 1.0 / 60) &&
			duel.Combat.Projectiles.Count == 1 && duel.Actor.Mana == 0 && duel.Target.Health == duel.Target.MaxHealth,
			"The release must create one projectile, empty the mana and deal no damage yet.");
		duel.FinishAttack();
		Require(events.Count == 2 && events[1].Kind == ProjectileEventKind.Impacted &&
			Near(events[1].SimTime - events[0].SimTime, 0.30) && Near(duel.Target.MaxHealth - duel.Target.Health, 16) &&
			duel.Combat.Projectiles.Count == 0 && duel.Traces.Count == 0 && duel.Actor.Hits == 1,
			"The impact must land 0.30 s after the release for the frozen 16 damage, without an AttackTrace.");

		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(40);
		duel.Actor.PowerMultiplier = 3;
		duel.Actor.Health = 0;
		duel.Tick(30);
		Require(Near(duel.Target.MaxHealth - duel.Target.Health, 16) &&
			duel.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Impacted,
			"A caster defeated after the release must still hit, with the damage frozen at the release.");

		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(40);
		duel.Target.Health = 0;
		duel.Tick(30);
		Require(duel.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Dissipated && duel.Actor.Mana == 0 &&
			duel.Target.Health == 0 && duel.Combat.Projectiles.Count == 0, "A dead target must dissipate the projectile.");

		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(40);
		duel.Target.Position += Vector2.Right * 3;
		duel.Tick(30);
		Require(duel.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Dissipated &&
			duel.Target.Health == duel.Target.MaxHealth && duel.Actor.Mana == 0,
			"A target beyond 3 cells must dissipate the projectile without refunding mana.");

		// O limite de 3 celulas e inclusivo; um pouco alem dele dissipa.
		foreach (var (offset, expectHit) in new[] { (3f, true), (3.01f, false) })
		{
			duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
			duel.Actor.Mana = 60;
			duel.Launch();
			duel.Tick(40);
			duel.Target.Position = duel.Actor.Position + Vector2.Right * offset;
			duel.Tick(30);
			Require(duel.Combat.ProjectileEvents[^1].Kind == (expectHit ? ProjectileEventKind.Impacted : ProjectileEventKind.Dissipated) &&
				(duel.Target.Health < duel.Target.MaxHealth) == expectHit,
				$"A target at {offset} cells must {(expectHit ? "be hit" : "dissipate the projectile")}.");
		}

		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(20);
		duel.Actor.Health = 0;
		duel.Tick(60);
		Require(duel.Combat.ProjectileEvents.Count == 0 && duel.Combat.Projectiles.Count == 0 && duel.Actor.Mana == 60,
			"A caster defeated before the release must create no projectile and keep the mana.");

		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		for (int hit = 0; hit < 4; hit++)
		{
			duel.Launch();
			duel.Resolve();
		}
		Require(duel.Combat.ProjectileEvents.Count == 0 && duel.Actor.Mana == 60, "Basic attacks must not create projectiles.");
		duel.Launch();
		double before = duel.Target.Health;
		duel.FinishAttack();
		Require(duel.Combat.ProjectileEvents.Count == 2 && Near(before - duel.Target.Health, 16) && duel.Actor.Mana == 0,
			"Four basic hits must be followed by one Fire Ball.");

		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Launch();
		int maxTraces = 0;
		for (int step = 0; step < 40 && duel.Actor.Hits == 0; step++)
		{
			duel.Tick(1);
			maxTraces = Math.Max(maxTraces, duel.Traces.Count);
		}
		Require(maxTraces == 1, "The basic attack must keep its AttackTrace.");

		var direct = (CreatureDefinition)mage.Duplicate();
		direct.Ability = (AbilityDefinition)mage.Ability.Duplicate();
		direct.Ability.ProjectileFlight = 0;
		duel = new Duel(rules, Spawn(direct, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		Require(Near(duel.Resolve(), 16) && duel.Combat.ProjectileEvents.Count == 0 && duel.Actor.Mana == 0,
			"A zero flight must keep the direct special hit.");

		string First() => RunMageCombat(rules, allies, enemies);
		string log = First();
		Require(log.Contains("Released") && log == First(), "The projectile events must be deterministic for one seed.");
	}

	private static string RunMageCombat(GameRules rules, CreatureRoster allies, EnemyRoster enemies, double delta = CombatStep)
	{
		var run = new ExpeditionRun(rules, allies, enemies, FixtureSeed);
		run.Army[1].Mana = run.Army[1].Definition.Ability.MaxMana;
		var log = new System.Text.StringBuilder();
		for (int call = 0; call < 200000 && !run.AdvanceCombat(delta); call++)
			foreach (var e in run.ProjectileEvents)
				log.Append(FormattableString.Invariant($"{e.Kind}:{e.Id}:{e.SimTime:F6}:{e.Target.Health};"));
		return log.ToString();
	}

	/// <summary>Critérios 1 a 16 da ficha do Mago de Fogo, com o relógio contado em ticks desde o início da ação (soltura no 29, impacto no 47, clipe no 54, intervalo de 84).</summary>
	private static void CheckFireballAcceptance(GameRules rules, CreatureDefinition recruit, CreatureDefinition mage,
		CreatureDefinition enemy)
	{
		const int Release = 29, Impact = 47, ClipEnd = 54, Interval = 84;

		// Criterios 1, 2, 3, 5 e 16: o ciclo completo com um alvo que sempre acerta.
		var duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		var manaAt = new List<int> { 0 };
		var healthAt = new List<double> { duel.Target.Health };
		var attackActive = new List<bool> { false };
		var actions = new List<(int Tick, bool Special)>();
		TimedAttack last = null;
		for (int tick = 1; tick <= Interval * 6 + 10; tick++)
		{
			duel.Tick(1);
			manaAt.Add(duel.Actor.Mana);
			healthAt.Add(duel.Target.Health);
			attackActive.Add(duel.Actor.Attack != null);
			if (duel.Actor.Attack != null && duel.Actor.Attack != last)
				actions.Add((tick, duel.Actor.Attack.IsSpecial));
			last = duel.Actor.Attack ?? last;
		}
		Require(actions.Count >= 6 && actions.Take(6).Select(a => a.Special).SequenceEqual([false, false, false, false, true, false]),
			"The action sequence must be four basics, the Fire Ball, then a basic again (criterion 1).");
		for (int index = 1; index < 6; index++)
			Require(actions[index].Tick - actions[index - 1].Tick == Interval,
				"Actions must start 1.40 s (84 ticks) apart (criterion 5).");
		Require(manaAt.Max() == 60 && manaAt[actions[0].Tick] == 0, "The mana must start at 0 and never pass 60 (criterion 2).");
		for (int index = 0; index < 4; index++)
		{
			int start = actions[index].Tick;
			Require(manaAt[start + 11] == 15 * index && manaAt[start + 12] == 15 * (index + 1) &&
				manaAt[start + ClipEnd] == 15 * (index + 1), "Each basic must add 15 mana exactly at its 200 ms contact (criterion 2).");
		}
		int fire = actions[4].Tick;
		Require(manaAt[fire + Release - 1] == 60 && manaAt[fire + Release] == 0 && healthAt[fire + Impact - 1] == healthAt[fire - 1] &&
			healthAt[fire + Impact] < healthAt[fire + Impact - 1],
			"The mana must reach 0 at the release (tick 29) and the damage must land at the impact (tick 47) (criteria 3 and 5).");
		Require(attackActive[fire + ClipEnd - 1] && !attackActive[fire + ClipEnd] && actions[5].Tick - fire == Interval,
			"The Fire Ball clip must end at 900 ms without moving the next action (criterion 5).");
		Require(Near(healthAt[actions[0].Tick - 1] - healthAt[actions[5].Tick - 1], 40) &&
			actions[5].Tick - actions[0].Tick == 420,
			"Without synergy the observed cycle must be 7.00 s and 40 damage (criterion 16).");

		// Criterio 2: um basico cancelado nao altera a mana (alem de CheckCancelledAttacks, no contato exato).
		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 30;
		duel.Launch();
		duel.Tick(11);
		duel.Target.Health = 0;
		duel.Tick(5);
		Require(duel.Actor.Mana == 30, "A basic attack cancelled just before the contact must not change the mana (criterion 2).");

		// Criterio 4: sem devolucao, e sao necessarios quatro novos basicos.
		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(Release);
		duel.Target.Health = 0;
		duel.Tick(Impact - Release + 5);
		Require(duel.Actor.Mana == 0 && duel.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Dissipated,
			"The dissipated projectile must leave the mana at 0 (criterion 4).");
		duel.Target.Health = duel.Target.MaxHealth;
		var next = new List<bool>();
		last = duel.Actor.Attack;
		for (int tick = 0; tick < Interval * 5 + 10; tick++)
		{
			duel.Tick(1);
			if (duel.Actor.Attack != null && duel.Actor.Attack != last)
				next.Add(duel.Actor.Attack.IsSpecial);
			last = duel.Actor.Attack ?? last;
		}
		Require(next.Take(5).SequenceEqual([false, false, false, false, true]),
			"Four new basics must be needed before the next Fire Ball (criterion 4).");

		// Criterios 6 e 9: alvo fixado na soltura; a morte antes do impacto dissipa. (CheckCancelledAttacks cobre a troca do mais proximo.)
		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		var other = duel.AddFoe(Vector2.Right);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(Release);
		var chosen = duel.Combat.ProjectileEvents[^1].Target;
		Require(chosen == duel.Target, "The release must pick the nearest living enemy.");
		duel.Target.Position += Vector2.Right * 3;
		other.Position = duel.Actor.Position + Vector2.Right;
		duel.Tick(Impact - Release);
		Require(duel.Combat.ProjectileEvents[^1].Target == chosen && duel.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Dissipated &&
			other.Health == other.MaxHealth, "A change of the nearest enemy after the release must not change the target (criterion 6).");

		// Criterio 7: alcance de 3 celulas medido no impacto, a partir do Mago (inclusive).
		foreach (var (distance, hit) in new[] { (3f, true), (3.02f, false) })
		{
			duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
			duel.Actor.Mana = 60;
			duel.Launch();
			duel.Tick(Release);
			duel.Target.Position = duel.Actor.Position + Vector2.Right * 5;
			duel.Tick(Impact - Release - 1);
			Require(duel.Target.Health == duel.Target.MaxHealth, "The range must not be checked before the impact.");
			duel.Target.Position = duel.Actor.Position + Vector2.Right * distance;
			duel.Tick(1);
			Require((duel.Target.Health < duel.Target.MaxHealth) == hit && duel.Combat.ProjectileEvents[^1].Kind ==
				(hit ? ProjectileEventKind.Impacted : ProjectileEventKind.Dissipated),
				$"The range check at the impact failed for a target at {distance} cells (criterion 7).");
		}

		// Criterios 8 e 12: Mago morto entre 480 e 779 ms; o alcance parte da casa dele.
		foreach (var (killAfter, distance, hit) in new[] { (0, 3f, true), (Impact - Release - 1, 3f, true), (0, 3.02f, false) })
		{
			duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
			duel.Actor.Mana = 60;
			duel.Launch();
			duel.Tick(Release);
			duel.Tick(killAfter);
			var cell = duel.Actor.Position;
			duel.Actor.Health = 0;
			duel.Target.Position = cell + Vector2.Right * distance;
			duel.Tick(Impact - Release - killAfter);
			Require(duel.Actor.Position == cell && (duel.Target.Health < duel.Target.MaxHealth) == hit &&
				duel.Combat.ProjectileEvents[^1].Kind == (hit ? ProjectileEventKind.Impacted : ProjectileEventKind.Dissipated) &&
				duel.Combat.Projectiles.Count == 0, "A Mage defeated after the release must resolve from its own cell (criteria 8 and 12).");
		}

		// Criterio 10: o dano fica fixado no Poder efetivo da soltura, para cima e para baixo.
		foreach (var (before, after, expected) in new[] { (1.25, 1.0, 20.0), (1.0, 1.25, 16.0) })
		{
			duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
			duel.Actor.PowerMultiplier = before;
			duel.Actor.Mana = 60;
			duel.Launch();
			duel.Tick(Release);
			duel.Actor.PowerMultiplier = after;
			duel.Tick(Impact - Release);
			Require(Near(duel.Target.MaxHealth - duel.Target.Health, expected),
				"A Power change between the release and the impact must not change the damage (criterion 10).");
		}

		// Criterio 11: morte antes da soltura (ticks 0 a 28), inclusive no ultimo tick antes dela.
		foreach (int alive in new[] { 0, 14, Release - 1 })
		{
			duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
			duel.Actor.Mana = 60;
			duel.Launch();
			duel.Tick(alive);
			duel.Actor.Health = 0;
			duel.Tick(Impact + 10);
			Require(duel.Combat.ProjectileEvents.Count == 0 && duel.Combat.Projectiles.Count == 0 && duel.Actor.Mana == 60 &&
				duel.Target.Health == duel.Target.MaxHealth, "A Mage defeated before the release must deal no damage and keep the mana (criterion 11).");
		}

		// Criterio 13: so o alvo escolhido sofre dano, sem area nem dano ao longo do tempo.
		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		var beside = duel.AddFoe(Vector2.Up);
		var behind = duel.AddFoe(Vector2.Right);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(Impact);
		double dealt = duel.Target.MaxHealth - duel.Target.Health;
		duel.Tick(Interval - Impact - 2);
		Require(Near(dealt, 16) && Near(duel.Target.MaxHealth - duel.Target.Health, 16) && beside.Health == beside.MaxHealth &&
			behind.Health == behind.MaxHealth, "The Fire Ball must hit only the selected target, without area or damage over time (criterion 13).");

		// Criterio 14: a mana do Mago e o contador do Recruta sao isolados.
		var recruitAlone = ActionLog(rules, recruit, null, enemy, recruitCounter: 0, mageMana: 0, Interval * 6)[0];
		var mageAlone = ActionLog(rules, null, mage, enemy, recruitCounter: 0, mageMana: 0, Interval * 6)[1];
		var together = ActionLog(rules, recruit, mage, enemy, recruitCounter: 0, mageMana: 60, Interval * 6);
		Require(together[0].SequenceEqual(recruitAlone), "The Mage mana must not alter the Recruit special cadence (criterion 14).");
		together = ActionLog(rules, recruit, mage, enemy, recruitCounter: 2, mageMana: 0, Interval * 6);
		Require(together[1].SequenceEqual(mageAlone), "The Recruit counter must not alter the Mage cadence (criterion 14).");

		// Criterio 15: o marco visual de soltura existe aos 480 ms e a simulacao entrega soltura e impacto a 480 e 780 ms.
		using var json = System.Text.Json.JsonDocument.Parse(
			Godot.FileAccess.GetFileAsString("res://art/characters/fire-mage/special-attack/animation.json"));
		var release = json.RootElement.GetProperty("events").EnumerateArray()
			.Single(e => e.GetProperty("name").GetString() == "visual_fireball_release");
		Require(release.GetProperty("time_ms").GetInt32() == 480 && Near(mage.Ability.Contact, 0.48) &&
			Near(mage.Ability.Contact + mage.Ability.ProjectileFlight, 0.78) && Near(mage.Ability.Duration, 0.9),
			"The visual release marker and the simulated release and impact times must be 480 ms and 780 ms (criterion 15).");

		// Decisao 022 e sem duplicidade: dissipar no fim do combate nao deixa projetil nem evento orfao.
		duel = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		duel.Actor.Mana = 60;
		duel.Launch();
		duel.Tick(Release + 5);
		duel.Combat.DissipatePending();
		int events = duel.Combat.ProjectileEvents.Count;
		duel.Tick(Impact);
		Require(events == 2 && duel.Combat.ProjectileEvents.Count == 2 && duel.Target.Health == duel.Target.MaxHealth,
			"A projectile dissipated at the combat end must not impact or emit a second terminal event.");
	}

	/// <summary>Registra, por ator, o tick e o tipo de cada ação iniciada. Cria Recruta e Mago no mesmo duelo quando ambos vêm preenchidos.</summary>
	private static List<(int Tick, bool Special)>[] ActionLog(GameRules rules, CreatureDefinition recruit, CreatureDefinition mage,
		CreatureDefinition enemy, int recruitCounter, int mageMana, int ticks)
	{
		var units = new List<CreatureState>();
		if (mage != null)
			units.Add(Spawn(mage, new Vector2(0, 2)));
		if (recruit != null)
			units.Add(Spawn(recruit, new Vector2(1, 1)));
		var duel = new Duel(rules, units[0], enemy);
		for (int index = 1; index < units.Count; index++)
			duel.AddAlly(units[index]);
		foreach (var unit in units)
		{
			unit.BasicHitsSinceSpecial = unit.UsesMana ? 0 : recruitCounter;
			unit.Mana = unit.UsesMana ? mageMana : 0;
		}
		var logs = new List<(int, bool)>[2] { [], [] };
		var last = new TimedAttack[2];
		for (int tick = 1; tick <= ticks; tick++)
		{
			duel.Tick(1);
			foreach (var unit in units)
			{
				int slot = unit.UsesMana ? 1 : 0;
				if (unit.Attack != null && unit.Attack != last[slot])
					logs[slot].Add((tick, unit.Attack.IsSpecial));
				last[slot] = unit.Attack ?? last[slot];
			}
		}
		return logs;
	}

	/// <summary>Os eventos do projétil dependem apenas dos passos fixos, não do tamanho dos quadros entregues.</summary>
	private static void CheckFrameRateIndependence(GameRules rules, CreatureRoster allies, EnemyRoster enemies)
	{
		string reference = RunMageCombat(rules, allies, enemies);
		Require(reference.Contains("Released") && reference == RunMageCombat(rules, allies, enemies, 1.0 / 144) &&
			reference == RunMageCombat(rules, allies, enemies, 1.0 / 30) && reference == RunMageCombat(rules, allies, enemies, 0.0071),
			"The projectile events must not depend on the frame rate.");
	}

	/// <summary>Habilidade Física escala com o Ataque e a de Magia com o Poder, sem misturar os atributos.</summary>
	private static void CheckPhysicalAndMagicDamage(GameRules rules, CreatureDefinition recruit,
		CreatureDefinition mage, CreatureDefinition enemy)
	{
		var warrior = new Duel(rules, Spawn(recruit, new Vector2(0, 2)), enemy);
		warrior.Actor.Power = 50;
		warrior.Actor.PowerMultiplier = 1.25;
		warrior.Actor.BasicHitsSinceSpecial = recruit.Ability.BasicHitsRequired;
		Require(warrior.Launch().IsSpecial && Near(warrior.Resolve(), 14) && warrior.Actor.Mana == 0,
			"A Physical special must ignore Power and deal 1.75 x Attack (14).");

		warrior = new Duel(rules, Spawn(recruit, new Vector2(0, 2)), enemy);
		warrior.Actor.Damage = 10;
		warrior.Actor.BasicHitsSinceSpecial = 2;
		warrior.Launch();
		Require(Near(warrior.Resolve(), 17.5), "A Recruit special must scale with its Attack (17.5).");

		warrior = new Duel(rules, Spawn(recruit, new Vector2(0, 2)), enemy);
		warrior.Actor.AttackMultiplier = 1.15;
		warrior.Actor.BasicHitsSinceSpecial = 2;
		warrior.Launch();
		Require(Near(warrior.Resolve(), 16.1), "The Warrior bonus must be applied once to the Recruit special (16.1).");

		var caster = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		caster.Actor.Damage = 100;
		caster.Actor.AttackMultiplier = 1.15;
		caster.Actor.Mana = 60;
		caster.Launch();
		Require(Near(caster.Resolve(), 16), "A Magic special must ignore Attack and the Warrior multiplier.");

		caster = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		caster.Actor.PowerMultiplier = 1.25;
		caster.Actor.Mana = 60;
		caster.Launch();
		Require(Near(caster.Resolve(), 20), "A Magic special must scale with the effective Power (20).");

		caster = new Duel(rules, Spawn(mage, new Vector2(0, 2)), enemy);
		caster.Actor.PowerMultiplier = 1.25;
		caster.Launch();
		Require(Near(caster.Resolve(), 6), "The Mage multiplier must not change the basic Attack.");
	}

	/// <summary>Com Guerreiro e Mago ativos ao mesmo tempo, cada multiplicador atinge apenas a própria classe.</summary>
	private static void CheckSynergiesWithoutInterference(GameRules rules, CreatureRoster allies, EnemyRoster enemies,
		CreatureDefinition recruit, CreatureDefinition mage)
	{
		var qaWarrior = (CreatureDefinition)recruit.Duplicate();
		qaWarrior.SpeciesId = "qa_warrior_partner";
		var qaMage = (CreatureDefinition)mage.Duplicate();
		qaMage.SpeciesId = "qa_mage_partner";
		var qaAllies = new CreatureRoster { Species = new(allies.Species.Concat([qaWarrior, qaMage])) };
		var qaRules = (GameRules)rules.Duplicate(true);
		qaRules.OpeningOverrideIds = [RecruitId, MageId, qaWarrior.SpeciesId, qaMage.SpeciesId];
		var run = new ExpeditionRun(qaRules, qaAllies, enemies, FixtureSeed);
		var warrior = run.Army[0];
		var caster = run.Army[1];
		var (_, classes) = run.CountComposition();
		Require(classes.GetValueOrDefault("Warrior") == 2 && classes.GetValueOrDefault("Mage") == 2,
			"The QA composition must hold two Warrior species and two Mage species.");
		warrior.Mana = caster.Mana = 20;

		run.BeginCombat();
		Require(run.Synergies.IsActive("warrior") && run.Synergies.IsActive("mage") && run.Synergies.IsActive("human") &&
			Near(warrior.AttackMultiplier, 1.15) && Near(warrior.PowerMultiplier, 1) &&
			Near(caster.AttackMultiplier, 1) && Near(caster.PowerMultiplier, 1.25),
			"Warrior and Mage synergies must each affect only their own class.");

		var warriorDuel = new Duel(qaRules, warrior, enemies.Species[0]);
		warriorDuel.Actor.BasicHitsSinceSpecial = 2;
		Require(warriorDuel.Launch().IsSpecial && Near(warriorDuel.Resolve(), 16.1),
			"The Recruit special with the Warrior synergy must deal 16.1.");
		var casterDuel = new Duel(qaRules, caster, enemies.Species[0]);
		Require(!casterDuel.Launch().IsSpecial && Near(casterDuel.Resolve(), 6),
			"The Mage synergy changed the basic Attack.");
		casterDuel.Actor.Mana = caster.Definition.Ability.MaxMana;
		Require(casterDuel.Launch().IsSpecial && Near(casterDuel.Resolve(), 20),
			"The Fire Ball with the Mage synergy must deal 20.");

		run.Foes[0].Health = 0;
		Require(run.AdvanceCombat(CombatStep) && !run.Synergies.IsActive("mage") && !run.Synergies.IsActive("warrior") &&
			Near(warrior.AttackMultiplier, 1) && Near(caster.PowerMultiplier, 1),
			"Combat end did not restore the Attack and Power multipliers.");
		run.Settle();
		caster.Mana = 45;
		RewardScenario.ResolveAndAdvance(run);
		Require(caster.Mana == 0 && warrior.Mana == 0, "Mana was not reset for the next combat.");

		var singleMage = new ExpeditionRun(rules, allies, enemies, FixtureSeed);
		singleMage.BeginCombat();
		Require(!singleMage.Synergies.IsActive("mage") && Near(singleMage.Army[1].PowerMultiplier, 1) &&
			singleMage.Synergies.IsActive("human"),
			"A single Mage species must not activate the Mage synergy, while Recruit and Mage activate Human.");
	}

	/// <summary>O catálogo de sinergias do Resource governa os efeitos, e um catálogo inválido é recusado.</summary>
	private static void CheckSynergyCatalog(GameRules rules, CreatureRoster allies, EnemyRoster enemies)
	{
		static SynergyDefinition Synergy(string id, TraitCategory category, string trait, int threshold, SynergyEffect effect,
			double value) => new() { Id = id, Category = category, Trait = trait, Threshold = threshold, Effect = effect, Value = value };

		GameRules With(params SynergyDefinition[] synergies)
		{
			var copy = (GameRules)rules.Duplicate(true);
			copy.Synergies = new(synergies);
			return copy;
		}

		var custom = new ExpeditionRun(With(Synergy("arcane", TraitCategory.Class, "Mage", 1, SynergyEffect.PowerMultiplier, 2),
			Synergy("hardy", TraitCategory.Race, "Human", 1, SynergyEffect.MaxHealthFlat, 10)), allies, enemies, FixtureSeed);
		custom.BeginCombat();
		var customMage = custom.Army.Single(unit => unit.Definition.ClassName == "Mage");
		Require(custom.Synergies.IsActive("arcane") && !custom.Synergies.IsActive("human") && Near(customMage.PowerMultiplier, 2) &&
			Near(customMage.AttackMultiplier, 1) && customMage.MaxHealth == customMage.Definition.BaseHealth + 10,
			"A synergy defined only in the Resource catalog must apply its own effect.");

		var empty = new ExpeditionRun(With(), allies, enemies, FixtureSeed);
		empty.BeginCombat();
		Require(empty.Army.All(unit => Near(unit.AttackMultiplier, 1) && unit.MaxHealth == unit.Definition.BaseHealth),
			"An empty synergy catalog must apply no effect.");

		var human = Synergy("human", TraitCategory.Race, "Human", 2, SynergyEffect.MaxHealthFlat, 30);
		void RequireRejectedCatalog(SynergyDefinition broken, string description) =>
			RequireRejectedRun(With(human, broken), allies, enemies, description);

		RequireRejectedCatalog(null, "an empty synergy entry");
		RequireRejectedCatalog(Synergy("human", TraitCategory.Class, "Mage", 2, SynergyEffect.PowerMultiplier, 1.25), "a duplicate synergy ID");
		RequireRejectedCatalog(Synergy("", TraitCategory.Class, "Mage", 2, SynergyEffect.PowerMultiplier, 1.25), "an empty synergy ID");
		RequireRejectedCatalog(Synergy("x", (TraitCategory)7, "Mage", 2, SynergyEffect.PowerMultiplier, 1.25), "an unknown category");
		RequireRejectedCatalog(Synergy("x", TraitCategory.Class, "Mage", 2, (SynergyEffect)7, 1.25), "an unknown effect");
		RequireRejectedCatalog(Synergy("x", TraitCategory.Class, "", 2, SynergyEffect.PowerMultiplier, 1.25), "an empty trait");
		RequireRejectedCatalog(Synergy("x", TraitCategory.Race, "Human", 3, SynergyEffect.PowerMultiplier, 1.25), "a duplicate category and trait");
		RequireRejectedCatalog(Synergy("x", TraitCategory.Class, "Mage", 0, SynergyEffect.PowerMultiplier, 1.25), "a zero threshold");
		RequireRejectedCatalog(Synergy("x", TraitCategory.Class, "Mage", 2, SynergyEffect.PowerMultiplier, 0), "a zero value");
		RequireRejectedCatalog(Synergy("x", TraitCategory.Class, "Mage", 2, SynergyEffect.PowerMultiplier, double.NaN), "a non-finite value");
		RequireRejectedCatalog(Synergy("x", TraitCategory.Class, "Mage", 2, SynergyEffect.MaxHealthFlat, 10.5), "a fractional health bonus");
	}

	private static void CheckCatalogValidation(GameRules rules, CreatureRoster allies, EnemyRoster enemies, CreatureDefinition mage)
	{
		void RequireRejected(Action<CreatureDefinition> change, string description)
		{
			var broken = (CreatureDefinition)mage.Duplicate();
			broken.Ability = (AbilityDefinition)mage.Ability.Duplicate();
			change(broken);
			var roster = new CreatureRoster { Species = new(allies.Species.Select(species => species == mage ? broken : species)) };
			RequireRejectedRun(rules, roster, enemies, description);
		}

		RequireRejected(definition => definition.Ability.ManaPerHit = 0, "mana maximum without a mana gain");
		RequireRejected(definition => definition.Ability.MaxMana = -1, "a negative mana maximum");
		RequireRejected(definition => definition.BasePower = -1, "a negative Power");
		RequireRejected(definition => definition.Ability.Ratio = -1, "a negative special ratio");
		RequireRejected(definition => definition.Ability.Ratio = double.NaN, "a non-finite special ratio");
		RequireRejected(definition => definition.Ability.Ratio = 0, "a special without damage");
		RequireRejected(definition => definition.Ability.Scaling = (SpecialScaling)7, "an unknown scaling");
		RequireRejected(definition => definition.Ability.ProjectileFlight = -0.1, "a negative projectile flight");
		RequireRejected(definition => definition.Ability.ProjectileFlight = double.NaN, "a NaN projectile flight");
		RequireRejected(definition => definition.Ability.ProjectileFlight = 0.5, "a flight that outlasts the clip");
		RequireRejected(definition => definition.Ability.ProjectileRange = 0, "a projectile without range");
		RequireRejected(definition => definition.Ability.ProjectileRange = double.NaN, "a NaN projectile range");
		RequireRejected(definition => definition.Ability.MaxMana = 0, "a mana-free special without a basic hit count");

		var noStart = (GameRules)rules.Duplicate(true);
		noStart.OpeningOverrideIds = [];
		noStart.OpeningPoolIds = [];
		RequireRejectedRun(noStart, allies, enemies, "an empty starting formation");
		var unknown = (GameRules)rules.Duplicate(true);
		unknown.OpeningOverrideIds = [RecruitId, "removed_ally"];
		RequireRejectedRun(unknown, allies, enemies, "an unknown starting ally");
		var unknownPool = (GameRules)rules.Duplicate(true);
		unknownPool.OpeningOverrideIds = [];
		unknownPool.OpeningPoolIds = [RecruitId, "removed_ally"];
		RequireRejectedRun(unknownPool, allies, enemies, "an unknown opening pool species");

		var run = new ExpeditionRun(rules, allies, enemies, FixtureSeed);
		int deckSize = run.DeckSize;
		Require(!run.Advance().Ok && run.Floor == 1 && run.DeckSize == deckSize,
			"Ascending before the floor is cleared must be rejected without changing the deck.");
	}

	private static void RequireRejectedRun(GameRules rules, CreatureRoster allies, EnemyRoster enemies, string description)
	{
		try
		{
			_ = new ExpeditionRun(rules, allies, enemies, FixtureSeed);
		}
		catch (ArgumentException)
		{
			return;
		}
		throw new InvalidOperationException($"The run accepted {description}.");
	}

	private static CreatureState Spawn(CreatureDefinition definition, Vector2 position) => new()
	{
		Definition = definition,
		Home = position,
		Position = position,
		StepOrigin = position,
		MaxHealth = definition.BaseHealth,
		Health = definition.BaseHealth,
		Damage = definition.BaseDamage,
		Power = definition.BasePower,
		AttackInterval = definition.AttackInterval,
		Cooldown = 0
	};

	private static bool Near(double left, double right, double tolerance = Tolerance) => Math.Abs(left - right) < tolerance;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}

	/// <summary>Um conjurador contra um alvo imóvel e resistente, avançado em passos fixos de 1/60 s.</summary>
	private sealed class Duel
	{
		private readonly CombatSimulation combat;
		private readonly List<CreatureState> army;
		private readonly List<CreatureState> foes;
		private readonly List<AttackTrace> traces = [];

		public CombatSimulation Combat => combat;
		public List<AttackTrace> Traces => traces;
		public CreatureState Actor { get; }
		public CreatureState Target { get; }

		public Duel(GameRules rules, CreatureState actor, CreatureDefinition enemy)
		{
			combat = new CombatSimulation(rules, new BoardLayout(rules), rules.MovementSpeed);
			Actor = actor;
			var position = actor.Position + Vector2.Right;
			Target = new CreatureState
			{
				Definition = enemy, IsEnemy = true, Home = position, Position = position, StepOrigin = position,
				MaxHealth = 100000, Health = 100000, AttackInterval = 1000, Cooldown = 1000
			};
			army = [Actor];
			foes = [Target];
		}

		public void AddAlly(CreatureState ally) => army.Add(ally);

		public CreatureState AddFoe(Vector2 offsetFromTarget)
		{
			var position = Target.Position + offsetFromTarget;
			var foe = new CreatureState
			{
				Definition = Target.Definition, IsEnemy = true, Home = position, Position = position, StepOrigin = position,
				MaxHealth = 100000, Health = 100000, AttackInterval = 1000, Cooldown = 1000
			};
			foes.Add(foe);
			return foe;
		}

		public void Tick(int count)
		{
			for (int index = 0; index < count; index++)
				combat.Tick(CombatStep, army, foes, traces);
		}

		/// <summary>Libera a recarga e avança um passo para que o conjurador trave o alvo e escolha o ataque.</summary>
		public TimedAttack Launch()
		{
			Actor.Cooldown = 0;
			Tick(1);
			Require(Actor.Attack != null, "The attack did not start.");
			return Actor.Attack;
		}

		public void FinishAttack()
		{
			for (int step = 0; step < 70 && Actor.Attack != null; step++)
				Tick(1);
			Require(Actor.Attack == null, "The attack did not finish within its duration.");
		}

		/// <summary>Conclui o ataque em andamento e devolve o dano causado ao alvo.</summary>
		public double Resolve()
		{
			double before = Target.Health;
			FinishAttack();
			return before - Target.Health;
		}
	}
}
