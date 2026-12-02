using System;
using Godot;
using System.Linq;

public partial class PrototypeBaseline : Node
{
	private ExpeditionController game;
	private Control hud;
	private ExpeditionRun Run => game.Run;
	private Godot.Collections.Array<CreatureState> Army => Run.Army;
	private ExpeditionPhase Phase => game.Phase;

	public override async void _Ready()
	{
		try
		{
			GD.Seed(1711);
			game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
			hud = game.GetNode<Control>("Composicao/HUD");
			var header = hud.GetNode<Control>("Cabecalho");
			header.Position += new Vector2(14, 6);
			var editorPosition = header.Position;
			AddChild(game);
			game.SetProcess(false);

			CheckShopAndSynergies();
			CheckFormationAndReroll();
			CheckFloorProgression();
			Require(header.Position.IsEqualApprox(editorPosition), "The HUD moved the authored header.");
			CheckDefeatAndRestart();
			CheckCombatGrid();
			CheckSharedDefinitions();
			await CheckPointerInput();
			GD.Print("PASS: shop, synergies, HUD, floor progression, restart, combat grid, shared definitions and pointer input.");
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
		Require(offers.Count == 3 && Army.Count == 1, "Unexpected opening hand or formation.");
		offers[0] = Run.CreateUnit(0, Vector2.Zero, false, 1);
		game.Refresh();
		var card = hud.GetNode("Base/Mao").GetChild<Control>(0);
		Require(card.GetNode<Control>("Brilho").Visible, "The marked card has no glow.");
		card.GetNode<Button>("Moldura").EmitSignal(BaseButton.SignalName.Pressed);
		Require(hud.GetNode<Control>("Ficha").Visible &&
			hud.GetNode("Ficha/Origem").GetChildCount() == 2, "Missing inspection or badges.");
		hud.GetNode<Button>("Ficha/Fechar").EmitSignal(BaseButton.SignalName.Pressed);
		card.GetNode<Button>("Invocar").EmitSignal(BaseButton.SignalName.Pressed);
		Require(offers[0] == null && Army.Count == 2 &&
			Run.Mana == 0 &&
			hud.GetNode<Label>("Base/Controles/Reserva/Mana").Text == "0", "Purchase failed.");

		var center = Army[0];
		var position = center.Position;
		Army[1].Position = position + Vector2.Right;
		Army.Add(Run.CreateUnit(0, position + Vector2.Left, false));
		game.Refresh();
		var list = hud.GetNode("Sinergias/Lista");
		Require(list.GetChildCount() == 2 && Mathf.IsEqualApprox(
			Run.AttackPower(center), center.Damage * 1.25f),
			"Matching neighbors must grant one attack bonus.");
		var badge = list.GetChild<Control>(0);
		badge.EmitSignal(Control.SignalName.MouseEntered);
		var tooltip = hud.GetNode<Control>("DicaSinergia");
		Require(tooltip.Visible && tooltip.GetNode<Label>("Margem/Texto").Text.Contains("25%") &&
			tooltip.GetGlobalRect().End.X < hud.GetNode<Control>("Sinergias").GlobalPosition.X,
			"Missing or misplaced synergy details.");
		badge.EmitSignal(Control.SignalName.MouseExited);
		Require(!tooltip.Visible, "The synergy details stayed open.");
		game.Restart();
	}

	private void CheckFormationAndReroll()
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
		Require(!Run.IsFrontline(Run.CreateUnit(0, new Vector2(0, 2), false)),
			"An unplaced card received a frontline bonus.");
		game.Restart();
		var reroll = hud.GetNode<Button>("Base/Controles/Renovar");
		var previousCard = Run.Offers[0];
		int openingMana = Run.Mana;
		reroll.EmitSignal(BaseButton.SignalName.Pressed);
		Require(Run.Mana == openingMana - Run.Rules.RerollCost && Run.Offers[0] != previousCard &&
			hud.GetNode<Label>("Base/Controles/Reserva/Mana").Text == Run.Mana.ToString(),
			"Reroll must draw a new hand and charge mana exactly once.");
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
			hud.GetNode<Button>("Base/Controles/Iniciar").EmitSignal(BaseButton.SignalName.Pressed);
			Require(Phase == ExpeditionPhase.Combat && !hud.GetNode<Control>("Base/Mao").Visible, "Combat did not start.");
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
			bool extraMana = floor != 1;
			int mana = Run.Mana;
			var choice = game.Hud.Panel.GetNode<Button>(extraMana ? "Mana" : "Discover");
			Require(choice.IsVisibleInTree(), "The chosen reward button is hidden.");
			choice.EmitSignal(BaseButton.SignalName.Pressed);
			choice.EmitSignal(BaseButton.SignalName.Pressed);
			Require(Phase == ExpeditionPhase.Ascent, "Missing elevator transition.");
			game._Process(3.0);
			Require(Phase == ExpeditionPhase.Preparation && Run.Floor == floor + 1 &&
				game.Board.FloorNumber == floor + 1,
				"The elevator advanced by the wrong number of floors.");
			Require(deck.Count == deckSize + 1 &&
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
		int copies = deck.Count(card => card == 0);
		Army[0].Health = 0;
		game.StartBattle();
		game._Process(0.05);
		Require(Phase == ExpeditionPhase.Defeat && Army.Count == 0 && deck.Count(card => card == 0) == copies - 1,
			"A casualty must remove one copy and end an empty formation's run.");
		var restart = game.Hud.Panel.GetNode<Button>("Restart");
		Require(restart.IsVisibleInTree(), "Missing defeat restart button.");
		restart.EmitSignal(BaseButton.SignalName.Pressed);
		Require(Phase == ExpeditionPhase.Preparation && Army.Count == 1 && Run.Floor == 1,
			"Restart did not restore the first floor.");
	}

	private void CheckCombatGrid()
	{
		var floor = game.GetNode<TileMapLayer>("Composicao/Arena/Piso");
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
		Require(definitions.Count == 10, "Expected one definition per atlas column.");
		for (int index = 0; index < definitions.Count; index++)
		{
			bool hostile = index >= 6;
			var definition = definitions[index];
			for (int mark = 0; mark <= 3; mark++)
			{
				var unit = battle.CreateUnit(index, Vector2.Zero, hostile, mark);
				Require(unit.Definition == definition && unit.MaxHealth == definition.BaseHealth + (mark == 1 ? battle.Rules.VitalHealthBonus : 0) &&
					Mathf.IsEqualApprox(unit.Damage, definition.BaseDamage + (mark == 2 ? battle.Rules.AstralDamageBonus : 0) + (hostile ? battle.Enemies.DamagePerFloor : 0)) &&
					Mathf.IsEqualApprox(unit.AttackInterval, definition.AttackInterval * (mark == 3 ? battle.Rules.SwiftIntervalMultiplier : 1)),
					$"Creature attributes differ for atlas column {index}, mark {mark}.");
			}
		}

		var first = battle.CreateUnit(0, Vector2.Zero, false);
		var second = battle.CreateUnit(0, Vector2.Right, false);
		first.Health -= 1;
		Require(second.Health == second.MaxHealth && first.Definition.BaseHealth == second.MaxHealth,
			"Changing one unit's health modified shared data.");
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
