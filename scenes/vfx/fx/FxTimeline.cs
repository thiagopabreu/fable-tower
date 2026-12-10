/// <summary>Curvas de easing do FX cinematografico. Todas valem 0 em t=0, 1 em t=1 e sao monotonicas.</summary>
internal enum FxCurve { Linear, EaseOutCubic, EaseInCubic, EaseInOutCubic, EaseInExpo, EaseOutExpo, EaseOutQuad, Smooth }

/// <summary>Resultado de avaliar uma camada num instante: ativa ou nao, progresso bruto e progresso com easing.</summary>
internal readonly record struct FxSample(bool Active, float Raw, float Eased);

/// <summary>Avaliacao pura da linha do tempo (sem nos, sem relogio): o mesmo instante sempre produz o mesmo resultado.</summary>
internal static class FxTimeline
{
	private const double ExpoSpan = 1023.0; // 2^10 - 1, normaliza as curvas expo para f(0) = 0 e f(1) = 1.

	public static float Ease(FxCurve curve, float t)
	{
		t = Math.Clamp(t, 0f, 1f);
		return curve switch
		{
			FxCurve.EaseOutCubic => 1 - MathF.Pow(1 - t, 3),
			FxCurve.EaseInCubic => t * t * t,
			FxCurve.EaseInOutCubic => t < 0.5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2,
			FxCurve.EaseInExpo => (float)((Math.Pow(2, 10 * t) - 1) / ExpoSpan),
			FxCurve.EaseOutExpo => (float)((1 - Math.Pow(2, -10 * t)) / (1 - 1 / (ExpoSpan + 1))),
			FxCurve.EaseOutQuad => 1 - (1 - t) * (1 - t),
			FxCurve.Smooth => t * t * (3 - 2 * t),
			_ => t
		};
	}

	/// <summary>Camada ativa em [start, start + dur). <paramref name="ms"/> e relativo ao evento-ancora.</summary>
	public static FxSample Evaluate(double ms, double startMs, double durMs, FxCurve curve)
	{
		if (double.IsNaN(ms) || durMs <= 0 || ms < startMs || ms >= startMs + durMs)
			return default;
		float raw = (float)((ms - startMs) / durMs);
		return new FxSample(true, raw, Ease(curve, raw));
	}

	public static FxSample Evaluate(double ms, FxLayerSpec layer) => Evaluate(ms, layer.StartMs, layer.DurMs, layer.Curve);

	public static bool TryParseCurve(string name, out FxCurve curve)
	{
		curve = name switch
		{
			"linear" => FxCurve.Linear,
			"ease_out_cubic" => FxCurve.EaseOutCubic,
			"ease_in_cubic" => FxCurve.EaseInCubic,
			"ease_in_out_cubic" => FxCurve.EaseInOutCubic,
			"ease_in_expo" => FxCurve.EaseInExpo,
			"ease_out_expo" => FxCurve.EaseOutExpo,
			"ease_out_quad" => FxCurve.EaseOutQuad,
			"smooth" => FxCurve.Smooth,
			_ => (FxCurve)(-1)
		};
		return (int)curve >= 0;
	}
}
