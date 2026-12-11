public enum NodeKind
{
	Chest,
	Merchant,
	BonusMana
}

public enum NodeState
{
	/// <summary>O tipo já é visível, mas nada foi aberto. O nó é aberto por clique (decisão 077).</summary>
	Closed,
	/// <summary>Aberto: o jogador pode reivindicar a carga ou comprar.</summary>
	Open,
	/// <summary>Recompensa reivindicada ou Mercador deixado: a subida está liberada.</summary>
	Resolved
}

/// <summary>Slot do Mercador numa visita. O estoque é recriado a cada visita; um slot comprado fica esgotado até a próxima.</summary>
public sealed class MerchantSlot(ItemDefinition item)
{
	public ItemDefinition Item { get; } = item;
	public bool Sold { get; internal set; }
}

/// <summary>
/// Nó de recompensa do andar (decisões 062, 077 e 080). Tipo e carga são definidos pela seed e pelo andar ao fim do combate
/// vencido e não dependem das ações do jogador. O estado só muda pelas ações da <see cref="ExpeditionRun"/>.
/// </summary>
public sealed class RewardNode
{
	internal RewardNode(int floor, NodeKind kind)
	{
		Floor = floor;
		Kind = kind;
	}

	public int Floor { get; }
	public NodeKind Kind { get; }
	public NodeState State { get; internal set; } = NodeState.Closed;
	/// <summary>Baú: espécie entregue ao descarte, ou nulo quando não há espécie elegível (então o baú dá mana).</summary>
	public string ChestSpeciesId { get; internal init; }
	/// <summary>Baú: moedas entregues além da espécie ou da mana.</summary>
	public int ChestCoins { get; internal init; }
	/// <summary>Baú sem espécie elegível: mana entregue no lugar da espécie. Zero quando há espécie.</summary>
	public int ChestMana { get; internal init; }
	/// <summary>Mercador: os slots fixos desta visita. Vazio nos demais nós.</summary>
	public IReadOnlyList<MerchantSlot> Stock { get; internal init; } = [];

	/// <summary>Tipo do nó do andar: stream Node com o andar como sal, pesos das regras. Função pura da seed e do andar.</summary>
	public static NodeKind RollKind(GameRules rules, long seed, int floor)
	{
		int roll = RunRandom.ForStream(seed, RngStream.Node, floor).NextInt(rules.ChestWeight + rules.MerchantWeight + rules.BonusManaWeight);
		if (roll < rules.ChestWeight)
			return NodeKind.Chest;
		return roll < rules.ChestWeight + rules.MerchantWeight ? NodeKind.Merchant : NodeKind.BonusMana;
	}
}
