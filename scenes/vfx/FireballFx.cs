using Godot;

/// <summary>
/// Composicao cinematografica da Bola de Fogo (experimental, camada HD-2D sobre o pixel art). Recebe ganchos do
/// <see cref="FireballVfx"/> (carga, soltura, impacto, cancelamento, dissipacao), mantem ate 3 conjuracoes num pool e
/// delega a avaliacao ao <see cref="FxLayerHost"/>. Nao decide nada de combate e nao toca na simulacao.
/// </summary>
internal sealed class FireballFx
{
	private const string ProfilePath = "res://art/vfx/fireball/fireball.fx.json";
	private readonly FxProfile profile;
	private readonly FxLayerHost[] hosts;
	private readonly FxDistortion distortion;
	private int ordinal, warmFrames;
	private bool warming;

	private FireballFx(FxProfile profile, Node2D layer, bool prewarm)
	{
		this.profile = profile;
		warmFrames = prewarm ? 3 : 0;
		distortion = new FxDistortion(layer, profile.Limits);
		hosts = new FxLayerHost[profile.Limits.MaxFireballs];
		for (int i = 0; i < hosts.Length; i++)
		{
			hosts[i] = new FxLayerHost(profile, distortion) { Name = $"FxHost{i}" };
			layer.AddChild(hosts[i]);
		}
	}

	public FxProfile Profile => profile;
	public int ActiveCasts => hosts.Count(h => h.InUse);
	public IReadOnlyList<FxLayerHost> Hosts => hosts;
	public FxDistortion Distortion => distortion;
	/// <summary>Deslocamento de tremor do quadro atual (zero em ReducedMotion, sem impacto ou apos o tremor).</summary>
	public Vector2 Shake { get; private set; }

	/// <summary>
	/// Le o perfil e cria os nos sob <paramref name="layer"/> (camada acima dos halos e abaixo das barras). Com
	/// <paramref name="prewarm"/>, os primeiros quadros desenham as camadas invisiveis para compilar os shaders.
	/// </summary>
	public static FireballFx Load(Node2D layer, bool prewarm = false)
	{
		using var file = Godot.FileAccess.Open(ProfilePath, Godot.FileAccess.ModeFlags.Read) ??
			throw new InvalidOperationException($"Missing VFX profile '{ProfilePath}'.");
		return new FireballFx(FxProfile.Parse(file.GetAsText(), "fireball.fx.json"), layer, prewarm);
	}

	/// <summary>Garante que o perfil use os mesmos eventos de <c>fireball.vfx.json</c>: soltura e impacto nao podem divergir.</summary>
	public void Validate(FireballParams parameters)
	{
		if (Math.Abs(profile.ReleaseMs - parameters.ReleaseMs) > 1e-6 ||
			Math.Abs(profile.ImpactMs - (parameters.ReleaseMs + parameters.FlightMs)) > 1e-6)
			throw new InvalidOperationException("fireball.fx.json anchors do not match the fireball.vfx.json timeline.");
	}

	public void Reset()
	{
		foreach (var host in hosts)
			host.End();
		Shake = Vector2.Zero;
	}

	public void OnCharge(CreatureState caster, double startClock) => Allocate(caster, startClock);

	public void OnRelease(CreatureState caster, int id, CreatureState target, double start)
	{
		var host = CasterHost(caster);
		if (host == null && Allocate(caster, start - profile.ReleaseMs / 1000) is { } fresh)
			host = fresh;
		host?.SetRelease(id, target, start);
	}

	public void OnImpact(int id, double start) => ProjectileHost(id)?.SetImpact(start);

	public void OnCancel(CreatureState caster, double start) => CasterHost(caster)?.Cancel(start);

	public void OnDissipated(int id, double start) => ProjectileHost(id)?.Dissipate(start);

	private FxLayerHost CasterHost(CreatureState caster) => hosts.FirstOrDefault(h => h.InUse && h.Caster == caster && !h.Released && !h.Stopped);

	private FxLayerHost ProjectileHost(int id) => hosts.FirstOrDefault(h => h.InUse && h.ProjectileId == id);

	/// <summary>Reserva um host livre. Sem vaga (alem de MaxFireballs) a conjuracao fica so com as camadas de pixel art.</summary>
	private FxLayerHost Allocate(CreatureState caster, double chargeStart)
	{
		if (CasterHost(caster) != null)
			return null;
		int rank = ActiveCasts;
		var plan = FxBudget.Plan(rank, profile.Limits);
		var host = hosts.FirstOrDefault(h => !h.InUse);
		if (host == null || !plan.Enabled)
			return null;
		host.Begin(caster, chargeStart, plan, ordinal++);
		return host;
	}

	/// <summary>Avanca todas as conjuracoes. Chamar uma vez por quadro, depois de <c>Observe</c>.</summary>
	public void Update(double clock, FireballVfx source, bool reducedMotion)
	{
		distortion.Begin();
		Warm();
		var shake = Vector2.Zero;
		foreach (var host in hosts)
		{
			if (!host.InUse)
				continue;
			if (host.IsFinished(clock))
			{
				host.End();
				continue;
			}
			if (host.ProjectileId >= 0 && source.FxFlight(host.ProjectileId, out var head, out var launch))
				(host.Head, host.Launch, host.HasHead) = (head, launch, true);
			var positions = new FxPositions(source.FxCasterPoint(host.Caster, (clock - host.ChargeStart) * 1000), host.Head, host.Launch,
				host.HasHead, host.Target != null ? source.FxTargetPoint(host.Target) : host.Head);
			host.Update(clock, positions, reducedMotion);
			if (!double.IsNaN(host.ImpactStart))
			{
				var s = FxPresentation.Shake((clock - host.ImpactStart) * 1000, host.ProjectileId, profile.Limits, reducedMotion);
				if (s.LengthSquared() > shake.LengthSquared())
					shake = s;
			}
		}
		distortion.Commit();
		Shake = shake;
	}

	private void Warm()
	{
		var host = hosts.FirstOrDefault(h => !h.InUse);
		if (host == null)
			return;
		if (warmFrames > 0)
		{
			host.Prewarm(new Vector2(120, 120));
			warmFrames--;
			warming = true;
		}
		else if (warming)
		{
			host.End();
			warming = false;
		}
	}

	/// <summary>
	/// Segundos extras de tint do HitFlash do alvo, para acompanhar o hitstop das camadas de impacto. So apresentacao: o sprite do
	/// alvo e a simulacao nao congelam; zero em ReducedMotion ou fora da janela do impacto.
	/// </summary>
	public double FlashHoldSeconds(CreatureState unit, double clock, bool reducedMotion) =>
		!reducedMotion && hosts.Any(h => h.InUse && h.Target == unit && !double.IsNaN(h.ImpactStart) && clock - h.ImpactStart < 0.4)
			? profile.Limits.HoldMs / 1000 : 0;

	/// <summary>Camadas visiveis agora, por fase (usado pelos testes e pela captura).</summary>
	public int VisibleLayers(FxPhase phase) => hosts.Sum(h => h.VisibleLayers(phase));
}
