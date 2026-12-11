using Godot;

internal enum AttackKind
{
	Basic,
	Ability,
	HunterShot
}

internal sealed class TimedAttack
{
	private const double TickTolerance = 1e-9;
	private static readonly StringName BasicClip = new("basic_attack");
	private static readonly StringName HunterClip = new("special_attack");
	private readonly double contact;
	private bool contactPassed;
	private bool targetInvalidated;

	public TimedAttack(CreatureState target, bool isSpecial, CreatureDefinition definition)
	{
		Target = target;
		var ability = definition.Ability;
		Kind = isSpecial ? AttackKind.Ability : AttackKind.Basic;
		contact = isSpecial ? ability.Contact : definition.BasicContact;
		Duration = isSpecial ? ability.Duration : definition.BasicDuration;
		Clip = isSpecial ? new StringName(ability.AnimationClip) : BasicClip;
		SurvivesDeath = isSpecial && ability.ResolvesAfterDeath;
	}

	/// <summary>Disparo de Caçador: o contato é o fim da mira e a duração é a do clipe <c>special_attack</c>.</summary>
	public TimedAttack(CreatureState target, CreatureDefinition definition, double aimTime)
	{
		Target = target;
		Kind = AttackKind.HunterShot;
		contact = aimTime;
		Duration = definition.HunterShotDuration;
		Clip = HunterClip;
		SurvivesDeath = true;
	}

	public CreatureState Target { get; internal set; }
	public AttackKind Kind { get; }
	public bool IsSpecial => Kind == AttackKind.Ability;
	public StringName Clip { get; }
	public double Duration { get; }
	/// <summary>Segundos entre o início e o contato.</summary>
	public double Contact => contact;
	/// <summary>Quando verdadeiro, a morte do atacante não cancela o ataque já iniciado.</summary>
	public bool SurvivesDeath { get; }
	public double Elapsed { get; private set; }
	public bool Finished => Elapsed + TickTolerance >= Duration;
	/// <summary>Verdadeiro apenas no passo em que a janela de contato foi atingida, válida ou não.</summary>
	public bool ContactReached { get; private set; }

	/// <summary>Contabiliza uma única janela de contato. O ataque comum usa o alvo do início; o especial com projétil escolhe o alvo na soltura.</summary>
	public bool Advance(double delta, bool targetValid)
	{
		Elapsed += delta;
		ContactReached = false;
		if (contactPassed)
			return false;
		targetInvalidated |= !targetValid;
		if (Elapsed + TickTolerance < contact)
			return false;
		contactPassed = true;
		ContactReached = true;
		return !targetInvalidated;
	}
}
