using Godot;

public partial class AttackTrace : RefCounted
{
	public Vector2 Origin { get; internal set; }
	public Vector2 Target { get; internal set; }
	public double TimeLeft { get; internal set; } = 0.22;
}
