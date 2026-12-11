using Godot;

public enum ItemKind
{
	Artifact,
	Consumable
}

public enum ItemEffect
{
	/// <summary>Artefato: soma <see cref="ItemDefinition.Amount"/> (fração) à vida máxima da linha de frente no início do combate, sem curar.</summary>
	FrontlineMaxHealth,
	/// <summary>Consumível: cura <see cref="ItemDefinition.Amount"/> (fração) da vida máxima base.</summary>
	HealFraction,
	/// <summary>Consumível: cura até a vida máxima base.</summary>
	HealFull
}

/// <summary>Item do Mercador (decisões 058 a 061, 069, 080). Preços, valores e limites são hipóteses editáveis no Resource.</summary>
[GlobalClass]
public partial class ItemDefinition : Resource
{
	[Export] public string Id { get; set; } = string.Empty;
	[Export] public string DisplayName { get; set; } = string.Empty;
	[Export] public ItemKind Kind { get; set; }
	/// <summary>Preço em moedas.</summary>
	[Export] public int Price { get; set; }
	[Export] public ItemEffect Effect { get; set; }
	/// <summary>Fração do efeito (por exemplo 0,1 para +10%). Ignorada por <see cref="ItemEffect.HealFull"/>.</summary>
	[Export] public double Amount { get; set; }
	/// <summary>Máximo de compras por run. Zero significa sem limite.</summary>
	[Export] public int PurchaseLimit { get; set; }

	/// <summary>
	/// Motivo pelo qual o consumível de cura não pode ser usado, ou nulo se pode. Só fora de combate, só em sobrevivente
	/// aliado vivo e com vida abaixo da máxima base; nunca ressuscita (decisões 060, 061 e 080). Consulta pura.
	/// </summary>
	public string HealBlocker(CreatureState target, bool inCombat)
	{
		if (Kind != ItemKind.Consumable || Effect is not (ItemEffect.HealFraction or ItemEffect.HealFull))
			return "This item does not heal.";
		if (inCombat)
			return "Healing is only possible outside combat.";
		if (target is not { IsAlive: true, IsEnemy: false })
			return "Only a living survivor can be healed.";
		return target.Health >= target.Definition.BaseHealth ? "The target already has full health." : null;
	}

	/// <summary>Vida recuperada no alvo: a fração (ou o total) da vida máxima base, sem passar dela. Zero se o uso for bloqueado.</summary>
	public double HealAmount(CreatureState target)
	{
		if (HealBlocker(target, inCombat: false) != null)
			return 0;
		double missing = target.Definition.BaseHealth - target.Health;
		return Effect == ItemEffect.HealFull ? missing : Math.Min(missing, Math.Ceiling(target.Definition.BaseHealth * Amount));
	}
}
