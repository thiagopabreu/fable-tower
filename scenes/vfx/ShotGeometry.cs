using Godot;

/// <summary>
/// Geometria pura dos disparos fisicos: espacamento p(u) = u + a·u·(1−u)² (a cabeca chega a 100% exatamente em u = 1, sem
/// ease-out puro), arco e a trajetoria. Nao conhece criaturas nem nos.
/// </summary>
internal static class ShotGeometry
{
	public static float Spacing(float u, float a)
	{
		u = Math.Clamp(u, 0f, 1f);
		return u + a * u * (1 - u) * (1 - u);
	}

	/// <summary>Velocidade relativa p'(u) = 1 + a·(1−u)·(1−3u): vale 1 + a na saida e 1 na chegada.</summary>
	public static float Speed(float u, float a)
	{
		u = Math.Clamp(u, 0f, 1f);
		return 1 + a * (1 - u) * (1 - 3 * u);
	}

	/// <summary>Trajetoria no quadro de progresso temporal <paramref name="u"/>. Alvos adjacentes usam o espacamento proprio.</summary>
	public static FxPath Build(Vector2 launch, Vector2 target, float u, ShotSettings settings, double flightMs)
	{
		float distance = launch.DistanceTo(target);
		float a = distance < settings.AdjacentPx ? settings.AdjacentSpacingA : settings.SpacingA;
		float arc = Math.Min(Math.Max(settings.ArcFraction * distance, settings.ArcMin), settings.ArcMax);
		return new FxPath(launch, target, arc, Spacing(u, a), Speed(u, a), (float)Math.Max(flightMs, 1));
	}

	/// <summary>Ponto do corpo da criatura a uma fracao da altura do sprite acima dos pes (nenhuma dimensao e de uma especie).</summary>
	public static Vector2 BodyPoint(Vector2 feet, CreatureDefinition definition, float lift) =>
		feet - new Vector2(0, definition.SpriteSize * lift);
}
