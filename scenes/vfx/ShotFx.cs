using Godot;

/// <summary>
/// Composicao cinematografica de UM tipo de disparo fisico (Cacador ou Disparo Preciso): pool pre-criado de
/// <see cref="FxLayerHost"/> (orcamento por habilidade), geometria derivada genericamente da posicao das pecas e agregacao do
/// tremor. Nao decide nada de combate: a <see cref="ShotVfx"/> traduz eventos e estado da simulacao em chamadas aqui.
/// </summary>
internal sealed class ShotFx
{
	private readonly FxProfile profile;
	private readonly FxLayerHost[] hosts;
	private readonly FxDistortion distortion;
	private readonly Func<CreatureState, Vector2> piecePosition;
	private int ordinal, warmFrames;
	private bool warming;

	private ShotFx(FxProfile profile, Node2D layer, Func<CreatureState, Vector2> piecePosition, bool prewarm)
	{
		(this.profile, this.piecePosition, warmFrames) = (profile, piecePosition, prewarm ? 3 : 0);
		distortion = new FxDistortion(layer, profile.Limits);
		hosts = new FxLayerHost[profile.Limits.MaxInstances];
		for (int i = 0; i < hosts.Length; i++)
		{
			hosts[i] = new FxLayerHost(profile, distortion) { Name = $"{profile.Element}Host{i}" };
			layer.AddChild(hosts[i]);
		}
	}

	public FxProfile Profile => profile;
	public FxLayerHost[] Hosts => hosts;
	public FxDistortion Distortion => distortion;
	/// <summary>Deslocamento de tremor do quadro (zero em ReducedMotion, sem impacto ou apos o tremor).</summary>
	public Vector2 Shake { get; private set; }

	public int ActiveHosts
	{
		get
		{
			int count = 0;
			foreach (var host in hosts)
				count += host.InUse ? 1 : 0;
			return count;
		}
	}

	public static ShotFx Load(string path, Node2D layer, Func<CreatureState, Vector2> piecePosition, bool prewarm = false)
	{
		using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read) ??
			throw new InvalidOperationException($"Missing VFX profile '{path}'.");
		return new ShotFx(FxProfile.Parse(file.GetAsText(), path), layer, piecePosition, prewarm);
	}

	/// <summary>Host da espera/carga do conjurador (ainda nao solto nem parado), ou nulo.</summary>
	public FxLayerHost ReadyHost(CreatureState caster)
	{
		foreach (var host in hosts)
			if (host.InUse && host.Caster == caster && !host.Released && !host.Stopped)
				return host;
		return null;
	}

	public FxLayerHost ShotHost(int id)
	{
		foreach (var host in hosts)
			if (host.InUse && host.ProjectileId == id)
				return host;
		return null;
	}

	/// <summary>Reserva um host para a espera. Sem vaga (alem de max_instances) o disparo fica so com a flecha simples.</summary>
	public FxLayerHost BeginReady(CreatureState caster, double clock) => Allocate(caster, clock, ready: true);

	/// <summary>Reserva um host para um disparo sem espera observada (orcamento cheio, ou observacao iniciada no meio).</summary>
	public FxLayerHost BeginAtRelease(CreatureState caster, double clock) => Allocate(caster, clock, ready: false);

	/// <summary>Recalcula o orcamento na soltura: so os disparos ja soltos contam como concorrentes (o estado pronto nao rebaixa o tiro).</summary>
	public void Replan(FxLayerHost host)
	{
		int rank = 0;
		foreach (var other in hosts)
			rank += other != host && other.InUse && other.Released ? 1 : 0;
		host.Replan(FxBudget.ShotPlan(rank, profile.Limits));
	}

	private FxLayerHost Allocate(CreatureState caster, double clock, bool ready)
	{
		var plan = FxBudget.ShotPlan(ActiveHosts, profile.Limits);
		if (!plan.Enabled)
			return null;
		foreach (var host in hosts)
		{
			if (host.InUse)
				continue;
			if (ready)
				host.BeginReady(caster, clock, plan, ordinal++);
			else
				host.Begin(caster, clock, plan, ordinal++);
			return host;
		}
		return null;
	}

	public void Reset()
	{
		foreach (var host in hosts)
			host.End();
		Shake = Vector2.Zero;
	}

	/// <summary>
	/// Avanca todos os hosts. Quem ja impactou desenha primeiro: a distorcao global e unica e a do impacto tem prioridade sobre a
	/// da soltura. <paramref name="distortionBlocked"/> cede a vez a distorcao da Bola de Fogo.
	/// </summary>
	public void Update(double clock, bool reducedMotion, bool distortionBlocked)
	{
		distortion.Begin(distortionBlocked);
		Warm();
		var shake = Vector2.Zero;
		foreach (var host in hosts)
			if (host.InUse && host.IsFinished(clock))
				host.End();
		for (int pass = 0; pass < 2; pass++)
			foreach (var host in hosts)
			{
				bool impacted = !double.IsNaN(host.ImpactStartClock);
				if (!host.InUse || impacted != (pass == 0))
					continue;
				var positions = Resolve(host);
				host.Update(clock, positions, reducedMotion);
				if (impacted)
				{
					var axis = host.Path.Valid ? host.Path.Target - host.Path.Launch : default;
					var s = FxPresentation.Shake((clock - host.ImpactStartClock) * 1000, host.ProjectileId, profile.Limits, reducedMotion, axis);
					if (s.LengthSquared() > shake.LengthSquared())
						shake = s;
				}
			}
		distortion.Commit();
		Shake = shake;
	}

	/// <summary>Ponto de saida, direcao e trajetoria do quadro, derivados das pecas (qualquer criatura, aliada ou inimiga).</summary>
	private FxPositions Resolve(FxLayerHost host)
	{
		var settings = profile.Shot;
		var caster = host.Caster;
		var origin = ShotGeometry.BodyPoint(piecePosition(caster), caster.Definition, settings.MuzzleLift);
		bool hasTarget = host.Target != null;
		var contact = hasTarget ? ShotGeometry.BodyPoint(piecePosition(host.Target), host.Target.Definition, settings.ContactLift) : origin;
		var aim = hasTarget && contact.DistanceSquaredTo(origin) > 1e-4f ? (contact - origin).Normalized() :
			host.Aim.LengthSquared() > 1e-4f ? host.Aim : Vector2.Right;
		var muzzle = origin + aim * settings.MuzzleForwardPx;
		if (hasTarget && host.Released)
		{
			host.Path = ShotGeometry.Build(muzzle, contact, host.Progress, settings, host.FlightMs);
			(host.Head, host.Launch, host.HasHead) = (host.Path.At(host.Path.Q), muzzle, true);
		}
		return new FxPositions(muzzle, host.Head, muzzle, host.HasHead, hasTarget ? contact : muzzle);
	}

	private void Warm()
	{
		FxLayerHost host = null;
		foreach (var candidate in hosts)
			if (!candidate.InUse)
			{
				host = candidate;
				break;
			}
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

	/// <summary>Segundos extras de tint do HitFlash do alvo, para acompanhar o hitstop (so cor; a simulacao nao congela).</summary>
	public double FlashHoldSeconds(CreatureState unit, double clock, bool reducedMotion)
	{
		if (reducedMotion)
			return 0;
		foreach (var host in hosts)
			if (host.InUse && host.Target == unit && !double.IsNaN(host.ImpactStartClock) && clock - host.ImpactStartClock < 0.4)
				return profile.Limits.HoldMs / 1000;
		return 0;
	}

	public int VisibleLayers(FxPhase phase)
	{
		int count = 0;
		foreach (var host in hosts)
			count += host.VisibleLayers(phase);
		return count;
	}
}
