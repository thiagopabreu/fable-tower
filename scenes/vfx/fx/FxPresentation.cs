using Godot;

/// <summary>Como uma camada aparece: oculta, simplificada (estatica) ou completa.</summary>
internal enum FxMode { Hidden, Simplified, Full }

/// <summary>
/// Regras puras de apresentacao (tremor, hitstop emulado, flash) e o unico ponto de decisao do ReducedMotion.
/// Nada aqui toca a simulacao nem o relogio da Arena: o hitstop so segura o tempo local das camadas de impacto.
/// </summary>
internal static class FxPresentation
{
	/// <summary>
	/// Em ReducedMotion: distorcao e particulas somem; luz e vortice ficam simplificados (sem pulso nem animacao);
	/// as demais seguem o modo declarado no JSON.
	/// </summary>
	public static FxMode Resolve(FxKind kind, FxReducedMode declared, bool reducedMotion)
	{
		if (!reducedMotion)
			return FxMode.Full;
		if (kind is FxKind.Distortion or FxKind.Burst or FxKind.Wisp || declared == FxReducedMode.Off)
			return FxMode.Hidden;
		if (kind is FxKind.Light or FxKind.Vortex or FxKind.Trail || declared == FxReducedMode.Reduced)
			return FxMode.Simplified;
		return FxMode.Full;
	}

	/// <summary>Multiplicador de amplitude dos flashes.</summary>
	public static float FlashScale(in FxLimits limits, bool reducedMotion) => reducedMotion ? limits.FlashReducedScale : 1f;

	/// <summary>Duracao de um quadro a 60 Hz: o flash so pode passar do teto aditivo durante ele.</summary>
	public const double FlashPeakMs = 1000.0 / 60;

	/// <summary>
	/// Teto de alfa aditivo de uma camada: AdditiveCap; o flash chega a FlashCap so no primeiro quadro; em ReducedMotion
	/// o teto global e ReducedCap.
	/// </summary>
	public static float Cap(in FxLimits limits, FxKind kind, double layerMs, bool reducedMotion)
	{
		if (reducedMotion)
			return limits.ReducedCap;
		return kind == FxKind.Flash && layerMs < FlashPeakMs ? limits.FlashCap : limits.AdditiveCap;
	}

	/// <summary>
	/// Tempo local de uma camada. O hitstop emulado segura so as camadas de impacto, e nunca o flash branco.
	/// Zero efeito em ReducedMotion. A simulacao e o relogio da Arena nao sao tocados.
	/// </summary>
	public static double LayerMs(FxKind kind, FxAnchor anchor, double ms, in FxLimits limits, bool reducedMotion) =>
		anchor == FxAnchor.Impact && kind is not (FxKind.Flash or FxKind.Bolt) ? ApplyHold(ms, limits, reducedMotion) : ms;

	/// <summary>Hitstop: o tempo local do impacto fica parado no pico por HoldMs.</summary>
	public static double ApplyHold(double impactMs, in FxLimits limits, bool reducedMotion)
	{
		if (reducedMotion || limits.HoldMs <= 0 || impactMs <= limits.HoldAtMs)
			return impactMs;
		return impactMs < limits.HoldAtMs + limits.HoldMs ? limits.HoldAtMs : impactMs - limits.HoldMs;
	}

	/// <summary>Duracao do hitstop efetivamente aplicada.</summary>
	public static double HoldMs(in FxLimits limits, bool reducedMotion) => reducedMotion ? 0 : limits.HoldMs;

	/// <summary>
	/// Tremor: comeca no FIM do hitstop (congela, depois treme), em passos de ShakeMs/4 com amplitude 2, 1, 1, 0 (em
	/// pixels nativos inteiros; multiplos de ShakeGridPx em coordenadas locais). Direcao deterministica pelo
	/// <paramref name="seed"/>. Zero em ReducedMotion.
	/// </summary>
	public static Vector2 Shake(double impactMs, int seed, in FxLimits limits, bool reducedMotion, Vector2 axis = default)
	{
		double t = impactMs - (limits.HoldAtMs + limits.HoldMs);
		if (reducedMotion || limits.ShakePx <= 0 || t < 0 || t >= limits.ShakeMs)
			return Vector2.Zero;
		var steps = limits.ShakeSteps;
		int step = (int)(t / (limits.ShakeMs / (steps?.Length ?? 4)));
		int amplitude = steps != null ? steps[Math.Min(step, steps.Length - 1)] :
			step switch { 0 => (int)MathF.Round(limits.ShakePx), 1 or 2 => (int)MathF.Round(limits.ShakePx / 2), _ => 0 };
		if (amplitude == 0)
			return Vector2.Zero;
		uint h = unchecked((uint)seed * 73856093u ^ (uint)step * 19349663u);
		h ^= h >> 13;
		h = unchecked(h * 0x5bd1e995u);
		h ^= h >> 15;
		// Com eixo (disparos fisicos) o tremor e um empurrao no eixo do tiro (oitava mais proxima) e o recuo inverso.
		uint octant = axis.LengthSquared() > 1e-6f ? (uint)(((int)MathF.Round(MathF.Atan2(axis.Y, axis.X) / (MathF.PI / 4)) + 8) % 8) : h & 7;
		float angle = octant * MathF.PI / 4 + (step % 2 == 0 ? 0 : MathF.PI);
		// Uma das 8 direcoes da bussola: cada componente vale -1, 0 ou 1 vez a amplitude (pixels nativos inteiros).
		var native = new Vector2(MathF.Round(MathF.Cos(angle)), MathF.Round(MathF.Sin(angle))) * amplitude;
		return native * limits.ShakeGridPx;
	}
}
