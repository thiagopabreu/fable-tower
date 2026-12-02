using Godot;

[GlobalClass]
public partial class CreatureRoster : Resource
{
	/// <summary>Espécies na ordem das colunas do atlas. As colunas aliadas vêm antes das inimigas.</summary>
	[Export] public Godot.Collections.Array<CreatureDefinition> Species { get; set; } = new();
}
