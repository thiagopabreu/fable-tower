using Godot;

/// <summary>Cenário determinístico do DeckState: mão, reposição, reembaralhamento, exaustão, conservação e determinismo.</summary>
internal static class DeckScenario
{
	internal static void Check()
	{
		CheckOpeningHand();
		CheckRefillAfterPlay();
		CheckReshuffle();
		CheckExhaustedNeverReturn();
		CheckAddToDiscard();
		CheckInvalidActions();
		CheckSmallAndEmptyDecks();
		CheckConservationFuzz();
		CheckDeterminism();
		GD.Print("PASS: Deck scenario, hand of 7, refill, reshuffle only when allowed, ethereal exhaustion, conservation, invalid actions and seed determinism.");
	}

	private static List<string> Cards(int count, string prefix = "c") =>
		Enumerable.Range(0, count).Select(i => $"{prefix}{i}").ToList();

	private static DeckState NewDeck(int count, long seed, out RunRandom random)
	{
		random = RunRandom.ForStream(seed, RngStream.Deck);
		return new DeckState(Cards(count), random);
	}

	private static string Snapshot(DeckState deck) =>
		$"{string.Join(",", deck.Hand)}|{deck.DrawCount}|{deck.DiscardCount}|{deck.ExhaustedCount}|{deck.TotalCount}";

	private static void CheckOpeningHand()
	{
		var deck = NewDeck(15, 1711, out var random);
		Require(deck.Hand.Count == 0 && deck.DrawCount == 15 && deck.TotalCount == 15, "A new deck must start with everything in the draw pile.");
		Require(deck.Refill(7, true, random) == 7, "The opening refill must draw 7 cards.");
		Require(deck.Hand.Count == 7 && deck.DrawCount == 8 && deck.DiscardCount == 0 && deck.TotalCount == 15,
			"The opening hand must have 7 cards.");
		Require(deck.Hand.Distinct().Count() == 7, "The hand holds duplicate cards from a duplicate-free deck.");
		Require(deck.Refill(7, true, random) == 0 && deck.Hand.Count == 7, "Refilling a full hand must not draw.");
	}

	private static void CheckRefillAfterPlay()
	{
		var deck = NewDeck(15, 1711, out var random);
		deck.Refill(7, true, random);
		string played = deck.Hand[2];
		Require(deck.PlayToDiscard(2) && deck.Hand.Count == 6 && deck.DiscardCount == 1 && !deck.Hand.Contains(played),
			"Playing a card must move it from the hand to the discard.");
		Require(deck.Refill(7, true, random) == 1 && deck.Hand.Count == 7 && deck.DrawCount == 7 && deck.DiscardCount == 1,
			"The hand was not refilled from the draw pile after playing.");
	}

	private static void CheckReshuffle()
	{
		var deck = NewDeck(9, 1711, out var random);
		deck.Refill(7, true, random);
		for (int i = 0; i < 5; i++)
			deck.PlayToDiscard(0);
		// Pilha: 2, mão: 2, descarte: 5.
		Require(deck.Refill(7, false, random) == 2 && deck.Hand.Count == 4 && deck.DrawCount == 0 && deck.DiscardCount == 5,
			"Without reshuffle the hand must stay short and the discard untouched.");
		Require(deck.Refill(7, false, random) == 0 && deck.DiscardCount == 5, "A second refill without reshuffle changed the state.");
		Require(deck.Refill(7, true, random) == 3 && deck.Hand.Count == 7 && deck.DrawCount == 2 && deck.DiscardCount == 0,
			"The discard must be reshuffled into the draw pile when allowed.");
		Require(deck.TotalCount == 9, "A reshuffle changed the card total.");
	}

	private static void CheckExhaustedNeverReturn()
	{
		var deck = new DeckState(["rune", "a", "b", "c", "d", "e", "f", "g"], new RunRandom(5));
		var random = new RunRandom(6);
		bool exhaustedRune = false;
		for (int round = 0; round < 12; round++)
		{
			deck.Refill(4, true, random);
			if (!exhaustedRune)
			{
				int index = deck.Hand.ToList().IndexOf("rune");
				if (index >= 0)
				{
					Require(deck.Exhaust(index), "Exhaust rejected a valid index.");
					exhaustedRune = true;
				}
			}
			Require(!exhaustedRune || !deck.Hand.Contains("rune"), "An exhausted card came back to the hand.");
			while (deck.Hand.Count > 0)
				deck.PlayToDiscard(0);
		}
		Require(exhaustedRune && deck.ExhaustedCount == 1, "The rune never reached the hand during the exhaustion test.");
		Require(deck.TotalCount == 8 && deck.DrawCount + deck.DiscardCount == 7, "Exhausting a card changed the totals incorrectly.");
	}

	private static void CheckAddToDiscard()
	{
		var deck = NewDeck(3, 11, out var random);
		deck.Refill(7, true, random);
		for (int i = 0; i < 3; i++)
			deck.PlayToDiscard(0);
		Require(deck.AddToDiscard("chest") && deck.DiscardCount == 4 && deck.TotalCount == 4, "AddToDiscard must grow the discard and total.");
		deck.Refill(7, true, random);
		Require(deck.Hand.Contains("chest") && deck.Hand.Count == 4, "A card added to the discard must join the next reshuffle.");
		Require(!deck.AddToDiscard("") && !deck.AddToDiscard(null!) && deck.TotalCount == 4, "AddToDiscard accepted an empty id.");
	}

	private static void CheckInvalidActions()
	{
		var deck = NewDeck(10, 3, out var random);
		deck.Refill(7, true, random);
		string before = Snapshot(deck);
		foreach (int index in new[] { -1, 7, 8, int.MaxValue, int.MinValue })
			Require(!deck.PlayToDiscard(index) && !deck.Exhaust(index), $"Index {index} was accepted.");
		Require(Snapshot(deck) == before, "Invalid actions changed the state.");

		var empty = new DeckState([], random);
		Require(!empty.PlayToDiscard(0) && !empty.Exhaust(0) && empty.TotalCount == 0, "An empty deck accepted a play.");
	}

	private static void CheckSmallAndEmptyDecks()
	{
		var random = new RunRandom(1);
		var empty = new DeckState([], random);
		Require(empty.Refill(7, true, random) == 0 && empty.Hand.Count == 0, "An empty deck must refill nothing.");
		Require(empty.Refill(7, false, random) == 0, "An empty deck must refill nothing without reshuffle.");

		var small = new DeckState(Cards(4), random);
		Require(small.Refill(7, true, random) == 4 && small.Hand.Count == 4 && small.DrawCount == 0, "A deck below 7 must give a smaller hand.");
		small.PlayToDiscard(0);
		Require(small.Refill(7, true, random) == 1 && small.Hand.Count == 4, "A small deck must reshuffle only the cards that exist.");
		Require(small.Refill(0, true, random) == 0 && small.Refill(-2, true, random) == 0, "A non-positive hand size must draw nothing.");
	}

	private static void CheckConservationFuzz()
	{
		var deck = NewDeck(12, 20261211, out var random);
		var actions = RunRandom.ForStream(20261211, RngStream.Deck, 1);
		int expected = 12;
		for (int i = 0; i < 200; i++)
		{
			switch (actions.NextInt(5))
			{
				case 0: deck.Refill(7, actions.NextInt(2) == 0, random); break;
				case 1: deck.PlayToDiscard(actions.NextInt(9) - 1); break;
				case 2: deck.Exhaust(actions.NextInt(9) - 1); break;
				case 3:
					if (deck.AddToDiscard($"new{i}"))
						expected++;
					break;
				default: deck.Refill(7, true, random); break;
			}
			Require(deck.TotalCount == expected && deck.DrawCount + deck.Hand.Count + deck.DiscardCount + deck.ExhaustedCount == expected,
				$"Card conservation broke at action {i}.");
			Require(deck.Hand.Count <= 7, "The hand exceeded 7 cards.");
		}
	}

	private static string RunSequence(long seed)
	{
		var random = RunRandom.ForStream(seed, RngStream.Deck);
		var deck = new DeckState(Cards(15), random);
		var log = new List<string>();
		for (int i = 0; i < 60; i++)
		{
			deck.Refill(7, i % 4 != 3, random);
			if (i % 5 == 0)
				deck.Exhaust(0);
			else
				deck.PlayToDiscard(i % 3);
			if (i % 11 == 0)
				deck.AddToDiscard($"chest{i}");
			log.Add(Snapshot(deck));
		}
		return string.Join(";", log);
	}

	private static void CheckDeterminism()
	{
		Require(RunSequence(1711) == RunSequence(1711), "The same seed and actions produced different decks.");
		Require(RunSequence(1711) != RunSequence(1712), "Different seeds produced the same deck evolution.");
	}

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
