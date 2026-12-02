using Godot;

[GlobalClass]
public partial class CreatureDefinition : Resource
{
	public const int AtlasCellSize = 64;
	[Export] public string SpeciesId { get; set; } = string.Empty;
	[Export] public string DisplayName { get; set; } = string.Empty;
	[Export] public string Race { get; set; } = string.Empty;
	[Export] public string ClassName { get; set; } = string.Empty;
	[Export] public int BaseHealth { get; set; }
	[Export] public int BaseDamage { get; set; }
	[Export] public double AttackInterval { get; set; }
	[Export] public double AttackRange { get; set; }
	[Export] public int ManaCost { get; set; }
	[Export] public Color CardTint { get; set; }

	[ExportGroup("Visuals")]
	[Export] public int AtlasColumn { get; set; } = -1;
	[Export] public float SpriteSize { get; set; } = 80;

	[ExportGroup("Encounter")]
	[Export] public int FirstEncounterFloor { get; set; } = 1;
	[Export] public int BellStrikeInterval { get; set; }
	[Export] public int BellStrikeDamage { get; set; }
}
