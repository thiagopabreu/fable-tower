/// <summary>Cálculo puro do progresso visual do voo da Bola de Fogo.</summary>
internal static class FireballFlight
{
	/// <summary>(SimTime atual - SimTime da soltura) / voo, limitado a [0, 1].</summary>
	public static double LinearProgress(double simTime, double releaseSimTime, double flightSeconds) =>
		flightSeconds <= 0 ? 1 : Math.Clamp((simTime - releaseSimTime) / flightSeconds, 0, 1);

	/// <summary>Aplica o slow-in de <c>flight.progress_formula</c>: parte a s0 da velocidade e acelera por e ms.</summary>
	public static double SlowIn(double linear, double flightMs, double easeInMs, double startSpeed)
	{
		double e = Math.Min(easeInMs, flightMs);
		if (e <= 0 || flightMs <= 0)
			return linear;
		double t = linear * flightMs;
		double v = 1 / (flightMs - e * (1 - startSpeed) / 2);
		double p = t < e ? v * (startSpeed * t + (1 - startSpeed) * t * t / (2 * e)) : v * (e * (1 + startSpeed) / 2 + t - e);
		return Math.Clamp(p, 0, 1);
	}
}
