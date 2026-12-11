/// <summary>
/// Deck da preparação: pilha de compra, mão, descarte e cartas exauridas. Só conhece ids (criaturas e Runas convivem)
/// e não depende de Nodes. Toda aleatoriedade vem do <see cref="RunRandom"/> recebido, para reproduzir a run pela seed.
/// </summary>
public sealed class DeckState
{
	private readonly List<string> draw;
	private readonly List<string> hand = [];
	private readonly List<string> discard = [];
	private readonly List<string> exhausted = [];

	/// <summary>Embaralha <paramref name="initialCards"/> com <paramref name="shuffle"/>; o fim da lista é o topo da pilha.</summary>
	public DeckState(IEnumerable<string> initialCards, RunRandom shuffle)
	{
		ArgumentNullException.ThrowIfNull(initialCards);
		ArgumentNullException.ThrowIfNull(shuffle);
		draw = [.. initialCards];
		shuffle.Shuffle(draw);
	}

	public IReadOnlyList<string> Hand => hand;
	public int DrawCount => draw.Count;
	public int DiscardCount => discard.Count;
	public int ExhaustedCount => exhausted.Count;
	public int TotalCount => draw.Count + hand.Count + discard.Count + exhausted.Count;
	/// <summary>Quantas vezes o descarte virou pilha de compra. A run o usa como sal do stream Deck, persistido no estado.</summary>
	public int ReshuffleCount { get; private set; }

	/// <summary>
	/// Compra até a mão ter <paramref name="handSize"/> cartas. Com a pilha vazia e <paramref name="allowReshuffle"/>,
	/// o descarte é embaralhado e vira a nova pilha; sem ele (combate) a mão fica menor. Retorna quantas cartas foram compradas.
	/// </summary>
	public int Refill(int handSize, bool allowReshuffle, RunRandom shuffle)
	{
		ArgumentNullException.ThrowIfNull(shuffle);
		int drawn = 0;
		while (hand.Count < handSize)
		{
			if (draw.Count == 0)
			{
				if (!allowReshuffle || discard.Count == 0)
					break;
				draw.AddRange(discard);
				discard.Clear();
				shuffle.Shuffle(draw);
				ReshuffleCount++;
			}
			hand.Add(draw[^1]);
			draw.RemoveAt(draw.Count - 1);
			drawn++;
		}
		return drawn;
	}

	/// <summary>A carta jogada sai da mão e vai ao descarte. Retorna falso, sem alterar o estado, se o índice for inválido.</summary>
	public bool PlayToDiscard(int handIndex) => Move(handIndex, discard);

	/// <summary>A carta sai da mão para as exauridas (Runa etérea): não volta ao reembaralhamento.</summary>
	public bool Exhaust(int handIndex) => Move(handIndex, exhausted);

	/// <summary>Carta nova (ex.: baú) entra no descarte e participa do próximo reembaralhamento.</summary>
	public bool AddToDiscard(string cardId)
	{
		if (string.IsNullOrEmpty(cardId))
			return false;
		discard.Add(cardId);
		return true;
	}

	private bool Move(int handIndex, List<string> destination)
	{
		if (handIndex < 0 || handIndex >= hand.Count)
			return false;
		destination.Add(hand[handIndex]);
		hand.RemoveAt(handIndex);
		return true;
	}
}
