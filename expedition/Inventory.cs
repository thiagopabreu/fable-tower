/// <summary>
/// Moedas, artefatos e consumíveis da expedição (decisões 059 a 061, 069 e 080). Estado puro, sem Nodes nem sorteios.
/// Toda operação que falha devolve falso sem alterar o estado.
/// </summary>
public sealed class Inventory
{
	private readonly Dictionary<string, int> purchases = new(StringComparer.Ordinal);
	private readonly Dictionary<string, int> consumables = new(StringComparer.Ordinal);
	private readonly HashSet<string> artifacts = new(StringComparer.Ordinal);

	public Inventory(int maximumCoins, int maximumConsumables = int.MaxValue)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(maximumCoins);
		ArgumentOutOfRangeException.ThrowIfNegative(maximumConsumables);
		MaximumCoins = maximumCoins;
		MaximumConsumables = maximumConsumables;
	}

	public int Coins { get; private set; }
	public int MaximumCoins { get; }
	/// <summary>Total de unidades de consumíveis que cabem no inventário (hipótese, vem das regras).</summary>
	public int MaximumConsumables { get; }
	public int TotalConsumables => consumables.Values.Sum();
	public IReadOnlyCollection<string> Artifacts => artifacts;

	/// <summary>Soma moedas até o teto e devolve quantas realmente entraram. Valores negativos não entram.</summary>
	public int AddCoins(int amount)
	{
		if (amount <= 0)
			return 0;
		int added = (int)Math.Min(amount, (long)MaximumCoins - Coins);
		Coins += added;
		return added;
	}

	/// <summary>Gasta moedas de forma atômica: sem saldo suficiente, ou com valor negativo, nada muda.</summary>
	public bool TrySpend(int amount)
	{
		if (amount < 0 || amount > Coins)
			return false;
		Coins -= amount;
		return true;
	}

	public bool HasArtifact(string id) => artifacts.Contains(id);
	public int ConsumableCount(string id) => consumables.GetValueOrDefault(id);
	public int PurchaseCount(string id) => purchases.GetValueOrDefault(id);

	/// <summary>Motivo pelo qual a compra seria rejeitada, ou nulo se for possível. Consulta pura.</summary>
	public string PurchaseBlocker(ItemDefinition item)
	{
		if (item == null || string.IsNullOrEmpty(item.Id) || item.Price < 0 || !Enum.IsDefined(item.Kind))
			return "This item is unavailable.";
		if (item.PurchaseLimit > 0 && PurchaseCount(item.Id) >= item.PurchaseLimit)
			return "Purchase limit reached.";
		if (item.Kind == ItemKind.Consumable && TotalConsumables >= MaximumConsumables)
			return "Consumables are full.";
		return Coins < item.Price ? "Not enough coins." : null;
	}

	/// <summary>Compra um item: confere o limite de compras e o saldo, gasta as moedas e guarda o item. Atômica.</summary>
	public ActionResult TryPurchase(ItemDefinition item)
	{
		if (PurchaseBlocker(item) is { } reason)
			return ActionResult.Fail(reason);
		TrySpend(item.Price);
		purchases[item.Id] = PurchaseCount(item.Id) + 1;
		if (item.Kind == ItemKind.Artifact)
			artifacts.Add(item.Id);
		else
			consumables[item.Id] = ConsumableCount(item.Id) + 1;
		return ActionResult.Success($"{item.DisplayName} purchased.");
	}

	/// <summary>Consome uma unidade do consumível. Falso, sem alterar o estado, se não houver nenhuma.</summary>
	public bool TryConsume(string id)
	{
		int count = ConsumableCount(id);
		if (count <= 0)
			return false;
		if (count == 1)
			consumables.Remove(id);
		else
			consumables[id] = count - 1;
		return true;
	}
}
