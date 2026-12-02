using Godot;

public partial class CreatureState : RefCounted
{
	public CreatureDefinition Definition { get; internal set; }
	public int Kind { get; internal set; }
	public int Mark { get; internal set; }
	public bool IsEnemy { get; internal set; }
	public double Damage { get; internal set; }
	public double AttackInterval { get; internal set; }
	public int MaxHealth { get; internal set; }
	public double Health { get; set; }
	public int Hits { get; internal set; }
	public double Cooldown { get; internal set; }
	public double Flash { get; internal set; }
	public Vector2 Home { get; set; }
	public Vector2 Position { get; set; }
	public Vector2 StepOrigin { get; internal set; }
	public Vector2 Destination { get; internal set; }
	public bool IsMoving { get; internal set; }

	public bool IsAlive => Health > 0;
	public Vector2 ExpectedCell => IsMoving ? Destination : Position;
}
