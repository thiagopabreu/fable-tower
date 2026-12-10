using Godot;

[GlobalClass]
public partial class CreatureDefinition : Resource
{
	public const int AtlasCellSize = 64;
	[Export] public string SpeciesId { get; set; } = string.Empty;
	[Export] public string DisplayName { get; set; } = string.Empty;
	[Export] public string Race { get; set; } = string.Empty;
	[Export] public string ClassName { get; set; } = string.Empty;
	[Export] public int Level { get; set; }
	[Export] public int BaseHealth { get; set; }
	/// <summary>Ataque: base do dano do ataque básico e das habilidades físicas.</summary>
	[Export] public int BaseDamage { get; set; }
	/// <summary>Poder: base do dano das habilidades de Magia.</summary>
	[Export] public int BasePower { get; set; }
	[Export] public double AttackInterval { get; set; }
	[Export] public double AttackRange { get; set; }
	[Export] public int ManaCost { get; set; }
	[Export] public Color CardTint { get; set; }
	[Export] public TimedAttackDefinition TimedAttack { get; set; }

	[ExportGroup("Combat mana")]
	/// <summary>Mana máxima de combate desta criatura. Zero significa que ela não usa mana.</summary>
	[Export] public int MaxMana { get; set; }
	[Export] public int ManaPerHit { get; set; }

	[ExportGroup("Visuals")]
	[Export] public int AtlasColumn { get; set; } = -1;
	[Export] public float SpriteSize { get; set; } = 80;
	[Export] public CreatureVisuals Visuals { get; set; }

	[ExportGroup("Encounter")]
	[Export] public int FirstEncounterFloor { get; set; } = 1;
	[Export] public int BellStrikeInterval { get; set; }
	[Export] public int BellStrikeDamage { get; set; }
}
