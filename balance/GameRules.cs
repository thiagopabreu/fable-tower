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
	[Export] public int HandLimit { get; set; }
	[Export] public double MarkChance { get; set; }

	[ExportGroup("Marks")]
	[Export] public int VitalHealthBonus { get; set; }
	[Export] public int AstralDamageBonus { get; set; }
	[Export] public double SwiftIntervalMultiplier { get; set; }

	[ExportGroup("Combat")]
	[Export] public int FinalFloor { get; set; }
	[Export] public double MovementSpeed { get; set; }
	[Export] public double SynergyMultiplier { get; set; }
	[Export] public double SynergyRadius { get; set; }
	[Export] public double FrontDamageReduction { get; set; }
}
