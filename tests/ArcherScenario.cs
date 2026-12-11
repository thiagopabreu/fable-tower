using Godot;

/// <summary>Cenário determinístico do Arqueiro da Torre: atributos, básico, Disparo Preciso e disparo de Caçador.</summary>
internal static class ArcherScenario
{
	private const string ArcherId = "tower_archer";
	private const int FixtureSeed = 20261211;
	private const double CombatStep = 1.0 / 60;
	private const double Tolerance = 1e-6;

	internal static void Check()
	{
		var rules = CombatManaScenario.ReferenceRules(GD.Load<GameRules>("res://balance/GameRules.tres"));
		var live = GD.Load<GameRules>("res://balance/GameRules.tres");
		var allies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
		var enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
		Require(rules != null && allies != null && enemies != null, "Archer scenario could not load the game Resources.");
		var archer = allies.Species.Single(species => species.SpeciesId == ArcherId);
		var hunter = rules.Synergies.Single(synergy => synergy.Id == "hunter");
		var foe = enemies.Species[0];

		CheckDefinitionAndVisuals(live, archer, hunter);
		CheckBasicAttack(rules, archer, foe);
		CheckAbilityCycle(rules, archer, hunter, foe);
		CheckPreciseShotEdges(rules, archer, foe);
		CheckHunterShot(rules, archer, hunter, foe);
		CheckHunterPriorityAndCleanup(rules, archer, hunter, foe);
		CheckTwoHuntersSameTarget(rules, archer, hunter, foe);
		CheckActivationAndReset(rules, allies, enemies, archer);
		CheckLiveSmoke(live, allies, enemies);
		GD.Print("PASS: Archer scenario, definition and visuals, basic attack, Precise Shot cycle, Hunter shot, activation and reset.");
	}

	// Valores de teste vigentes (balacing.md): Arqueiro AttackInterval 1,0 s (aprovado 1,30) e AttackRange 3,0 (aprovado 2,0);
	// Caçador Threshold 1 (aprovado 2) e Interval 2 s (aprovado 6). O teste deve voltar aos aprovados quando o GD os consolidar.
	private static void CheckDefinitionAndVisuals(GameRules live, CreatureDefinition archer, SynergyDefinition hunter)
	{
		var ability = archer.Ability;
		Require(archer.Level == 1 && archer.Race == "Bestial" && archer.ClassName == "Hunter" && archer.BaseHealth == 50 &&
			archer.BaseDamage == 7 && archer.BasePower == 0 && Near(archer.AttackInterval, 1) && Near(archer.AttackRange, 3) &&
			archer.ManaCost == 2 && Near(archer.BasicContact, 0.2) && Near(archer.BasicDuration, 0.48) &&
			Near(archer.HunterShotDuration, 0.56), "The Archer's approved attributes or timings differ.");
		Require(ability != null && ability.Name == "Disparo Preciso" && ability.Scaling == SpecialScaling.Physical &&
			ability.FixedDamage == 0 && Near(ability.Ratio, 1.2) && Near(ability.Contact, 0.21) && Near(ability.Duration, 0.32) &&
			ability.BasicHitsRequired == 2 && ability.MaxMana == 0 && ability.ProjectileFlight == 0 &&
			ability.AnimationClip == "precise_attack" && ability.ResolvesAfterDeath && ability.ShowsReadyIndicator &&
			ability.ConsumeOnInvalidContact, "The Precise Shot definition differs.");
		Require(live.StartingDeck.Count(id => id == ArcherId) == 2 && live.Synergies.Contains(hunter) &&
			hunter.Category == TraitCategory.Class && hunter.Trait == "Hunter" && hunter.Threshold == 1 &&
			hunter.Effect == SynergyEffect.HunterShot && Near(hunter.Value, 1.75) && Near(hunter.Interval, 2) &&
			Near(hunter.RangeBonus, 2) && Near(hunter.AimTime, 0.3), "The Hunter synergy or the starting deck differs.");

		CreatureAnimationPlayback.Validate(archer);
		var visuals = archer.Visuals;
		var frames = visuals.Frames;
		Require(visuals.Placeholder && visuals.Pivot == new Vector2(35, 56) && visuals.Portrait == frames.GetFrameTexture("idle", 0) &&
			visuals.Portrait.Region == new Rect2(0, 0, 64, 64), "The Archer's placeholder visuals differ.");
		Require(frames.HasAnimation("precise_attack") && Near(SumDurations(frames, "precise_attack"), 0.32) &&
			Near(SumDurations(frames, "special_attack"), 0.56) && Near(SumDurations(frames, "basic_attack"), 0.48) &&
			Near(SumDurations(frames, "special_attack", 3), hunter.AimTime), "The Archer's clips do not match the combat timings.");
	}

	private static void CheckBasicAttack(GameRules rules, CreatureDefinition archer, CreatureDefinition foeDefinition)
	{
		// Teste vigente: alcance 3,0 (aprovado 2,0; ver balacing.md); as casas de borda foram deslocadas em uma célula.
		foreach (var (cell, reaches) in new[] { (new Vector2(2, 1), true), (new Vector2(3, 0), true), (new Vector2(3, 1), false) })
		{
			var field = new Field(rules, archer);
			field.AddFoe(foeDefinition, cell);
			field.Archer.Cooldown = 0;
			field.Tick(1);
			Require(field.Archer.Attack is { Kind: AttackKind.Basic } == reaches && field.Archer.IsMoving == !reaches,
				$"The basic attack range check failed for a target at {cell}.");
		}

		var duel = new Field(rules, archer);
		var target = duel.AddFoe(foeDefinition, new Vector2(1, 1));
		duel.Slot();
		duel.Tick(11);
		Require(target.Health == target.MaxHealth, "The basic attack hit before its 200 ms contact.");
		duel.Tick(1);
		Require(Near(target.MaxHealth - target.Health, 7) && duel.Archer.BasicHitsSinceSpecial == 1 && duel.Archer.Hits == 1,
			"The basic attack did not deal 7 at the 200 ms contact.");

		var lost = new Field(rules, archer);
		var gone = lost.AddFoe(foeDefinition, new Vector2(1, 0));
		var other = lost.AddFoe(foeDefinition, new Vector2(0, 1));
		lost.Slot();
		lost.Tick(5);
		gone.Health = 0;
		lost.FinishAttack();
		Require(other.Health == other.MaxHealth && lost.Archer.BasicHitsSinceSpecial == 0 && lost.Archer.Hits == 0 &&
			lost.Archer.Cooldown > 0.5, "A basic attack whose target died retargeted, hit or restarted the interval.");

		Require(KillArcherAt(rules, archer, foeDefinition, ticksAfterStart: 5, Basic: true) == 0 &&
			Near(KillArcherAt(rules, archer, foeDefinition, ticksAfterStart: 13, Basic: true), 7),
			"A basic attack must be cancelled by death before contact and keep its damage after it.");
	}

	/// <summary>Dano causado ao alvo por um ataque iniciado e depois interrompido pela morte do Arqueiro.</summary>
	private static double KillArcherAt(GameRules rules, CreatureDefinition archer, CreatureDefinition foeDefinition,
		int ticksAfterStart, bool Basic)
	{
		var field = new Field(rules, archer);
		var killer = field.AddFoe(foeDefinition, new Vector2(1, 0));
		if (!Basic)
			field.Archer.BasicHitsSinceSpecial = 2;
		field.Slot();
		field.Tick(ticksAfterStart);
		killer.Damage = 1000;
		killer.Cooldown = 0;
		field.Tick(1);
		Require(!field.Archer.IsAlive, "The QA enemy did not defeat the Archer.");
		field.Tick(40);
		Require(field.Archer.Attack == null, "A dead Archer kept an attack that does not resolve after death.");
		return killer.MaxHealth - killer.Health;
	}

	private static void CheckAbilityCycle(GameRules rules, CreatureDefinition archer, SynergyDefinition hunter,
		CreatureDefinition foeDefinition)
	{
		var field = new Field(rules, archer);
		var target = field.AddFoe(foeDefinition, new Vector2(1, 0));
		AttackKind[] expected = [AttackKind.Basic, AttackKind.Basic, AttackKind.Ability, AttackKind.Basic];
		double[] damage = [7, 7, 8.4, 7];
		int[] counter = [1, 2, 0, 1];
		for (int slot = 0; slot < expected.Length; slot++)
		{
			double before = target.Health;
			Require(field.Slot() == expected[slot], $"Cycle slot {slot} of B, B, DP had the wrong attack.");
			if (expected[slot] == AttackKind.Ability)
				Require(field.Archer.Attack.Clip == "precise_attack", "The Precise Shot used the wrong clip.");
			field.FinishAttack();
			Require(Near(before - target.Health, damage[slot]) && field.Archer.BasicHitsSinceSpecial == counter[slot],
				$"Cycle slot {slot} of B, B, DP had the wrong damage or counter.");
		}

		var mixed = new Field(rules, archer);
		var victim = mixed.AddFoe(foeDefinition, new Vector2(1, 0));
		mixed.Archer.Hunter = new HunterShotState(hunter);
		Require(mixed.Slot() == AttackKind.Basic, "The first slot must be basic while the Hunter shot is still arming.");
		mixed.FinishAttack();
		mixed.Archer.Hunter.Advance(hunter.Interval);
		double health = victim.Health;
		Require(mixed.Slot() == AttackKind.HunterShot && mixed.Archer.BasicHitsSinceSpecial == 2,
			"The Hunter shot must take the second slot and count toward the Precise Shot.");
		mixed.FinishAttack();
		Require(Near(health - victim.Health, 1.75 * 7), "The Hunter shot of the B, C, DP cycle dealt the wrong damage.");
		health = victim.Health;
		Require(mixed.Slot() == AttackKind.Ability, "The slot after B, C must be the Precise Shot.");
		mixed.FinishAttack();
		Require(Near(health - victim.Health, 8.4) && mixed.Archer.BasicHitsSinceSpecial == 0,
			"The Precise Shot of the B, C, DP cycle dealt the wrong damage or kept the counter.");
	}

	private static void CheckPreciseShotEdges(GameRules rules, CreatureDefinition archer, CreatureDefinition foeDefinition)
	{
		// P2 (PROVISIONAL): o alvo morre antes do contato e o disparo é consumido, sem dano e sem troca de alvo.
		var field = new Field(rules, archer);
		var gone = field.AddFoe(foeDefinition, new Vector2(1, 0));
		var other = field.AddFoe(foeDefinition, new Vector2(0, 1));
		field.Archer.BasicHitsSinceSpecial = 2;
		Require(field.Slot() == AttackKind.Ability, "The armed Archer did not start the Precise Shot.");
		field.Tick(5);
		gone.Health = 0;
		field.FinishAttack();
		Require(field.Archer.BasicHitsSinceSpecial == 0 && other.Health == other.MaxHealth && field.Archer.Hits == 0,
			"A Precise Shot whose target died must be consumed without damage or retargeting.");

		Require(Near(KillArcherAt(rules, archer, foeDefinition, ticksAfterStart: 5, Basic: false), 8.4),
			"A Precise Shot must still be applied after the Archer died before its contact.");

		var idle = new Field(rules, archer);
		var dead = idle.AddFoe(foeDefinition, new Vector2(1, 0));
		dead.Health = 0;
		idle.Archer.BasicHitsSinceSpecial = 2;
		idle.Tick(100);
		Require(idle.Archer.Attack == null && idle.Archer.BasicHitsSinceSpecial == 2,
			"The Precise Shot must stay pending without a target.");
		var late = idle.AddFoe(foeDefinition, new Vector2(1, 0));
		Require(idle.Slot() == AttackKind.Ability, "The pending Precise Shot did not fire at the first slot with a target.");
		idle.FinishAttack();
		Require(Near(late.MaxHealth - late.Health, 8.4), "The pending Precise Shot dealt the wrong damage.");
	}

	private static void CheckHunterShot(GameRules rules, CreatureDefinition archer, SynergyDefinition hunter,
		CreatureDefinition foeDefinition)
	{
		var field = new Field(rules, archer);
		var near = field.AddFoe(foeDefinition, new Vector2(1, 0), 500);
		var weak = field.AddFoe(foeDefinition, new Vector2(3, 1), 100);
		// Teste vigente: alcance 3,0 + bônus 2 = 5 (aprovado 2 + 2 = 4); (3, 3) ficaria dentro, então o alvo externo vai para (5, 3).
		var outside = field.AddFoe(foeDefinition, new Vector2(5, 3), 10);
		field.Archer.Hunter = new HunterShotState(hunter);
		field.Archer.Cooldown = 1000;
		// Teste vigente: intervalo do Caçador 2 s (aprovado 6 s; ver balacing.md); lê o valor do recurso.
		int intervalTicks = (int)Math.Round(hunter.Interval * 60);
		field.Tick(intervalTicks - 1);
		Require(!field.Archer.Hunter.Pending, "The Hunter shot was pending before the interval.");
		field.Tick(1);
		Require(field.Archer.Hunter.Pending, "The Hunter shot was not pending at the interval.");
		field.Tick(600);
		Require(field.Archer.Hunter.Elapsed <= hunter.Interval + Tolerance && field.Archer.Attack == null &&
			field.Combat.Projectiles.Count == 0, "A pending Hunter shot accumulated or fired without a free attack slot.");

		var start = field.Archer.Position;
		field.Slot();
		var shot = field.Combat.Projectiles.Single();
		Require(field.Archer.Attack.Kind == AttackKind.HunterShot && field.Archer.Attack.Target == weak &&
			shot.Target == weak && shot.Origin == ProjectileOrigin.HunterShot && Near(shot.Damage, 12.25) &&
			Near(shot.Range, archer.AttackRange + hunter.RangeBonus) && Near(shot.Flight, 0.3) && !field.Archer.Hunter.Pending &&
			field.Archer.Position == start && !field.Archer.IsMoving && field.Archer.Attack.Clip == "special_attack",
			"The Hunter shot must pick the lowest maximum health within its attack range plus the Hunter bonus and fire without moving.");
		field.Archer.Damage = 100;
		field.Tick(16);
		Require(weak.Health == weak.MaxHealth, "The Hunter shot hit before its 300 ms aim ended.");
		var playback = new CreatureAnimationPlayback(archer.Visuals, 0);
		field.Tick(1);
		Require(weak.Health == weak.MaxHealth, "The Hunter shot hit before 300 ms.");
		field.Tick(1);
		Require(Near(weak.MaxHealth - weak.Health, 12.25) && near.Health == near.MaxHealth && outside.Health == outside.MaxHealth &&
			field.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Impacted &&
			field.Combat.ProjectileEvents[^1].Origin == ProjectileOrigin.HunterShot,
			"The Hunter shot did not deal 175% of the Attack fixed at t0 to the selected target only.");
		playback.Observe(field.Archer, 0, 0, inCombat: true);
		Require(playback.TextureFor(field.Archer, 0, 0) == archer.Visuals.Frames.GetFrameTexture("special_attack", 3),
			"The Hunter shot clip is not at its release frame at 300 ms.");
		field.FinishAttack();
		Require(field.Archer.Position == start, "The Archer moved after the Hunter shot.");

		// P1 (PROVISIONAL): empate de vida máxima e atual vai para a menor distância e, depois, para a ordem da lista.
		var ties = new Field(rules, archer);
		var far = ties.AddFoe(foeDefinition, new Vector2(3, 1), 100);
		var closer = ties.AddFoe(foeDefinition, new Vector2(1, 2), 100);
		var sameDistance = ties.AddFoe(foeDefinition, new Vector2(2, 1), 100);
		var wounded = ties.AddFoe(foeDefinition, new Vector2(1, 0), 100);
		wounded.Health = 60;
		ties.Archer.Hunter = new HunterShotState(hunter);
		ties.Archer.Hunter.Advance(hunter.Interval);
		Require(ties.Slot() == AttackKind.HunterShot && ties.Archer.Attack.Target == wounded,
			"The Hunter tie must prefer the lowest current health.");
		wounded.Health = 0;
		ties.FinishAttack();
		ties.Archer.Hunter.Advance(hunter.Interval);
		ties.Slot();
		Require(ties.Archer.Attack.Target == closer && far != closer && sameDistance != closer,
			"The residual Hunter tie must prefer the closest target, then the list order.");
	}

	private static void CheckHunterPriorityAndCleanup(GameRules rules, CreatureDefinition archer, SynergyDefinition hunter,
		CreatureDefinition foeDefinition)
	{
		var field = new Field(rules, archer);
		var target = field.AddFoe(foeDefinition, new Vector2(1, 0));
		field.Archer.Hunter = new HunterShotState(hunter);
		field.Archer.Hunter.Advance(hunter.Interval);
		field.Archer.BasicHitsSinceSpecial = 2;
		double health = target.Health;
		Require(field.Slot() == AttackKind.HunterShot && field.Archer.BasicHitsSinceSpecial == 2,
			"The Hunter shot must take priority over a ready Precise Shot and keep the counter at 2.");
		field.FinishAttack();
		Require(Near(health - target.Health, 12.25), "The Hunter shot and the Precise Shot were combined.");
		health = target.Health;
		Require(field.Slot() == AttackKind.Ability, "The Precise Shot did not fire at the slot after the Hunter shot.");
		field.FinishAttack();
		Require(Near(health - target.Health, 8.4) && field.Archer.BasicHitsSinceSpecial == 0,
			"The deferred Precise Shot dealt the wrong damage.");

		// Morte entre t0 e o impacto: o disparo resolve. Morte antes de t0: o disparo pendente é cancelado.
		var after = new Field(rules, archer);
		var killer = after.AddFoe(foeDefinition, new Vector2(1, 0), 500);
		var victim = after.AddFoe(foeDefinition, new Vector2(2, 2), 100);
		after.Archer.Hunter = new HunterShotState(hunter);
		after.Archer.Hunter.Advance(hunter.Interval);
		after.Slot();
		after.Tick(3);
		killer.Damage = 1000;
		killer.Cooldown = 0;
		after.Tick(1);
		Require(!after.Archer.IsAlive && after.Archer.Attack != null, "The Hunter shot must survive its caster's death.");
		after.Tick(40);
		Require(Near(victim.MaxHealth - victim.Health, 12.25), "A Hunter shot released before death must still resolve.");

		var before = new Field(rules, archer);
		var killer2 = before.AddFoe(foeDefinition, new Vector2(1, 0), 500);
		var untouched = before.AddFoe(foeDefinition, new Vector2(2, 2), 100);
		before.Archer.Hunter = new HunterShotState(hunter);
		before.Archer.Hunter.Advance(hunter.Interval);
		before.Archer.Cooldown = 1000;
		killer2.Damage = 1000;
		killer2.Cooldown = 0;
		before.Tick(60);
		Require(!before.Archer.IsAlive && before.Combat.Projectiles.Count == 0 && untouched.Health == untouched.MaxHealth,
			"A pending Hunter shot must be cancelled by the death of its Archer.");

		// Alvo morto, alvo fora do alcance e fim do combate dissipam sem dano nem devolução do disparo.
		foreach (string cause in new[] { "dead", "out of range", "combat end" })
		{
			var lost = new Field(rules, archer);
			var mark = lost.AddFoe(foeDefinition, new Vector2(3, 1), 100);
			lost.Archer.Hunter = new HunterShotState(hunter);
			lost.Archer.Hunter.Advance(hunter.Interval);
			lost.Slot();
			lost.Tick(5);
			if (cause == "dead")
				mark.Health = 0;
			else if (cause == "out of range")
				mark.Position = new Vector2(6, 3); // Teste vigente: alcance 5 (aprovado 4); (3, 3) ainda acertaria.
			else
				lost.Combat.DissipatePending();
			lost.Tick(20);
			Require(lost.Combat.Projectiles.Count == 0 && lost.Combat.ProjectileEvents[^1].Kind == ProjectileEventKind.Dissipated &&
				(cause == "dead" || mark.Health == mark.MaxHealth) && !lost.Archer.Hunter.Pending,
				$"The Hunter shot did not dissipate without damage or refund when the target was lost ({cause}).");
		}
	}

	private static void CheckActivationAndReset(GameRules rules, CreatureRoster allies, EnemyRoster enemies, CreatureDefinition archer)
	{
		var partner = (CreatureDefinition)archer.Duplicate();
		partner.SpeciesId = "qa_hunter_partner";
		var qaAllies = new CreatureRoster { Species = new(allies.Species.Append(partner)) };

		GameRules With(params string[] deck)
		{
			var copy = (GameRules)rules.Duplicate();
			copy.StartingAllyIds = [ArcherId];
			copy.StartingDeck = deck;
			copy.StartingMana = 20;
			copy.HandLimit = deck.Length;
			return copy;
		}

		var single = new ExpeditionRun(With(ArcherId, ArcherId), qaAllies, enemies, FixtureSeed);
		single.Buy(0);
		single.BeginCombat();
		// Teste vigente: limiar do Caçador 1 (aprovado 2; ver balacing.md). Com limiar 1 uma espécie já ativa a sinergia,
		// então a regra "cópias da mesma espécie não somam" só é observável com limiar de pelo menos 2.
		if (rules.Synergies.Single(synergy => synergy.Id == "hunter").Threshold >= 2)
			Require(!single.Synergies.IsActive("hunter") && single.Army.All(unit => unit.Hunter == null),
				"Two copies of the same species must not activate the Hunter synergy.");

		var run = new ExpeditionRun(With(ArcherId, partner.SpeciesId), qaAllies, enemies, FixtureSeed);
		int index = run.Offers.ToList().FindIndex(offer => offer.Definition.SpeciesId == partner.SpeciesId);
		Require(index >= 0 && run.Buy(index).Contains("joined", StringComparison.Ordinal), "The QA Hunter partner could not be summoned.");
		run.BeginCombat();
		Require(run.Synergies.IsActive("hunter") && run.Army.All(unit => unit.Hunter is { Elapsed: 0 }),
			"Two Hunter species must start the shot timer for each Hunter at the start of combat.");

		var unit = run.Army[0];
		unit.BasicHitsSinceSpecial = 2;
		foreach (var foe in run.Foes)
			foe.Health = 0;
		Require(run.AdvanceCombat(CombatStep) && run.Army.All(member => member.Hunter == null),
			"The Hunter state was not removed when the combat ended.");
		run.Settle();
		unit.BasicHitsSinceSpecial = 2;
		run.Advance(extraMana: false);
		Require(unit.BasicHitsSinceSpecial == 0, "The Precise Shot counter did not reset for the next combat.");

		bool rejected = false;
		var shortClip = (CreatureDefinition)archer.Duplicate();
		shortClip.HunterShotDuration = 0.1;
		try
		{
			_ = new ExpeditionRun(rules, new CreatureRoster { Species = new(allies.Species.Select(species => species == archer ? shortClip : species)) },
				enemies, FixtureSeed);
		}
		catch (ArgumentException)
		{
			rejected = true;
		}
		Require(rejected, "A Hunter species with a clip shorter than the aim time must be rejected.");
	}

	/// <summary>Roda um combate completo com os Resources reais, o Arqueiro comprado e a segunda unidade deslocada.</summary>
	private static void CheckLiveSmoke(GameRules live, CreatureRoster allies, EnemyRoster enemies)
	{
		var rules = (GameRules)live.Duplicate();
		rules.StartingMana = 20;
		var run = new ExpeditionRun(rules, allies, enemies, FixtureSeed);
		int index = run.Offers.ToList().FindIndex(offer => offer?.Definition.SpeciesId == ArcherId);
		for (int seed = 1; index < 0 && seed < 64; seed++)
		{
			run = new ExpeditionRun(rules, allies, enemies, FixtureSeed + seed);
			index = run.Offers.ToList().FindIndex(offer => offer?.Definition.SpeciesId == ArcherId);
		}
		Require(index >= 0 && run.Buy(index).Contains("joined", StringComparison.Ordinal), "The live Archer offer could not be summoned.");
		// Formação inicial vigente: somente o Arqueiro (balacing.md), então a cópia comprada é a última do exército.
		var archer = run.Army.Last(unit => unit.Definition.SpeciesId == ArcherId);
		Require(run.TryPlaceAlly(archer, run.Layout.AlliedCells.Last()), "The Archer could not be placed.");
		for (int step = 0; step < ExpeditionRun.MaximumCombatTicks + 5 && !run.AdvanceCombat(CombatStep); step++) { }
		Require(run.CombatTicks > 0 && (run.CombatStalemate || !run.Army.Any(u => u.IsAlive) || !run.Foes.Any(u => u.IsAlive)),
			"The live combat with the Archer did not run to its end.");
	}

	/// <summary>Critério 17: dois Caçadores no mesmo alvo aplicam os dois danos.</summary>
	private static void CheckTwoHuntersSameTarget(GameRules rules, CreatureDefinition archer, SynergyDefinition hunter,
		CreatureDefinition foeDefinition)
	{
		var field = new Field(rules, archer);
		var second = field.AddAlly(archer, new Vector2(0, 1));
		var target = field.AddFoe(foeDefinition, new Vector2(3, 1), 100);
		foreach (var unit in new[] { field.Archer, second })
		{
			unit.Hunter = new HunterShotState(hunter);
			unit.Hunter.Advance(hunter.Interval);
		}
		field.Tick(1);
		Require(field.Combat.Projectiles.Count == 2, "Both Hunters must release a shot at the same target.");
		field.Tick(20);
		Require(Near(target.MaxHealth - target.Health, 2 * 12.25), "Two Hunter shots must both damage the same target.");
	}

	private static double SumDurations(SpriteFrames frames, string clip, int count = int.MaxValue)
	{
		double total = 0;
		for (int index = 0; index < Math.Min(count, frames.GetFrameCount(clip)); index++)
			total += frames.GetFrameDuration(clip, index) / frames.GetAnimationSpeed(clip);
		return total;
	}

	/// <summary>Arqueiro na casa (0, 0) contra inimigos de teste que só atacam quando o cenário libera a recarga.</summary>
	private sealed class Field
	{
		private readonly List<CreatureState> army;
		private readonly List<CreatureState> foes = [];
		private readonly List<AttackTrace> traces = [];

		public Field(GameRules rules, CreatureDefinition archer)
		{
			Combat = new CombatSimulation(rules, new BoardLayout(rules), rules.MovementSpeed);
			Archer = new CreatureState
			{
				Definition = archer, Home = Vector2.Zero, Position = Vector2.Zero, StepOrigin = Vector2.Zero,
				MaxHealth = archer.BaseHealth, Health = archer.BaseHealth, Damage = archer.BaseDamage,
				AttackInterval = archer.AttackInterval, Cooldown = 0
			};
			army = [Archer];
		}

		public CombatSimulation Combat { get; }
		public CreatureState Archer { get; }

		public CreatureState AddAlly(CreatureDefinition definition, Vector2 cell)
		{
			var ally = new CreatureState
			{
				Definition = definition, Home = cell, Position = cell, StepOrigin = cell,
				MaxHealth = definition.BaseHealth, Health = definition.BaseHealth, Damage = definition.BaseDamage,
				AttackInterval = definition.AttackInterval, Cooldown = 0
			};
			army.Add(ally);
			return ally;
		}

		public CreatureState AddFoe(CreatureDefinition definition, Vector2 cell, int health = 500)
		{
			// Alcance enorme: os inimigos de teste não andam, então as distâncias do cenário se mantêm.
			var stationary = (CreatureDefinition)definition.Duplicate();
			stationary.AttackRange = 20;
			var foe = new CreatureState
			{
				Definition = stationary, IsEnemy = true, Home = cell, Position = cell, StepOrigin = cell,
				MaxHealth = health, Health = health, AttackInterval = 1000, Cooldown = 1000
			};
			foes.Add(foe);
			return foe;
		}

		public void Tick(int count)
		{
			for (int index = 0; index < count; index++)
				Combat.Tick(CombatStep, army, foes, traces);
		}

		/// <summary>Libera a recarga, avança um passo e devolve o tipo do ataque iniciado.</summary>
		public AttackKind Slot()
		{
			Archer.Cooldown = 0;
			Tick(1);
			Require(Archer.Attack != null, "The Archer did not start an attack.");
			return Archer.Attack.Kind;
		}

		public void FinishAttack()
		{
			for (int step = 0; step < 80 && Archer.Attack != null; step++)
				Tick(1);
			Require(Archer.Attack == null, "The attack did not finish within its duration.");
		}
	}

	private static bool Near(double left, double right) => Math.Abs(left - right) < Tolerance;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
