using Godot;

internal readonly record struct HaloStop(float Radius, Color Color, float Alpha);
internal readonly record struct ChargeStage(string Id, double StartMs, double EndMs, int ClipFrame, float Diameter, float AlphaScale);
internal readonly record struct HaloFrame(double DurationMs, Vector2 Radii, HaloStop[] Stops);
internal readonly record struct TrailBand(float UMax, Color Color, bool Additive, float Alpha);
internal readonly record struct RingFrame(double DurationMs, float Width, Color Color, float Alpha, Color? FillColor, float FillAlpha, float FillFrom);

/// <summary>Parâmetros procedurais de <c>fireball.vfx.json</c>, validados na leitura.</summary>
internal sealed class FireballParams
{
	/// <summary>Teto de alfa de todo desenho aditivo (halos, rastro, anel).</summary>
	public const float AdditiveCap = 0.30f;

	public float NativeToLocal { get; private init; }
	public double ReleaseMs { get; private init; }
	public double FlightMs { get; private init; }
	public double ChargeStartMs { get; private init; }
	public Color Shadow { get; private init; }
	public ChargeStage[] ChargeStages { get; private init; }
	public Dictionary<int, Vector2> ChargeAnchors { get; private init; }
	public HaloStop[] ChargeStops { get; private init; }
	public double CancelMs { get; private init; }
	public float CancelAlphaScale { get; private init; }
	public string CancelStage { get; private init; }
	public Vector2 ReleaseAnchor { get; private init; }
	public HaloFrame[] ReleaseHalo { get; private init; }
	public Vector2 LaunchAnchor { get; private init; }
	public Vector2 ImpactAnchor { get; private init; }
	public double EaseInMs { get; private init; }
	public double EaseStartSpeed { get; private init; }
	public double DissipateMs { get; private init; }
	public float TrailLength { get; private init; }
	public Vector2 TrailWidth { get; private init; }
	public TrailBand[] TrailBands { get; private init; }
	public Vector2 TrailAdditiveAlpha { get; private init; }
	public float[] EmberU { get; private init; }
	public Color[] EmberColors { get; private init; }
	public int EmberLimit { get; private init; }
	public float HeadDiameter { get; private init; }
	public HaloStop[] HeadStops { get; private init; }
	public Vector2 ShadowRadii { get; private init; }
	public float ShadowAlpha { get; private init; }
	public Vector2 ImpactAnchorHalo { get; private init; }
	public HaloFrame[] ImpactHalo { get; private init; }
	public bool RingEnabled { get; private init; }
	public float RingAspect { get; private init; }
	public RingFrame[] Ring { get; private init; }
	public float ReducedChargeDiameter { get; private init; }
	public (double Start, float Scale)[] ReducedChargeSteps { get; private init; }
	public double ReducedChargeEndMs { get; private init; }
	public double ReducedReleaseMs { get; private init; }
	public float ReducedReleaseDiameter { get; private init; }
	public HaloStop ReducedReleaseStop { get; private init; }
	public float ReducedTrailLength { get; private init; }
	public int ReducedHeadFrame { get; private init; }
	public float ReducedHeadHaloAlpha { get; private init; }
	public float ReducedImpactHaloAlpha { get; private init; }
	public double ReducedImpactHaloMs { get; private init; }

	public static FireballParams Parse(string json, string source)
	{
		var r = VfxReader.Root(json, source);
		float k = (float)r.Num("native_to_local");
		const float cap = AdditiveCap;
		if (r.At("additive_rule").Num("max_alpha") > cap + 1e-6)
			throw r.At("additive_rule").Fail($"max_alpha must not exceed {cap}");
		var palette = r.At("palette");
		Color Pal(string name) => ParseColor(palette, name);
		var timeline = r.At("timeline");
		var halo = r.At("charge_halo");
		var cancel = r.At("charge_cancel");
		var release = r.At("release_halo");
		var flight = r.At("flight");
		var trail = r.At("trail");
		var embers = r.At("trail_embers");
		var head = r.At("head_halo");
		var shadow = r.At("projectile_shadow");
		var impact = r.At("impact_halo");
		var ring = r.At("ground_ring");
		var reduced = r.At("reduced_motion");

		var stages = halo.List("stages").Select(s => new ChargeStage(s.Str("id"), s.Num("start_ms"), s.Num("end_ms"), (int)s.Num("clip_frame"),
			(float)s.Num("diameter_px"), Scale(s, "alpha_scale"))).ToArray();
		var anchors = new Dictionary<int, Vector2>();
		var anchorReader = halo.At("anchor_by_clip_frame");
		foreach (var stage in stages)
			anchors[stage.ClipFrame] = anchorReader.Vec(stage.ClipFrame.ToString());
		foreach (int extra in new[] { 3, 4 })
			if (!anchors.ContainsKey(extra))
				anchors[extra] = anchorReader.Vec(extra.ToString());
		if (stages.Length == 0 || !stages.Any(s => s.Id == cancel.Str("halo_stage")))
			throw halo.Fail("stages must not be empty and must contain the charge_cancel halo_stage");

		HaloStop[] Stops(VfxReader reader) => reader.List("stops").Select(s =>
			new HaloStop((float)s.Num("radius"), Pal(s.Str("color")), CheckAdditive((float)s.Num("alpha"), cap, s))).ToArray();
		HaloFrame[] Frames(VfxReader reader, bool sizes) => reader.List("frames").Select(f => new HaloFrame(f.Num("duration_ms"),
			sizes ? f.Vec("size_px") / 2 : f.Vec("radii_px"), Stops(f))).ToArray();

		var bands = trail.List("bands").Select(b => new TrailBand((float)b.Num("u_max"), Pal(b.Str("color")),
			b.Str("blend") == "additive", b.Has("alpha") ? (float)b.Num("alpha") : 0)).ToArray();
		var ringFrames = ring.List("frames").Select(f => new RingFrame(f.Num("duration_ms"), (float)f.Num("width_px"),
			Pal(f.Str("color")), CheckAdditive((float)f.Num("alpha"), cap, f),
			f.Has("inner_fill") ? Pal(f.At("inner_fill").Str("color")) : null,
			f.Has("inner_fill") ? CheckAdditive((float)f.At("inner_fill").Num("alpha"), cap, f) : 0,
			f.Has("inner_fill") ? (float)f.At("inner_fill").Num("from_v") : 0)).ToArray();
		var rc = reduced.At("charge").At("halo");
		var rr = reduced.At("release").At("halo");
		var rf = reduced.At("flight");
		var ri = reduced.At("impact").At("halo");
		var launch = flight.At("launch_anchor");
		var emberU = embers.Nums("at_u").Select(u => (float)u).ToArray();
		var emberColors = embers.Strs("colors").Select(Pal).ToArray();
		if (emberU.Length != emberColors.Length || bands.Length == 0 || ringFrames.Length == 0)
			throw r.Fail("trail_embers, trail bands and ground_ring frames are inconsistent");
		var width = trail.Vec("width_px");
		var addAlpha = trail.Vec("additive_alpha");
		foreach (float a in new[] { addAlpha.X, addAlpha.Y })
			CheckAdditive(a, cap, trail);
		return new FireballParams
		{
			NativeToLocal = k, ReleaseMs = timeline.Num("release_ms"), FlightMs = timeline.Num("flight_time_ms"),
			ChargeStartMs = timeline.Num("charge_start_ms"), Shadow = Pal(shadow.Str("color")),
			ChargeStages = stages, ChargeAnchors = anchors, ChargeStops = Stops(halo),
			CancelMs = cancel.Num("duration_ms"), CancelAlphaScale = Scale(cancel, "alpha_scale"), CancelStage = cancel.Str("halo_stage"),
			ReleaseAnchor = release.Vec("anchor"), ReleaseHalo = Frames(release, sizes: true),
			LaunchAnchor = launch.Vec("point"), ImpactAnchor = flight.At("impact_anchor").Vec("point"),
			EaseInMs = flight.Num("ease_in_ms"), EaseStartSpeed = flight.Num("ease_in_start_speed"),
			DissipateMs = flight.At("dissipate_if_hit_voided").Num("duration_ms"),
			TrailLength = (float)trail.Num("length_px_max"), TrailWidth = width, TrailBands = bands, TrailAdditiveAlpha = addAlpha,
			EmberU = emberU, EmberColors = emberColors, EmberLimit = (int)embers.Num("max_simultaneous_global"),
			HeadDiameter = (float)head.Num("diameter_px"), HeadStops = Stops(head),
			ShadowRadii = shadow.Vec("radii_px"), ShadowAlpha = (float)shadow.Num("alpha"),
			ImpactAnchorHalo = impact.Vec("anchor"), ImpactHalo = Frames(impact, sizes: false),
			RingEnabled = ring.Bool("enabled"), RingAspect = (float)ring.Num("aspect"), Ring = ringFrames,
			ReducedChargeDiameter = (float)rc.Num("diameter_px"),
			ReducedChargeSteps = rc.List("steps").Select(s => (s.Num("start_ms"), Scale(s, "alpha_scale"))).ToArray(),
			ReducedChargeEndMs = rc.Num("end_ms"), ReducedReleaseMs = rr.Num("duration_ms"),
			ReducedReleaseDiameter = (float)rr.Num("diameter_px"),
			ReducedReleaseStop = new HaloStop(1, Pal(rr.Str("color")), CheckAdditive((float)rr.Num("alpha"), cap, rr)),
			ReducedTrailLength = (float)rf.Num("trail_length_px_max"), ReducedHeadFrame = (int)rf.Num("head_frame"),
			ReducedHeadHaloAlpha = Scale(rf, "head_halo_alpha_scale"),
			ReducedImpactHaloAlpha = Scale(ri, "alpha_scale"), ReducedImpactHaloMs = ri.Num("duration_ms")
		};
	}

	/// <summary>Multiplicador de alfa. Fora de [0, 1] poderia furar o teto aditivo.</summary>
	private static float Scale(VfxReader reader, string key)
	{
		double value = reader.Num(key);
		return value >= 0 && value <= 1 ? (float)value : throw reader.Fail($"{key} must be within [0, 1]");
	}

	private static float CheckAdditive(float alpha, float cap, VfxReader where) =>
		alpha >= 0 && alpha <= cap + 1e-6f ? alpha : throw where.Fail($"additive alpha {alpha} exceeds the {cap} limit");

	private static Color ParseColor(VfxReader palette, string name)
	{
		string hex = palette.Str(name);
		return Color.HtmlIsValid(hex) ? new Color(hex) : throw palette.Fail($"invalid color '{hex}'");
	}
}
