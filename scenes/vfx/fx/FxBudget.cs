/// <summary>Plano de qualidade de um fireball: o que ele pode desenhar dado quantos ja estao ativos.</summary>
/// <param name="Rank">Posicao da instancia no pool (0 = a primeira). Camadas com <c>drop_rank</c> somem a partir dela.</param>
internal readonly record struct FxBudgetPlan(bool Enabled, bool Distortion, float ParticleScale, int Rank = 0);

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

	/// <summary>
	/// Orcamento dos disparos fisicos: ate MaxInstances modernas. A distorcao global unica e arbitrada pela prioridade (quem pede
	/// primeiro no quadro, impacto antes de soltura); camadas <c>drop_rank</c> caem a partir da 2a instancia, as particulas
	/// caem pela metade na 3a. O excedente fica so com a flecha simples da apresentacao.
	/// </summary>
	public static FxBudgetPlan ShotPlan(int rank, in FxLimits limits) =>
		rank >= limits.MaxInstances ? new FxBudgetPlan(false, false, 0, rank)
			: new FxBudgetPlan(true, limits.MaxDistortions > 0, rank <= 1 ? 1f : 0.5f, rank);

	public static int ScaledCount(int count, float scale) => Math.Max(1, (int)MathF.Round(count * scale));
}
