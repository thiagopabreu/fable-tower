/// <summary>Fonte do projétil, para a apresentação distinguir a Bola de Fogo do disparo de Caçador.</summary>
public enum ProjectileOrigin
{
	Ability,
	HunterShot
}

/// <summary>Projétil em voo com o dano congelado na soltura. Só a simulação o altera.</summary>
public sealed class PendingProjectile
{
	public int Id { get; init; }
	public CreatureState Caster { get; init; }
	public CreatureState Target { get; init; }
	public double Damage { get; init; }
	/// <summary>Alcance máximo, em células, entre o conjurador e o alvo no impacto.</summary>
	public double Range { get; init; }
	/// <summary>Segundos totais de voo, da soltura ao impacto.</summary>
	public double Flight { get; init; }
	public ProjectileOrigin Origin { get; init; }
	/// <summary>Célula do conjurador na soltura (t0). O disparo de Caçador mede o alcance a partir dela.</summary>
	public Godot.Vector2 CasterCell { get; init; }
	public double TimeLeft { get; internal set; }
}

/// <summary>Mira de Ca?ador em curso. Dano e alcance s?o fixados quando a mira come?a.</summary>
public sealed record HunterAimState(int Id, CreatureState Caster, CreatureState Target,
	double Damage, double Duration, double Range, Godot.Vector2 From)
{
	public double TimeLeft { get; internal set; } = Duration;
}

public enum ProjectileEventKind
{
	Released,
	Impacted,
	Dissipated,
	/// <summary>A soltura não ocorreu porque não havia inimigo vivo. A mana é mantida e o evento traz Target nulo.</summary>
	Cancelled,
	AimStarted
}

/// <summary>Fato ocorrido na simulação, para a apresentação reagir sem acoplar-se às regras.</summary>
public readonly record struct ProjectileEvent(
	ProjectileEventKind Kind, int Id, CreatureState Caster, CreatureState Target,
	Godot.Vector2 From, Godot.Vector2 To, double SimTime, ProjectileOrigin Origin = ProjectileOrigin.Ability);
