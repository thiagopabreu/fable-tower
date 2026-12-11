using Godot;

/// <summary>
/// Cenário determinístico do deck, da mão de 7 cartas, das Runas, da criatura inicial por seed e do Inventory
/// (decisões 053 a 056, 064 a 066, 068, 069, 071 a 076 e 079 a 081). Os números do deck e das Runas são hipóteses a simular.
/// </summary>
internal static class RunDeckScenario
{
	private const string RecruitId = "tower_recruit";
	private const string ArcherId = "tower_archer";
	private const string MageId = "fire_mage";
	private const string Spark = "rune_centelha";
	private const string Ember = "rune_brasa";
	private const string Aegis = "rune_egide";
	private const string Tide = "rune_mare";
	private const int FixtureSeed = 20261211;
	private const double CombatStep = 1.0 / 60;

	private static GameRules live;
	private static CreatureRoster allies;
	private static EnemyRoster enemies;

	internal static void Check()
	{
		live = GD.Load<GameRules>("res://balance/GameRules.tres");
		allies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
		enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
		Require(live != null && allies != null && enemies != null, "Deck scenario could not load the game Resources.");

		CheckLiveResources();
		CheckOpening();
		CheckHandAndPlay();
		CheckReshuffleOutsideCombat();
		CheckEtherealRunes();
		CheckRuneEffects();
		CheckRuneValidation();
		CheckCatalogValidation();
		CheckInventory();
		CheckDeterminism();
		GD.Print("PASS: Deck scenario, hand of 7, reshuffle, ethereal Runes, Rune effects and validation, opening by seed, inventory, determinism.");
	}

	/// <summary>Valores de teste vigentes (hipóteses das decisões 064, 068 e 069): deck de 15 cartas, 4 tipos de Runa, itens do Mercador.</summary>
	private static void CheckLiveResources()
	{
		var deck = live.StartingDeck;
		Require(deck.Length == 15 && live.HandLimit == 7 && live.MaximumCoins == 10 && live.OpeningOverrideIds.Length == 0 &&
			deck.Count(id => id == Spark) == 2 && deck.Count(id => id == Ember) == 1 && deck.Count(id => id == Aegis) == 2 &&
			deck.Count(id => id == Tide) == 1 && deck.Count(id => id == RecruitId) == 3 && deck.Count(id => id == ArcherId) == 3 &&
			deck.Count(id => id == MageId) == 3, "The starting deck must hold 6 Runas and 3 copies of each of the 3 species.");
		Require(live.OpeningPoolIds.OrderBy(id => id, StringComparer.Ordinal).SequenceEqual([MageId, ArcherId, RecruitId]),
			"The opening pool must be the three current species.");

		RuneDefinition Rune(string id) => live.Runes.Single(rune => rune.Id == id);
		var spark = Rune(Spark);
		var ember = Rune(Ember);
		var aegis = Rune(Aegis);
		var tide = Rune(Tide);
		Require(spark.Effect == RuneEffect.DirectDamage && spark.Target == RuneTarget.Enemy && spark.ManaCost == 1 && spark.Amount == 12 &&
			ember.Effect == RuneEffect.DirectDamage && ember.Target == RuneTarget.Enemy && ember.ManaCost == 2 && ember.Amount == 24 &&
			aegis.Effect == RuneEffect.Shield && aegis.Target == RuneTarget.Ally && aegis.ManaCost == 1 && aegis.Amount == 15 && aegis.Duration == 6 &&
			tide.Effect == RuneEffect.Slow && tide.Target == RuneTarget.Enemy && tide.ManaCost == 2 && tide.Amount == 0.7 && tide.Duration == 4,
			"The Rune values differ from decision 068 (hypotheses).");

		ItemDefinition Item(string id) => live.Items.Single(item => item.Id == id);
		var horseshoe = Item("horseshoe_of_the_watch");
		var bandages = Item("bandages");
		var elixir = Item("tower_elixir");
		Require(horseshoe.Kind == ItemKind.Artifact && horseshoe.Price == 6 && horseshoe.PurchaseLimit == 1 &&
			horseshoe.Effect == ItemEffect.FrontlineMaxHealth && horseshoe.Amount == 0.1 &&
			bandages.Kind == ItemKind.Consumable && bandages.Price == 2 && bandages.Effect == ItemEffect.HealFraction && bandages.Amount == 0.3 &&
			elixir.Kind == ItemKind.Consumable && elixir.Price == 5 && elixir.Effect == ItemEffect.HealFull,
			"The Merchant item values differ from decisions 059, 060 and 069 (hypotheses).");
	}

	/// <summary>A criatura inicial é uma só, sorteada pela seed no stream Opening, fora do deck, e não depende do deck nem da ordem do pool.</summary>
	private static void CheckOpening()
	{
		string[] sorted = [MageId, ArcherId, RecruitId];
		var seen = new HashSet<string>();
		for (int seed = 1; seed <= 60; seed++)
		{
			var run = new ExpeditionRun(live, allies, enemies, seed);
			string expected = sorted[RunRandom.ForStream(seed, RngStream.Opening).NextInt(sorted.Length)];
			Require(run.Army.Count == 1 && run.Army[0].Definition.SpeciesId == expected && run.DeckSize == 15,
				$"Seed {seed} must open with the one creature drawn from the Opening stream, outside the deck.");
			seen.Add(expected);
			Require(run.Army[0].Home == run.Layout.ClampToFormation(new Vector2(1, run.Layout.FrontRow)),
				"The opening creature must keep the default starting cell.");
		}
		Require(seen.Count == 3, "Sixty seeds must reach all three opening species.");

		var reversedPool = (GameRules)live.Duplicate();
		reversedPool.OpeningPoolIds = [.. live.OpeningPoolIds.Reverse()];
		reversedPool.StartingDeck = [.. live.StartingDeck.Reverse()];
		for (int seed = 1; seed <= 20; seed++)
			Require(new ExpeditionRun(reversedPool, allies, enemies, seed).Army[0].Definition.SpeciesId ==
				new ExpeditionRun(live, allies, enemies, seed).Army[0].Definition.SpeciesId,
				"The opening must not depend on the pool order or on the deck.");

		var cell = new ExpeditionRun(live, allies, enemies, 1, new Vector2(0, 3));
		Require(cell.Army[0].Home == new Vector2(0, 3), "The opening creature must follow the configured starting cell.");
	}

	private static GameRules Rules(string[] deck, int mana = 20, params string[] opening)
	{
		var rules = (GameRules)live.Duplicate();
		rules.StartingDeck = deck;
		rules.DiscoverableIds = [];
		rules.StartingMana = mana;
		rules.OpeningOverrideIds = opening.Length == 0 ? [RecruitId] : opening;
		return rules;
	}

	private static ExpeditionRun NewRun(GameRules rules, long seed = FixtureSeed) => new(rules, allies, enemies, seed);

	private static int IndexOf(ExpeditionRun run, string id) => run.Hand.ToList().FindIndex(card => card.Id == id);

	private static int FirstCreature(ExpeditionRun run) => run.Hand.ToList().FindIndex(card => !card.IsRune);

	/// <summary>Estado que uma ação rejeitada não pode alterar: mão, pilhas, mana, formação, vida, escudo e lentidão.</summary>
	private static string Snapshot(ExpeditionRun run) =>
		string.Join(",", run.Hand.Select(card => card.Id)) + $"|{run.DrawPileCount}/{run.DiscardPileCount}/{run.ExhaustedCount}|" +
		$"{run.Mana}|{run.ReshuffleCount}|" + string.Join(";", run.Army.Concat(run.Foes).Select(unit =>
			FormattableString.Invariant($"{unit.Definition.SpeciesId}:{unit.Health:R}:{unit.ShieldAmount:R}:{unit.SlowFactor:R}:{unit.Home}")));

	private static void RequireRejected(ExpeditionRun run, ActionResult result, string description)
	{
		string before = Snapshot(run);
		Require(!result.Ok && !string.IsNullOrEmpty(result.Message), $"{description} must be rejected.");
		Require(before == Snapshot(run), $"{description} changed the state.");
	}

	/// <summary>A mão tem 7 cartas, jogar uma criatura a leva ao descarte e repõe a mão, e entradas inválidas não mudam nada.</summary>
	private static void CheckHandAndPlay()
	{
		var run = NewRun(Rules(live.StartingDeck));
		Require(run.Hand.Count == 7 && run.DrawPileCount == 8 && run.DiscardPileCount == 0 && run.ExhaustedCount == 0 &&
			run.DeckSize == 15 && run.Hand.All(card => card.IsRune ? card.Rune != null && card.Creature == null : card.Creature != null),
			"The opening hand must hold 7 of the 15 cards with the other 8 in the draw pile.");

		int index = FirstCreature(run);
		Require(index >= 0, "The fixture seed must open with a creature in hand.");
		var card = run.Hand[index];
		int mana = run.Mana;
		var played = run.PlayCreature(index);
		Require(played.Ok && played.Message.Contains("joined", StringComparison.Ordinal) && run.Army.Count == 2 &&
			run.Army[^1].Definition.SpeciesId == card.Id && run.Mana == mana - card.ManaCost &&
			run.Hand.Count == 7 && run.DrawPileCount == 7 && run.DiscardPileCount == 1 && run.DeckSize == 15,
			"Playing a creature must put the copy on the board, the card in the discard and refill the hand to 7.");

		int runeIndex = run.Hand.ToList().FindIndex(entry => entry.IsRune);
		if (runeIndex >= 0)
			RequireRejected(run, run.PlayCreature(runeIndex), "Summoning a Rune card");
		RequireRejected(run, run.PlayCreature(-1), "A negative hand index");
		RequireRejected(run, run.PlayCreature(7), "An out-of-range hand index");

		var broke = NewRun(Rules(live.StartingDeck, mana: 0));
		RequireRejected(broke, broke.PlayCreature(FirstCreature(broke)), "A summon without mana");

		var small = Rules(live.StartingDeck);
		small.BoardSize = new Vector2I(2, 2);
		small.AlliedRows = 1;
		small.EnemySpawnCells = [Vector2.Zero];
		var tight = NewRun(small);
		Require(tight.PlayCreature(FirstCreature(tight)).Ok && !tight.HasFormationSpace, "The two-cell formation must fill up.");
		RequireRejected(tight, tight.PlayCreature(FirstCreature(tight)), "A summon into a full formation");

		run.BeginCombat();
		RequireRejected(run, run.PlayCreature(FirstCreature(run)), "A summon during combat");

		// Uma baixa não remove carta do deck (decisão 071).
		var fallen = run.Army[^1];
		fallen.Health = 0;
		foreach (var foe in run.Foes)
			foe.Health = 0;
		Require(run.AdvanceCombat(CombatStep) && run.Settle() == 1 && run.Army.Count == 1 && run.DeckSize == 15 &&
			run.ExhaustedCount == 0 && run.Hand.Count == 7, "A casualty must not touch the deck.");
	}

	/// <summary>O reembaralhamento só ocorre fora do combate: na preparação e no fim do combate, nunca no meio dele.</summary>
	private static void CheckReshuffleOutsideCombat()
	{
		// Preparação: 9 cartas e mão de 7. A terceira jogada esvazia a pilha e reembaralha o descarte.
		var rules = Rules([RecruitId, RecruitId, RecruitId, ArcherId, ArcherId, ArcherId, MageId, MageId, MageId]);
		var run = NewRun(rules);
		var counters = new List<string>();
		for (int play = 1; play <= 3; play++)
		{
			Require(run.PlayCreature(0).Ok && run.Hand.Count == 7 && run.DeckSize == 9, "A play must refill the hand to 7.");
			counters.Add($"{run.ReshuffleCount}/{run.DrawPileCount}/{run.DiscardPileCount}");
		}
		Require(counters.SequenceEqual(["0/1/1", "0/0/2", "1/2/0"]),
			$"The discard must be reshuffled when the draw pile runs out ({string.Join(" ", counters)}).");
		var twin = NewRun(rules);
		for (int play = 1; play <= 3; play++)
			twin.PlayCreature(0);
		Require(string.Join(",", run.Hand.Select(card => card.Id)) == string.Join(",", twin.Hand.Select(card => card.Id)),
			"The same seed and plays must reshuffle identically (the salt is the persisted reshuffle counter).");

		// Combate: a mão encolhe sem reposição e o reembaralhamento só acontece ao fim.
		string[] combatDeck = [Spark, Spark, Spark, RecruitId, RecruitId, RecruitId, ArcherId, ArcherId, MageId, MageId];
		ExpeditionRun fight = null;
		for (int seed = 1; seed <= 400 && fight == null; seed++)
		{
			var candidate = NewRun(Rules(combatDeck), seed);
			int creature = FirstCreature(candidate);
			if (creature >= 0 && candidate.PlayCreature(creature).Ok && candidate.Hand.Count(card => card.IsRune) == 3)
				fight = candidate;
		}
		Require(fight != null, "No seed puts all three Runes in hand after the first play.");
		Require(fight.Hand.Count == 7 && fight.DrawPileCount == 2 && fight.DiscardPileCount == 1 && fight.ReshuffleCount == 0,
			"The combat setup must hold 7 in hand, 2 in the draw pile and 1 in the discard.");
		fight.BeginCombat();
		foreach (var foe in fight.Foes)
		{
			foe.MaxHealth = 1000;
			foe.Health = 1000;
		}
		for (int cast = 0; cast < 3; cast++)
		{
			int rune = fight.Hand.ToList().FindIndex(card => card.IsRune);
			Require(fight.CastRune(rune, fight.Foes[0]).Ok, "A Rune must be castable during combat.");
		}
		Require(fight.Hand.Count == 4 && fight.DrawPileCount == 2 && fight.DiscardPileCount == 1 && fight.ReshuffleCount == 0 &&
			fight.ExhaustedCount == 3, "In combat the hand must shrink with no refill and no reshuffle.");
		RequireRejected(fight, fight.PlayCreature(0), "Summoning in combat");
		foreach (var foe in fight.Foes)
			foe.Health = 0;
		Require(fight.AdvanceCombat(CombatStep) && fight.Hand.Count == 7 && fight.DrawPileCount == 0 &&
			fight.DiscardPileCount == 0 && fight.ReshuffleCount == 1 && fight.DeckSize == 10,
			"At the end of combat the hand must be refilled, reshuffling the discard once.");
	}

	/// <summary>A Runa usada (na preparação ou em combate) sai do deck pelo resto da expedição e nunca volta à mão.</summary>
	private static void CheckEtherealRunes()
	{
		var run = NewRun(Rules([Spark, Spark, Ember, Aegis, Aegis, Tide, RecruitId, RecruitId, ArcherId, MageId]));
		int casts = 0;
		for (int rune; (rune = run.Hand.ToList().FindIndex(card => card.IsRune)) >= 0;)
		{
			var result = run.CastRune(rune, run.ValidTargets(rune).FirstOrDefault());
			Require(result.Ok, $"A Rune must be castable in preparation: {result.Message}");
			casts++;
		}
		Require(casts == 6 && run.ExhaustedCount == 6 && run.DeckSize == 10 && run.Hand.Count == 4 && run.Hand.All(card => !card.IsRune),
			"Every Rune must be consumed once and leave only the 4 creature cards.");
		for (int round = 0; round < 6; round++)
		{
			Require(run.PlayCreature(0).Ok || run.Mana < 2 || !run.HasFormationSpace, "A creature must be summonable.");
			if (round == 3)
				RewardScenario.ClearAndAdvance(run);
			Require(run.Hand.Count == 4 && run.Hand.All(card => !card.IsRune) && run.ExhaustedCount == 6,
				"A used Rune must never return in a reshuffle or on the next floor.");
		}
	}

	private static ExpeditionRun RuneRun(int mana = 20, params string[] extra)
	{
		var run = NewRun(Rules([Spark, Ember, Aegis, Tide, RecruitId, .. extra], mana));
		foreach (var foe in run.Foes)
		{
			foe.MaxHealth = 100;
			foe.Health = 100;
		}
		return run;
	}

	/// <summary>Cada Runa aplica o efeito dos Resources, gasta a mana, exaure a carta, e os efeitos da preparação chegam ao combate.</summary>
	private static void CheckRuneEffects()
	{
		RuneDefinition Rune(string id) => live.Runes.Single(rune => rune.Id == id);
		var run = RuneRun();
		var foe = run.Foes[0];
		var ally = run.Army[0];

		int index = IndexOf(run, Spark);
		Require(run.ValidTargets(index).SequenceEqual([foe]), "A damage Rune must target the living enemies.");
		var result = run.CastRune(index, foe);
		Require(result.Ok && result.Message.Contains("Centelha", StringComparison.Ordinal) && Math.Abs(100 - foe.Health - Rune(Spark).Amount) < 1e-6 &&
			run.Mana == 20 - Rune(Spark).ManaCost && run.ExhaustedCount == 1 && run.Hand.Count == 4 && IndexOf(run, Spark) < 0,
			"Centelha must deal its direct damage, cost its mana and exhaust the card.");

		index = IndexOf(run, Ember);
		int mana = run.Mana;
		double healthBefore = foe.Health;
		Require(run.CastRune(index, foe).Ok && Math.Abs(healthBefore - foe.Health - Rune(Ember).Amount) < 1e-6 &&
			run.Mana == mana - Rune(Ember).ManaCost, "Brasa must deal its larger direct damage.");
		double expectedHealth = healthBefore - Rune(Ember).Amount;

		index = IndexOf(run, Aegis);
		Require(run.ValidTargets(index).SequenceEqual([ally]), "A shield Rune must only target allies.");
		mana = run.Mana;
		Require(run.CastRune(index, ally).Ok && Math.Abs(ally.ShieldAmount - Rune(Aegis).Amount) < 1e-6 && ally.ShieldInstances == 1 &&
			run.Mana == mana - Rune(Aegis).ManaCost, "Égide must shield the chosen ally.");

		index = IndexOf(run, Tide);
		mana = run.Mana;
		Require(run.CastRune(index, foe).Ok && Math.Abs(foe.SlowFactor - Rune(Tide).Amount) < 1e-6 && run.Mana == mana - Rune(Tide).ManaCost,
			"Maré must slow the chosen enemy.");

		// Efeitos da preparação persistem até o combate: o tempo de escudo e lentidão só corre em combate e o dano permanece.
		run.BeginCombat();
		foreach (var unit in run.Army.Concat(run.Foes))
			unit.Cooldown = 1000;
		Require(!run.AdvanceCombat(0.5) && ally.ShieldInstances == 1 && foe.SlowFactor < 1 && Math.Abs(foe.Health - expectedHealth) < 1e-6,
			"Preparation effects must survive into the combat.");
		run.AdvanceCombat(Rune(Aegis).Duration + 0.5);
		Require(ally.ShieldInstances == 0 && Math.Abs(foe.SlowFactor - 1) < 1e-9, "Shield and slow must expire after their duration in combat.");

		// Morte por Runa é uma morte normal: o combate termina e o inimigo sai do jogo no Settle.
		var kill = RuneRun();
		kill.Foes[0].Health = 10;
		Require(kill.CastRune(IndexOf(kill, Ember), kill.Foes[0]).Ok && !kill.Foes[0].IsAlive && kill.ValidTargets(IndexOf(kill, Spark)).Count == 0,
			"A Rune must be able to kill an enemy.");
		Require(kill.AdvanceCombat(CombatStep) && kill.Army.All(unit => unit.IsAlive), "Killing every enemy with a Rune must win the combat.");
	}

	/// <summary>Validação atômica de CastRune: entradas inválidas não mudam o estado; sem alvo válido a conjuração gasta (decisão 076).</summary>
	private static void CheckRuneValidation()
	{
		var broke = RuneRun(mana: 0);
		RequireRejected(broke, broke.CastRune(IndexOf(broke, Spark), broke.Foes[0]), "A cast without mana");
		foreach (var foe in broke.Foes)
			foe.Health = 0;
		RequireRejected(broke, broke.CastRune(IndexOf(broke, Spark), null), "A cast without mana, even with no target");

		// Andar 3 tem dois inimigos: um alvo morto convive com um alvo válido.
		var run = RuneRun();
		RewardScenario.ClearAndAdvance(run);
		RewardScenario.ClearAndAdvance(run);
		Require(run.Foes.Count == 2, "Floor 3 must have two enemies.");
		var living = run.Foes[1];
		var dead = run.Foes[0];
		dead.Health = 0;
		int spark = IndexOf(run, Spark);
		int aegis = IndexOf(run, Aegis);
		int creature = FirstCreature(run);
		RequireRejected(run, run.CastRune(-1, living), "A negative hand index");
		RequireRejected(run, run.CastRune(run.Hand.Count, living), "An out-of-range hand index");
		RequireRejected(run, run.CastRune(creature, living), "Casting a creature card");
		RequireRejected(run, run.CastRune(spark, null), "A null target while valid targets exist");
		RequireRejected(run, run.CastRune(spark, dead), "A dead target");
		RequireRejected(run, run.CastRune(spark, run.Army[0]), "A damage Rune on an ally");
		RequireRejected(run, run.CastRune(aegis, living), "A shield Rune on an enemy");
		RequireRejected(run, run.CastRune(aegis, NewRun(Rules([RecruitId])).Army[0]), "A target from another run");
		Require(run.CastRune(spark, living).Ok, "The valid target must still be accepted after the rejections.");

		// Teto de escudo (decisão 086): bloqueia sem custo; o teto é por alvo.
		var cap = RuneRun(20, Aegis, Aegis);
		var first = cap.Army[0];
		Require(cap.CastRune(IndexOf(cap, Aegis), first).Ok && cap.CastRune(IndexOf(cap, Aegis), first).Ok && first.ShieldInstances == 2,
			"Two shields must be allowed on one ally.");
		RequireRejected(cap, cap.CastRune(IndexOf(cap, Aegis), first), "A third shield on the same ally");
		Require(cap.PlayCreature(FirstCreature(cap)).Ok, "A second ally must be summonable.");
		Require(cap.CastRune(IndexOf(cap, Aegis), cap.Army[1]).Ok && cap.Army[1].ShieldInstances == 1,
			"The shield cap must apply per target.");

		// Sem nenhum alvo válido: gasta a mana e a carta etérea, sem alterar mais nada.
		var empty = RuneRun();
		foreach (var foe in empty.Foes)
			foe.Health = 0;
		int mana = empty.Mana;
		var fizzle = empty.CastRune(IndexOf(empty, Spark), null);
		Require(fizzle.Ok && fizzle.Message.Contains("no target", StringComparison.Ordinal) && empty.Mana == mana - 1 &&
			empty.ExhaustedCount == 1 && IndexOf(empty, Spark) < 0 && empty.Foes.All(foe => foe.Health == 0),
			"A Rune with no valid target must spend the mana and the card.");
		var alone = RuneRun();
		alone.Army[0].Health = 0;
		mana = alone.Mana;
		Require(alone.CastRune(IndexOf(alone, Aegis), null).Ok && alone.Mana == mana - 1 && alone.ExhaustedCount == 1,
			"A shield Rune with no living ally must also be spent.");

		// Depois do combate, e antes da próxima preparação, nada pode ser conjurado.
		var over = RuneRun();
		over.BeginCombat();
		foreach (var foe in over.Foes)
			foe.Health = 0;
		Require(over.AdvanceCombat(CombatStep), "The combat must end.");
		Require(over.ValidTargets(IndexOf(over, Spark)).Count == 0, "A finished combat offers no targets.");
		RequireRejected(over, over.CastRune(IndexOf(over, Spark), over.Army[0]), "A cast after the combat ended");
	}

	/// <summary>Catálogos e deck inválidos são recusados pela criação da run.</summary>
	private static void CheckCatalogValidation()
	{
		void RequireRejectedRules(Action<GameRules> change, string description)
		{
			var rules = (GameRules)live.Duplicate();
			rules.Runes = new(live.Runes.Select(rune => (RuneDefinition)rune.Duplicate()));
			rules.Items = new(live.Items.Select(item => (ItemDefinition)item.Duplicate()));
			change(rules);
			try
			{
				_ = NewRun(rules);
			}
			catch (ArgumentException)
			{
				return;
			}
			throw new InvalidOperationException($"The run accepted {description}.");
		}

		RequireRejectedRules(r => r.Runes[1].Id = r.Runes[0].Id, "a duplicate Rune id");
		RequireRejectedRules(r => r.Runes[0].Id = RecruitId, "a Rune id that matches a species");
		RequireRejectedRules(r => r.Runes[0].Id = "", "an empty Rune id");
		RequireRejectedRules(r => r.Runes[0].ManaCost = -1, "a negative Rune cost");
		RequireRejectedRules(r => r.Runes[0].Amount = 0, "a Rune without effect amount");
		RequireRejectedRules(r => r.Runes[0].Amount = double.NaN, "a non-finite Rune amount");
		RequireRejectedRules(r => r.Runes[3].Amount = 1.5, "a slow factor above 1");
		RequireRejectedRules(r => r.Runes[2].Duration = 0, "a shield without duration");
		RequireRejectedRules(r => r.Runes[2].Target = RuneTarget.Enemy, "a shield aimed at enemies");
		RequireRejectedRules(r => r.Runes[0].Target = RuneTarget.Ally, "a damage Rune aimed at allies");
		RequireRejectedRules(r => r.Runes[0].Effect = (RuneEffect)9, "an unknown Rune effect");
		RequireRejectedRules(r => r.Items[1].Id = r.Items[0].Id, "a duplicate item id");
		RequireRejectedRules(r => r.Items[0].Price = -1, "a negative item price");
		RequireRejectedRules(r => r.Items[0].PurchaseLimit = -1, "a negative purchase limit");
		RequireRejectedRules(r => r.Items[0].Kind = ItemKind.Consumable, "an artifact effect on a consumable");
		RequireRejectedRules(r => r.Items[1].Kind = ItemKind.Artifact, "a heal effect on an artifact");
		RequireRejectedRules(r => r.Items[1].Amount = 1.5, "a heal fraction above 1");
		RequireRejectedRules(r => r.Items[0].Amount = 0, "an artifact without bonus");
		RequireRejectedRules(r => r.StartingDeck = [.. r.StartingDeck, "removed_card"], "an unknown deck card");
		RequireRejectedRules(r => r.HandLimit = 0, "a hand limit of zero");
		RequireRejectedRules(r => r.MaximumCoins = -1, "a negative coin cap");
	}

	private static void CheckInventory()
	{
		var horseshoe = live.Items.Single(item => item.Id == "horseshoe_of_the_watch");
		var bandages = live.Items.Single(item => item.Id == "bandages");
		var elixir = live.Items.Single(item => item.Id == "tower_elixir");
		var run = NewRun(Rules(live.StartingDeck));
		Require(run.Inventory.Coins == 0 && run.Inventory.MaximumCoins == 10, "The run must start with no coins and the configured cap.");

		var inventory = new Inventory(10);
		Require(inventory.AddCoins(8) == 8 && inventory.AddCoins(5) == 2 && inventory.Coins == 10 && inventory.AddCoins(1) == 0 &&
			inventory.AddCoins(-3) == 0 && inventory.Coins == 10, "Coins must stop at the cap and ignore negative amounts.");
		Require(!inventory.TrySpend(11) && !inventory.TrySpend(-1) && inventory.Coins == 10, "An unaffordable or negative spend must change nothing.");
		Require(inventory.TrySpend(0) && inventory.TrySpend(4) && inventory.Coins == 6, "A valid spend must take exactly the amount.");

		var broke = new Inventory(10);
		broke.AddCoins(5);
		var refused = broke.TryPurchase(horseshoe);
		Require(!refused.Ok && broke.Coins == 5 && !broke.HasArtifact(horseshoe.Id) && broke.PurchaseCount(horseshoe.Id) == 0,
			"A purchase without enough coins must change nothing.");
		broke.AddCoins(5);
		Require(broke.TryPurchase(horseshoe).Ok && broke.Coins == 4 && broke.HasArtifact(horseshoe.Id) && broke.PurchaseCount(horseshoe.Id) == 1,
			"Buying the Ferradura must spend 6 coins and record the artifact.");
		broke.AddCoins(10);
		var limited = broke.TryPurchase(horseshoe);
		Require(!limited.Ok && broke.Coins == 10 && broke.PurchaseCount(horseshoe.Id) == 1 && broke.Artifacts.Count == 1,
			"The Ferradura is limited to one purchase per run, with no charge for the refused one.");
		Require(broke.TryPurchase(bandages).Ok && broke.TryPurchase(bandages).Ok && broke.ConsumableCount(bandages.Id) == 2 && broke.Coins == 6 &&
			broke.TryPurchase(elixir).Ok && broke.Coins == 1, "Consumables must stack and spend their price.");
		Require(broke.TryConsume(bandages.Id) && broke.ConsumableCount(bandages.Id) == 1 && broke.TryConsume(bandages.Id) &&
			!broke.TryConsume(bandages.Id) && broke.ConsumableCount(bandages.Id) == 0, "A consumable can only be used while it is in stock.");
		Require(!broke.TryPurchase(null).Ok, "A null item must be refused.");

		// Validações de cura (decisões 060, 061 e 080): só fora de combate, só em sobrevivente vivo com vida abaixo da base.
		var unit = run.Army[0];
		int baseHealth = unit.Definition.BaseHealth;
		Require(bandages.HealBlocker(unit, inCombat: false) != null && bandages.HealAmount(unit) == 0, "A full-health target cannot be healed.");
		unit.Health = baseHealth - 40;
		Require(bandages.HealBlocker(unit, inCombat: false) == null && bandages.HealBlocker(unit, inCombat: true) != null,
			"Healing must be blocked during combat.");
		Require(bandages.HealAmount(unit) == Math.Ceiling(baseHealth * 0.3) && elixir.HealAmount(unit) == 40,
			"Ataduras heal 30% of the base maximum health and the Elixir heals fully.");
		unit.Health = baseHealth - 5;
		Require(bandages.HealAmount(unit) == 5 && elixir.HealAmount(unit) == 5, "Healing must never exceed the base maximum health.");
		unit.Health = 0;
		Require(elixir.HealBlocker(unit, inCombat: false) != null && elixir.HealAmount(unit) == 0, "A dead creature cannot be healed.");
		unit.Health = baseHealth - 5;
		Require(horseshoe.HealBlocker(unit, inCombat: false) != null, "An artifact is not a healing item.");
		Require(elixir.HealBlocker(NewRun(Rules(live.StartingDeck)).Foes[0], inCombat: false) != null, "Enemies cannot be healed.");
	}

	/// <summary>Mesma seed e mesmas ações dão os mesmos resultados; seeds ou decks diferentes não deslocam os inimigos.</summary>
	private static void CheckDeterminism()
	{
		string Foes(ExpeditionRun run) => string.Join(";", run.Foes.Select(unit => $"{unit.Definition.SpeciesId}@{unit.Home}/{unit.Cooldown:R}"));

		List<string> Play(ExpeditionRun run)
		{
			var log = new List<string> { Snapshot(run) };
			for (int floor = 0; floor < 5; floor++)
			{
				int creature = FirstCreature(run);
				if (creature >= 0)
					run.PlayCreature(creature);
				int rune = run.Hand.ToList().FindIndex(card => card.IsRune);
				if (rune >= 0)
					run.CastRune(rune, run.ValidTargets(rune).FirstOrDefault());
				log.Add(Snapshot(run));
				RewardScenario.ClearAndAdvance(run);
			}
			return log;
		}

		var a = Play(NewRun(live, 777));
		Require(a.SequenceEqual(Play(NewRun(live, 777))), "The same seed and actions must produce the same hand, piles, mana and board.");
		Require(!a.SequenceEqual(Play(NewRun(live, 778))), "Different seeds must not produce the same run.");

		var reversed = (GameRules)live.Duplicate();
		reversed.StartingDeck = [.. live.StartingDeck.Reverse()];
		var original = NewRun(live, 777);
		var other = NewRun(reversed, 777);
		for (int floor = 0; floor < 5; floor++)
		{
			Require(Foes(original) == Foes(other), "The deck contents must not change the enemies of a floor.");
			RewardScenario.ClearAndAdvance(original);
			RewardScenario.ClearAndAdvance(other);
		}
	}

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
