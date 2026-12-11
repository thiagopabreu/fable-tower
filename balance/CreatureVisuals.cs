using Godot;

[GlobalClass]
public partial class CreatureVisuals : Resource
{
	[Export] public AtlasTexture Portrait { get; set; }
	[Export] public SpriteFrames Frames { get; set; }
	[Export] public Vector2 Pivot { get; set; }
	/// <summary>Arte provisória, sinalizada na ficha da criatura.</summary>
	[Export] public bool Placeholder { get; set; }
	/// <summary>Quando verdadeiro, a apresentação desenha uma flecha visual nos ataques cronometrados.</summary>
	[Export] public bool DrawsArrow { get; set; }
}
