using System;
using Godot;
using System.Linq;

public partial class PrototypeBaseline : Node
{
	private ExpeditionController game;
	private Control hud;
	private ExpeditionRun Run => game.Run;
	private IReadOnlyList<CreatureState> Army => Run.Army;
	private ExpeditionPhase Phase => game.Phase;

	public override async void _Ready()
	{
		try
		{
			game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
			game.Rules = CombatManaScenario.ReferenceRules(game.Rules);
			game.Allies = CombatManaScenario.ReferenceAllies(game.Allies, game.Rules);
			game.ExpeditionSeed = 1711;
			hud = game.GetNode<Control>("Composition/HUD");
			var header = hud.GetNode<Control>("Header");
			header.Position += new Vector2(14, 6);
			var editorPosition = header.Position;
			AddChild(game);
			game.SetProcess(false);

			CheckShopAndSynergies();
			CheckFormation();
			CheckFloorProgression();
			Require(header.Position.IsEqualApprox(editorPosition), "The HUD moved the authored header.");
			CheckDefeatAndRestart();
			CheckStalemateAndRestart();
			CheckCasualtyDeckFeedback();
			CheckCombatGrid();
			CheckSharedDefinitions();
			RecruitScenario.Check();
			RngScenario.Check();
			DeckScenario.Check();
			CombatManaScenario.Check();
			ArcherScenario.Check();
			RuneCombatScenario.Check();
			CheckDeterministicCombat();
			CheckRunStreams();
			CheckReorderedCatalog();
			CheckBoardConfiguration();
			CheckMovementSpeed();
			await CheckPointerInput();
			GD.Print("PASS: shop, synergies, HUD, progression, stalemate and restart, casualty deck feedback, combat grid, catalog, replay, run streams and seed, movement speed and pointer input.");
			GetTree().Quit();
		}
		catch (Exception error)
		{
			GD.PushError(error.ToString());
			GetTree().Quit(1);
		}
	}

	private void CheckShopAndSynergies()
	{
		Require(Phase == ExpeditionPhase.Preparation && Run.Mana == 2, "Unexpected opening state.");
		var offers = Run.Offers;
		Require(offers.Count == 3 && Army.Count == 2 &&
			Army.Select(unit => unit.Definition.SpeciesId).SequenceEqual(Run.Rules.StartingAllyIds) &&
			Army.Select(unit => unit.Home).Distinct().Count() == 2,
			"Unexpected opening hand or formation: both starting allies must stand on their own cells.");
		const int slot = 0;
		var card = hud.GetNode("Base/Hand").GetChild<Control>(slot);
		card.GetNode<Button>("Frame").EmitSignal(BaseButton.SignalName.Pressed);
		Require(hud.GetNode<Control>("CreatureSheet").Visible &&
			hud.GetNode("CreatureSheet/Tags").GetChildCount() == 2, "Missing inspection or badges.");
		hud.GetNode<Button>("CreatureSheet/Close").EmitSignal(BaseButton.SignalName.Pressed);
		card.GetNode<Button>("Summon").EmitSignal(BaseButton.SignalName.Pressed);
		Require(offers[slot] == null && Army.Count == 3 &&
			Run.Mana == 0 &&
			hud.GetNode<Label>("Base/Controls/Reserve/Mana").Text == "0", "Purchase failed.");

		var recruit = Army[0];
		var partner = Army[2];
		var counts = hud.GetNode<Label>("TeamComposition/Counts");
		Require(hud.GetNode<Label>("TeamComposition/Effects").Text == "Threshold: 2 distinct species.",
			"The composition panel must show the threshold without the obsolete trait message.");
		Require(hud.GetNode<Label>("TeamComposition/Title").Text == "Team composition" &&
			counts.Text.Contains("Human  2/2") && counts.Text.Contains("Warrior  1/2") &&
			counts.Text.Contains("Mage  1/2"), "A copy must count as the same species.");

		var distantCell = Run.Layout.AlliedCells.Where(cell => Run.AtCell(cell) == null || Run.AtCell(cell) == partner)
			.MaxBy(cell => cell.DistanceSquaredTo(recruit.Home));
		Require(Run.TryPlaceAlly(partner, distantCell), "Could not place the distant partner.");
		game.Refresh();
		Require(counts.Text.Contains("Human  2/2") && counts.Text.Contains("Mage  1/2"),
			"Distant allies must keep counting by species.");

		Require(Run.TryPlaceAlly(partner, recruit.Home + Vector2.Right), "Could not place the adjacent partner.");
		game.Refresh();
		Require(counts.Text.Contains("Human  2/2") && counts.Text.Contains("Mage  1/2"),
			"Moving the partner must not change composition.");

		var target = Run.Foes[0];
		target.Position = recruit.Position + Vector2.Up;
		target.Cooldown = 100;
		var team = Army.ToList();
		foreach (var ally in team)
			ally.Cooldown = ally == recruit ? 0 : 100;
		double healthBefore = target.Health;
		var combat = new CombatSimulation(Run.Rules, Run.Layout, Run.Rules.MovementSpeed);
		for (int tick = 0; tick < 60 && target.Health == healthBefore; tick++)
			combat.Tick(1.0 / 60, team, [target], []);
		Require(Mathf.IsEqualApprox(target.Health, healthBefore - recruit.Damage),
			"Adjacent allies must not add a proximity attack bonus.");

		foreach (var unit in Army.Where(unit => unit.Definition.ClassName == "Mage"))
			unit.Health = 0;
		((ExpeditionHud)hud).UpdateCombat(null);
		Require(counts.Text.Contains("Human  1/2") && !counts.Text.Contains("Mage"),
			"A defeated species must stop counting.");
		game.Restart();
	}

	private void CheckFormation()
	{
		game.Buy(0);
		var first = Army[0];
		var second = Army[1];
		var origin = first.Home;
		var destination = second.Home;
		Require(Run.TryPlaceAlly(first, destination) && first.Position == destination &&
			second.Position == origin && Run.AtCell(origin) == second && Run.AtCell(destination) == first,
			"Dropping an ally onto another ally must swap their formation cells.");
		Require(!Run.TryPlaceAlly(first, Vector2.Zero) && first.Home == destination,
			"An ally was placed on an enemy cell.");
		Require(!Run.IsFrontline(Run.CreateUnit(Run.Rules.StartingAllyIds[0], new Vector2(0, 2), false)),
			"An unplaced card received a frontline bonus.");
		game.Restart();
	}

	private void CheckFloorProgression()
	{
		var survivor = Army[0];
		var home = survivor.Home;
		survivor.Health = 31.0;
		var deck = Run.Deck;
		var deckSize = deck.Count;
		for (int floor = 1; floor <= 10; floor++)
		{
			hud.GetNode<Button>("Base/Controls/Start").EmitSignal(BaseButton.SignalName.Pressed);
			Require(Phase == ExpeditionPhase.Combat && !hud.GetNode<Control>("Base/Hand").Visible, "Combat did not start.");
			// Força a vitória para testar a recompensa e o elevador independentemente da duração do combate.
			foreach (var enemy in Run.Foes)
				enemy.Health = 0;
			game._Process(0.05);
			if (floor == 10)
			{
				Require(Phase == ExpeditionPhase.Victory, "The last floor did not end the run.");
				return;
			}

			Require(Phase == ExpeditionPhase.Reward, "Missing reward selection.");
			// O baralho inicial já contém todas as espécies aliadas, então não há descoberta a oferecer.
			bool extraMana = true;
			int mana = Run.Mana;
			Require(Run.UndiscoveredCount == 0 && !game.Hud.Panel.GetNode<Button>("Discover").IsVisibleInTree(),
				"An empty discovery pool must hide the discovery reward.");
			if (floor == 1)
			{
				game.ChooseReward(false);
				Require(Phase == ExpeditionPhase.Reward, "An empty discovery reward must be ignored.");
			}
			var choice = game.Hud.Panel.GetNode<Button>("Mana");
			Require(choice.IsVisibleInTree(), "The chosen reward button is hidden.");
			choice.EmitSignal(BaseButton.SignalName.Pressed);
			choice.EmitSignal(BaseButton.SignalName.Pressed);
			Require(Phase == ExpeditionPhase.Ascent, "Missing elevator transition.");
			game._Process(3.0);
			Require(Phase == ExpeditionPhase.Preparation && Run.Floor == floor + 1 &&
				game.Board.FloorNumber == floor + 1,
				"The elevator advanced by the wrong number of floors.");
			Require(deck.Count == deckSize &&
				Run.Mana == Math.Min(20, mana + (extraMana ? 3 : 2)),
				"Incorrect reward or income.");
			Require(survivor.Position == home && survivor.Health == 31,
				"The survivor lost its formation or remaining health.");
		}
	}

	private void CheckDefeatAndRestart()
	{
		game.Restart();
		var deck = Run.Deck;
		string starter = Run.Rules.StartingAllyIds[0];
		int copies = deck.Count(card => card == starter);
		foreach (var unit in Army)
			unit.Health = 0;
		game.StartBattle();
		game._Process(0.05);
		Require(Phase == ExpeditionPhase.Defeat && Army.Count == 0 && deck.Count(card => card == starter) == copies - 1,
			"A casualty must remove one copy and end an empty formation's run.");
		var restart = game.Hud.Panel.GetNode<Button>("Restart");
		Require(restart.IsVisibleInTree(), "Missing defeat restart button.");
		restart.EmitSignal(BaseButton.SignalName.Pressed);
		Require(Phase == ExpeditionPhase.Preparation && Army.Count == 2 && Run.Floor == 1,
			"Restart did not restore the first floor.");
	}

	private void CheckStalemateAndRestart()
	{
		game.Restart();
		var opening = Run;
		int startingMana = opening.Mana;
		var startingDeck = opening.Deck.ToArray();
		var startingHand = opening.Offers.Select(card => card.Definition.SpeciesId).ToArray();
		var startingAllies = Army.Select(unit => (unit.Definition, unit.Home, unit.Health)).ToArray();

		game.Buy(0);
		int battleMana = Run.Mana;
		Require(Army.Count == 3 && battleMana < startingMana,
			"The stalemate setup must spend mana and add an ally so restart can restore both.");
		// Remove damage from this encounter's units only, leaving the configured roster intact.
		foreach (var unit in Army.Concat(Run.Foes))
			unit.Damage = unit.Power = 0;

		hud.GetNode<Button>("Base/Controls/Start").EmitSignal(BaseButton.SignalName.Pressed);
		const int tickLimit = 3600;
		const double tick = 1.0 / 60;
		game._Process((tickLimit - 1) * tick);
		Require(Phase == ExpeditionPhase.Combat && Run.CombatTicks == tickLimit - 1 && !Run.CombatStalemate,
			"Combat ended before reaching the 3,600-tick limit.");
		game._Process(tick);
		Require(Phase == ExpeditionPhase.Stalemate && Run.CombatStalemate && Run.CombatTicks == tickLimit &&
			Army.Any(unit => unit.IsAlive) && Run.Foes.Any(unit => unit.IsAlive),
			"Combat must end in stalemate at exactly 3,600 ticks with both sides alive.");

		var panel = game.Hud.Panel;
		Require(!panel.GetNode<Button>("Mana").IsVisibleInTree() &&
			!panel.GetNode<Button>("Discover").IsVisibleInTree() &&
			!panel.GetNode<ProgressBar>("Progress").IsVisibleInTree(),
			"A stalemate exposed a reward or the ascent progress bar.");
		game._Process(3.0);
		Require(Phase == ExpeditionPhase.Stalemate && Run.Floor == 1 && game.Board.FloorNumber == 1 &&
			Run.Mana == battleMana && Run.Deck.SequenceEqual(startingDeck),
			"A stalemate advanced the floor or changed the deck or mana.");

		var restart = panel.GetNode<Button>("Restart");
		Require(restart.IsVisibleInTree(), "Missing stalemate restart button.");
		restart.EmitSignal(BaseButton.SignalName.Pressed);
		Require(Run != opening && Phase == ExpeditionPhase.Preparation && Run.Floor == 1 &&
			game.Board.FloorNumber == 1 && Run.CombatTicks == 0 && !Run.CombatStalemate &&
			Run.Mana == startingMana && Run.Deck.SequenceEqual(startingDeck) &&
			Run.Offers.Select(card => card.Definition.SpeciesId).SequenceEqual(startingHand) &&
			Army.Select(unit => (unit.Definition, unit.Home, unit.Health)).SequenceEqual(startingAllies),
			"Restart after stalemate did not restore the opening expedition.");
	}

	private void CheckCasualtyDeckFeedback()
	{
		var originalRules = game.Rules;
		var rules = (GameRules)originalRules.Duplicate();
		rules.StartingDeck = [rules.StartingAllyIds[0]];
		game.Rules = rules;
		game.Restart();

		var message = hud.GetNode<Label>("Message");
		game.Buy(0);
		Require(Army.Count == 3 && Run.Deck.Count == 1, "The deck feedback scenario needs three allies and one copy.");
		Army[0].Health = 0;
		game.StartBattle();
		foreach (var enemy in Run.Foes)
			enemy.Health = 0;
		game._Process(0.05);
		Require(Phase == ExpeditionPhase.Reward && Run.Army.Count == 2 && Run.Deck.Count == 0 &&
			message.Text == "One copy was removed from your deck.",
			"Losing an ally with a matching copy must remove and report exactly one copy.");

		game.ChooseReward(true);
		game._Process(3.0);
		Require(Phase == ExpeditionPhase.Preparation && Run.Floor == 2 && Run.Deck.Count == 0,
			"Ascending with a mana reward must preserve the deck after the first casualty.");

		foreach (var unit in Army)
			unit.Health = 0;
		game.StartBattle();
		game._Process(0.05);
		Require(Phase == ExpeditionPhase.Defeat && Run.Army.Count == 0 && Run.Deck.Count == 0 &&
			message.Text == "Your deck is unchanged.",
			"Losing an ally after its copies are exhausted must not report another removal.");

		game.Rules = originalRules;
		game.Restart();
	}

	private void CheckCombatGrid()
	{
		var floor = game.GetNode<TileMapLayer>("Composition/Arena/Ground");
		Require(floor.GetUsedCells().Count == 16, "Expected a four-by-four floor.");
		game.Buy(0);
		game.StartBattle();
		var occupied = new System.Collections.Generic.HashSet<Vector2>();
		for (int tick = 0; tick < 4000 && Phase == ExpeditionPhase.Combat; tick++)
		{
			game._Process(0.05);
			occupied.Clear();
			foreach (var unit in Army.Concat(Run.Foes))
			{
				if (unit.Health <= 0)
					continue;
				bool moving = unit.IsMoving;
				var origin = moving ? unit.StepOrigin : unit.Position;
				Require(occupied.Add(origin), "Two living units occupy one cell.");
				if (moving)
					Require(occupied.Add(unit.Destination), "A reserved cell was reused.");
			}
		}
		Require(Phase == ExpeditionPhase.Reward, "The opening battle did not resolve to a victory.");
	}

	private void CheckSharedDefinitions()
	{
		var battle = Run;
		var definitions = Run.Species;
		Require(definitions.Count(species => species.Visuals == null) == game.Enemies.Species.Count &&
			definitions.Count(species => species.Visuals != null) == game.Allies.Species.Count,
			"Allies must use authored visuals and only enemies may keep atlas columns.");
		for (int index = 0; index < definitions.Count; index++)
		{
			var definition = definitions[index];
			bool hostile = game.Enemies.Species.Contains(definition);
			var unit = battle.CreateUnit(definition.SpeciesId, Vector2.Zero, hostile);
			Require(unit.Definition == definition && unit.MaxHealth == definition.BaseHealth &&
				Mathf.IsEqualApprox(unit.Damage, definition.BaseDamage + (hostile ? battle.Enemies.DamagePerFloor : 0)) &&
				Mathf.IsEqualApprox(unit.Power, definition.BasePower) && unit.Mana == 0 &&
				Mathf.IsEqualApprox(unit.AttackInterval, definition.AttackInterval),
				$"Creature attributes differ for {definition.SpeciesId}.");
		}

		var first = battle.CreateUnit(battle.Rules.StartingAllyIds[0], Vector2.Zero, false);
		var second = battle.CreateUnit(battle.Rules.StartingAllyIds[0], Vector2.Right, false);
		first.Health -= 1;
		Require(second.Health == second.MaxHealth && first.Definition.BaseHealth == second.MaxHealth,
			"Changing one unit's health modified shared data.");
	}

	private ExpeditionRun NewRun(long seed) => new(game.Rules, game.Allies, game.Enemies, seed);

	/// <summary>Verifica que o estado da luta independe do agrupamento dos passos em quadros.</summary>
	private void CheckDeterministicCombat()
	{
		var first = NewRun(1711);
		GD.Randi();
		var second = NewRun(first.Seed);
		Require(first.Offers.Select(card => card.Definition.SpeciesId)
			.SequenceEqual(second.Offers.Select(card => card.Definition.SpeciesId)),
			"The opening hand depends on random calls outside the run.");
		first.Buy(0);
		second.Buy(0);
		for (int frame = 0; frame < 200; frame++)
		{
			first.AdvanceCombat(0.1);
			for (int step = 0; step < 3; step++)
				second.AdvanceCombat(1.0 / 30);
			Require(Snapshot(first).SequenceEqual(Snapshot(second)),
				"Identical combat diverged when frames were split.");
		}
	}

	private static IEnumerable<(Vector2 Position, double Health, int Hits, double Cooldown, int Mana)> Snapshot(ExpeditionRun run) =>
		run.Army.Concat(run.Foes).Select(unit => (unit.Position, unit.Health, unit.Hits, unit.Cooldown, unit.Mana));

	/// <summary>Impressão digital dos inimigos de um andar: espécie, casa e cooldown inicial, na ordem de criação.</summary>
	private static string FoeSignature(ExpeditionRun run) => string.Join(";",
		run.Foes.Select(unit => $"{unit.Definition.SpeciesId}@{unit.Home}/{unit.Cooldown:R}"));

	/// <summary>Percorre os andares aplicando as ações do jogador e devolve os inimigos de cada andar.</summary>
	private static string SpeciesLayout(ExpeditionRun run) => string.Join(";",
		run.Foes.Select(unit => $"{unit.Definition.SpeciesId}@{unit.Home}"));

	private List<string> PlayThrough(ExpeditionRun run, bool buy, bool discover, Func<ExpeditionRun, string> signature = null)
	{
		signature ??= FoeSignature;
		var floors = new List<string> { signature(run) };
		while (run.Floor < run.Rules.FinalFloor)
		{
			if (buy)
				run.Buy(0);
			run.Advance(!discover);
			floors.Add(signature(run));
		}
		return floors;
	}

	/// <summary>Verifica que a seed reproduz a run, que as ações do jogador não deslocam os inimigos e que a seed é pública.</summary>
	private void CheckRunStreams()
	{
		// As espécies QA ficam fora do baralho inicial: sem elas o catálogo real não tem o que descobrir.
		var recruit = game.Allies.Species.Single(species => species.SpeciesId == game.Rules.StartingAllyIds[0]);
		var qaSpecies = new[] { "qa_a", "qa_b", "qa_c" }.Select(id =>
		{
			var species = (CreatureDefinition)recruit.Duplicate();
			species.SpeciesId = id;
			return species;
		});
		var catalog = new CreatureRoster { Species = new(game.Allies.Species.Concat(qaSpecies)) };
		ExpeditionRun Make(long seed) => new(game.Rules, catalog, game.Enemies, seed);

		var first = Make(1711);
		var second = Make(1711);
		Require(first.Seed == 1711, "An explicit seed was not respected.");
		Require(PlayThrough(first, true, true).SequenceEqual(PlayThrough(second, true, true)) &&
			first.Deck.SequenceEqual(second.Deck) &&
			first.Offers.Select(card => card?.Definition.SpeciesId).SequenceEqual(second.Offers.Select(card => card?.Definition.SpeciesId)),
			"The same seed and actions produced different runs.");
		Require(first.Deck.Count > game.Rules.StartingDeck.Length, "The discovery arm of the stream test did not discover anything.");

		var passive = PlayThrough(Make(1711), false, false);
		var bought = Make(1711);
		var boughtFloors = PlayThrough(bought, true, false);
		Require(bought.Army.Count > game.Rules.StartingAllyIds.Length, "The buying arm of the stream test did not buy anything.");
		Require(passive.SequenceEqual(PlayThrough(Make(1711), true, true)) && passive.SequenceEqual(boughtFloors),
			"Player actions (buying, discovering) changed the enemies of a floor.");

		var compositions = Enumerable.Range(1, 20).Select(seed => string.Join("|", PlayThrough(Make(seed), false, false, SpeciesLayout))).ToList();
		Require(compositions.Distinct().Count() > 10, "Different seeds produced mostly identical enemy compositions.");

		var randomSeeds = Enumerable.Range(0, 20).Select(_ => new ExpeditionRun(game.Rules, game.Allies, game.Enemies).Seed).ToList();
		Require(randomSeeds.All(seed => seed >= 0) && randomSeeds.Distinct().Count() > 1, "Random run seeds are negative or do not vary.");
		foreach (long invalid in new long[] { -1, -5 })
		{
			try
			{
				NewRun(invalid);
				throw new InvalidOperationException($"The run accepted the negative seed {invalid}.");
			}
			catch (ArgumentOutOfRangeException)
			{
			}
		}

		long fixedSeed = game.ExpeditionSeed;
		game.ExpeditionSeed = 424242;
		game.Restart();
		Require(game.Run.Seed == 424242, "The controller did not pass the fixed seed to the run.");
		game.ExpeditionSeed = -1;
		game.Restart();
		Require(game.Run.Seed >= 0, "The -1 sentinel did not draw a random non-negative seed.");
		game.ExpeditionSeed = -5;
		var previous = game.Run;
		try
		{
			game.Restart();
			throw new InvalidOperationException("The controller accepted a negative seed other than -1.");
		}
		catch (ArgumentOutOfRangeException)
		{
		}
		Require(game.Run == previous, "A rejected seed replaced the current run.");
		game.ExpeditionSeed = fixedSeed;
		game.Restart();
	}

	/// <summary>Reordena os catálogos e verifica que a seleção das espécies e a coluna do chefe permanecem estáveis.</summary>
	private void CheckReorderedCatalog()
	{
		// As espécies QA ficam fora do baralho inicial para que a descoberta ainda sorteie entre várias candidatas.
		var recruit = game.Allies.Species.Single(species => species.SpeciesId == game.Rules.StartingAllyIds[0]);
		var qaSpecies = new[] { "qa_a", "qa_b", "qa_c" }.Select(id =>
		{
			var species = (CreatureDefinition)recruit.Duplicate();
			species.SpeciesId = id;
			return species;
		}).ToArray();
		var catalog = new CreatureRoster { Species = new(game.Allies.Species.Concat(qaSpecies)) };
		var allies = new CreatureRoster { Species = new(Enumerable.Reverse(catalog.Species)) };
		var enemies = (EnemyRoster)game.Enemies.Duplicate();
		enemies.Species = new(Enumerable.Reverse(game.Enemies.Species));
		var original = new ExpeditionRun(game.Rules, catalog, game.Enemies, 1711);
		var reordered = new ExpeditionRun(game.Rules, allies, enemies, original.Seed);
		for (int floor = 1; floor <= game.Rules.FinalFloor; floor++)
		{
			Require(original.Foes.Select(unit => unit.Definition.SpeciesId)
				.SequenceEqual(reordered.Foes.Select(unit => unit.Definition.SpeciesId)),
				"Reordering the catalog changed the encounter.");
			if (floor == game.Rules.FinalFloor)
			{
				var boss = reordered.Foes[0].Definition;
				Require(boss.SpeciesId == enemies.FinalBossId && boss.BellStrikeInterval > 0 &&
					game.Board.Portrait(boss).Region.Position.X == boss.AtlasColumn * CreatureDefinition.AtlasCellSize,
					"The final encounter lost its configured boss, ability or portrait.");
				CheckBellStrike(reordered, boss.SpeciesId);
				break;
			}
			original.Advance(false);
			reordered.Advance(false);
			Require(original.Deck.SequenceEqual(reordered.Deck), "Reordering the catalog changed a discovery.");
			Require(floor > 3 || original.Deck.Count == game.Rules.StartingDeck.Length + floor,
				"The reordered catalog scenario did not discover a new species.");
		}
	}

	/// <summary>Confere que o golpe do sino afeta o segundo alvo somente na frequência configurada.</summary>
	private static void CheckBellStrike(ExpeditionRun run, string bossId)
	{
		var boss = run.CreateUnit(bossId, new Vector2(0, 1), true);
		var primary = run.CreateUnit(run.Rules.StartingAllyIds[0], new Vector2(0, 2), false);
		var secondary = run.CreateUnit(run.Rules.StartingAllyIds[0], new Vector2(3, 3), false);
		var combat = new CombatSimulation(run.Rules, run.Layout, run.Rules.MovementSpeed);
		List<AttackTrace> traces = [];
		for (int hit = 1; hit <= boss.Definition.BellStrikeInterval; hit++)
		{
			boss.Cooldown = 0;
			combat.Tick(1.0 / 60, [primary, secondary], [boss], traces);
			int splashDamage = hit == boss.Definition.BellStrikeInterval ? boss.Definition.BellStrikeDamage : 0;
			Require(secondary.Health == secondary.MaxHealth - splashDamage, "Bell strike triggered at the wrong time.");
		}
	}

	/// <summary>Exercita a formação e o limite de invocações em uma grade diferente da cena padrão.</summary>
	private void CheckBoardConfiguration()
	{
		var rules = (GameRules)game.Rules.Duplicate();
		rules.BoardSize = new Vector2I(2, 2);
		rules.AlliedRows = 1;
		rules.EnemySpawnCells = [Vector2.Zero];
        rules.StartingMana = 4;
		var startingAllies = rules.StartingAllyIds;
		var twoAllies = new ExpeditionRun(rules, game.Allies, game.Enemies, 1711, new Vector2(8, 8));
		Require(twoAllies.Army.Select(unit => unit.Home).SequenceEqual([new Vector2(1, 1), new Vector2(0, 1)]) &&
			!twoAllies.HasFormationSpace, "Each starting ally must take its own formation cell.");
		rules.BoardSize = new Vector2I(1, 2);
		try
		{
			_ = new ExpeditionRun(rules, game.Allies, game.Enemies, 1711);
			throw new InvalidOperationException("More starting allies than formation cells must be rejected.");
		}
		catch (ArgumentException)
		{
		}
		rules.BoardSize = new Vector2I(2, 2);
		rules.StartingAllyIds = [startingAllies[0]];
		var run = new ExpeditionRun(rules, game.Allies, game.Enemies, 1711, new Vector2(8, 8));
		Require(run.Army[0].Home == new Vector2(1, 1) && run.IsFrontline(run.Army[0]) && run.HasFormationSpace,
			"The starting ally did not follow the configured formation.");
        var hand = hud.GetNode("Base/Hand");
        var summon = hand.GetChild<Control>(1).GetNode<Button>("Summon");
        game.Hud.Present(run, game.Board, ExpeditionPhase.Preparation, null, "", 0);
        Require(summon.IsVisibleInTree() && !summon.Disabled && summon.Text == "Summon",
            "An affordable offer with space must be available to summon.");

		run.Buy(0);
        game.Hud.Present(run, game.Board, ExpeditionPhase.Preparation, null, "", 0);
        Require(summon.IsVisibleInTree() && summon.Disabled && summon.Text == "Formation full",
            "An affordable offer must show when the formation is full.");
        var consumed = hand.GetChild<Control>(0);
        Require(consumed.GetNode<Label>("Name").Text == "Summoned" &&
            !consumed.GetNode<Button>("Summon").IsVisibleInTree(), "A consumed offer must still show as summoned.");
		int mana = run.Mana;
		run.Buy(1);
		Require(!run.HasFormationSpace && run.Army.Count == 2 && run.Offers[1] != null && run.Mana == mana,
			"A full formation consumed another offer or charged mana.");
		Require(!run.TryPlaceAlly(run.Army[0], new Vector2(2, 1)) &&
			!run.TryPlaceAlly(run.Army[0], new Vector2(0.5f, 1)),
			"The formation accepted an invalid cell.");

        rules.StartingAllyIds = startingAllies;
        rules.StartingMana = 0;
        run = new ExpeditionRun(rules, game.Allies, game.Enemies, 1711, new Vector2(8, 8));
        Require(!run.HasFormationSpace && run.Offers[1].Definition.ManaCost > run.Mana,
            "The unaffordable offer check needs a full formation and an offer above the mana reserve.");
        game.Hud.Present(run, game.Board, ExpeditionPhase.Preparation, null, "", 0);
        Require(summon.IsVisibleInTree() && summon.Disabled && summon.Text == "Summon",
            "An unaffordable offer must not report a full formation.");
        game.Refresh();
	}

	/// <summary>Confere os limites do movimento e a precisão do primeiro passo antes de atingir o alcance.</summary>
	private void CheckMovementSpeed()
	{
		var rules = (GameRules)game.Rules.Duplicate();
		rules.EnemySpawnCells = [new Vector2(1, 0)];
		const double minimumForFourCells = 60.0 / (1 << 22);
		const double minimumForEightCells = 60.0 / (1 << 21);

		ExpeditionRun AtSpeed(double speed)
		{
			rules.MovementSpeed = speed;
			return new ExpeditionRun(rules, game.Allies, game.Enemies, 1711);
		}

		void RequireRejected(double speed)
		{
			try
			{
				AtSpeed(speed);
			}
			catch (ArgumentOutOfRangeException error) when (error.ParamName == nameof(GameRules.MovementSpeed))
			{
				return;
			}
			throw new InvalidOperationException($"The run accepted unsupported movement speed {speed}.");
		}

		foreach (double speed in new[] { 0, -1, double.NaN, double.PositiveInfinity,
			double.NegativeInfinity, Math.BitDecrement(minimumForFourCells), Math.BitIncrement(60d) })
			RequireRejected(speed);

		var minimumSpeedRun = AtSpeed(minimumForFourCells);
		var maximumSpeedRun = AtSpeed(60);
		// Uma edição no Resource não substitui a velocidade validada dessas expedições.
		rules.MovementSpeed = 0;
		minimumSpeedRun.AdvanceCombat(1.0 / 60);
		maximumSpeedRun.AdvanceCombat(1.0 / 60);
		Require(minimumSpeedRun.Army[0].Position.Y < 2, "Minimum movement speed did not yield a representable step.");
		Require(maximumSpeedRun.Army[0].Position == new Vector2(1, 1), "Maximum movement speed did not reach the next cell.");

		rules.BoardSize = new Vector2I(8, 4);
		rules.EnemySpawnCells = [new Vector2(7, 1)];
		RequireRejected(minimumForFourCells);
		var wideBoardRun = AtSpeed(minimumForEightCells);
		wideBoardRun.AdvanceCombat(1.0 / 60);
		Require(wideBoardRun.Foes[0].Position == new Vector2(MathF.BitDecrement(7), 1),
			"Minimum movement speed did not advance the enemy by one representable step from the edge.");
	}

	/// <summary>Envia eventos de mouse à cena para verificar a inspeção e a troca de casas com a arena deslocada.</summary>
	private async System.Threading.Tasks.Task CheckPointerInput()
	{
		game.Restart();
		game.Buy(0);
		game.Board.Position += new Vector2(30, 15);
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		var first = Army[0];
		var second = Army[1];
		var origin = first.Home;
		var destination = second.Home;
		var transform = game.Board.GetGlobalTransformWithCanvas();
		var start = transform * (game.Board.Screen(origin) - new Vector2(0, 15));
		var end = transform * (game.Board.Screen(destination) - new Vector2(0, 15));
		SendMouseButton(start, true);
		SendMouseButton(start, false);
		Require(game.Inspected == first, "Clicking a translated board piece must inspect it.");
		game.Inspect(null);
		SendMouseButton(start, true);
		using var motion = new InputEventMouseMotion { Position = end, ButtonMask = MouseButtonMask.Left };
		GetViewport().PushInput(motion, true);
		SendMouseButton(end, false);
		Require(first.Home == destination && second.Home == origin &&
			game.Board.Dragged == null && game.Inspected == null,
			"Dragging onto an ally must swap the two cells and finish the gesture.");
	}

	private void SendMouseButton(Vector2 point, bool pressed)
	{
		using var click = new InputEventMouseButton { Position = point, ButtonIndex = MouseButton.Left, Pressed = pressed };
		GetViewport().PushInput(click, true);
	}

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
