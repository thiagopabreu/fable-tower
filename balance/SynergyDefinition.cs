using Godot;

public enum TraitCategory
{
	Race,
	Class
}

public enum SynergyEffect
{
	/// <summary>Soma <see cref="SynergyDefinition.Value"/> (inteiro) à vida máxima, sem curar.</summary>
	MaxHealthFlat,
	/// <summary>Multiplica o Ataque efetivo por <see cref="SynergyDefinition.Value"/>.</summary>
	AttackMultiplier,
	/// <summary>Multiplica o Poder efetivo por <see cref="SynergyDefinition.Value"/>.</summary>
	PowerMultiplier
}

/// <summary>Sinergia de composição: quando a contagem de espécies com o traço atinge o limite, os aliados com o traço recebem o efeito durante o combate.</summary>
[GlobalClass]
public partial class SynergyDefinition : Resource
{
	[Export] public string Id { get; set; } = string.Empty;
	[Export] public TraitCategory Category { get; set; }
	/// <summary>Raça ou classe, comparada com <see cref="CreatureDefinition.Race"/> ou <see cref="CreatureDefinition.ClassName"/>.</summary>
	[Export] public string Trait { get; set; } = string.Empty;
	/// <summary>Espécies distintas vivas com o traço necessárias para ativar a sinergia.</summary>
	[Export] public int Threshold { get; set; } = 2;
	[Export] public SynergyEffect Effect { get; set; }
	[Export] public double Value { get; set; }
}
