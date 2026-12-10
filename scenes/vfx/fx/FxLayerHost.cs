using Godot;

/// <summary>Posicoes (coordenadas locais da Arena) que a apresentacao do VFX fornece a cada quadro.</summary>
internal readonly record struct FxPositions(Vector2 Caster, Vector2 Head, Vector2 Launch, bool HasHead, Vector2 Target);

/// <summary>
/// Uma conjuracao do fireball: aplica o perfil a um conjunto pre-criado (pool) de nos. Cada camada e avaliada contra o evento
/// que a ancora; nada aqui conhece regras de combate. Reutilizada entre conjuracoes (Begin/End).
/// </summary>
internal sealed partial class FxLayerHost : Node2D
{
	private const double MaxLifeSeconds = 4, StopFadeSeconds = 0.06;
	private readonly FxProfile profile;
	private readonly FxLayerNode[] nodes;
	private readonly FxLightPulse light;
	private readonly FxDistortion distortion;
	private FxBudgetPlan plan;
	private double bornAt, chargeStart = double.NaN, releaseStart = double.NaN, impactStart = double.NaN, cancelStart = double.NaN,
		dissipateStart = double.NaN;
	private float shaderSeed;
	private bool reduced;

	public FxLayerHost(FxProfile profile, FxDistortion distortion)
	{
		this.profile = profile;
		this.distortion = distortion;
		light = new FxLightPulse(this, profile.Limits.CreatureLightShare);
		nodes = profile.Layers.Select(spec => CreateNode(spec)).ToArray();
		Visible = false;
	}

	public bool InUse { get; private set; }
	public CreatureState Caster { get; private set; }
	public CreatureState Target { get; private set; }
	public int ProjectileId { get; private set; } = -1;
	public Vector2 Head { get; set; }
	public Vector2 Launch { get; set; }
	public bool HasHead { get; set; }
	public double ChargeStart => chargeStart;
	public double ImpactStart => impactStart;
	public bool Released => !double.IsNaN(releaseStart);
	public bool Stopped => !double.IsNaN(cancelStart) || !double.IsNaN(dissipateStart);
	public FxLightPulse Light => light;
	public IReadOnlyList<FxLayerNode> Nodes => nodes;

	private FxLayerNode CreateNode(FxLayerSpec spec) => spec.Kind switch
	{
		FxKind.Glow or FxKind.Flash => new FxGlowLayer(spec, profile.Limits, this),
		FxKind.Vortex => new FxVortexLayer(spec, profile.Limits, this),
		FxKind.Shockwave => new FxShockwaveLayer(spec, profile.Limits, this),
		FxKind.Smoke => new FxSmokeLayer(spec, profile.Limits, this),
		FxKind.Trail => new FxTrailLayer(spec, profile.Limits, this),
		FxKind.Burst => new FxBurstLayer(spec, profile.Limits, this),
		FxKind.Light => new FxLightLayer(spec, profile.Limits, light),
		_ => new FxDistortionLayer(spec, profile.Limits, distortion)
	};

	public void Begin(CreatureState caster, double charge, FxBudgetPlan budget, int ordinal)
	{
		InUse = true;
		(Caster, Target, ProjectileId, HasHead) = (caster, null, -1, false);
		(plan, bornAt, chargeStart, releaseStart, impactStart, cancelStart, dissipateStart) =
			(budget, charge, charge, double.NaN, double.NaN, double.NaN, double.NaN);
		shaderSeed = ordinal % 97 * 1.7f;
		Visible = true;
	}

	public void SetRelease(int id, CreatureState target, double start)
	{
		(ProjectileId, Target, releaseStart) = (id, target, start);
	}

	/// <summary>Variante de Begin para um release sem carga observada (ex.: observacao iniciada no meio do ataque).</summary>
	public void BeginAtRelease(CreatureState caster, FxBudgetPlan budget, int ordinal, double start) =>
		Begin(caster, start - profile.ReleaseMs / 1000, budget, ordinal);

	public void SetImpact(double start) => impactStart = start;
	public void Cancel(double start) => cancelStart = double.IsNaN(cancelStart) ? start : cancelStart;
	public void Dissipate(double start) => dissipateStart = double.IsNaN(dissipateStart) ? start : dissipateStart;

	/// <summary>Instante desde a ancora, em ms, ou NaN se o evento ainda nao ocorreu.</summary>
	private double AnchorMs(FxAnchor anchor, double clock)
	{
		double start = anchor switch
		{
			FxAnchor.CasterClipStart => chargeStart,
			FxAnchor.Release => releaseStart,
			FxAnchor.Impact => impactStart,
			FxAnchor.Cancel => cancelStart,
			_ => dissipateStart
		};
		return (clock - start) * 1000;
	}

	public void Update(double clock, in FxPositions positions, bool reducedMotion)
	{
		reduced = reducedMotion;
		var limits = profile.Limits;
		float time = (float)(clock % 1000);
		float flash = FxPresentation.FlashScale(limits, reducedMotion);
		double stopAt = double.IsNaN(cancelStart) ? dissipateStart : cancelStart;
		var direction = HasHead && (Head - Launch).LengthSquared() > 1e-4f ? (Head - Launch).Normalized() : Vector2.Right;
		float distance = HasHead ? Head.DistanceTo(Launch) : 0;
		var towardCaster = (positions.Caster - positions.Target).LengthSquared() > 1e-4f ? (positions.Caster - positions.Target).Normalized() : Vector2.Left;
		light.Begin();
		foreach (var node in nodes)
		{
			var spec = node.Spec;
			// O hitstop segura so o tempo local das camadas de impacto (nunca o flash); a simulacao segue intacta.
			double ms = FxPresentation.LayerMs(spec.Kind, spec.Anchor, AnchorMs(spec.Anchor, clock), limits, reducedMotion);
			var mode = FxPresentation.Resolve(spec.Kind, spec.Reduced, reducedMotion);
			float fade = 1;
			if (Stopped && spec.Anchor is not (FxAnchor.Cancel or FxAnchor.Dissipate))
				fade = (float)Math.Clamp(1 - (clock - stopAt) / StopFadeSeconds, 0, 1);
			var sample = double.IsNaN(ms) ? default : FxTimeline.Evaluate(ms, spec);
			if (!sample.Active || mode == FxMode.Hidden || fade <= 0 || !plan.Enabled)
			{
				node.Hide();
				continue;
			}
			var at = spec.At switch
			{
				FxAt.Caster => positions.Caster,
				FxAt.Head => HasHead ? positions.Head : positions.Caster,
				_ => Target != null ? positions.Target : positions.Head
			};
			node.Show(new FxFrame(at, direction, distance, sample, mode, fade, flash, time, shaderSeed, Math.Max(ProjectileId, 0), plan,
				reducedMotion, towardCaster));
		}
		light.Commit();
	}

	/// <summary>Todas as camadas da conjuracao ja terminaram (ou a conjuracao ficou sem eventos por tempo demais).</summary>
	public bool IsFinished(double clock)
	{
		if (!InUse)
			return true;
		if (clock - bornAt > MaxLifeSeconds)
			return true;
		if (!double.IsNaN(impactStart))
			return clock >= impactStart + (profile.EndOffsetMs(FxAnchor.Impact) + FxPresentation.HoldMs(profile.Limits, reduced)) / 1000;
		if (!double.IsNaN(cancelStart))
			return clock >= cancelStart + profile.EndOffsetMs(FxAnchor.Cancel) / 1000;
		if (!double.IsNaN(dissipateStart))
			return clock >= dissipateStart + profile.EndOffsetMs(FxAnchor.Dissipate) / 1000;
		return false;
	}

	/// <summary>
	/// Desenha todas as camadas (menos particulas) com opacidade desprezivel, para o driver compilar os shaders e a variante
	/// iluminada do canvas antes da primeira conjuracao real (evita o engasgo do primeiro uso no gl_compatibility).
	/// </summary>
	public void Prewarm(Vector2 at)
	{
		Visible = true;
		light.Begin();
		foreach (var node in nodes)
		{
			if (node.Spec.Kind == FxKind.Burst)
				continue;
			node.Show(new FxFrame(at, Vector2.Right, 40, new FxSample(true, 0.5f, 0.5f), FxMode.Full, 0.01f, 1, 0, 0, 0, new FxBudgetPlan(true, true, 1)));
		}
		light.Commit();
	}

	public int VisibleLayers(FxPhase phase) => nodes.Count(n => n.Shown && n.Spec.Phase == phase);

	public void End()
	{
		foreach (var node in nodes)
			node.Hide();
		light.Begin();
		light.Commit();
		(InUse, Caster, Target, ProjectileId, HasHead, Visible) = (false, null, null, -1, false, false);
	}
}
