/// <summary>Temporizador do disparo de Caçador de uma criatura. Guarda no máximo um disparo pendente, sem acúmulo.</summary>
internal sealed class HunterShotState(SynergyDefinition rule)
{
	private const double TickTolerance = 1e-9;

	public SynergyDefinition Rule { get; } = rule;
	public double Elapsed { get; private set; }
	public bool Pending => Elapsed + TickTolerance >= Rule.Interval;

	/// <summary>Avança o temporizador até o intervalo. O excedente não é acumulado.</summary>
	public void Advance(double dt) => Elapsed = Math.Min(Rule.Interval, Elapsed + dt);

	/// <summary>Consome o disparo em t0 e reinicia o temporizador.</summary>
	public void Consume() => Elapsed = 0;
}
