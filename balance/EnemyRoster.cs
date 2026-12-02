using Godot;

[GlobalClass]
public partial class EnemyRoster : CreatureRoster
{
	[ExportGroup("Floor Scaling")]
	[Export] public int HealthPerFloor { get; set; }
	[Export] public double DamagePerFloor { get; set; }

	[Export] public string FinalBossId { get; set; } = string.Empty;
}
