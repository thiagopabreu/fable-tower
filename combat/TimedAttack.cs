internal sealed class TimedAttack(CreatureState target, bool isSpecial, CreatureDefinition definition)
{
	private const double TickTolerance = 1e-9;
	private readonly double contact = isSpecial ? definition.Ability.Contact : definition.BasicContact;
	private readonly double duration = isSpecial ? definition.Ability.Duration : definition.BasicDuration;
	private bool contactPassed;
	private bool targetInvalidated;

	public CreatureState Target { get; internal set; } = target;
	public bool IsSpecial { get; } = isSpecial;
	public double Elapsed { get; private set; }
	public bool Finished => Elapsed + TickTolerance >= duration;

	/// <summary>Contabiliza uma única janela de contato. O ataque comum usa o alvo do início; o especial com projétil escolhe o alvo na soltura.</summary>
	public bool Advance(double delta, bool targetValid)
	{
		Elapsed += delta;
		if (contactPassed)
			return false;
		targetInvalidated |= !targetValid;
		if (Elapsed + TickTolerance < contact)
			return false;
		contactPassed = true;
		return !targetInvalidated;
	}
}
