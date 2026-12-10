using Godot;

/// <summary>Atributo de combate que escala o dano da habilidade.</summary>
public enum SpecialScaling
{
	Physical,
	Magic
}

[GlobalClass]
public partial class TimedAttackDefinition : Resource
{
	[Export] public double BasicContact { get; set; }
	[Export] public double BasicDuration { get; set; }
	[Export] public string SpecialName { get; set; } = string.Empty;
	/// <summary>Ataques básicos entre habilidades para criaturas sem mana. Ignorado quando a criatura usa mana.</summary>
	[Export] public int BasicHitsPerSpecial { get; set; }
	/// <summary>Física escala com o Ataque efetivo. Magia escala com o Poder efetivo.</summary>
	[Export] public SpecialScaling SpecialScaling { get; set; }
	/// <summary>Parte fixa do dano da habilidade.</summary>
	[Export] public int SpecialDamage { get; set; }
	/// <summary>Coeficiente aplicado ao atributo escolhido em <see cref="SpecialScaling"/>.</summary>
	[Export] public double SpecialRatio { get; set; }
	[Export] public double SpecialContact { get; set; }
	[Export] public double SpecialDuration { get; set; }

	/// <summary>Segundos de voo entre a soltura (<see cref="SpecialContact"/>) e o impacto. Zero mantém o golpe direto.</summary>
	[Export] public double SpecialProjectileFlight { get; set; }

	internal bool IsValid(bool usesMana) =>
		IsValidTiming(BasicContact, BasicDuration) && IsValidTiming(SpecialContact, SpecialDuration) &&
		double.IsFinite(SpecialProjectileFlight) && SpecialProjectileFlight >= 0 &&
		SpecialContact + SpecialProjectileFlight <= SpecialDuration &&
		!string.IsNullOrWhiteSpace(SpecialName) && Enum.IsDefined(SpecialScaling) &&
		(usesMana || BasicHitsPerSpecial > 0) && SpecialDamage >= 0 &&
		double.IsFinite(SpecialRatio) && SpecialRatio >= 0 && (SpecialDamage > 0 || SpecialRatio > 0);

	private static bool IsValidTiming(double contact, double duration) =>
		double.IsFinite(contact) && double.IsFinite(duration) && contact > 0 && contact < duration;
}
