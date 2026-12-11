using Godot;

internal static class RecruitScenario
{
	private const string RecruitId = "tower_recruit";
	private const int FixtureSeed = 20261209;
	private const int FirstManualOfferSeed = 1711;
	private const double CombatStep = 1.0 / 60;
	private const double Tolerance = 1e-6;

	internal static void Check()
	{
		var rules = CombatManaScenario.ReferenceRules(GD.Load<GameRules>("res://balance/GameRules.tres"));
		var allies = CombatManaScenario.ReferenceAllies(GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres"), rules);
		var enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
		Require(rules != null && allies != null && enemies != null, "Recruit scenario could not load the game Resources.");
		Require(Near(rules.MovementSpeed, 0.65), "Recruit must use the global board movement speed.");

		var recruit = allies.Species.Single(species => species.SpeciesId == RecruitId);
		CheckDefinitionAndVisuals(recruit, rules.StartingDeck);
		CheckRecruitment(rules, allies, enemies, recruit);
		CheckTimedAttacks(recruit, enemies.Species[0], rules);
		CheckSynergiesAndReset(rules, allies, enemies, recruit);
		GD.Print($"PASS: Recruit scenario, manual offer seed {ManualOfferSeed(rules, allies, enemies)}, synergy fixture seed {FixtureSeed}.");
	}

	/// <summary>Primeira semente a partir de 1711 cuja mão inicial oferece o Recruta, para a compra manual.</summary>
	private static int ManualOfferSeed(GameRules rules, CreatureRoster allies, EnemyRoster enemies) =>
		Enumerable.Range(FirstManualOfferSeed, 64).First(seed => new ExpeditionRun(rules, allies, enemies, seed)
			.Hand.Any(card => card.Id == RecruitId));

	private static void CheckDefinitionAndVisuals(CreatureDefinition recruit, string[] startingDeck)
	{
		Require(recruit.Level == 1 && recruit.Race == "Human" && recruit.ClassName == "Warrior" &&
			recruit.BaseHealth == 62 && recruit.BaseDamage == 8 && Near(recruit.AttackInterval, 1.15) &&
			Near(recruit.AttackRange, 1) && recruit.ManaCost == 2,
			"Recruit's approved level, traits or combat attributes differ.");
		Require(startingDeck.Count(id => id == RecruitId) == 2,
			"The starting summon deck must contain two Recruit copies.");
		Require(recruit.Ability != null && recruit.Ability.BasicHitsRequired == 2 &&
			recruit.Ability.Scaling == SpecialScaling.Physical && recruit.Ability.FixedDamage == 0 &&
			Near(recruit.Ability.Ratio, 1.75) && recruit.Ability.MaxMana == 0 && recruit.BasePower == 0 &&
			Near(recruit.BasicContact, 0.370) &&
			Near(recruit.Ability.Contact, 0.455),
			"Recruit's attack cadence or contact timing differs from the approved definition.");

		CreatureAnimationPlayback.Validate(recruit);
		var visuals = recruit.Visuals;
		var frames = visuals.Frames;
		Require(visuals.Pivot == new Vector2(32, 62) && visuals.Portrait.Region == new Rect2(0, 0, 64, 64) &&
			visuals.Portrait == frames.GetFrameTexture("idle", 0),
			"Recruit's board pivot or idle portrait differs from its approved master sprite.");
		CheckClip(frames, "idle", [0.300, 0.200, 0.220, 0.280], loop: true);
		CheckClip(frames, "run", [0.070, 0.060, 0.060, 0.050, 0.070, 0.060, 0.060, 0.050], loop: true);
		CheckClip(frames, "basic_attack", [0.070, 0.085, 0.080, 0.090, 0.045, 0.070, 0.055, 0.090, 0.115], loop: false);
		CheckClip(frames, "special_attack", [0.075, 0.085, 0.100, 0.150, 0.045, 0.080, 0.070, 0.100, 0.130], loop: false);
		CheckClip(frames, "hit", [0.050, 0.075, 0.085, 0.090], loop: false);
		CheckClip(frames, "death", [0.055, 0.085, 0.105, 0.095, 0.085, 0.100, 0.250], loop: false);

		var basicContact = frames.GetFrameTexture("basic_attack", 5) as AtlasTexture;
		var specialContact = frames.GetFrameTexture("special_attack", 5) as AtlasTexture;
		Require(basicContact?.Region == new Rect2(128, 64, 64, 64) &&
			specialContact?.Region == new Rect2(128, 64, 64, 64),
			"The basic or special attack contact frame is not frame 5 in its sheet.");
		Require(Near(SumFrameDurations(frames, "basic_attack", 5), recruit.BasicContact) &&
			Near(SumFrameDurations(frames, "special_attack", 5), recruit.Ability.Contact),
			"Attack contacts do not align with frame 5 in the approved animation sheets.");

		var actor = MakeActor(recruit, new Vector2(0, 2));
		var playback = new CreatureAnimationPlayback(visuals, 0);
		playback.Observe(actor, 0, 0, inCombat: false);
		Require(playback.TextureFor(actor, 0, 0) == frames.GetFrameTexture("idle", 0),
			"Idle playback did not begin with its first frame.");
		actor.IsMoving = true;
		playback.Observe(actor, 0.1, 0, inCombat: true);
		Require(playback.TextureFor(actor, 0.1, 0) == frames.GetFrameTexture("run", 0),
			"Movement playback did not begin with its first run frame.");
		playback.Observe(actor, 0.2, 0, inCombat: false);
		Require(actor.IsMoving && playback.TextureFor(actor, 0.2, 0) == frames.GetFrameTexture("idle", 0),
			"Run playback continued after combat left a movement step unfinished.");
		actor.HitVersion++;
		playback.Observe(actor, 0.21, 0.01, inCombat: false);
		Require(playback.TextureFor(actor, 0.21, 0.01) == frames.GetFrameTexture("hit", 0),
			"A queued hit reaction was suppressed outside combat.");
	}

	private static void CheckClip(SpriteFrames frames, string name, double[] durations, bool loop)
	{
		var animation = new StringName(name);
		var loopMode = loop ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None;
		Require(frames.HasAnimation(animation) && frames.GetFrameCount(animation) == durations.Length &&
			frames.GetAnimationLoopMode(animation) == loopMode && Near(frames.GetAnimationSpeed(animation), 1),
			$"The {name} clip has the wrong frame count, loop setting or playback speed.");
		for (int index = 0; index < durations.Length; index++)
			Require(Near(frames.GetFrameDuration(animation, index), durations[index]),
				$"The {name} clip has a wrong duration for frame {index}.");
	}

	private static double SumFrameDurations(SpriteFrames frames, string name, int count)
	{
		double total = 0;
		for (int index = 0; index < count; index++)
			total += frames.GetFrameDuration(name, index) / frames.GetAnimationSpeed(name);
		return total;
	}

	private static void CheckRecruitment(GameRules rules, CreatureRoster allies, EnemyRoster enemies,
		CreatureDefinition recruit)
	{
		var run = new ExpeditionRun(rules, allies, enemies, ManualOfferSeed(rules, allies, enemies));
		Require(run.Hand.Count(card => card.Id == RecruitId) == 2 && run.DeckSize == 4 &&
			run.Army.Count(unit => unit.Definition == recruit) == 1,
			"The expedition summon deck or formation did not retain the starting Recruit copies.");
		int offerIndex = run.Hand.ToList().FindIndex(card => card.Id == RecruitId);
		int manaBeforePurchase = run.Mana;
		Require(offerIndex >= 0 && run.PlayCreature(offerIndex).Message.Contains(recruit.DisplayName, StringComparison.Ordinal),
			"The Recruit card could not be summoned.");
		var summoned = run.Army.Last();
		Require(summoned.Definition == recruit && run.Army.Count == 3, "The summoned Recruit did not join the formation.");
		Require(run.Mana == manaBeforePurchase - 2 && summoned.Health == 62 && summoned.MaxHealth == 62 &&
			Near(summoned.Damage, 8) && Near(summoned.AttackInterval, 1.15),
			"Recruit purchase cost or summoned base stats are wrong.");
		var destination = run.Layout.AlliedCells.Last();
		Require(run.TryPlaceAlly(summoned, destination) && summoned.Home == destination && summoned.Position == destination,
			"Recruit could not be repositioned on an allied formation cell.");
		summoned.Health = 0;
		Require(run.Settle() == 1 && run.DeckSize == 4 && run.Hand.Count(card => card.Id == RecruitId) == 2,
			"A defeated Recruit must leave the deck unchanged (decision 071).");
	}

	private static void CheckTimedAttacks(CreatureDefinition recruit, CreatureDefinition enemyDefinition, GameRules rules)
	{
		var actor = MakeActor(recruit, new Vector2(0, 2));
		var primary = MakeTarget(enemyDefinition, new Vector2(1, 2));
		var secondary = MakeTarget(enemyDefinition, new Vector2(0, 1));
		List<CreatureState> army = [actor];
		List<CreatureState> foes = [primary, secondary];
		List<AttackTrace> traces = [];
		var combat = new CombatSimulation(rules, new BoardLayout(rules), rules.MovementSpeed);
		double clock = 0;
		var playback = new CreatureAnimationPlayback(recruit.Visuals, clock);
		playback.Observe(actor, clock, 0, inCombat: true);

		ResolveAttack(combat, army, foes, traces, actor, primary, 8, false, ref clock);
		Require(actor.Hits == 1 && actor.BasicHitsSinceSpecial == 1,
			"The first valid basic impact did not advance the attack counter once.");
		ResolveAttack(combat, army, foes, traces, actor, primary, 8, false, ref clock,
			playback, receiveHitDuringAction: true);
		Require(actor.Hits == 2 && actor.BasicHitsSinceSpecial == 2,
			"The second valid basic impact did not arm the special attack.");

		StartAttack(combat, army, foes, traces, actor, isSpecial: true, ref clock);
		AdvanceTicks(combat, army, foes, traces, ref clock, 20);
		Require(actor.Attack.Elapsed < recruit.Ability.Contact,
			"The QA target invalidation occurred after the special contact.");
		primary.Health = 0;
		AdvanceUntilAttackEnds(combat, army, foes, traces, actor, ref clock);
		Require(actor.Hits == 2 && actor.BasicHitsSinceSpecial == 2 && secondary.Health == secondary.MaxHealth,
			"An invalidated special target consumed the charge or received damage.");

		ResolveAttack(combat, army, foes, traces, actor, secondary, 14, true, ref clock, playback);
		Require(actor.Hits == 3 && actor.BasicHitsSinceSpecial == 0,
			"A valid special impact did not deal one attack and reset its counter.");
		StartAttack(combat, army, foes, traces, actor, isSpecial: false, ref clock);
		secondary.Damage = 2 * actor.Health;
		secondary.Cooldown = 0;
		double targetHealth = secondary.Health;
		AdvanceTicks(combat, army, foes, traces, ref clock, 45);
		Require(!actor.IsAlive && actor.Attack == null && Near(secondary.Health, targetHealth),
			"A Recruit killed during windup resolved its future hit.");
		playback.Observe(actor, clock, 0, inCombat: false);
		var deathTexture = playback.TextureFor(actor, clock + 0.776, 0);
		Require(deathTexture == recruit.Visuals.Frames.GetFrameTexture("death", 6),
			"Death playback did not retain its final pose after the 775 ms clip.");
	}

	private static void CheckSynergiesAndReset(GameRules rules, CreatureRoster allies,
		EnemyRoster enemies, CreatureDefinition recruit)
	{
		var duplicateRules = CopyRules(rules, [RecruitId], RecruitId);
		var duplicateRun = new ExpeditionRun(duplicateRules, allies, enemies, FixtureSeed);
		BuyEveryOffer(duplicateRun, RecruitId);
		var duplicateCopies = duplicateRun.Army.Where(unit => unit.Definition.SpeciesId == RecruitId).ToArray();
		Require(duplicateCopies.Length == 2, "The duplicate-species synergy fixture did not buy two Recruit copies.");
		var (duplicateRaces, duplicateClasses) = duplicateRun.CountComposition();
		Require(duplicateRaces.GetValueOrDefault("Human") == 1 && duplicateClasses.GetValueOrDefault("Warrior") == 1,
			"Two copies of one species counted twice toward composition.");
		duplicateRun.BeginCombat();
		Require(!duplicateRun.Synergies.IsActive("human") && !duplicateRun.Synergies.IsActive("warrior") &&
			duplicateCopies.All(unit => unit.MaxHealth == recruit.BaseHealth && Near(unit.AttackMultiplier, 1)),
			"Duplicate Recruit copies incorrectly activated a synergy.");

		// Parceiro sintético: outra espécie Humana e Guerreira, compartilhando os visuais do Recruta.
		var partner = (CreatureDefinition)recruit.Duplicate();
		partner.SpeciesId = "qa_human_warrior_partner";
		partner.BaseHealth = 70;
		var qaAllies = new CreatureRoster { Species = new(allies.Species.Append(partner)) };
		var qaRules = CopyRules(rules, [RecruitId, partner.SpeciesId], RecruitId);
		var run = new ExpeditionRun(qaRules, qaAllies, enemies, FixtureSeed);
		BuyEveryOffer(run, RecruitId, partner.SpeciesId);
		var fighters = run.Army.Where(unit => unit.Definition.Race == "Human" && unit.Definition.ClassName == "Warrior").ToArray();
		var woundedRecruit = fighters.First(unit => unit.Definition.SpeciesId == RecruitId);
		var otherRecruit = fighters.Last(unit => unit.Definition.SpeciesId == RecruitId);
		var helper = fighters.Single(unit => unit.Definition.SpeciesId == partner.SpeciesId);
		woundedRecruit.Health = 40;
		run.BeginCombat();
		Require(run.Synergies.IsActive("human") && run.Synergies.IsActive("warrior") &&
			woundedRecruit.MaxHealth == 92 && woundedRecruit.Health == 40 &&
			otherRecruit.MaxHealth == 92 && otherRecruit.Health == recruit.BaseHealth &&
			helper.MaxHealth == helper.Definition.BaseHealth + 30 && Near(woundedRecruit.AttackMultiplier, 1.15),
			"Human or Warrior synergy did not apply the approved frozen bonus without healing.");

		helper.Health = 0;
		Require(run.Synergies.IsActive("human") && run.Synergies.IsActive("warrior") &&
			woundedRecruit.MaxHealth == 92 && Near(woundedRecruit.AttackMultiplier, 1.15),
			"The combat synergies changed after the partner species was defeated.");

		var target = MakeTarget(enemies.Species[0], new Vector2(1, 2));
		woundedRecruit.Position = woundedRecruit.Home = woundedRecruit.StepOrigin = new Vector2(0, 2);
		woundedRecruit.Health = 40;
		woundedRecruit.Cooldown = 0;
		var team = new List<CreatureState> { woundedRecruit };
		var foes = new List<CreatureState> { target };
		List<AttackTrace> traces = [];
		var combat = new CombatSimulation(qaRules, run.Layout, qaRules.MovementSpeed);
		double clock = 0;
		ResolveAttack(combat, team, foes, traces, woundedRecruit, target, 8 * 1.15, special: false, ref clock);
		woundedRecruit.BasicHitsSinceSpecial = 2;
		ResolveAttack(combat, team, foes, traces, woundedRecruit, target, 14 * 1.15, special: true, ref clock);
		Require(Near(target.MaxHealth - target.Health, 8 * 1.15 + 1.75 * 8 * 1.15) && Near(14 * 1.15, 16.1),
			"Warrior synergy did not scale the basic attack and the special once through the effective Attack (16.1).");

		run.Foes[0].Health = 0;
		Require(run.AdvanceCombat(CombatStep) && !run.Synergies.IsActive("human") && !run.Synergies.IsActive("warrior") &&
			woundedRecruit.MaxHealth == recruit.BaseHealth && Near(woundedRecruit.AttackMultiplier, 1),
			"Combat end did not remove the frozen synergy effects.");
		run.Settle();
		woundedRecruit.BasicHitsSinceSpecial = 2;
		RewardScenario.ResolveAndAdvance(run);
		Require(woundedRecruit.BasicHitsSinceSpecial == 0,
			"The Recruit special counter did not reset for the next combat.");
	}

	private static void ResolveAttack(CombatSimulation simulation, List<CreatureState> team,
		List<CreatureState> targets, List<AttackTrace> traces, CreatureState attacker,
		CreatureState expectedTarget, double expectedDamage, bool special, ref double time,
		CreatureAnimationPlayback animation = null, bool receiveHitDuringAction = false)
	{
		double healthBefore = expectedTarget.Health;
		StartAttack(simulation, team, targets, traces, attacker, special, ref time);
		if (receiveHitDuringAction)
		{
			expectedTarget.Damage = 1;
			expectedTarget.AttackInterval = 1000;
			expectedTarget.Cooldown = 0;
		}
		int targetVersion = expectedTarget.DamageVersion;
		int attackerVersion = attacker.DamageVersion;
		int contactSteps = 0;
		int maximumSteps = (int)Math.Ceiling((special ? attacker.Definition.Ability.Duration :
			attacker.Definition.BasicDuration) / CombatStep) + 1;
		while (expectedTarget.DamageVersion == targetVersion && contactSteps < maximumSteps)
		{
			AdvanceTicks(simulation, team, targets, traces, ref time, 1);
			contactSteps++;
			animation?.Observe(attacker, time, 0, inCombat: true);
		}
		double contact = special ? attacker.Definition.Ability.Contact :
			attacker.Definition.BasicContact;
		Require(expectedTarget.DamageVersion == targetVersion + 1 && attacker.Attack?.Target == expectedTarget &&
			contactSteps == (int)Math.Ceiling(contact / CombatStep - 1e-9) &&
			Near(healthBefore - expectedTarget.Health, expectedDamage),
			$"{(special ? "Special" : "Basic")} hit missed its locked target or contact step.");
		if (animation != null)
		{
			string clip = special ? "special_attack" : "basic_attack";
			Require(animation.TextureFor(attacker, time, 0) == attacker.Definition.Visuals.Frames.GetFrameTexture(clip, 5),
				"The attack did not display its contact frame at the impact time.");
		}
		AdvanceUntilAttackEnds(simulation, team, targets, traces, attacker, ref time, animation);
		if (receiveHitDuringAction)
			Require(attacker.DamageVersion == attackerVersion + 1 && animation.TextureFor(attacker, time, 0) ==
				attacker.Definition.Visuals.Frames.GetFrameTexture("hit", 0),
				"A pending hit reaction did not play after the attack animation.");
	}

	private static GameRules CopyRules(GameRules source, string[] deck, params string[] startingAllies)
	{
		var copy = (GameRules)source.Duplicate(true);
		copy.OpeningOverrideIds = startingAllies;
		copy.StartingDeck = deck;
		copy.StartingMana = 20;
		copy.HandLimit = deck.Length;
		return copy;
	}

	private static void BuyEveryOffer(ExpeditionRun run, params string[] speciesIds)
	{
		foreach (var speciesId in speciesIds)
		{
			int index = run.Hand.ToList().FindIndex(card => card.Id == speciesId);
			Require(index >= 0 && run.PlayCreature(index).Message.Contains("joined the formation", StringComparison.Ordinal),
				$"The QA composition could not recruit '{speciesId}'.");
		}
	}

	private static void AdvanceTicks(CombatSimulation combat, List<CreatureState> army,
		List<CreatureState> foes, List<AttackTrace> traces, ref double clock, int count)
	{
		for (int index = 0; index < count; index++)
		{
			combat.Tick(CombatStep, army, foes, traces);
			clock += CombatStep;
		}
	}

	private static void AdvanceUntilAttackEnds(CombatSimulation combat, List<CreatureState> army,
		List<CreatureState> foes, List<AttackTrace> traces, CreatureState attacker,
		ref double clock, CreatureAnimationPlayback animation = null)
	{
		int steps = 0;
		while (attacker.Attack != null && steps++ < 70)
		{
			AdvanceTicks(combat, army, foes, traces, ref clock, 1);
			animation?.Observe(attacker, clock, 0, inCombat: true);
		}
		Require(attacker.Attack == null, "Timed attack did not finish within its configured duration.");
	}

	private static void StartAttack(CombatSimulation combat, List<CreatureState> army,
		List<CreatureState> foes, List<AttackTrace> traces, CreatureState attacker,
		bool isSpecial, ref double clock)
	{
		attacker.Cooldown = 0;
		AdvanceTicks(combat, army, foes, traces, ref clock, 1);
		Require(attacker.Attack is { } attack && attack.IsSpecial == isSpecial,
			"The next locked attack did not match the expected action.");
	}

	private static CreatureState MakeActor(CreatureDefinition definition, Vector2 position) => new()
	{
		Definition = definition,
		Home = position,
		Position = position,
		StepOrigin = position,
		MaxHealth = definition.BaseHealth,
		Health = definition.BaseHealth,
		Damage = definition.BaseDamage,
		AttackInterval = definition.AttackInterval,
		Cooldown = 0
	};

	private static CreatureState MakeTarget(CreatureDefinition definition, Vector2 position) => new()
	{
		Definition = definition,
		IsEnemy = true,
		Home = position,
		Position = position,
		StepOrigin = position,
		MaxHealth = 500,
		Health = 500,
		AttackInterval = 1000,
		Cooldown = 1000
	};

	private static bool Near(double left, double right) => Math.Abs(left - right) < Tolerance;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
