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
	PowerMultiplier,
	/// <summary>Concede um disparo periódico de longo alcance. <see cref="SynergyDefinition.Value"/> é o coeficiente do Ataque efetivo.</summary>
	HunterShot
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

	[ExportGroup("Hunter shot")]
	/// <summary>Segundos entre disparos, contados desde o início do combate. Só vale para <see cref="SynergyEffect.HunterShot"/>.</summary>
	[Export] public double Interval { get; set; }
	/// <summary>Células somadas ao alcance básico para escolher o alvo do disparo.</summary>
	[Export] public double RangeBonus { get; set; }
	/// <summary>Segundos entre a escolha do alvo (t0) e o impacto, com a mira visível.</summary>
	[Export] public double AimTime { get; set; }
}
