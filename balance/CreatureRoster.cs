using Godot;

[GlobalClass]
public partial class CreatureRoster : Resource
{
	/// <summary>Catálogo de espécies. O identificador e a coluna do atlas são definidos em cada recurso.</summary>
	[Export] public Godot.Collections.Array<CreatureDefinition> Species { get; set; } = new();
}
