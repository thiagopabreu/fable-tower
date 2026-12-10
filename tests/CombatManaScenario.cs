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
		var allies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
		var enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
		Require(rules != null && allies != null && enemies != null, "Mana scenario could not load the game Resources.");
		var recruit = allies.Species.Single(species => species.SpeciesId == RecruitId);
		var liveMage = allies.Species.Single(species => species.SpeciesId == MageId);

		CheckMageDefinition(liveRules, allies, liveMage);
		// As regras de combate usam um mago de referência, para que o ajuste fino do balanceamento não quebre os testes.
		var mage = ReferenceMage(liveMage);
		var fixtureAllies = new CreatureRoster { Species = new(allies.Species.Select(species => species == liveMage ? mage : species)) };
		CheckManaCycle(rules, mage, enemies.Species[0]);
		CheckPerCreatureMaximum(rules, mage, enemies.Species[0]);
		CheckCancelledAttacks(rules, mage, enemies.Species[0]);
		CheckFireballProjectile(rules, fixtureAllies, enemies, mage);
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
		reference.StartingAllyIds = [RecruitId, MageId];
		reference.StartingDeck = [RecruitId, RecruitId, MageId, MageId];
		return reference;
	}

	/// <summary>Confere a identidade do Mago vivo e que o GameRules real só referencia aliados do catálogo real, sem fixar a formação.</summary>
	private static void CheckMageDefinition(GameRules liveRules, CreatureRoster allies, CreatureDefinition mage)
	{
		Require(mage.Ability != null && mage.Ability.Name == "Bola de Fogo", "The Fire Mage must keep the Fire Ball ability.");
		CreatureAnimationPlayback.Validate(mage);
		var ids = allies.Species.Select(species => species.SpeciesId).ToHashSet(StringComparer.Ordinal);
		Require(liveRules.StartingAllyIds.Length > 0 &&
			liveRules.StartingAllyIds.All(ids.Contains) && liveRules.StartingDeck.All(ids.Contains),
			"The real starting allies and deck must be non-empty and reference allied species.");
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

	private static string RunMageCombat(GameRules rules, CreatureRoster allies, EnemyRoster enemies)
	{
		var run = new ExpeditionRun(rules, allies, enemies, FixtureSeed);
		run.Army[1].Mana = run.Army[1].Definition.Ability.MaxMana;
		var log = new System.Text.StringBuilder();
		for (int tick = 0; tick < 3600 && !run.AdvanceCombat(CombatStep); tick++)
			foreach (var e in run.ProjectileEvents)
				log.Append(FormattableString.Invariant($"{e.Kind}:{e.Id}:{e.SimTime:F6}:{e.Target.Health};"));
		return log.ToString();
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
		Require(Near(warrior.Resolve(), 17.5), "An Astral Recruit special must scale with its Attack (17.5).");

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
		qaRules.StartingAllyIds = [RecruitId, MageId, qaWarrior.SpeciesId, qaMage.SpeciesId];
		qaRules.MarkChance = 0;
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
		run.Advance(extraMana: true);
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
		noStart.StartingAllyIds = [];
		RequireRejectedRun(noStart, allies, enemies, "an empty starting formation");
		var unknown = (GameRules)rules.Duplicate(true);
		unknown.StartingAllyIds = [RecruitId, "removed_ally"];
		RequireRejectedRun(unknown, allies, enemies, "an unknown starting ally");

		var run = new ExpeditionRun(rules, allies, enemies, FixtureSeed);
		var deck = run.Deck.ToArray();
		Require(run.UndiscoveredCount == 0 && run.Advance(extraMana: false) == "The survivors reached the next floor." &&
			run.Deck.SequenceEqual(deck), "An empty discovery pool must advance without error or deck changes.");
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
