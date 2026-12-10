using Godot;

[GlobalClass]
public partial class CreatureVisuals : Resource
{
	[Export] public AtlasTexture Portrait { get; set; }
	[Export] public SpriteFrames Frames { get; set; }
	[Export] public Vector2 Pivot { get; set; }
}
