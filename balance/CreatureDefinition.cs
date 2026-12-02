using Godot;

[GlobalClass]
public partial class CreatureDefinition : Resource
{
	[Export] public string DisplayName { get; set; } = string.Empty;
	[Export] public string Race { get; set; } = string.Empty;
	[Export] public string ClassName { get; set; } = string.Empty;
	[Export] public int BaseHealth { get; set; }
	[Export] public int BaseDamage { get; set; }
	[Export] public double AttackInterval { get; set; }
	[Export] public double AttackRange { get; set; }
	[Export] public int ManaCost { get; set; }
	[Export] public Color CardTint { get; set; }
}
