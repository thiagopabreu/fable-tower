public enum NodeKind
{
	Chest,
	Merchant,
	BonusMana
}

public enum NodeState
{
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
/// Visita de recompensa criada ao escolher um nó do mapa (decisões 077 e 090). A carga do baú deriva da seed, do andar
/// e das espécies ainda elegíveis. O estado só muda pelas ações da <see cref="ExpeditionRun"/>.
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
	public NodeState State { get; internal set; } = NodeState.Open;
	/// <summary>Baú: espécie entregue ao descarte, ou nulo quando não há espécie elegível (então o baú dá mana).</summary>
	public string ChestSpeciesId { get; internal init; }
	/// <summary>Baú: moedas entregues além da espécie ou da mana.</summary>
	public int ChestCoins { get; internal init; }
	/// <summary>Baú sem espécie elegível: mana entregue no lugar da espécie. Zero quando há espécie.</summary>
	public int ChestMana { get; internal init; }
	/// <summary>Mercador: os slots fixos desta visita. Vazio nos demais nós.</summary>
	public IReadOnlyList<MerchantSlot> Stock { get; internal init; } = [];
}
