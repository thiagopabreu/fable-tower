/// <summary>Seed numérica da expedição e derivação das seeds de cada <see cref="RngStream"/>.</summary>
public static class RunSeed
{
	private const ulong Gamma = 0x9E3779B97F4A7C15UL;
	private const ulong MixA = 0xBF58476D1CE4E5B9UL;
	private const ulong MixB = 0x94D049BB133111EBUL;

	/// <summary>Seed aleatória não negativa; -1 fica reservado como sentinela de "sem seed" no Export.</summary>
	public static long NewRandom() => Random.Shared.NextInt64();

	/// <summary>
	/// Deriva a seed de um stream a partir da seed da run e de um sal opcional (por exemplo, o índice do andar),
	/// com SplitMix64 e constantes explícitas. O resultado não depende de plataforma, versão da Godot ou do runtime.
	/// </summary>
	public static ulong Derive(long runSeed, RngStream stream, int salt = 0)
	{
		ulong state = unchecked((ulong)runSeed);
		ulong mixed = Next(ref state);
		state = mixed ^ ((ulong)(uint)(int)stream << 32 | (uint)salt);
		return Next(ref state);
	}

	/// <summary>Um passo do SplitMix64: avança o estado e devolve a saída misturada.</summary>
	internal static ulong Next(ref ulong state)
	{
		unchecked
		{
			state += Gamma;
			ulong z = state;
			z = (z ^ z >> 30) * MixA;
			z = (z ^ z >> 27) * MixB;
			return z ^ z >> 31;
		}
	}
}
