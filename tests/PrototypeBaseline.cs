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
			CheckCasualtyKeepsDeck();
			CheckCombatGrid();
			CheckSharedDefinitions();
			RecruitScenario.Check();
			RngScenario.Check();
			DeckScenario.Check();
			CombatManaScenario.Check();
			ArcherScenario.Check();
			RuneCombatScenario.Check();
			RunDeckScenario.Check();
			RewardScenario.Check();
			CombatCapsScenario.Check();
			CheckDeterministicCombat();
			CheckRunStreams();
			CheckSeedHud();
			CheckReorderedCatalog();
			CheckBoardConfiguration();
			CheckMovementSpeed();
			await CheckPointerInput();
			CheckRuneAiming();
			await CheckPlaytestHandLayout();
			GD.Print("PASS: shop, synergies, HUD, progression, reward nodes, merchant, loot, stalemate and restart, casualty keeps the deck, combat grid, catalog, replay, run streams and seed, movement speed, pointer input and rune aiming.");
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
		// O baralho de referência tem 4 cartas de criatura: a mão (limite 7) as contém todas, sem paginação.
		Require(Run.Hand.Count == 4 && Run.DeckSize == 4 && Army.Count == 2 &&
			Army.Select(unit => unit.Definition.SpeciesId).SequenceEqual(Run.Rules.OpeningOverrideIds) &&
			Army.Select(unit => unit.Home).Distinct().Count() == 2,
			"Unexpected opening hand or formation: both starting allies must stand on their own cells.");
		int slot = Run.Hand.ToList().FindIndex(entry => entry.Id == "tower_recruit");
		var card = game.Hud.CardAt(slot);
		card.GetNode<Button>("Frame").EmitSignal(BaseButton.SignalName.Pressed);
		Require(hud.GetNode<Control>("CreatureSheet").Visible &&
			hud.GetNode("CreatureSheet/Tags").GetChildCount() == 2, "Missing inspection or badges.");
		hud.GetNode<Button>("CreatureSheet/Close").EmitSignal(BaseButton.SignalName.Pressed);
		card.GetNode<Button>("Summon").EmitSignal(BaseButton.SignalName.Pressed);
		Require(Run.Hand.Count == 4 && Army.Count == 3 &&
			Run.Mana == 0 &&
			hud.GetNode<Label>("Base/Controls/Reserve/Mana").Text == "0", "Purchase failed.");

		var recruit = Army[0];
		var partner = Army[2];
		var counts = hud.GetNode<Label>("TeamComposition/Counts");
		Require(hud.GetNode<Label>("TeamComposition/Title").Text == "Team synergies" &&
			counts.Text.Contains("Human   2/2 species\nReady for battle · +30 max health") &&
			counts.Text.Contains("Warrior   1/2 species\nNeed 1 more · Attack") &&
			counts.Text.Contains("Mage   1/2 species\nNeed 1 more · Power"),
			"The composition panel must show each rule's distinct species, status and effect.");

		var distantCell = Run.Layout.AlliedCells.Where(cell => Run.AtCell(cell) == null || Run.AtCell(cell) == partner)
			.MaxBy(cell => cell.DistanceSquaredTo(recruit.Home));
		Require(Run.TryPlaceAlly(partner, distantCell), "Could not place the distant partner.");
		game.Refresh();
		Require(counts.Text.Contains("Human   2/2") && counts.Text.Contains("Mage   1/2"),
			"Distant allies must keep counting by species.");

		Require(Run.TryPlaceAlly(partner, recruit.Home + Vector2.Right), "Could not place the adjacent partner.");
		game.Refresh();
		Require(counts.Text.Contains("Human   2/2") && counts.Text.Contains("Mage   1/2"),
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
		Require(counts.Text.Contains("Human   1/2 species\nNeed 1 more") && !counts.Text.Contains("Mage"),
			"A defeated species must stop counting.");
		game.Restart();
	}

	private void CheckFormation()
	{
		game.PlayCard(0);
		var first = Army[0];
		var second = Army[1];
		var origin = first.Home;
		var destination = second.Home;
		Require(Run.TryPlaceAlly(first, destination) && first.Position == destination &&
			second.Position == origin && Run.AtCell(origin) == second && Run.AtCell(destination) == first,
			"Dropping an ally onto another ally must swap their formation cells.");
		Require(!Run.TryPlaceAlly(first, Vector2.Zero) && first.Home == destination,
			"An ally was placed on an enemy cell.");
		Require(!Run.IsFrontline(Run.CreateUnit(Run.Rules.OpeningOverrideIds[0], new Vector2(0, 2), false)),
			"An unplaced card received a frontline bonus.");
		game.Restart();
	}

	private void CheckFloorProgression()
	{
		var survivor = Army[0];
		var home = survivor.Home;
		survivor.Health = 31.0;
		int deckSize = Run.DeckSize;
		var routeMap = hud.GetNode<Control>("RouteMap");
		Require(routeMap.IsVisibleInTree() &&
			Enumerable.Range(1, Run.Map.FinalFloor - 1).All(floor =>
				Enumerable.Range(0, RewardMap.LaneCount).All(lane =>
					routeMap.GetNode<Button>($"Stop_{floor:D2}_{lane}").Disabled)),
			"The full route map must be visible before the first battle, with future stops unavailable.");
		bool checkedMerchant = false;
		for (int floor = 1; floor <= Run.Map.FinalFloor; floor++)
		{
			hud.GetNode<Button>("Base/Controls/Start").EmitSignal(BaseButton.SignalName.Pressed);
			// Em combate a mão continua visível (para as Runas), mas as criaturas ficam desabilitadas e não há botão de início.
			Require(Phase == ExpeditionPhase.Combat && hud.GetNode<Control>("Base/Hand").Visible &&
				!hud.GetNode<Control>("Base/Controls/Start").Visible &&
				game.Hud.CardAt(0).GetNode<Button>("Summon").Disabled, "Combat did not start.");
			// Força a vitória para testar a recompensa e o elevador independentemente da duração do combate.
			foreach (var enemy in Run.Foes)
				enemy.Health = 0;
			game._Process(0.05);
			if (floor == 10)
			{
				Require(Phase == ExpeditionPhase.Victory && checkedMerchant && Run.Route.Count == Run.Map.FinalFloor - 1 &&
					routeMap.GetNode<Button>("Guardian").IsVisibleInTree(),
					"The fixture must visit a merchant, traverse every map layer and reach the Guardian.");
				return;
			}

			Require(Phase == ExpeditionPhase.Reward && Run.CurrentNode == null,
				"Winning must show route choices without opening a stop.");
			int lane = Enumerable.Range(0, RewardMap.LaneCount).First(candidate => Run.CanOpenNode(floor, candidate));
			var routeBeforeChoice = Run.Route.ToArray();
			var stop = routeMap.GetNode<Button>($"Stop_{floor:D2}_{lane}");
			Require(stop.IsVisibleInTree() && !stop.Disabled, "A reachable route stop must be enabled after victory.");
			int mana = Run.Mana;
			NodeKind rewardKind = Run.Map.KindAt(floor, lane);
			stop.EmitSignal(BaseButton.SignalName.Pressed);
			var node = Run.CurrentNode;
			Require(node is { State: NodeState.Open } && node.Kind == rewardKind &&
				Run.Route.SequenceEqual(routeBeforeChoice.Append(lane)),
				"Clicking a reachable map stop must record and open that exact reward.");
			int rewardMana = node.Kind switch
			{
				NodeKind.Chest => node.ChestMana,
				NodeKind.BonusMana => Run.Rules.BonusMana,
				_ => 0
			};
			game.Ascend();
			Require(Phase == ExpeditionPhase.Reward, "An unresolved stop must block ascent.");
			if (node.Kind == NodeKind.Merchant)
			{
				if (!checkedMerchant)
				{
					Run.Inventory.AddCoins(Run.Inventory.MaximumCoins);
					game.Refresh();
					var stock = game.Hud.Panel.GetNode<VBoxContainer>("Merchant/Stock");
					var row = stock.GetChild<VBoxContainer>(1);
					var bandages = row.GetNode<Button>("Buy");
					var effect = row.GetNode<Label>("Effect");
					Require(effect.IsVisibleInTree() && effect.Text.Contains("base max health"),
						"Merchant item effects must be readable without a tooltip.");
					Require(bandages.IsVisibleInTree() && !bandages.Disabled, "The stocked merchant slot must be available.");
					bandages.EmitSignal(BaseButton.SignalName.Pressed);
					Require(!row.Visible && Run.Inventory.ConsumableCount("bandages") == 1 &&
						hud.GetNode<Label>("Header/Coins").Text == $"Coins {Run.Coins}/{Run.Inventory.MaximumCoins}",
						"A purchased slot must disappear and update the coin balance.");
					checkedMerchant = true;
				}
				game.Hud.Panel.GetNode<Button>("Merchant/Leave").EmitSignal(BaseButton.SignalName.Pressed);
			}
			else
				game.Hud.Panel.GetNode<Button>("Claim").EmitSignal(BaseButton.SignalName.Pressed);
			Require(node.State == NodeState.Resolved && Phase == ExpeditionPhase.Reward, "Resolving a node must enable ascent.");
			var ascend = game.Hud.Panel.GetNode<Button>("Ascend");
			Require(ascend.IsVisibleInTree(), "The elevator button is hidden after resolving the node.");
			ascend.EmitSignal(BaseButton.SignalName.Pressed);
			ascend.EmitSignal(BaseButton.SignalName.Pressed);
			Require(Phase == ExpeditionPhase.Ascent, "Missing elevator transition.");
			game._Process(3.0);
			Require(Phase == ExpeditionPhase.Preparation && Run.Floor == floor + 1 &&
				game.Board.FloorNumber == floor + 1,
				"The elevator advanced by the wrong number of floors.");
			Require(Run.DeckSize == deckSize && Run.Hand.Count == 4 &&
				Run.Mana == Math.Min(Run.Rules.MaximumMana, mana + rewardMana + Run.Rules.ManaPerFloor),
				"Incorrect reward or income.");
			Require(survivor.Position == home && survivor.Health == 31,
				"The survivor lost its formation or remaining health.");
		}
	}

	private void CheckDefeatAndRestart()
	{
		game.Restart();
		int deckSize = Run.DeckSize;
		foreach (var unit in Army)
			unit.Health = 0;
		game.StartBattle();
		game._Process(0.05);
		Require(Phase == ExpeditionPhase.Defeat && Army.Count == 0 && Run.DeckSize == deckSize && Run.Hand.Count == 4,
			"A casualty must leave the deck unchanged and end an empty formation's run.");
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
		int startingDeckSize = opening.DeckSize;
		var startingHand = opening.Hand.Select(card => card.Id).ToArray();
		var startingAllies = Army.Select(unit => (unit.Definition, unit.Home, unit.Health)).ToArray();

		game.PlayCard(0);
		var battleHand = Run.Hand.Select(card => card.Id).ToArray();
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
		var routeMap = hud.GetNode<Control>("RouteMap");
		Require(routeMap.GetChildren().OfType<Button>().Where(button => button.Name.ToString().StartsWith("Stop_", StringComparison.Ordinal))
			.All(button => button.Disabled) && !panel.GetNode<Button>("Claim").IsVisibleInTree() &&
			!panel.GetNode<Button>("Ascend").IsVisibleInTree() &&
			!panel.GetNode<ProgressBar>("Progress").IsVisibleInTree(),
			"A stalemate exposed a reward or the ascent progress bar.");
		game._Process(3.0);
		Require(Phase == ExpeditionPhase.Stalemate && Run.Floor == 1 && game.Board.FloorNumber == 1 &&
			Run.Mana == battleMana && Run.DeckSize == startingDeckSize && Run.Hand.Select(card => card.Id).SequenceEqual(battleHand),
			"A stalemate advanced the floor or changed the deck or mana.");

		var restart = panel.GetNode<Button>("Restart");
		Require(restart.IsVisibleInTree(), "Missing stalemate restart button.");
		restart.EmitSignal(BaseButton.SignalName.Pressed);
		Require(Run != opening && Phase == ExpeditionPhase.Preparation && Run.Floor == 1 &&
			game.Board.FloorNumber == 1 && Run.CombatTicks == 0 && !Run.CombatStalemate &&
			Run.Mana == startingMana && Run.DeckSize == startingDeckSize &&
			Run.Hand.Select(card => card.Id).SequenceEqual(startingHand) &&
			Army.Select(unit => (unit.Definition, unit.Home, unit.Health)).SequenceEqual(startingAllies),
			"Restart after stalemate did not restore the opening expedition.");
	}

	/// <summary>Uma baixa não remove carta do deck (decisão 071): o deck e a mão ficam como estão e a mensagem diz isso.</summary>
	private void CheckCasualtyKeepsDeck()
	{
		var originalRules = game.Rules;
		var rules = (GameRules)originalRules.Duplicate();
		rules.StartingDeck = [rules.OpeningOverrideIds[0]];
		rules.ChestWeight = rules.MerchantWeight = 0;
		game.Rules = rules;
		game.Restart();

		var message = hud.GetNode<Label>("Message");
		game.PlayCard(0);
		Require(Army.Count == 3 && Run.DeckSize == 1 && Run.Hand.Count == 1,
			"The casualty scenario needs three allies and a one-card deck.");
		Army[0].Health = 0;
		game.StartBattle();
		foreach (var enemy in Run.Foes)
			enemy.Health = 0;
		game._Process(0.05);
		Require(Phase == ExpeditionPhase.Reward && Run.Army.Count == 2 && Run.DeckSize == 1 && Run.Hand.Count == 1 &&
			message.Text == "Your deck is unchanged.",
			"Losing an ally must not remove a card and must report an unchanged deck.");

		int lane = Enumerable.Range(0, RewardMap.LaneCount).First(candidate => Run.CanOpenNode(Run.Floor, candidate));
		game.OpenNode(Run.Floor, lane);
		game.ClaimReward();
		game.Ascend();
		game._Process(3.0);
		Require(Phase == ExpeditionPhase.Preparation && Run.Floor == 2 && Run.DeckSize == 1,
			"Ascending with a mana reward must preserve the deck after a casualty.");

		foreach (var unit in Army)
			unit.Health = 0;
		game.StartBattle();
		game._Process(0.05);
		Require(Phase == ExpeditionPhase.Defeat && Run.Army.Count == 0 && Run.DeckSize == 1 &&
			message.Text == "Your deck is unchanged.",
			"Losing every ally must still leave the deck unchanged.");

		game.Rules = originalRules;
		game.Restart();
	}

	private void CheckCombatGrid()
	{
		var floor = game.GetNode<TileMapLayer>("Composition/Arena/Ground");
		Require(floor.GetUsedCells().Count == 16, "Expected a four-by-four floor.");
		game.PlayCard(0);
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

		var first = battle.CreateUnit(battle.Rules.OpeningOverrideIds[0], Vector2.Zero, false);
		var second = battle.CreateUnit(battle.Rules.OpeningOverrideIds[0], Vector2.Right, false);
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
		Require(first.Hand.Select(card => card.Id).SequenceEqual(second.Hand.Select(card => card.Id)),
			"The opening hand depends on random calls outside the run.");
		first.PlayCreature(0);
		second.PlayCreature(0);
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

	/// <summary>Composição e posição inicial dos inimigos, sem atributos de combate.</summary>
	private static string SpeciesLayout(ExpeditionRun run) => string.Join(";",
		run.Foes.Select(unit => $"{unit.Definition.SpeciesId}@{unit.Home}"));

	/// <summary>Percorre os andares aplicando as ações do jogador e devolve a assinatura dos inimigos de cada andar.</summary>
	private static List<string> PlayThrough(ExpeditionRun run, Action<ExpeditionRun> act, Func<ExpeditionRun, string> signature = null)
	{
		signature ??= FoeSignature;
		var floors = new List<string> { signature(run) };
		while (run.Floor < run.Rules.FinalFloor)
		{
			act?.Invoke(run);
			RewardScenario.ClearAndAdvance(run);
			floors.Add(signature(run));
		}
		return floors;
	}

	private static void PlayFirstCreature(ExpeditionRun run)
	{
		int index = run.Hand.ToList().FindIndex(card => !card.IsRune);
		if (index >= 0)
			run.PlayCreature(index);
	}

	/// <summary>Conjura a primeira Runa da mão no primeiro alvo válido (ou sem alvo, se não houver).</summary>
	private static void CastFirstRune(ExpeditionRun run)
	{
		int index = run.Hand.ToList().FindIndex(card => card.IsRune);
		if (index >= 0)
			run.CastRune(index, run.ValidTargets(index).FirstOrDefault());
	}

	/// <summary>Estado da run que as ações do jogador alteram: mão, pilhas, mana, contador de reembaralhamento e formação.</summary>
	private static string PlayerState(ExpeditionRun run) =>
		$"{string.Join(",", run.Hand.Select(card => card.Id))}|{run.DrawPileCount}/{run.DiscardPileCount}/{run.ExhaustedCount}|" +
		$"{run.Mana}|{run.ReshuffleCount}|{string.Join(",", run.Army.Select(unit => unit.Definition.SpeciesId))}";

	private void CheckSeedHud()
	{
		var seedLabel = hud.GetNode<Label>("Header/Seed");
		var seedInput = hud.GetNode<LineEdit>("Header/SeedInput");
		var apply = hud.GetNode<Button>("Header/ApplySeed");
		long fixedSeed = game.ExpeditionSeed;
		var previous = Run;
		seedInput.Text = "-2";
		apply.EmitSignal(BaseButton.SignalName.Pressed);
		Require(ReferenceEquals(Run, previous), "A negative seed entered in the HUD must leave the current run in place.");
		seedInput.Text = "9223372036854775807";
		apply.EmitSignal(BaseButton.SignalName.Pressed);
		Require(Run.Seed == long.MaxValue && seedLabel.Text == $"Seed {long.MaxValue}",
			"The HUD must accept and display the full range of non-negative seeds.");
		var expectedState = PlayerState(Run);
		string expectedFoes = FoeSignature(Run);
		game.Restart();
		Require(Run.Seed == long.MaxValue && PlayerState(Run) == expectedState && FoeSignature(Run) == expectedFoes,
			"An explicitly entered seed must reproduce the opening on restart.");
		game.RestartWithSeed(fixedSeed.ToString());
	}

	/// <summary>Verifica que a seed reproduz a run, que as ações do jogador não deslocam os inimigos e que a seed é pública.</summary>
	private void CheckRunStreams()
	{
		// O baralho de referência ganha as quatro Runas para que as ações de conjurar façam parte do cenário.
		var streamRules = (GameRules)game.Rules.Duplicate();
		streamRules.StartingDeck = [.. game.Rules.StartingDeck, "rune_centelha", "rune_brasa", "rune_egide", "rune_mare"];
		ExpeditionRun Make(long seed) => new(streamRules, game.Allies, game.Enemies, seed);
		Action<ExpeditionRun> both = run =>
		{
			PlayFirstCreature(run);
			CastFirstRune(run);
		};

		var first = Make(1711);
		var second = Make(1711);
		Require(first.Seed == 1711, "An explicit seed was not respected.");
		Require(PlayThrough(first, both).SequenceEqual(PlayThrough(second, both)) &&
			PlayerState(first) == PlayerState(second),
			"The same seed and actions produced different runs (enemies, hand, piles or mana).");
		Require(first.ExhaustedCount > 0 && first.Army.Count > game.Rules.OpeningOverrideIds.Length,
			"The stream test did not cast a Rune or summon a creature.");

		var passive = PlayThrough(Make(1711), null);
		Require(passive.SequenceEqual(PlayThrough(Make(1711), PlayFirstCreature)) &&
			passive.SequenceEqual(PlayThrough(Make(1711), CastFirstRune)) && passive.SequenceEqual(PlayThrough(Make(1711), both)),
			"Player actions (summoning, casting Runes, reshuffling) changed the enemies of a floor.");

		// Seeds diferentes embaralham de forma diferente: a primeira mão não é sempre a mesma.
		Require(Enumerable.Range(1, 20).Select(seed => string.Join(",", Make(seed).Hand.Select(card => card.Id))).Distinct().Count() > 5,
			"Different seeds produced mostly identical opening hands.");

		var compositions = Enumerable.Range(1, 20).Select(seed => string.Join("|", PlayThrough(Make(seed), null, SpeciesLayout))).ToList();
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
		var catalog = game.Allies;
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
			RewardScenario.ClearAndAdvance(original);
			RewardScenario.ClearAndAdvance(reordered);
			Require(PlayerState(original) == PlayerState(reordered), "Reordering the catalog changed the hand or the deck.");
		}
	}

	/// <summary>Confere que o golpe do sino afeta o segundo alvo somente na frequência configurada.</summary>
	private static void CheckBellStrike(ExpeditionRun run, string bossId)
	{
		var boss = run.CreateUnit(bossId, new Vector2(0, 1), true);
		var primary = run.CreateUnit(run.Rules.OpeningOverrideIds[0], new Vector2(0, 2), false);
		var secondary = run.CreateUnit(run.Rules.OpeningOverrideIds[0], new Vector2(3, 3), false);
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
		var startingAllies = rules.OpeningOverrideIds;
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
		rules.OpeningOverrideIds = [startingAllies[0]];
		var run = new ExpeditionRun(rules, game.Allies, game.Enemies, 1711, new Vector2(8, 8));
		Require(run.Army[0].Home == new Vector2(1, 1) && run.IsFrontline(run.Army[0]) && run.HasFormationSpace,
			"The starting ally did not follow the configured formation.");
        var summon = game.Hud.CardAt(1).GetNode<Button>("Summon");
        game.Hud.Present(run, game.Board, ExpeditionPhase.Preparation, null, "", 0);
        Require(summon.IsVisibleInTree() && !summon.Disabled && summon.Text == "Summon",
            "An affordable card with space must be available to summon.");

		run.PlayCreature(0);
        game.Hud.Present(run, game.Board, ExpeditionPhase.Preparation, null, "", 0);
        Require(summon.IsVisibleInTree() && summon.Disabled && summon.Text == "Formation full",
            "An affordable card must show when the formation is full.");
        Require(run.Hand.Count == 4, "A played card must be replaced so the hand keeps its size.");
        int mana = run.Mana;
        var handBefore = run.Hand.Select(card => card.Id).ToArray();
        var rejected = run.PlayCreature(1);
        Require(!rejected.Ok && !run.HasFormationSpace && run.Army.Count == 2 && run.Mana == mana &&
        run.Hand.Select(card => card.Id).SequenceEqual(handBefore),
        "A full formation consumed a card or charged mana.");
		Require(!run.TryPlaceAlly(run.Army[0], new Vector2(2, 1)) &&
			!run.TryPlaceAlly(run.Army[0], new Vector2(0.5f, 1)),
			"The formation accepted an invalid cell.");

        rules.OpeningOverrideIds = startingAllies;
        rules.StartingMana = 0;
        run = new ExpeditionRun(rules, game.Allies, game.Enemies, 1711, new Vector2(8, 8));
        Require(!run.HasFormationSpace && run.Hand[1].ManaCost > run.Mana,
        "The unaffordable card check needs a full formation and a card above the mana reserve.");
        game.Hud.Present(run, game.Board, ExpeditionPhase.Preparation, null, "", 0);
        Require(summon.IsVisibleInTree() && summon.Disabled && summon.Text == "Summon",
            "An unaffordable card must not report a full formation.");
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
		game.PlayCard(0);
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

	/// <summary>
	/// Mira por clique no controlador: a Runa só é conjurada ao escolher o alvo, Esc cancela sem custo, um alvo inválido é
	/// rejeitado sem custo, a mira pausa o combate, criaturas ficam desabilitadas em combate e, sem alvos, a carta se perde.
	/// </summary>
	private void CheckRuneAiming()
	{
		var originalRules = game.Rules;
		var rules = (GameRules)originalRules.Duplicate();
		rules.StartingDeck = ["rune_centelha", "rune_egide", "tower_recruit"];
		rules.StartingMana = 5;
		game.Rules = rules;
		game.Restart();
		var interaction = game.Board.Interaction;
		var message = hud.GetNode<Label>("Message");
		int spark = Run.Hand.ToList().FindIndex(card => card.Id == "rune_centelha");
		Require(spark >= 0 && Run.Hand.Count == 3 && !game.Hud.CardAt(spark).GetNode<Button>("Summon").Disabled &&
			game.Hud.CardAt(spark).GetNode<Button>("Summon").Text == "Cast", "The Rune card must be castable during preparation.");

		var foe = Run.Foes[0];
		foe.MaxHealth = 100;
		foe.Health = 100;
		int mana = Run.Mana;
		game.PlayCard(spark);
		Require(interaction.Aiming && Run.Mana == mana && foe.Health == 100 && Run.ExhaustedCount == 0,
			"Choosing a Rune with targets must only start the aim.");
		interaction.EmitSignal(BoardInteraction.SignalName.InspectionClosed);
		Require(!interaction.Aiming && Run.Mana == mana && Run.Hand.Count == 3 && Run.ExhaustedCount == 0,
			"Cancelling the aim must cost nothing.");

		game.PlayCard(spark);
		interaction.EmitSignal(BoardInteraction.SignalName.TargetPicked, Army[0]);
		Require(interaction.Aiming && Run.Mana == mana && foe.Health == 100 && Run.ExhaustedCount == 0,
			"An invalid target must be rejected without cost and keep the aim.");
		interaction.EmitSignal(BoardInteraction.SignalName.TargetPicked, foe);
		Require(!interaction.Aiming && Run.Mana == mana - 1 && Mathf.IsEqualApprox(foe.Health, 88) &&
			Run.ExhaustedCount == 1 && Run.Hand.Count == 2, "Picking a valid target must cast the Rune and exhaust the card.");

		int shield = Run.Hand.ToList().FindIndex(card => card.Id == "rune_egide");
		int recruitCard = Run.Hand.ToList().FindIndex(card => card.Id == "tower_recruit");
		game.StartBattle();
		Require(game.Hud.CardAt(recruitCard).GetNode<Button>("Summon").Disabled &&
			!game.Hud.CardAt(shield).GetNode<Button>("Summon").Disabled, "In combat only the Rune card must stay enabled.");
		int armyCount = Army.Count;
		game.PlayCard(recruitCard);
		Require(Army.Count == armyCount && Run.Hand.Count == 2, "A creature card must not be summoned during combat.");

		game.PlayCard(shield);
		int ticks = Run.CombatTicks;
		game._Process(1.0);
		Require(interaction.Aiming && Run.CombatTicks == ticks, "Aiming must pause the combat simulation.");
		interaction.EmitSignal(BoardInteraction.SignalName.TargetPicked, Army[0]);
		Require(!interaction.Aiming && Mathf.IsEqualApprox(Army[0].ShieldAmount, 15) && Run.Hand.Count == 1 &&
			Run.ExhaustedCount == 2, "A Rune cast in combat must apply, exhaust the card and not refill the hand.");
		game._Process(0.5);
		Require(Run.CombatTicks > ticks, "The combat must resume after the cast.");

		game.Restart();
		foreach (var enemy in Run.Foes)
			enemy.Health = 0;
		mana = Run.Mana;
		game.PlayCard(Run.Hand.ToList().FindIndex(card => card.Id == "rune_centelha"));
		Require(!interaction.Aiming && Run.Mana == mana - 1 && Run.ExhaustedCount == 1 &&
			message.Text.Contains("no target", StringComparison.Ordinal),
			"A Rune with no valid target must be spent and lost (decision 076).");

		game.Rules = originalRules;
		game.Restart();
	}

	private async Task CheckPlaytestHandLayout()
	{
		game.Rules = GD.Load<GameRules>("res://balance/GameRules.tres");
		game.Allies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
		game.ExpeditionSeed = 5106936937416782786L;
		game.Restart();
		var counts = hud.GetNode<Label>("TeamComposition/Counts");
		Require(counts.Text.Contains("Hunter   1/1 species\nReady for battle · Hunter shot charges in 2 s"),
			"The synergy panel must display the Hunter shot's configured charge time.");
		game.PlayCard(Run.Hand.ToList().FindIndex(card => card.Id == "tower_recruit"));
		game.StartBattle();
		foreach (var enemy in Run.Foes)
			enemy.Health = 0;
		game._Process(0.05);
		int routeLane = Enumerable.Range(0, RewardMap.LaneCount).First(candidate => Run.CanOpenNode(Run.Floor, candidate));
		game.OpenNode(Run.Floor, routeLane);
		var selectedKind = Run.CurrentNode.Kind;
		if (selectedKind == NodeKind.Merchant) game.LeaveMerchant();
		else if (selectedKind == NodeKind.Chest) game.ClaimReward();
		else game.ClaimReward();
		game.Ascend();
		game._Process(3.0);

		int shield = Run.Hand.ToList().FindIndex(card => card.Id == "rune_egide");
		game.PlayCard(shield);
		game.PickTarget(Army[0]);
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

		Require(Run.Floor == 2 && Run.ExhaustedCount == 1 && Run.Hand.Count == 7 && Run.Hand[6].Id == "fire_mage",
			"The graphical playtest fixture must refill the seventh slot with the Fire Mage in preparation.");
		var controls = hud.GetNode<Control>("Base/Controls");
		var last = game.Hud.CardAt(6);
		Require(last.IsVisibleInTree() && last.GetGlobalRect().End.X <= controls.GetGlobalRect().Position.X,
			"The seventh card must fit before the controls.");
		for (int slot = 0; slot < Run.Hand.Count; slot++)
		{
			var card = game.Hud.CardAt(slot);
			var title = card.GetNode<Label>("Name");
			var trait = card.GetNode<Label>("Trait");
			Require(title.GetVisibleLineCount() == title.GetLineCount() &&
				title.GetRect().End.X < card.Size.X && title.GetRect().End.Y <= trait.Position.Y,
				$"The title on card {slot + 1} must fit before the trait.");
		}
	}

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
