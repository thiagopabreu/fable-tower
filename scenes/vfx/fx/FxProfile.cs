using System.Text.Json;
using Godot;

internal enum FxKind { Glow, Flash, Light, Shockwave, Distortion, Trail, Burst, Vortex, Smoke, Bolt, Wisp }
/// <summary>
/// Evento da simulacao que ancora o tempo da camada. Cancel e Dissipate cobrem as versoes curtas. Ready e Charge so existem no
/// schema de disparos fisicos: Ready e a espera em laco (pronto) e Charge e a janela que antecede a soltura, dirigida pelo tempo
/// restante ate o slot de ataque (nunca por um temporizador proprio).
/// </summary>
internal enum FxAnchor { CasterClipStart, Release, Impact, Cancel, Dissipate, Ready, Charge }
/// <summary>Onde a camada fica: na mao do conjurador, na cabeca do projetil ou no alvo.</summary>
internal enum FxAt { Caster, Head, Target }
internal enum FxReducedMode { Off, Reduced, Keep }
internal enum FxPhase { Convergence, Compression, Release, Trajectory, Impact, Dissipation, Cancel, Dissipated, Ready, Charge }

/// <summary>Limites declarados em <c>limits</c>. Cada valor tem um teto fixo no codigo (<see cref="FxProfile"/>).</summary>
/// <param name="AdditiveCap">Teto de alfa das camadas de render moderno (aprovado em 0,60).</param>
/// <param name="FlashCap">Teto do flash, valido por no maximo 1 quadro (0,75). Depois vale AdditiveCap.</param>
/// <param name="ReducedCap">Teto global em ReducedMotion (0,45).</param>
/// <param name="ShakePx">Amplitude do tremor em pixels nativos inteiros; <paramref name="ShakeGridPx"/> converte para local.</param>
/// <param name="CreatureLightShare">Fracao da energia da luz do chao aplicada as criaturas (no maximo 0,5).</param>
/// <param name="ShakeSteps">Amplitudes (px nativos) dos passos iguais do tremor; nulo mantem o padrao 2-1-1-0 da Bola de Fogo.</param>
/// <remarks><see cref="MaxFireballs"/> vale como maximo de instancias modernas simultaneas (max_instances nos disparos fisicos).</remarks>
internal readonly record struct FxLimits(float AdditiveCap, float FlashCap, float ReducedCap, int MaxFireballs, int MaxParticles,
	int MaxDistortions, float MaxDistortionPx, float ShakePx, float ShakeGridPx, double ShakeMs, double HoldAtMs, double HoldMs,
	float FlashReducedScale, float CreatureLightShare, int[] ShakeSteps = null)
{
	public int MaxInstances => MaxFireballs;
}

/// <summary>
/// Movimento e geometria de um disparo fisico (schema <c>shot-vfx@1</c>): espacamento p(u) = u + a·u·(1−u)², arco opcional e os
/// pontos de saida e contato como fracao do tamanho do sprite (nenhum valor depende de uma especie).
/// </summary>
internal sealed record ShotSettings(double ChargeMs, double ReadyFadeMs, double StopFadeMs, float SpacingA, float AdjacentSpacingA,
	float AdjacentPx, float ArcFraction, float ArcMin, float ArcMax, float GridPx, float MuzzleLift, float MuzzleForwardPx, float ContactLift);

/// <summary>Parametros especificos do tipo de camada. Cores (chaves color*) ja vem resolvidas pela paleta.</summary>
internal sealed class FxParams
{
	private readonly Dictionary<string, double> numbers = [];
	private readonly Dictionary<string, string> texts = [];
	private readonly Dictionary<string, Color> colors = [];

	public bool Has(string key) => numbers.ContainsKey(key) || texts.ContainsKey(key) || colors.ContainsKey(key);
	public float Num(string key, float fallback = 0) => numbers.TryGetValue(key, out double v) ? (float)v : fallback;
	public int Int(string key, int fallback = 0) => numbers.TryGetValue(key, out double v) ? (int)v : fallback;
	public string Str(string key, string fallback = "") => texts.GetValueOrDefault(key, fallback);
	public Color Col(string key, Color fallback) => colors.GetValueOrDefault(key, fallback);

	internal static FxParams Read(VfxReader reader, IReadOnlyDictionary<string, Color> palette)
	{
		var result = new FxParams();
		if (reader.Raw.ValueKind != JsonValueKind.Object)
			throw reader.Fail("expected an object");
		foreach (var property in reader.Raw.EnumerateObject())
		{
			if (property.Value.ValueKind == JsonValueKind.Number)
				result.numbers[property.Name] = property.Value.GetDouble();
			else if (property.Value.ValueKind == JsonValueKind.String && property.Name.StartsWith("color"))
				result.colors[property.Name] = palette.TryGetValue(property.Value.GetString(), out var c) ? c :
					throw reader.Fail($"{property.Name} references unknown palette color '{property.Value.GetString()}'");
			else if (property.Value.ValueKind == JsonValueKind.String)
				result.texts[property.Name] = property.Value.GetString();
			else
				throw reader.Fail($"param '{property.Name}' must be a number or a string");
		}
		return result;
	}
}

/// <summary>Uma camada do FX: o que e (Kind), para que serve (Role), quando (Anchor + StartMs/DurMs) e onde (At).</summary>
internal sealed record FxLayerSpec(string Id, FxPhase Phase, string Role, FxKind Kind, FxAnchor Anchor, FxAt At, double StartMs,
	double DurMs, FxCurve Curve, FxReducedMode Reduced, FxParams Params)
{
	public double EndMs => StartMs + DurMs;
}

/// <summary>
/// Perfil de FX de um elemento (<c>fable-tower/element-vfx@1</c>): paleta, limites e camadas. Fogo e o primeiro; gelo ou
/// raio sao outro JSON mais um <c>*Fx.cs</c> pequeno. Valida valores, fases, tetos e a concorrencia de particulas.
/// </summary>
internal sealed class FxProfile
{
	public const string Schema = "fable-tower/element-vfx@1";
	/// <summary>Schema irmao para disparos fisicos (flechas): sem vortice nem luz obrigatoria, com espera e carga dirigidas pelo slot.</summary>
	public const string ShotSchema = "fable-tower/shot-vfx@1";
	public const float HardAdditiveCap = 0.60f, HardFlashCap = 0.75f, HardReducedCap = 0.45f, HardCreatureLightShare = 0.5f;
	// Decisao do Game Director (2026-12-10, emenda A11): o teto tecnico 0,60 (flash 0,75, reduzido 0,45) tambem vale para os
	// disparos fisicos. Os valores do Artist (<= 0,50; flash <= 0,60) sao o alvo artistico declarado em cada perfil.
	public const double ShotCancelMaxMs = 100, ShotMaxChargeMs = 600, ShotMaxFlightMs = 1000;
	public const int HardMaxFireballs = 3, HardMaxParticles = 24, HardMaxDistortions = 1;
	public const float HardMaxDistortionPx = 160f, HardShakePx = 3f, HardFlashReducedScale = 0.5f;
	public const double HardShakeMs = 120, HardHoldMs = 60, CancelMaxMs = 80;
	/// <summary>Janela de convergencia e compressao, ms desde o inicio do clipe do conjurador.</summary>
	public const double ConvergenceStartMs = 80;

	private static readonly Dictionary<FxKind, string[]> Required = new()
	{
		[FxKind.Glow] = ["size_from", "size_to", "intensity_from", "intensity_to", "color_core", "color_edge"],
		[FxKind.Flash] = ["size_from", "size_to", "intensity_from", "intensity_to", "color_core", "color_edge"],
		[FxKind.Light] = ["energy_from", "energy_to", "radius_from", "radius_to", "color"],
		[FxKind.Shockwave] = ["size_from", "size_to", "intensity", "color_core", "color_edge"],
		[FxKind.Distortion] = ["size", "strength"],
		[FxKind.Trail] = ["length_max", "width_from", "width_to", "intensity", "color_core", "color_edge"],
		[FxKind.Burst] = ["count", "shape", "speed_min", "speed_max", "life_min", "life_max", "size_min", "size_max", "color_a", "color_b"],
		[FxKind.Vortex] = ["size_from", "size_to", "intensity_from", "intensity_to", "color_core", "color_edge"],
		[FxKind.Smoke] = ["size_from", "size_to", "intensity", "color_rim", "color_smoke"],
		[FxKind.Bolt] = ["length", "shaft_width", "color_shaft", "color_tip", "color_fletch"],
		[FxKind.Wisp] = ["strands", "length_px", "radius_from", "radius_to", "turns", "width", "intensity_from", "intensity_to", "color_core", "color_edge"]
	};

	public string Element { get; private init; }
	public double ReleaseMs { get; private init; }
	public double ImpactMs { get; private init; }
	public FxLimits Limits { get; private init; }
	/// <summary>Verdadeiro no schema de disparos fisicos.</summary>
	public bool IsShot => Shot != null;
	public ShotSettings Shot { get; private init; }
	/// <summary>Janela de carga antes da soltura (ms); zero fora dos disparos fisicos.</summary>
	public double ChargeMs => Shot?.ChargeMs ?? 0;
	/// <summary>Fade das camadas ao parar (cancelamento ou dissipacao): fixo em 60 ms na Bola de Fogo.</summary>
	public double StopFadeMs => Shot?.StopFadeMs ?? 60;
	/// <summary>Quanto depois do impacto ainda ha particulas vivas de camadas anteriores (so disparos fisicos).</summary>
	public double TailAfterImpactMs { get; private set; }
	public IReadOnlyDictionary<string, Color> Palette { get; private init; }
	public FxLayerSpec[] Layers { get; private init; }

	/// <summary>Instante absoluto (ms desde o inicio do clipe) do evento-ancora. Cancel e Dissipate dependem do jogo: 0.</summary>
	public double AnchorMs(FxAnchor anchor) => anchor switch
	{
		FxAnchor.Release => ReleaseMs,
		FxAnchor.Impact => ImpactMs,
		FxAnchor.Ready or FxAnchor.Charge => -ChargeMs,
		_ => 0
	};

	/// <summary>Fim absoluto de uma camada. Espera e carga terminam na soltura; rajadas continuas deixam as particulas vivas terminar.</summary>
	private double AbsEnd(FxLayerSpec layer)
	{
		double end = AnchorMs(layer.Anchor) + layer.EndMs;
		if (layer.Anchor is FxAnchor.Ready or FxAnchor.Charge)
			return Math.Min(end, ReleaseMs);
		return layer.Kind == FxKind.Burst && layer.Params.Int("continuous") > 0 ? end + layer.Params.Num("life_max") * 1000 : end;
	}

	/// <summary>Ultimo instante (relativo a ancora) em que alguma camada daquela ancora ainda esta ativa.</summary>
	public double EndOffsetMs(FxAnchor anchor)
	{
		double end = 0;
		foreach (var layer in Layers)
			if (layer.Anchor == anchor)
				end = Math.Max(end, layer.EndMs);
		return end;
	}

	/// <summary>Maior numero de particulas simultaneas, varrendo as janelas das camadas de rajada (em tempo absoluto).</summary>
	public int PeakParticles()
	{
		var bursts = Layers.Where(l => l.Kind == FxKind.Burst).ToArray();
		int peak = 0;
		foreach (var probe in bursts)
		{
			double t = AnchorMs(probe.Anchor) + probe.StartMs;
			int sum = bursts.Where(b => t >= AnchorMs(b.Anchor) + b.StartMs && t < AbsEnd(b)).Sum(b => b.Params.Int("count"));
			peak = Math.Max(peak, sum);
		}
		return peak;
	}

	/// <summary>Maior numero de camadas de um tipo ativas ao mesmo tempo (tempo absoluto, sem o hitstop).</summary>
	public int PeakConcurrent(FxKind kind)
	{
		var layers = Layers.Where(l => l.Kind == kind).ToArray();
		return layers.Select(probe => AnchorMs(probe.Anchor) + probe.StartMs)
			.Select(t => layers.Count(l => t >= AnchorMs(l.Anchor) + l.StartMs && t < AbsEnd(l))).DefaultIfEmpty(0).Max();
	}

	public static FxProfile Parse(string json, string source)
	{
		var r = VfxReader.Root(json, source);
		string schema = r.Str("schema");
		bool shot = schema == ShotSchema;
		if (!shot && schema != Schema)
			throw r.Fail($"schema must be '{Schema}' or '{ShotSchema}'");
		var palette = new Dictionary<string, Color>();
		var paletteReader = r.At("palette");
		foreach (var property in paletteReader.Raw.EnumerateObject())
		{
			string hex = paletteReader.Str(property.Name);
			palette[property.Name] = Color.HtmlIsValid(hex) ? new Color(hex) : throw paletteReader.Fail($"invalid color '{hex}'");
		}
		var anchors = r.At("anchors_ms");
		double release, impact;
		ShotSettings settings = null;
		if (shot)
		{
			(release, impact) = (0, anchors.Num("flight"));
			settings = ReadShot(r, anchors);
		}
		else
		{
			(release, impact) = (anchors.Num("release"), anchors.Num("impact"));
			if (release <= ConvergenceStartMs || impact <= release)
				throw anchors.Fail("anchors must satisfy 80 < release < impact");
		}
		var limits = ReadLimits(r.At("limits"), shot);
		var layers = r.List("layers").Select(l => ReadLayer(l, palette, shot)).ToArray();
		if (layers.Length == 0 || layers.Select(l => l.Id).Distinct().Count() != layers.Length)
			throw r.Fail("layers must be non-empty with unique ids");
		var profile = new FxProfile
		{
			Element = r.Str("element"), ReleaseMs = release, ImpactMs = impact, Limits = limits, Palette = palette, Layers = layers,
			Shot = settings
		};
		foreach (var layer in layers)
		{
			profile.CheckPhase(layer, r);
			if (layer.Kind == FxKind.Distortion && layer.Params.Num("size") > limits.MaxDistortionPx)
				throw r.Fail($"distortion '{layer.Id}' exceeds max_distortion_px ({limits.MaxDistortionPx})");
		}
		if (profile.PeakParticles() > limits.MaxParticles)
			throw r.Fail($"simultaneous particles ({profile.PeakParticles()}) exceed max_particles ({limits.MaxParticles})");
		if (profile.PeakConcurrent(FxKind.Distortion) > limits.MaxDistortions)
			throw r.Fail($"simultaneous distortion layers exceed max_distortions ({limits.MaxDistortions})");
		if (!shot && layers.Count(l => l.Kind == FxKind.Light) == 0)
			throw r.Fail("at least one light layer is required");
		if (shot)
		{
			if (!layers.Any(l => l.Kind == FxKind.Bolt && l.Phase == FxPhase.Trajectory))
				throw r.Fail("a shot profile needs a bolt layer in the trajectory phase");
			double tail = layers.Where(l => l.Anchor is FxAnchor.Release or FxAnchor.Impact).Select(profile.AbsEnd).DefaultIfEmpty(0).Max();
			profile = profile.WithTail(Math.Max(0, tail - impact));
		}
		return profile;
	}

	private FxProfile WithTail(double tail)
	{
		var copy = (FxProfile)MemberwiseClone();
		copy.TailAfterImpactMs = tail;
		return copy;
	}

	private static ShotSettings ReadShot(VfxReader r, VfxReader anchors)
	{
		var motion = r.At("motion");
		var origin = r.At("origin");
		var timing = r.At("timing");
		double charge = anchors.Num("charge");
		if (charge <= 0 || charge > ShotMaxChargeMs || anchors.Num("flight") <= 0 || anchors.Num("flight") > ShotMaxFlightMs)
			throw anchors.Fail($"charge must be within (0, {ShotMaxChargeMs}] and flight within (0, {ShotMaxFlightMs}]");
		return new ShotSettings(charge, Within(timing, "ready_fade_ms", 1, 400), Within(timing, "stop_fade_ms", 1, ShotCancelMaxMs),
			Within(motion, "spacing_a", -0.9, 1.4), Within(motion, "adjacent_spacing_a", -0.9, 1.4), Within(motion, "adjacent_px", 0, 200),
			Within(motion, "arc_fraction", 0, 0.3), Within(motion, "arc_min", 0, 40), Within(motion, "arc_max", 0, 40),
			Within(motion, "grid_px", 0.5, 2), Within(origin, "muzzle_lift", 0, 1), Within(origin, "muzzle_forward_px", 0, 40),
			Within(origin, "contact_lift", 0, 1));
	}

	private static FxLimits ReadLimits(VfxReader l, bool shot)
	{
		float cap = Within(l, "additive_cap", 0.05, HardAdditiveCap);
		float flash = Within(l, "flash_cap", cap, HardFlashCap), reduced = Within(l, "reduced_cap", 0.05, Math.Min(cap, HardReducedCap));
		int[] steps = null;
		if (l.Has("shake_steps"))
		{
			steps = l.Nums("shake_steps").Select(v => (int)v).ToArray();
			if (steps.Length is < 1 or > 8 || steps.Any(v => v < 0 || v > HardShakePx))
				throw l.Fail($"shake_steps must hold 1-8 amplitudes within [0, {HardShakePx}]");
		}
		return new FxLimits(cap, flash, reduced, (int)Within(l, shot ? "max_instances" : "max_fireballs", 1, HardMaxFireballs),
			(int)Within(l, "max_particles", 1, HardMaxParticles),
			(int)Within(l, "max_distortions", 0, HardMaxDistortions), Within(l, "max_distortion_px", 8, HardMaxDistortionPx),
			Within(l, "shake_px", 0, HardShakePx), Within(l, "shake_grid_px", 0.5, 2), Within(l, "shake_ms", 1, HardShakeMs),
			Within(l, "hold_at_ms", 0, 200), Within(l, "hold_ms", 0, HardHoldMs), Within(l, "flash_reduced_scale", 0, HardFlashReducedScale),
			Within(l, "creature_light_share", 0, HardCreatureLightShare), steps);
	}

	private static float Within(VfxReader reader, string key, double min, double max)
	{
		double value = reader.Num(key);
		return value >= min - 1e-6 && value <= max + 1e-6 ? (float)value : throw reader.Fail($"{key} must be within [{min}, {max}]");
	}

	private static FxLayerSpec ReadLayer(VfxReader l, IReadOnlyDictionary<string, Color> palette, bool shot)
	{
		string id = l.Str("id");
		string role = l.Str("role").Trim();
		if (id.Length == 0 || role.Length < 8)
			throw l.Fail("id and a meaningful role are required");
		var kind = l.Str("kind") switch
		{
			"glow" => FxKind.Glow, "flash" => FxKind.Flash, "light" => FxKind.Light, "shockwave" => FxKind.Shockwave,
			"distortion" => FxKind.Distortion, "trail" => FxKind.Trail, "burst" => FxKind.Burst, "vortex" => FxKind.Vortex,
			"smoke" => FxKind.Smoke, "bolt" when shot => FxKind.Bolt, "wisp" when shot => FxKind.Wisp, _ => throw l.Fail("unknown kind")
		};
		var phase = l.Str("phase") switch
		{
			"convergence" => FxPhase.Convergence, "compression" => FxPhase.Compression, "release" => FxPhase.Release,
			"trajectory" => FxPhase.Trajectory, "impact" => FxPhase.Impact, "dissipation" => FxPhase.Dissipation,
			"cancel" => FxPhase.Cancel, "dissipated" => FxPhase.Dissipated,
			"ready" when shot => FxPhase.Ready, "charge" when shot => FxPhase.Charge, _ => throw l.Fail("unknown phase")
		};
		var anchor = l.Str("anchor") switch
		{
			"caster_clip_start" => FxAnchor.CasterClipStart, "release" => FxAnchor.Release, "impact" => FxAnchor.Impact,
			"cancel" => FxAnchor.Cancel, "dissipate" => FxAnchor.Dissipate,
			"ready" when shot => FxAnchor.Ready, "charge" when shot => FxAnchor.Charge, _ => throw l.Fail("unknown anchor")
		};
		var at = l.Str("at") switch
		{
			"caster" => FxAt.Caster, "head" => FxAt.Head, "target" => FxAt.Target, _ => throw l.Fail("unknown 'at'")
		};
		var reduced = l.Str("reduced_motion") switch
		{
			"off" => FxReducedMode.Off, "reduced" => FxReducedMode.Reduced, "keep" => FxReducedMode.Keep,
			_ => throw l.Fail("reduced_motion must be off, reduced or keep")
		};
		if (!FxTimeline.TryParseCurve(l.Str("curve"), out var curve))
			throw l.Fail("unknown curve");
		double start = l.Num("start_ms"), dur = l.Num("dur_ms");
		if (start < 0 || dur <= 0 || dur > 2000)
			throw l.Fail("start_ms must be >= 0 and dur_ms within (0, 2000]");
		if (kind is FxKind.Distortion or FxKind.Burst or FxKind.Wisp && reduced != FxReducedMode.Off)
			throw l.Fail("distortion, burst and wisp layers must declare reduced_motion 'off'");
		if (kind == FxKind.Bolt && reduced != FxReducedMode.Keep)
			throw l.Fail("bolt layers must declare reduced_motion 'keep'");
		var parameters = FxParams.Read(l.At("params"), palette);
		foreach (string key in Required[kind])
			if (!parameters.Has(key))
				throw l.At("params").Fail($"missing param '{key}' for kind {l.Str("kind")}");
		bool continuous = parameters.Int("continuous") > 0;
		if (kind == FxKind.Burst && (parameters.Num("life_min") <= 0 || parameters.Num("life_max") < parameters.Num("life_min") ||
			!continuous && parameters.Num("life_max") * 1000 > dur + 1e-6 || parameters.Int("count") < 1 || parameters.Str("shape") is not ("dot" or "streak")))
			throw l.At("params").Fail("burst needs 0 < life_min <= life_max <= dur_ms, count >= 1 and shape dot|streak");
		return new FxLayerSpec(id, phase, role, kind, anchor, at, start, dur, curve, reduced, parameters);
	}

	/// <summary>Cada fase tem uma janela em ms desde o clipe. Nada de impacto comeca antes da ancora de impacto.</summary>
	private void CheckPhase(FxLayerSpec layer, VfxReader where)
	{
		double abs = AnchorMs(layer.Anchor) + layer.StartMs, end = AnchorMs(layer.Anchor) + layer.EndMs;
		(FxAnchor Anchor, double Min, double Max) window = IsShot ? ShotWindow(layer) : layer.Phase switch
		{
			FxPhase.Convergence => (FxAnchor.CasterClipStart, ConvergenceStartMs, 330),
			FxPhase.Compression => (FxAnchor.CasterClipStart, 330, ReleaseMs),
			FxPhase.Release => (FxAnchor.Release, ReleaseMs, ImpactMs + 20),
			FxPhase.Trajectory => (FxAnchor.Release, ReleaseMs, ImpactMs),
			FxPhase.Impact => (FxAnchor.Impact, ImpactMs, 1200),
			FxPhase.Dissipation => (FxAnchor.Impact, 900, 1200),
			FxPhase.Cancel => (FxAnchor.Cancel, 0, CancelMaxMs),
			_ => (FxAnchor.Dissipate, 0, CancelMaxMs)
		};
		if (layer.Anchor != window.Anchor || abs < window.Min - 1e-6 || end > window.Max + 1e-6)
			throw where.Fail($"layer '{layer.Id}' ({layer.Phase}) must anchor on {window.Anchor} within [{window.Min}, {window.Max}] ms, got {abs}..{end}");
	}

	/// <summary>Janelas do schema de disparos fisicos (ms absolutos; a soltura e o zero, o impacto e o voo nominal).</summary>
	private (FxAnchor, double, double) ShotWindow(FxLayerSpec layer) => layer.Phase switch
	{
		FxPhase.Ready => (FxAnchor.Ready, -ChargeMs, -ChargeMs + 2000),
		FxPhase.Charge => (FxAnchor.Charge, -ChargeMs, 0),
		FxPhase.Release => (FxAnchor.Release, 0, ImpactMs + 20),
		FxPhase.Trajectory => (FxAnchor.Release, 0, ImpactMs),
		FxPhase.Impact => (FxAnchor.Impact, ImpactMs, ImpactMs + 600),
		FxPhase.Dissipation => (FxAnchor.Impact, ImpactMs, ImpactMs + 600),
		FxPhase.Cancel => (FxAnchor.Cancel, 0, ShotCancelMaxMs),
		FxPhase.Dissipated => (FxAnchor.Dissipate, 0, ShotCancelMaxMs),
		_ => (FxAnchor.Release, 0, 0)
	};
}
