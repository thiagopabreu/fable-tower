using Godot;

/// <summary>Atributo de combate que escala o dano da habilidade.</summary>
public enum SpecialScaling
{
	Physical,
	Magic
}

/// <summary>Habilidade de uma criatura, embutida no Resource da própria criatura. Os tempos do ataque básico ficam na criatura.</summary>
[GlobalClass]
public partial class AbilityDefinition : Resource
{
	[Export] public string Name { get; set; } = string.Empty;
	/// <summary>Física escala com o Ataque efetivo. Magia escala com o Poder efetivo.</summary>
	[Export] public SpecialScaling Scaling { get; set; }
	/// <summary>Parte fixa do dano da habilidade.</summary>
	[Export] public int FixedDamage { get; set; }
	/// <summary>Coeficiente aplicado ao atributo escolhido em <see cref="Scaling"/>.</summary>
	[Export] public double Ratio { get; set; }

	[ExportGroup("Timing")]
	[Export] public double Contact { get; set; }
	[Export] public double Duration { get; set; }
	/// <summary>Segundos de voo entre a soltura (<see cref="Contact"/>) e o impacto. Zero mantém o golpe direto.</summary>
	[Export] public double ProjectileFlight { get; set; }
	/// <summary>Distância máxima, em células, entre o conjurador e o alvo para o projétil ainda acertar. Usada só com voo.</summary>
	[Export] public double ProjectileRange { get; set; }

	[ExportGroup("Presentation and resolution")]
	/// <summary>Clipe de animação da habilidade no <see cref="SpriteFrames"/> da criatura.</summary>
	[Export] public string AnimationClip { get; set; } = "special_attack";
	/// <summary>Quando verdadeiro, a habilidade já iniciada ainda resolve o contato se o conjurador morrer antes dele.</summary>
	[Export] public bool ResolvesAfterDeath { get; set; }
	/// <summary>Quando verdadeiro, a apresentação indica que a habilidade está pronta.</summary>
	[Export] public bool ShowsReadyIndicator { get; set; }
	/// <summary>PROVISIONAL. Quando verdadeiro, um contato sem alvo válido consome a habilidade (zera o contador) em vez de mantê-la.</summary>
	[Export] public bool ConsumeOnInvalidContact { get; set; }

	[ExportGroup("Trigger")]
	/// <summary>Mana máxima de combate. Zero significa que a criatura não usa mana e a habilidade depende de <see cref="BasicHitsRequired"/>.</summary>
	[Export] public int MaxMana { get; set; }
	[Export] public int ManaPerHit { get; set; }
	/// <summary>Ataques básicos entre habilidades para criaturas sem mana. Ignorado quando <see cref="MaxMana"/> é maior que zero.</summary>
	[Export] public int BasicHitsRequired { get; set; }

	internal bool IsValid() =>
		!string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(AnimationClip) && Enum.IsDefined(Scaling) &&
		FixedDamage >= 0 && double.IsFinite(Ratio) && Ratio >= 0 && (FixedDamage > 0 || Ratio > 0) &&
		IsValidTiming(Contact, Duration) &&
		double.IsFinite(ProjectileFlight) && ProjectileFlight >= 0 && Contact + ProjectileFlight <= Duration &&
		(ProjectileFlight == 0 || double.IsFinite(ProjectileRange) && ProjectileRange > 0) &&
		MaxMana >= 0 && ManaPerHit >= 0 && (MaxMana > 0 ? ManaPerHit > 0 : BasicHitsRequired > 0);

	internal static bool IsValidTiming(double contact, double duration) =>
		double.IsFinite(contact) && double.IsFinite(duration) && contact > 0 && contact < duration;
}
