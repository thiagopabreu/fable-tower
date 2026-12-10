/// <summary>Plano de qualidade de um fireball: o que ele pode desenhar dado quantos ja estao ativos.</summary>
internal readonly record struct FxBudgetPlan(bool Enabled, bool Distortion, float ParticleScale);

/// <summary>
/// Orcamento do FX. Ordem de degradacao quando ha varios fireballs: distorcao, depois particulas, por fim a luz
/// (a luz so some junto com o fireball excedente). O limite global de distorcao (1) e imposto no no compartilhado.
/// </summary>
internal static class FxBudget
{
	/// <param name="rank">Quantos fireballs ja estavam ativos quando este comecou (0 = o primeiro).</param>
	public static FxBudgetPlan Plan(int rank, in FxLimits limits)
	{
		if (rank >= limits.MaxFireballs)
			return new FxBudgetPlan(false, false, 0);
		return new FxBudgetPlan(true, rank == 0 && limits.MaxDistortions > 0, rank <= 1 ? 1f : 0.5f);
	}

	public static int ScaledCount(int count, float scale) => Math.Max(1, (int)MathF.Round(count * scale));
}
