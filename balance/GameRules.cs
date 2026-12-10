using Godot;

[GlobalClass]
public partial class GameRules : Resource
{
	[ExportGroup("Economy")]
	[Export] public int StartingMana { get; set; }
	[Export] public int MaximumMana { get; set; }
	[Export] public int ManaPerFloor { get; set; }
	[Export] public int BonusMana { get; set; }
	[Export] public int RerollCost { get; set; }

	[ExportGroup("Summoning")]
	[Export] public string[] StartingAllyIds { get; set; } = [];
	[Export] public string[] StartingDeck { get; set; } = [];
	[Export] public int HandLimit { get; set; }
	[Export] public double MarkChance { get; set; }

	[ExportGroup("Marks")]
	[Export] public int VitalHealthBonus { get; set; }
	[Export] public int AstralDamageBonus { get; set; }
	[Export] public double SwiftIntervalMultiplier { get; set; }

	[ExportGroup("Combat")]
	[Export] public int FinalFloor { get; set; }
	[Export] public double MovementSpeed { get; set; }
	[Export] public double FrontDamageReduction { get; set; }

	[ExportGroup("Board")]
	[Export] public Vector2I BoardSize { get; set; } = new(4, 4);
	[Export] public int AlliedRows { get; set; } = 2;
	[Export] public Vector2[] EnemySpawnCells { get; set; } = [];

	[ExportGroup("Synergies")]
	/// <summary>Catálogo de sinergias de composição, aplicado na ordem da lista.</summary>
	[Export] public Godot.Collections.Array<SynergyDefinition> Synergies { get; set; } = new();
}
