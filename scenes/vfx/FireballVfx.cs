using Godot;

/// <summary>
/// Apresentação da Bola de Fogo: lê eventos e estado da simulação e desenha sprites e halos na Arena.
/// Não altera a simulação. Carga vem de <c>unit.Attack</c>; soltura, voo e impacto vêm só dos eventos de projétil.
/// </summary>
internal sealed class FireballVfx
{
	private const string Root = "res://art/vfx/fireball";

	/// <summary>
	/// Variante ReducedMotion da carga: colunas 05 e 06 do sheet, fora de <c>frame_files</c>. Os tempos e as âncoras
	/// (quadros 03 e 04 do clipe) só constam no campo <c>notes</c> de <c>charge/animation.json</c>.
	/// </summary>
	private static readonly (double StartMs, double EndMs, string File, int AnchorFrame)[] ReducedCharge =
		[(280, 430, "frames/05.png", 3), (430, 480, "frames/06.png", 4)];

	private sealed class Flight
	{
		public int Id;
		public CreatureState Caster, Target;
		public double ReleaseSim, FlightSeconds, ReleaseClock;
		public int Side, Jitter;
	}

	private readonly record struct Timed(CreatureState Unit, double Start);
	private readonly record struct Dissipation(Vector2 Position, double Start);
	private readonly record struct Pixel(Vector2 Position, Color Color);

	private readonly FireballParams p;
	private readonly VfxPartManifest charge, release, flight, impact, smoke, impactReduced;
	private readonly Texture2D[] reducedCharge;
	private readonly Func<CreatureState, Vector2> piecePosition;
	private readonly double impactLifeMs;
	private readonly Dictionary<int, Flight> flights = [];
	private readonly Dictionary<CreatureState, double> charging = [];
	private readonly List<Timed> releases = [], impacts = [], cancels = [];
	private readonly List<Dissipation> dissipations = [];
	private readonly HashSet<long> seen = [];
	private readonly HashSet<Vector2I> occupied = [];
	private readonly List<Pixel> additivePixels = [], normalPixels = [];
	private double clock, simNow, lastSim;
	private FireballFx fx;

	internal int ActiveFlights => flights.Count;
	internal int ActiveCharges => charging.Count;
	internal int ActiveReleases => releases.Count;
	internal int ActiveImpacts => impacts.Count;
	internal int ActiveCancels => cancels.Count;
	internal int ActiveDissipations => dissipations.Count;

	/// <summary>Troca o desenho por halos fixos e sprites estáticos. Não altera o timing.</summary>
	public bool ReducedMotion { get; set; }

	/// <summary>Deslocamento de tremor da camada cinematografica, ja zerado em ReducedMotion.</summary>
	internal Vector2 Shake => fx?.Shake ?? Vector2.Zero;

	/// <summary>Distorcao global da Bola de Fogo visivel neste quadro (tem prioridade sobre a dos disparos).</summary>
	internal bool DistortionActive => fx?.Distortion.Visible ?? false;

	/// <summary>Segundos em que o tint do HitFlash do alvo se estende alem da simulacao (hitstop emulado).</summary>
	internal double FlashHoldSeconds(CreatureState unit) => fx?.FlashHoldSeconds(unit, clock, ReducedMotion) ?? 0;

	/// <summary>Liga a camada cinematografica (experimental). Sem ela o VFX segue so com as camadas de pixel art.</summary>
	internal void AttachFx(FireballFx value)
	{
		value?.Validate(p);
		fx = value;
	}

	public FireballVfx(FireballParams parameters, VfxPartManifest charge, VfxPartManifest release, VfxPartManifest flight,
		VfxPartManifest impact, VfxPartManifest smoke, VfxPartManifest impactReduced, Texture2D[] reducedCharge,
		Func<CreatureState, Vector2> piecePosition)
	{
		(p, this.charge, this.release, this.flight, this.impact, this.smoke, this.impactReduced) =
			(parameters, charge, release, flight, impact, smoke, impactReduced);
		this.reducedCharge = reducedCharge;
		this.piecePosition = piecePosition;
		Require(charge.TriggerEvent == "caster_clip_start" && Math.Abs(charge.TriggerOffsetMs - p.ChargeStartMs) < 1e-6,
			"charge must start at caster_clip_start + charge_start_ms");
		Require(release.TriggerEvent == "visual_fireball_release" && flight.TriggerEvent == "visual_fireball_release",
			"release and flight must trigger on visual_fireball_release");
		Require(impact.TriggerEvent == "projectile_hit" && smoke.TriggerEvent == "projectile_hit" &&
			impactReduced.TriggerEvent == "projectile_hit", "impact parts must trigger on projectile_hit");
		Require(impact.FrameFiles.Length > 3 && smoke.FrameFiles.Length > 1, "impact needs frame 03 and smoke needs frame 01");
		Require(reducedCharge.Length == ReducedCharge.Length, "reduced charge textures are missing");
		impactLifeMs = Math.Max(Math.Max(impact.DurationMs, smoke.TriggerOffsetMs + smoke.DurationMs),
			Math.Max(impactReduced.DurationMs, Math.Max(p.Ring.Sum(f => f.DurationMs), p.ImpactHalo.Sum(f => f.DurationMs))));
	}

	/// <summary>Carrega e valida os manifestos e as texturas. Falha com <see cref="InvalidOperationException"/> se algo faltar.</summary>
	public static FireballVfx Load(Func<CreatureState, Vector2> piecePosition)
	{
		var parameters = FireballParams.Parse(Read($"{Root}/fireball.vfx.json"), "fireball.vfx.json");
		VfxPartManifest Part(string name)
		{
			var part = VfxPartManifest.Parse(Read($"{Root}/{name}/animation.json"), name);
			part.LoadTextures($"{Root}/{name}");
			return part;
		}
		var charge = Part("charge");
		var reduced = ReducedCharge.Select(r => VfxPartManifest.LoadTexture($"{Root}/charge/{r.File}", charge.FrameSize)).ToArray();
		return new FireballVfx(parameters, charge, Part("release"), Part("flight"), Part("impact"), Part("impact-smoke"),
			Part("impact-reduced"), reduced, piecePosition);
	}

	/// <summary>Criaturas com especial de projétil e sprites próprios usam este VFX no lugar da trilha genérica.</summary>
	public static bool Casts(CreatureDefinition definition) =>
		definition.Visuals != null && definition.Ability is { ProjectileFlight: > 0 };

	/// <summary>Confere se o roteiro do VFX coincide com os tempos da definição de combate.</summary>
	public void Validate(CreatureDefinition definition)
	{
		var ability = definition.Ability;
		Require(Math.Abs(ability.Contact * 1000 - p.ReleaseMs) < 0.5 &&
			Math.Abs(ability.ProjectileFlight * 1000 - p.FlightMs) < 0.5,
			$"VFX timeline does not match the special timing of '{definition.SpeciesId}'");
	}

	public void Reset()
	{
		flights.Clear();
		charging.Clear();
		releases.Clear();
		impacts.Clear();
		cancels.Clear();
		dissipations.Clear();
		seen.Clear();
		lastSim = 0;
		fx?.Reset();
	}

	/// <summary>Consome os eventos novos e atualiza a carga. Chamar uma vez por quadro, antes do desenho.</summary>
	public void Observe(ExpeditionRun run, double clock)
	{
		double sim = run.CombatSimTime;
		if (sim < lastSim)
		{
			// A simulação reiniciou (liquidação do combate). Os efeitos em curso seguem o relógio da Arena e continuam.
			flights.Clear();
			charging.Clear();
			seen.Clear();
		}
		lastSim = simNow = sim;
		this.clock = clock;
		foreach (var e in run.ProjectileEvents)
			if (e.Origin == ProjectileOrigin.Ability && seen.Add((long)e.Id * 4 + (int)e.Kind))
				Apply(e, clock - (sim - e.SimTime));

		var gone = flights.Values.Where(f => !run.Projectiles.Any(x => x.Id == f.Id)).Select(f => f.Id).ToList();
		foreach (int id in gone)
			flights.Remove(id);
		ObserveCharge(run.Army);
		ObserveCharge(run.Foes);
		Prune(releases, Math.Max(release.DurationMs, p.ReleaseHalo.Sum(f => f.DurationMs)));
		Prune(impacts, impactLifeMs);
		Prune(cancels, p.CancelMs);
		dissipations.RemoveAll(d => (clock - d.Start) * 1000 >= p.DissipateMs);
		fx?.Update(clock, this, ReducedMotion);
	}

	private void Prune(List<Timed> list, double lifeMs) => list.RemoveAll(t => (clock - t.Start) * 1000 >= lifeMs);

	private void Apply(ProjectileEvent e, double start)
	{
		switch (e.Kind)
		{
			case ProjectileEventKind.Released:
				charging.Remove(e.Caster);
				releases.Add(new Timed(e.Caster, start));
				fx?.OnRelease(e.Caster, e.Id, e.Target, start);
				var seed = new Random(e.Id);
				flights[e.Id] = new Flight
				{
					Id = e.Id, Caster = e.Caster, Target = e.Target, ReleaseSim = e.SimTime, ReleaseClock = start,
					FlightSeconds = e.Caster.Definition.Ability.ProjectileFlight,
					Side = seed.Next(2), Jitter = seed.Next(-1, 2)
				};
				break;
			case ProjectileEventKind.Impacted:
				flights.Remove(e.Id);
				impacts.Add(new Timed(e.Target, start));
				fx?.OnImpact(e.Id, start);
				break;
			case ProjectileEventKind.Cancelled:
				charging.Remove(e.Caster);
				if (!ReducedMotion)
					cancels.Add(new Timed(e.Caster, start));
				fx?.OnCancel(e.Caster, start);
				break;
			default:
				// Também vale para o projétil descartado no fim do combate, que some onde a cabeça estava.
				if (flights.Remove(e.Id, out var lost))
					dissipations.Add(new Dissipation(HeadPosition(lost, Progress(lost, e.SimTime), out _), start));
				fx?.OnDissipated(e.Id, start);
				break;
		}
	}

	private void ObserveCharge(IReadOnlyList<CreatureState> team)
	{
		foreach (var unit in team)
		{
			if (!Casts(unit.Definition))
				continue;
			if (unit.IsAlive && unit.Attack is { IsSpecial: true } attack && attack.Elapsed * 1000 < p.ReleaseMs)
			{
				if (!charging.ContainsKey(unit))
					fx?.OnCharge(unit, clock - attack.Elapsed);
				charging[unit] = attack.Elapsed;
				continue;
			}
			bool released = unit.IsAlive && unit.Attack is { IsSpecial: true };
			if (charging.Remove(unit) && !released)
			{
				if (!ReducedMotion)
					cancels.Add(new Timed(unit, clock));
				fx?.OnCancel(unit, clock);
			}
		}
	}

	/// <summary>Monta rastro e fagulhas do quadro. Chamar no início do <c>_Draw</c> da Arena.</summary>
	public void BeginDraw()
	{
		additivePixels.Clear();
		normalPixels.Clear();
		int embers = 0;
		foreach (var f in flights.Values)
			BuildTrail(f, ref embers);
	}

	private void BuildTrail(Flight f, ref int embers)
	{
		float k = p.NativeToLocal;
		var head = HeadPosition(f, Progress(f), out _);
		var launch = HeadPosition(f, 0, out _);
		var dir = HeadPosition(f, 1, out _) - launch;
		if (dir.LengthSquared() < 1e-6f)
			return;
		dir = dir.Normalized();
		var perp = new Vector2(-dir.Y, dir.X);
		float maxLength = ReducedMotion ? p.ReducedTrailLength : p.TrailLength;
		int length = (int)Math.Floor(Math.Min(maxLength, head.DistanceTo(launch) / k));
		if (length < 1)
			return;
		occupied.Clear();
		for (int i = 0; i < length; i++)
		{
			float u = (i + 0.5f) / length;
			int width = Math.Max(1, (int)Math.Round(Mathf.Lerp(p.TrailWidth.X, p.TrailWidth.Y, u)));
			var band = BandAt(u);
			var color = new Color(band.Color, band.Additive ? Mathf.Lerp(p.TrailAdditiveAlpha.X, p.TrailAdditiveAlpha.Y, u) : band.Alpha);
			for (int j = 0; j < width; j++)
			{
				var position = Snap(head - dir * (i * k) + perp * ((j - (width - 1) / 2f) * k));
				if (occupied.Add(new Vector2I((int)Math.Round(position.X / k), (int)Math.Round(position.Y / k))))
					(band.Additive ? additivePixels : normalPixels).Add(new Pixel(position, color));
			}
		}
		if (ReducedMotion)
			return;
		for (int n = 0; n < p.EmberU.Length && embers < p.EmberLimit; n++, embers++)
		{
			float u = p.EmberU[n];
			int width = Math.Max(1, (int)Math.Round(Mathf.Lerp(p.TrailWidth.X, p.TrailWidth.Y, u)));
			float side = (n + f.Side) % 2 == 0 ? 1 : -1;
			var at = head - dir * (u * length * k + f.Jitter * k) + perp * (side * (width / 2f + 1.5f) * k);
			normalPixels.Add(new Pixel(Snap(at), p.EmberColors[n]));
		}
	}

	private TrailBand BandAt(float u)
	{
		foreach (var band in p.TrailBands)
			if (u <= band.UMax)
				return band;
		return p.TrailBands[^1];
	}

	private double Progress(Flight f) => Progress(f, simNow);

	private double Progress(Flight f, double simTime)
	{
		double linear = FireballFlight.LinearProgress(simTime, f.ReleaseSim, f.FlightSeconds);
		return ReducedMotion ? linear : FireballFlight.SlowIn(linear, f.FlightSeconds * 1000, p.EaseInMs, p.EaseStartSpeed);
	}

	/// <summary>Posição local da cabeça: trilha no chão do conjurador ao alvo mais a altura interpolada das âncoras.</summary>
	private Vector2 HeadPosition(Flight f, double progress, out Vector2 ground)
	{
		var (casterPivot, casterScale) = Frame(f.Caster);
		var (targetPivot, targetScale) = Frame(f.Target);
		var start = piecePosition(f.Caster) + new Vector2((p.LaunchAnchor.X - casterPivot.X) * casterScale, 0);
		ground = start.Lerp(piecePosition(f.Target), (float)progress);
		float height = Mathf.Lerp((casterPivot.Y - p.LaunchAnchor.Y) * casterScale, (targetPivot.Y - p.ImpactAnchor.Y) * targetScale, (float)progress);
		return ground - new Vector2(0, height);
	}

	private static (Vector2 Pivot, float Scale) Frame(CreatureState unit)
	{
		float side = unit.Definition.SpriteSize, cell = CreatureDefinition.AtlasCellSize;
		return unit.Definition.Visuals is { } visuals ? (visuals.Pivot, side / cell) :
			(new Vector2(cell / 2, (side - 5) * cell / side), side / cell);
	}

	/// <summary>
	/// Ponto da carga na mao do conjurador, interpolado entre as ancoras dos quadros do clipe (sem saltos) ate a soltura.
	/// <paramref name="ms"/> conta desde o inicio do clipe.
	/// </summary>
	internal Vector2 FxCasterPoint(CreatureState unit, double ms)
	{
		var stages = p.ChargeStages;
		var from = Anchor(unit, p.ChargeAnchors[stages[0].ClipFrame]);
		double fromMs = stages[0].StartMs;
		if (ms <= fromMs)
			return from;
		for (int i = 1; i <= stages.Length; i++)
		{
			bool last = i == stages.Length;
			double toMs = last ? p.ReleaseMs : stages[i].StartMs;
			var to = Anchor(unit, last ? p.ReleaseAnchor : p.ChargeAnchors[stages[i].ClipFrame]);
			if (ms < toMs)
				return from.Lerp(to, (float)((ms - fromMs) / (toMs - fromMs)));
			(from, fromMs) = (to, toMs);
		}
		return from;
	}

	/// <summary>Ponto de impacto do alvo, o mesmo do halo de impacto em pixel art.</summary>
	internal Vector2 FxTargetPoint(CreatureState unit) => Anchor(unit, p.ImpactAnchorHalo);

	/// <summary>Cabeca atual e ponto de lancamento do projetil, sem alinhar a grade de pixels (a magia e suave). Falso se nao esta em voo.</summary>
	internal bool FxFlight(int id, out Vector2 head, out Vector2 launch)
	{
		head = launch = default;
		if (!flights.TryGetValue(id, out var f))
			return false;
		head = HeadPosition(f, Progress(f), out _);
		launch = HeadPosition(f, 0, out _);
		return true;
	}

	private Vector2 Snap(Vector2 v) => (v / p.NativeToLocal).Round() * p.NativeToLocal;

	private Vector2 Anchor(CreatureState unit, Vector2 native)
	{
		var (pivot, scale) = Frame(unit);
		return Snap(piecePosition(unit)) + (native - pivot) * scale;
	}

	/// <summary>Camada de chão: sombra do projétil e anel do impacto, sob as criaturas.</summary>
	public void DrawGround(CanvasItem c)
	{
		float k = p.NativeToLocal;
		foreach (var f in flights.Values)
		{
			HeadPosition(f, Progress(f), out var ground);
			Ellipse(c, Snap(ground), p.ShadowRadii * k, new Color(p.Shadow, p.ShadowAlpha));
		}
		if (ReducedMotion || !p.RingEnabled)
			return;
		foreach (var hit in impacts)
		{
			double ms = (clock - hit.Start) * 1000;
			foreach (var frame in p.Ring)
			{
				if (ms < frame.DurationMs)
				{
					// Aproxima o aditivo do anel com mistura normal; o alfa já respeita o limite aditivo.
					var center = Snap(piecePosition(hit.Unit));
					float rx = frame.Width / 2 * k, ry = rx / p.RingAspect;
					if (frame.FillColor is { } fill)
						Annulus(c, center, rx, ry, frame.FillFrom, 0.9f, new Color(fill, frame.FillAlpha));
					Annulus(c, center, rx, ry, 0.9f, 1f, new Color(frame.Color, frame.Alpha));
					break;
				}
				ms -= frame.DurationMs;
			}
		}
	}

	/// <summary>Sprites presos à criatura, desenhados logo depois dela: carga, soltura, impacto e fumaça.</summary>
	public void DrawAttached(CanvasItem c, CreatureState unit)
	{
		if (charging.TryGetValue(unit, out double elapsed))
			DrawCharge(c, unit, elapsed * 1000);
		foreach (var rel in releases)
			if (rel.Unit == unit && !ReducedMotion)
				DrawPart(c, release, (clock - rel.Start) * 1000, Anchor(unit, release.AnchorFor(0)));
		foreach (var hit in impacts)
		{
			if (hit.Unit != unit)
				continue;
			double ms = (clock - hit.Start) * 1000;
			var at = Anchor(unit, impact.AnchorFor(0));
			if (ReducedMotion)
				DrawPart(c, impactReduced, ms, at);
			else
			{
				DrawPart(c, impact, ms, at);
				DrawPart(c, smoke, ms - smoke.TriggerOffsetMs, at);
			}
		}
	}

	private void DrawCharge(CanvasItem c, CreatureState unit, double ms)
	{
		if (!ReducedMotion)
		{
			int frame = charge.FrameAt(ms - charge.TriggerOffsetMs);
			if (frame >= 0)
				DrawFrame(c, charge, frame, Anchor(unit, charge.AnchorFor(frame)), 1);
			return;
		}
		for (int i = 0; i < ReducedCharge.Length; i++)
		{
			var (start, end, _, anchorFrame) = ReducedCharge[i];
			if (ms >= start && ms < end)
				DrawTexture(c, reducedCharge[i], charge, Anchor(unit, p.ChargeAnchors[anchorFrame]), 1);
		}
	}

	private void DrawPart(CanvasItem c, VfxPartManifest part, double ms, Vector2 at)
	{
		int frame = part.FrameAt(ms);
		if (frame >= 0)
			DrawFrame(c, part, frame, at, 1);
	}

	private void DrawFrame(CanvasItem c, VfxPartManifest part, int frame, Vector2 at, float alphaScale) =>
		DrawTexture(c, part.Textures[frame], part, at, (float)part.Alpha[frame] * alphaScale);

	private void DrawTexture(CanvasItem c, Texture2D texture, VfxPartManifest part, Vector2 at, float alpha)
	{
		float k = p.NativeToLocal;
		c.DrawTextureRect(texture, new Rect2(at - part.Pivot * k, part.FrameSize * k), false, new Color(1, 1, 1, alpha));
	}

	/// <summary>Camada aérea: rastro translúcido, fagulhas, cabeça do projétil e a dissipação.</summary>
	public void DrawAir(CanvasItem c)
	{
		float k = p.NativeToLocal;
		foreach (var pixel in normalPixels)
			c.DrawRect(new Rect2(pixel.Position - Vector2.One * k / 2, Vector2.One * k), pixel.Color);
		foreach (var f in flights.Values)
		{
			int frame = ReducedMotion ? p.ReducedHeadFrame : flight.FrameAt((clock - f.ReleaseClock) * 1000);
			if (frame >= 0)
				DrawFrame(c, flight, frame, Snap(HeadPosition(f, Progress(f), out _)) + flight.AnchorFor(0) * k, 1);
		}
		foreach (var d in dissipations)
		{
			double ms = (clock - d.Start) * 1000;
			if (ms < 0)
				continue;
			DrawFrame(c, impact, 3, d.Position, 1);
			DrawFrame(c, smoke, 1, d.Position, 1);
		}
	}

	/// <summary>Halos em mistura aditiva, desenhados num nó com material ADD acima da Arena.</summary>
	public void DrawAdditive(CanvasItem c)
	{
		float k = p.NativeToLocal;
		foreach (var (unit, elapsed) in charging)
			DrawChargeHalo(c, unit, elapsed * 1000);
		foreach (var cancel in cancels)
		{
			var stage = p.ChargeStages.First(s => s.Id == p.CancelStage);
			DrawHalo(c, Anchor(cancel.Unit, p.ChargeAnchors[stage.ClipFrame]), Vector2.One * stage.Diameter / 2, p.ChargeStops, p.CancelAlphaScale);
		}
		foreach (var rel in releases)
			DrawReleaseHalo(c, rel.Unit, (clock - rel.Start) * 1000);
		foreach (var hit in impacts)
			DrawImpactHalo(c, hit.Unit, (clock - hit.Start) * 1000);
		foreach (var pixel in additivePixels)
			c.DrawRect(new Rect2(pixel.Position - Vector2.One * k / 2, Vector2.One * k), pixel.Color);
		foreach (var f in flights.Values)
			DrawHalo(c, Snap(HeadPosition(f, Progress(f), out _)), Vector2.One * p.HeadDiameter / 2, p.HeadStops,
				ReducedMotion ? p.ReducedHeadHaloAlpha : 1);
	}

	private void DrawChargeHalo(CanvasItem c, CreatureState unit, double ms)
	{
		foreach (var stage in p.ChargeStages)
		{
			if (ms < stage.StartMs || ms >= stage.EndMs)
				continue;
			var at = Anchor(unit, p.ChargeAnchors[stage.ClipFrame]);
			if (!ReducedMotion)
			{
				DrawHalo(c, at, Vector2.One * stage.Diameter / 2, p.ChargeStops, stage.AlphaScale);
				return;
			}
			float scale = 0;
			foreach (var step in p.ReducedChargeSteps)
				if (ms >= step.Start)
					scale = step.Scale;
			if (scale > 0 && ms < p.ReducedChargeEndMs)
				DrawHalo(c, at, Vector2.One * p.ReducedChargeDiameter / 2, p.ChargeStops, scale);
			return;
		}
	}

	private void DrawReleaseHalo(CanvasItem c, CreatureState unit, double ms)
	{
		var at = Anchor(unit, p.ReleaseAnchor);
		if (ReducedMotion)
		{
			if (ms < p.ReducedReleaseMs)
				DrawHalo(c, at, Vector2.One * p.ReducedReleaseDiameter / 2, [p.ReducedReleaseStop], 1);
			return;
		}
		foreach (var frame in p.ReleaseHalo)
		{
			if (ms < frame.DurationMs)
			{
				DrawHalo(c, at, frame.Radii, frame.Stops, 1);
				return;
			}
			ms -= frame.DurationMs;
		}
	}

	private void DrawImpactHalo(CanvasItem c, CreatureState unit, double ms)
	{
		var at = Anchor(unit, p.ImpactAnchorHalo);
		if (ReducedMotion)
		{
			int frame = impactReduced.FrameAt(ms);
			if (ms < p.ReducedImpactHaloMs && frame >= 0)
				DrawHalo(c, at, p.ImpactHalo[0].Radii, p.ImpactHalo[0].Stops, p.ReducedImpactHaloAlpha * (float)impactReduced.Alpha[frame]);
			return;
		}
		foreach (var frame in p.ImpactHalo)
		{
			if (ms < frame.DurationMs)
			{
				if (frame.Radii.X > 0)
					DrawHalo(c, at, frame.Radii, frame.Stops, 1);
				return;
			}
			ms -= frame.DurationMs;
		}
	}

	/// <summary>Cada parada do halo vale para a faixa entre o raio anterior e o seu, evitando somar alfas.</summary>
	private void DrawHalo(CanvasItem c, Vector2 center, Vector2 radii, IReadOnlyList<HaloStop> stops, float alphaScale)
	{
		float inner = 0;
		foreach (var stop in stops.OrderBy(s => s.Radius))
		{
			Annulus(c, center, radii.X * p.NativeToLocal, radii.Y * p.NativeToLocal, inner, stop.Radius,
				new Color(stop.Color, stop.Alpha * alphaScale));
			inner = stop.Radius;
		}
	}

	private static void Ellipse(CanvasItem c, Vector2 center, Vector2 radii, Color color) =>
		Annulus(c, center, radii.X, radii.Y, 0, 1, color);

	private static void Annulus(CanvasItem c, Vector2 center, float rx, float ry, float from, float to, Color color)
	{
		if (rx <= 0 || ry <= 0 || to <= from)
			return;
		c.DrawSetTransform(center, 0, new Vector2(1, ry / rx));
		if (from <= 0)
			c.DrawCircle(Vector2.Zero, rx * to, color);
		else
			c.DrawArc(Vector2.Zero, rx * (from + to) / 2, 0, Mathf.Tau, 32, color, rx * (to - from));
		c.DrawSetTransform(Vector2.Zero);
	}

	private static string Read(string path)
	{
		using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read) ??
			throw new InvalidOperationException($"Missing VFX manifest '{path}'.");
		return file.GetAsText();
	}

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message + ".");
	}
}
