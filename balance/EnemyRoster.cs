using Godot;

[GlobalClass]
public partial class EnemyRoster : CreatureRoster
{
	[ExportGroup("Floor Scaling")]
	[Export] public int HealthPerFloor { get; set; }
	[Export] public double DamagePerFloor { get; set; }

	[ExportGroup("Bell Guardian")]
	[Export] public int AttacksPerBellStrike { get; set; }
	[Export] public int BellStrikeDamage { get; set; }
}
