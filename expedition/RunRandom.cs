/// <summary>Gerador determinístico da expedição (SplitMix64), independente do gerador da Godot e do .NET.</summary>
public sealed class RunRandom
{
	private ulong state;

	public RunRandom(ulong seed) => state = seed;

	/// <summary>Gerador do stream indicado, derivado da seed da run.</summary>
	public static RunRandom ForStream(long runSeed, RngStream stream, int salt = 0) =>
		new(RunSeed.Derive(runSeed, stream, salt));

	public ulong NextUInt64() => RunSeed.Next(ref state);

	/// <summary>Inteiro uniforme em [0, max), por rejeição para evitar o viés do módulo.</summary>
	public int NextInt(int max)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(max);
		ulong range = (ulong)max;
		ulong threshold = unchecked(0UL - range) % range;
		ulong value;
		do
			value = NextUInt64();
		while (value < threshold);
		return (int)(value % range);
	}

	/// <summary>Real uniforme em [0, 1) com 53 bits de precisão.</summary>
	public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

	/// <summary>Fisher-Yates: do fim para o início, trocando cada posição com uma anterior ou ela mesma.</summary>
	public void Shuffle<T>(IList<T> items)
	{
		for (int i = items.Count - 1; i > 0; i--)
		{
			int j = NextInt(i + 1);
			(items[i], items[j]) = (items[j], items[i]);
		}
	}
}
