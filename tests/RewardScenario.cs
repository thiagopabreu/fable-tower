using Godot;

internal static class RewardScenario
{
	private const string Tracker = "tower_tracker";
	private const string Horseshoe = "horseshoe_of_the_watch";
	private const string Bandages = "bandages";
	private const string Elixir = "tower_elixir";

	internal static void Check()
	{
		var rules = GD.Load<GameRules>("res://balance/GameRules.tres");
		var allies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
		var enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
		CheckLiveChest(rules, allies, enemies);
		CheckMerchant(rules, allies, enemies);
		CheckLootAndBonusMana(rules, allies, enemies);
	}

	private static void CheckLiveChest(GameRules rules, CreatureRoster allies, EnemyRoster enemies)
	{
		long seed = Enumerable.Range(0, 200).First(candidate =>
			RewardNode.RollKind(rules, candidate, 1) == NodeKind.Chest &&
			RewardNode.RollKind(rules, candidate, 2) == NodeKind.Chest);
		var run = new ExpeditionRun(rules, allies, enemies, seed);
		var replay = new ExpeditionRun(rules, new CreatureRoster { Species = new(Enumerable.Reverse(allies.Species)) }, enemies, seed);
		var tracker = allies.Species.Single(species => species.SpeciesId == Tracker);
		Require(tracker is { Race: "Elemental", ClassName: "Hunter", BaseHealth: 58, BaseDamage: 6, ManaCost: 2, Ability: null } &&
			tracker.AttackInterval == 1.4 && tracker.AttackRange == 1.5 && tracker.Visuals is { Placeholder: true },
			"The discoverable Tracker must use the playtest stats and its placeholder.");
		CreatureAnimationPlayback.Validate(tracker);
		Require(!run.Rules.StartingDeck.Contains(Tracker) && run.Army.All(unit => unit.Definition.SpeciesId != Tracker),
			"The Tracker must enter the live run through the chest.");
		var recruit = run.Hand.ToList().FindIndex(card => card.ManaCost <= run.Mana && !card.IsRune);
		Require(run.PlayCreature(recruit).Ok, "The chest stream test must change the player's actions.");

		Win(run);
		Win(replay);
		var chest = run.CurrentNode;
		Require(chest is { Kind: NodeKind.Chest, State: NodeState.Closed, ChestSpeciesId: Tracker } &&
			chest.ChestSpeciesId == replay.CurrentNode.ChestSpeciesId && chest.ChestCoins == replay.CurrentNode.ChestCoins &&
			chest.ChestCoins >= rules.ChestMinCoins && chest.ChestCoins <= rules.ChestMaxCoins &&
			run.LootCoins == replay.LootCoins, "The seed must reproduce the live chest and loot independently of summoning.");
		int coins = run.Coins;
		int total = run.DeckSize;
		int discard = run.DiscardPileCount;
		var hand = run.Hand.ToArray();
		Require(!run.ClaimChest().Ok && !run.Advance().Ok && run.Floor == 1,
			"A closed chest may not be claimed or bypassed.");
		Require(run.OpenNode().Ok && !run.OpenNode().Ok && chest.State == NodeState.Open &&
			run.Coins == coins && run.DeckSize == total, "Opening twice may not grant a reward.");
		Require(run.ClaimChest().Ok && !run.ClaimChest().Ok && chest.State == NodeState.Resolved &&
			run.Coins == Math.Min(rules.MaximumCoins, coins + chest.ChestCoins) && run.DeckSize == total + 1 &&
			run.DiscardPileCount == discard + 1 && run.Hand.SequenceEqual(hand),
			"A chest must grant the Tracker once, directly to the discard.");
		run.Settle();
		Require(ReferenceEquals(run.CurrentNode, chest), "Repeated settlement may not reroll the node.");
		var survivor = run.Army[0];
		survivor.HitVersion = 2;
		survivor.AbsorbedVersion = 1;
		survivor.DamageVersion = 1;
		Require(run.Advance().Ok && run.CurrentNode == null, "A claimed chest must allow ascent once.");
		Require(survivor.HitVersion == 0 && survivor.AbsorbedVersion == 0 && survivor.DamageVersion == 0,
			"Hits from the previous floor must not produce feedback after ascent.");
		Win(run);
		Require(run.CurrentNode is { Kind: NodeKind.Chest, ChestSpeciesId: null } &&
			run.CurrentNode.ChestMana == rules.ChestFallbackMana, "A discovered species may not be granted again.");
		int mana = run.Mana;
		Require(run.OpenNode().Ok && run.ClaimChest().Ok && run.DeckSize == total + 1 &&
			run.Mana == Math.Min(rules.MaximumMana, mana + rules.ChestFallbackMana), "An exhausted chest must grant its fallback.");
	}

	private static void CheckMerchant(GameRules live, CreatureRoster allies, EnemyRoster enemies)
	{
		var rules = (GameRules)live.Duplicate();
		rules.ChestWeight = rules.BonusManaWeight = 0;
		rules.MaximumConsumables = 1;
		rules.OpeningOverrideIds = ["tower_recruit", "fire_mage"];
		rules.Synergies = new();
		var run = new ExpeditionRun(rules, allies, enemies, 1711);
		Win(run);
		var visit = run.CurrentNode;
		Require(visit is { Kind: NodeKind.Merchant, State: NodeState.Closed } &&
			visit.Stock.Select(slot => slot.Item.Id).SequenceEqual([Horseshoe, Bandages, Elixir]) &&
			!run.BuyItem(0).Ok && !run.Leave().Ok, "A closed merchant may not process purchases or exits.");
		Require(run.OpenNode().Ok && !run.BuyItem(-1).Ok && !run.BuyItem(3).Ok,
			"The merchant must reject unavailable slots.");
		run.Inventory.AddCoins(rules.MaximumCoins);
		int mana = run.Mana;
		Require(run.BuyItem(0).Ok && run.BuyItem(1).Ok && !run.BuyItem(1).Ok && !run.BuyItem(2).Ok &&
			visit.Stock.Take(2).All(slot => slot.Sold) && !visit.Stock[2].Sold && run.Coins == 2 && run.Mana == mana &&
			run.Inventory.HasArtifact(Horseshoe) && run.Inventory.ConsumableCount(Bandages) == 1 && !run.Advance().Ok,
			"Merchant purchases must use coins, honor stock and wait for an explicit exit.");
		var front = run.Army[0];
		var rear = run.Army[1];
		run.TryPlaceAlly(front, new Vector2(0, run.Layout.FrontRow));
		run.TryPlaceAlly(rear, new Vector2(0, run.Layout.FrontRow + 1));
		Require(!run.UseConsumable(Bandages, front).Ok && !run.UseConsumable(Bandages, run.Foes[0]).Ok &&
			run.Inventory.ConsumableCount(Bandages) == 1, "Healing an invalid or full-health target may not spend the item.");
		front.Health -= 30;
		double wounded = front.Health;
		Require(run.UseConsumable(Bandages, front).Ok && front.Health == wounded + Math.Ceiling(front.Definition.BaseHealth * 0.3) &&
			run.Inventory.ConsumableCount(Bandages) == 0 && !run.UseConsumable(Bandages, front).Ok,
			"Bandages must heal a living survivor once and spend the item.");
		run.Inventory.AddCoins(rules.MaximumCoins);
		Require(run.BuyItem(2).Ok && run.Leave().Ok && run.Advance().Ok, "The merchant must sell the Elixir and allow ascent after leaving.");

		wounded = front.Health;
		front.Position = rear.Home;
		rear.Position = front.Home;
		run.BeginCombat();
		run.BeginCombat();
		Require(front.MaxHealth == front.Definition.BaseHealth + Math.Ceiling(front.Definition.BaseHealth * 0.1) &&
			rear.MaxHealth == rear.Definition.BaseHealth && front.Health == wounded &&
			!run.UseConsumable(Elixir, front).Ok && run.Inventory.ConsumableCount(Elixir) == 1,
			"The Horseshoe must grant temporary max health from Home once, without healing or allowing combat consumables.");
		Win(run);
		Require(front.MaxHealth == front.Definition.BaseHealth && front.Health == wounded,
			"Finishing combat must remove the Horseshoe max health bonus.");
		Require(!ReferenceEquals(run.CurrentNode, visit) && run.CurrentNode.Stock.All(slot => !slot.Sold) &&
			run.OpenNode().Ok, "A new merchant visit must restock.");
		run.Inventory.AddCoins(rules.MaximumCoins);
		Require(!run.BuyItem(0).Ok && !run.BuyItem(1).Ok && run.Coins == rules.MaximumCoins && run.Inventory.TotalConsumables == 1,
			"The once-per-run artifact and consumable capacity must be enforced even with funds.");
		Require(run.UseConsumable(Elixir, front).Ok && front.Health == front.Definition.BaseHealth &&
			run.BuyItem(1).Ok && run.Inventory.ConsumableCount(Bandages) == 1,
			"The Elixir must heal fully and free capacity for another purchase.");
	}

	private static void CheckLootAndBonusMana(GameRules live, CreatureRoster allies, EnemyRoster enemies)
	{
		var rules = (GameRules)live.Duplicate();
		rules.ChestWeight = rules.MerchantWeight = 0;
		rules.BonusMana = 4;
		rules.StartingDeck = ["rune_centelha"];
		rules.StartingMana = rules.MaximumMana;
		rules.LootChance = 1;
		rules.MaximumCoins = 1;
		rules.FinalFloor = 2;
		var run = new ExpeditionRun(rules, allies, enemies, 1711);
		Require(!run.Advance().Ok, "A player may not ascend during preparation.");
		run.Foes[0].Health = 1;
		Require(run.CastRune(0, run.Foes[0]).Ok && !run.Foes[0].IsAlive, "The loot fixture must defeat its foe with a Rune.");
		Win(run);
		Require(run.Coins == 1 && run.LootCoins == 1 && run.CurrentNode is { Kind: NodeKind.BonusMana, State: NodeState.Closed },
			"A Rune defeat must yield the guaranteed loot and a closed bonus mana node.");
		run.Settle();
		Require(run.OpenNode().Ok && !run.ClaimChest().Ok && run.ClaimBonusMana().Ok && !run.ClaimBonusMana().Ok &&
			run.LootCoins == 1 && run.Mana == rules.MaximumMana,
			"Mana rewards must grant once, cap at maximum mana, and preserve the loot settlement.");
		Require(run.Advance().Ok, "The resolved mana node must allow ascent.");
		Win(run);
		Require(run.CurrentNode == null && run.Coins == 1 && run.LootCoins == 0 && !run.Advance().Ok,
			"The last floor must preserve the coin cap and end without a node.");

		var loss = new ExpeditionRun(rules, allies, enemies, 1711);
		loss.Army[0].Health = 0;
		loss.Foes[0].Health = 0;
		Require(loss.AdvanceCombat(ExpeditionRun.CombatStep), "The defeat fixture must settle.");
		loss.Settle();
		Require(loss.CurrentNode == null && loss.Coins == 0 && !loss.Advance().Ok,
			"Defeat must yield neither loot nor an ascent.");
	}

	internal static void ClearAndAdvance(ExpeditionRun run)
	{
		Win(run);
		ResolveAndAdvance(run);
	}

	internal static void ResolveAndAdvance(ExpeditionRun run)
	{
		Require(run.OpenNode().Ok, "The fixture needs to open a reward after winning.");
		var resolved = run.CurrentNode.Kind switch
		{
			NodeKind.Chest => run.ClaimChest(),
			NodeKind.Merchant => run.Leave(),
			_ => run.ClaimBonusMana()
		};
		Require(resolved.Ok && run.Advance().Ok, "Resolving the reward must allow the next floor.");
	}

	private static void Win(ExpeditionRun run)
	{
		foreach (var foe in run.Foes)
			foe.Health = 0;
		Require(run.AdvanceCombat(ExpeditionRun.CombatStep), "The fixture must finish a won combat.");
		run.Settle();
	}

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
