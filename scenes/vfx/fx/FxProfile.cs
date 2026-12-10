using System.Text.Json;
using Godot;

internal enum FxKind { Glow, Flash, Light, Shockwave, Distortion, Trail, Burst, Vortex, Smoke }
/// <summary>Evento da simulacao que ancora o tempo da camada. Cancel e Dissipate cobrem as versoes curtas.</summary>
internal enum FxAnchor { CasterClipStart, Release, Impact, Cancel, Dissipate }
/// <summary>Onde a camada fica: na mao do conjurador, na cabeca do projetil ou no alvo.</summary>
internal enum FxAt { Caster, Head, Target }
internal enum FxReducedMode { Off, Reduced, Keep }
internal enum FxPhase { Convergence, Compression, Release, Trajectory, Impact, Dissipation, Cancel, Dissipated }

/// <summary>Limites declarados em <c>limits</c>. Cada valor tem um teto fixo no codigo (<see cref="FxProfile"/>).</summary>
/// <param name="AdditiveCap">Teto de alfa das camadas de render moderno (aprovado em 0,60).</param>
/// <param name="FlashCap">Teto do flash, valido por no maximo 1 quadro (0,75). Depois vale AdditiveCap.</param>
/// <param name="ReducedCap">Teto global em ReducedMotion (0,45).</param>
/// <param name="ShakePx">Amplitude do tremor em pixels nativos inteiros; <paramref name="ShakeGridPx"/> converte para local.</param>
/// <param name="CreatureLightShare">Fracao da energia da luz do chao aplicada as criaturas (no maximo 0,5).</param>
internal readonly record struct FxLimits(float AdditiveCap, float FlashCap, float ReducedCap, int MaxFireballs, int MaxParticles,
	int MaxDistortions, float MaxDistortionPx, float ShakePx, float ShakeGridPx, double ShakeMs, double HoldAtMs, double HoldMs,
	float FlashReducedScale, float CreatureLightShare);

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
	public const float HardAdditiveCap = 0.60f, HardFlashCap = 0.75f, HardReducedCap = 0.45f, HardCreatureLightShare = 0.5f;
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
		[FxKind.Smoke] = ["size_from", "size_to", "intensity", "color_rim", "color_smoke"]
	};

	public string Element { get; private init; }
	public double ReleaseMs { get; private init; }
	public double ImpactMs { get; private init; }
	public FxLimits Limits { get; private init; }
	public IReadOnlyDictionary<string, Color> Palette { get; private init; }
	public FxLayerSpec[] Layers { get; private init; }

	/// <summary>Instante absoluto (ms desde o inicio do clipe) do evento-ancora. Cancel e Dissipate dependem do jogo: 0.</summary>
	public double AnchorMs(FxAnchor anchor) => anchor switch
	{
		FxAnchor.Release => ReleaseMs,
		FxAnchor.Impact => ImpactMs,
		_ => 0
	};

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
			int sum = bursts.Where(b => t >= AnchorMs(b.Anchor) + b.StartMs && t < AnchorMs(b.Anchor) + b.EndMs).Sum(b => b.Params.Int("count"));
			peak = Math.Max(peak, sum);
		}
		return peak;
	}

	/// <summary>Maior numero de camadas de um tipo ativas ao mesmo tempo (tempo absoluto, sem o hitstop).</summary>
	public int PeakConcurrent(FxKind kind)
	{
		var layers = Layers.Where(l => l.Kind == kind).ToArray();
		return layers.Select(probe => AnchorMs(probe.Anchor) + probe.StartMs)
			.Select(t => layers.Count(l => t >= AnchorMs(l.Anchor) + l.StartMs && t < AnchorMs(l.Anchor) + l.EndMs)).DefaultIfEmpty(0).Max();
	}

	public static FxProfile Parse(string json, string source)
	{
		var r = VfxReader.Root(json, source);
		if (r.Str("schema") != Schema)
			throw r.Fail($"schema must be '{Schema}'");
		var palette = new Dictionary<string, Color>();
		var paletteReader = r.At("palette");
		foreach (var property in paletteReader.Raw.EnumerateObject())
		{
			string hex = paletteReader.Str(property.Name);
			palette[property.Name] = Color.HtmlIsValid(hex) ? new Color(hex) : throw paletteReader.Fail($"invalid color '{hex}'");
		}
		var anchors = r.At("anchors_ms");
		double release = anchors.Num("release"), impact = anchors.Num("impact");
		if (release <= ConvergenceStartMs || impact <= release)
			throw anchors.Fail("anchors must satisfy 80 < release < impact");
		var limits = ReadLimits(r.At("limits"));
		var layers = r.List("layers").Select(l => ReadLayer(l, palette)).ToArray();
		if (layers.Length == 0 || layers.Select(l => l.Id).Distinct().Count() != layers.Length)
			throw r.Fail("layers must be non-empty with unique ids");
		var profile = new FxProfile
		{
			Element = r.Str("element"), ReleaseMs = release, ImpactMs = impact, Limits = limits, Palette = palette, Layers = layers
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
		if (layers.Count(l => l.Kind == FxKind.Light) == 0)
			throw r.Fail("at least one light layer is required");
		return profile;
	}

	private static FxLimits ReadLimits(VfxReader l)
	{
		float cap = Within(l, "additive_cap", 0.05, HardAdditiveCap);
		float flash = Within(l, "flash_cap", cap, HardFlashCap), reduced = Within(l, "reduced_cap", 0.05, Math.Min(cap, HardReducedCap));
		return new FxLimits(cap, flash, reduced, (int)Within(l, "max_fireballs", 1, HardMaxFireballs), (int)Within(l, "max_particles", 1, HardMaxParticles),
			(int)Within(l, "max_distortions", 0, HardMaxDistortions), Within(l, "max_distortion_px", 8, HardMaxDistortionPx),
			Within(l, "shake_px", 0, HardShakePx), Within(l, "shake_grid_px", 0.5, 2), Within(l, "shake_ms", 1, HardShakeMs),
			Within(l, "hold_at_ms", 0, 200), Within(l, "hold_ms", 0, HardHoldMs), Within(l, "flash_reduced_scale", 0, HardFlashReducedScale),
			Within(l, "creature_light_share", 0, HardCreatureLightShare));
	}

	private static float Within(VfxReader reader, string key, double min, double max)
	{
		double value = reader.Num(key);
		return value >= min - 1e-6 && value <= max + 1e-6 ? (float)value : throw reader.Fail($"{key} must be within [{min}, {max}]");
	}

	private static FxLayerSpec ReadLayer(VfxReader l, IReadOnlyDictionary<string, Color> palette)
	{
		string id = l.Str("id");
		string role = l.Str("role").Trim();
		if (id.Length == 0 || role.Length < 8)
			throw l.Fail("id and a meaningful role are required");
		var kind = l.Str("kind") switch
		{
			"glow" => FxKind.Glow, "flash" => FxKind.Flash, "light" => FxKind.Light, "shockwave" => FxKind.Shockwave,
			"distortion" => FxKind.Distortion, "trail" => FxKind.Trail, "burst" => FxKind.Burst, "vortex" => FxKind.Vortex,
			"smoke" => FxKind.Smoke, _ => throw l.Fail("unknown kind")
		};
		var phase = l.Str("phase") switch
		{
			"convergence" => FxPhase.Convergence, "compression" => FxPhase.Compression, "release" => FxPhase.Release,
			"trajectory" => FxPhase.Trajectory, "impact" => FxPhase.Impact, "dissipation" => FxPhase.Dissipation,
			"cancel" => FxPhase.Cancel, "dissipated" => FxPhase.Dissipated, _ => throw l.Fail("unknown phase")
		};
		var anchor = l.Str("anchor") switch
		{
			"caster_clip_start" => FxAnchor.CasterClipStart, "release" => FxAnchor.Release, "impact" => FxAnchor.Impact,
			"cancel" => FxAnchor.Cancel, "dissipate" => FxAnchor.Dissipate, _ => throw l.Fail("unknown anchor")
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
		if (kind is FxKind.Distortion or FxKind.Burst && reduced != FxReducedMode.Off)
			throw l.Fail("distortion and burst layers must declare reduced_motion 'off'");
		var parameters = FxParams.Read(l.At("params"), palette);
		foreach (string key in Required[kind])
			if (!parameters.Has(key))
				throw l.At("params").Fail($"missing param '{key}' for kind {l.Str("kind")}");
		if (kind == FxKind.Burst && (parameters.Num("life_min") <= 0 || parameters.Num("life_max") < parameters.Num("life_min") ||
			parameters.Num("life_max") * 1000 > dur + 1e-6 || parameters.Int("count") < 1 || parameters.Str("shape") is not ("dot" or "streak")))
			throw l.At("params").Fail("burst needs 0 < life_min <= life_max <= dur_ms, count >= 1 and shape dot|streak");
		return new FxLayerSpec(id, phase, role, kind, anchor, at, start, dur, curve, reduced, parameters);
	}

	/// <summary>Cada fase tem uma janela em ms desde o clipe. Nada de impacto comeca antes da ancora de impacto.</summary>
	private void CheckPhase(FxLayerSpec layer, VfxReader where)
	{
		double abs = AnchorMs(layer.Anchor) + layer.StartMs, end = AnchorMs(layer.Anchor) + layer.EndMs;
		(FxAnchor Anchor, double Min, double Max) window = layer.Phase switch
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
}
