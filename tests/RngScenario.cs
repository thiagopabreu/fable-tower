using Godot;

/// <summary>Cenário determinístico do RNG da expedição: valores de referência, independência entre streams e distribuição.</summary>
internal static class RngScenario
{
	internal static void Check()
	{
		CheckReferenceValues();
		CheckStreamsAndSalts();
		CheckReproducibility();
		CheckRejection();
		CheckDistribution();
		CheckNoPlatformHashing();
		GD.Print("PASS: RNG scenario, SplitMix64 reference values, derived streams, reproducibility, NextInt distribution and hash-free sources.");
	}

	/// <summary>Literais calculados fora do jogo: qualquer deriva na derivação ou no gerador quebra a reprodução das seeds.</summary>
	private static void CheckReferenceValues()
	{
		var raw = new RunRandom(0);
		Require(raw.NextUInt64() == 0xE220A8397B1DCDAFUL && raw.NextUInt64() == 0x6E789E6AA1B965F4UL &&
			raw.NextUInt64() == 0x06C45D188009454FUL, "SplitMix64 no longer matches the published reference sequence.");

		Require(RunSeed.Derive(0, RngStream.Opening, 0) == 0x2D3C4559EEF15B4BUL &&
			RunSeed.Derive(0, RngStream.Encounter, 0) == 0x1A70AB171DB2BD52UL &&
			RunSeed.Derive(1711, RngStream.Opening, 0) == 0x60790B4F90C9B3ECUL &&
			RunSeed.Derive(1711, RngStream.Encounter, 0) == 0xD54BFB0A50164637UL &&
			RunSeed.Derive(1711, RngStream.Deck, 0) == 0x61D400FC93720A76UL &&
			RunSeed.Derive(1711, RngStream.Cooldown, 0) == 0x8BBD8B83E77C5D82UL &&
			RunSeed.Derive(1711, RngStream.Encounter, 5) == 0xC61F0C7A7B2D9CD9UL &&
			RunSeed.Derive(20261211, RngStream.Opening, 0) == 0xD69A62800A3C01E7UL &&
			RunSeed.Derive(-1, RngStream.Deck, 0) == 0x57937041B559F77CUL,
			"A derived stream seed changed.");

		var deck = RunRandom.ForStream(1711, RngStream.Deck);
		int[] ints = [deck.NextInt(10), deck.NextInt(10), deck.NextInt(10), deck.NextInt(10), deck.NextInt(10)];
		Require(ints.SequenceEqual([0, 9, 8, 4, 2]), "NextInt reference sequence changed.");
		Require(RunRandom.ForStream(1711, RngStream.Deck).NextDouble() == 0.2936616942443371,
			"NextDouble reference value changed.");
		var items = Enumerable.Range(0, 8).ToList();
		RunRandom.ForStream(1711, RngStream.Opening).Shuffle(items);
		Require(items.SequenceEqual([7, 6, 1, 5, 3, 2, 0, 4]), "Shuffle reference permutation changed.");

		Require((int)RngStream.Opening == 1 && (int)RngStream.Encounter == 2 && (int)RngStream.Deck == 3 &&
			(int)RngStream.Node == 4 && (int)RngStream.Chest == 5 && (int)RngStream.Loot == 6 &&
			(int)RngStream.Merchant == 7 && (int)RngStream.Cooldown == 8, "An RngStream value was renumbered.");
	}

	private static void CheckStreamsAndSalts()
	{
		var seeds = new HashSet<ulong>();
		foreach (var stream in Enum.GetValues<RngStream>())
			foreach (int salt in new[] { 0, 1, 2, 3 })
				Require(seeds.Add(RunSeed.Derive(1711, stream, salt)), $"Stream {stream} salt {salt} collided with another seed.");
		Require(RunSeed.Derive(1711, RngStream.Deck) != RunSeed.Derive(1712, RngStream.Deck),
			"Different run seeds derived the same stream seed.");

		// Consumir um stream não desloca os demais.
		var untouched = RunRandom.ForStream(1711, RngStream.Encounter).NextUInt64();
		var deck = RunRandom.ForStream(1711, RngStream.Deck);
		for (int i = 0; i < 1000; i++)
			deck.NextUInt64();
		var encounter = RunRandom.ForStream(1711, RngStream.Encounter);
		Require(encounter.NextUInt64() == untouched, "Consuming one stream changed another.");
	}

	private static void CheckReproducibility()
	{
		var first = RunRandom.ForStream(20261211, RngStream.Loot, 3);
		var second = RunRandom.ForStream(20261211, RngStream.Loot, 3);
		for (int i = 0; i < 200; i++)
			Require(first.NextInt(1 + i % 17) == second.NextInt(1 + i % 17) && first.NextDouble() == second.NextDouble(),
				"The same stream and seed produced different sequences.");
		Require(RunSeed.Derive(1711, RngStream.Node, 2) == RunSeed.Derive(1711, RngStream.Node, 2),
			"Derive is not deterministic.");
		for (int i = 0; i < 100; i++)
			Require(RunSeed.NewRandom() >= 0, "A random run seed was negative.");

		var random = new RunRandom(7);
		Require(random.NextInt(1) == 0, "NextInt(1) must always be zero.");
		foreach (int invalid in new[] { 0, -3 })
		{
			try
			{
				random.NextInt(invalid);
				throw new InvalidOperationException($"NextInt accepted {invalid}.");
			}
			catch (ArgumentOutOfRangeException)
			{
			}
		}
		var sorted = Enumerable.Range(0, 20).ToList();
		new RunRandom(99).Shuffle(sorted);
		Require(sorted.Order().SequenceEqual(Enumerable.Range(0, 20)), "Shuffle lost or duplicated items.");
		new RunRandom(1).Shuffle(new List<int>());
	}

	/// <summary>
	/// Para max 1.000.000.007 o limiar de rejeição é 2^64 mod max = 582.344.008. A seed abaixo, obtida invertendo o SplitMix64,
	/// produz primeiro 582.344.007 (rejeitado, por ficar abaixo do limiar) e depois 0x76FCBC42A9707D26 (aceito).
	/// </summary>
	private static void CheckRejection()
	{
		const ulong seed = 0x271C25FE4E4D7276UL;
		const int max = 1_000_000_007;
		Require(new RunRandom(seed).NextUInt64() == 582344007UL, "The rejection fixture seed no longer yields the low first output.");
		var random = new RunRandom(seed);
		Require(random.NextInt(max) == 85623683, "NextInt did not discard the output below the rejection threshold.");
		Require(random.NextUInt64() == 0xE7F1510D05069AC0UL, "NextInt consumed a number of outputs other than two.");
	}

	private static void CheckDistribution()
	{
		const int draws = 60000;
		var random = RunRandom.ForStream(1711, RngStream.Chest);
		foreach (int max in new[] { 3, 7, 10 })
		{
			var counts = new int[max];
			for (int i = 0; i < draws; i++)
			{
				int value = random.NextInt(max);
				Require(value >= 0 && value < max, "NextInt left its range.");
				counts[value]++;
			}
			double expected = (double)draws / max;
			Require(counts.All(count => Math.Abs(count - expected) < expected * 0.05),
				$"NextInt({max}) shows gross bias: {string.Join(",", counts)}.");
		}

		double sum = 0;
		for (int i = 0; i < draws; i++)
		{
			double value = random.NextDouble();
			Require(value >= 0 && value < 1, "NextDouble left [0, 1).");
			sum += value;
		}
		Require(Math.Abs(sum / draws - 0.5) < 0.01, "NextDouble mean is off.");

		var first = new int[4];
		for (int i = 0; i < draws; i++)
		{
			var items = new List<int> { 0, 1, 2, 3 };
			random.Shuffle(items);
			first[items[0]]++;
		}
		Require(first.All(count => Math.Abs(count - draws / 4.0) < draws / 4.0 * 0.05),
			$"Shuffle favours a position: {string.Join(",", first)}.");
		Require(random.NextInt(int.MaxValue) >= 0, "NextInt failed for a very large range.");
	}

	/// <summary>Os códigos de hash do .NET variam com a plataforma e a versão: nenhum arquivo do RNG pode usá-los.</summary>
	private static void CheckNoPlatformHashing()
	{
		string[] forbidden = ["Get" + "HashCode", "Hash" + "Code"];
		foreach (string file in new[] { "RngStream", "RunSeed", "RunRandom" })
		{
			string path = ProjectSettings.GlobalizePath($"res://expedition/{file}.cs");
			Require(File.Exists(path), $"Cannot read {file}.cs to check for platform hashing.");
			string text = File.ReadAllText(path);
			Require(!forbidden.Any(text.Contains), $"{file}.cs uses a platform-dependent hash code.");
		}
	}

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
