using Godot;

internal enum VfxBlend { Normal, Additive, Translucent }

/// <summary>Manifesto <c>animation.json</c> de uma parte do VFX: quadros, tempos, alfas, camada, gatilho e âncoras.</summary>
internal sealed class VfxPartManifest
{
	private static readonly string[] TriggerEvents = ["caster_clip_start", "visual_fireball_release", "projectile_hit"];
	private static readonly string[] AnchorSpaces = ["caster_native", "target_native", "projectile"];
	private static readonly string[] Layers = ["ground", "attach_caster", "attach_target", "air"];
	private double[] starts;

	public string Name { get; private init; }
	public Vector2 FrameSize { get; private init; }
	public Vector2 Pivot { get; private init; }
	public bool Loop { get; private init; }
	public string[] FrameFiles { get; private init; }
	public double[] DurationsMs { get; private init; }
	public double[] Alpha { get; private init; }
	public VfxBlend Blend { get; private init; }
	public string Layer { get; private init; }
	public string TriggerEvent { get; private init; }
	public double TriggerOffsetMs { get; private init; }
	public string AnchorSpace { get; private init; }
	public Vector2[] AnchorPoints { get; private init; }
	public Texture2D[] Textures { get; private set; }
	public double DurationMs => starts[^1] + DurationsMs[^1];

	public static VfxPartManifest Parse(string json, string source)
	{
		var r = VfxReader.Root(json, source);
		var files = r.Strs("frame_files");
		var durations = r.Nums("durations_ms");
		var alpha = r.Nums("modulate_alpha");
		if (files.Length == 0 || durations.Length != files.Length || alpha.Length != files.Length)
			throw r.Fail("frame_files, durations_ms and modulate_alpha must have the same non-zero length");
		if (durations.Any(d => !(d > 0)) || alpha.Any(a => !(a >= 0 && a <= 1)))
			throw r.Fail("durations_ms must be positive and modulate_alpha within [0, 1]");

		var blend = r.Str("blend") switch
		{
			"normal" => VfxBlend.Normal,
			"additive" => VfxBlend.Additive,
			"translucent" => VfxBlend.Translucent,
			var other => throw r.Fail($"unknown blend '{other}'")
		};
		var layer = r.Str("layer");
		if (Array.IndexOf(Layers, layer) < 0)
			throw r.Fail($"unknown layer '{layer}'");

		var trigger = r.At("trigger");
		string triggerEvent = trigger.Str("event");
		double offset = trigger.Num("offset_ms");
		if (Array.IndexOf(TriggerEvents, triggerEvent) < 0 || offset < 0)
			throw trigger.Fail("unknown event or negative offset_ms");

		var anchor = r.At("anchor");
		string space = anchor.Str("space");
		if (Array.IndexOf(AnchorSpaces, space) < 0)
			throw anchor.Fail($"unknown space '{space}'");
		var points = anchor.Has("points") ? anchor.Vecs("points") : [anchor.Vec("point")];
		if (points.Length != 1 && points.Length != files.Length)
			throw anchor.Fail("points must have one entry or one per frame");

		var starts = new double[durations.Length];
		for (int i = 1; i < starts.Length; i++)
			starts[i] = starts[i - 1] + durations[i - 1];
		return new VfxPartManifest
		{
			Name = r.Str("name"), FrameSize = r.Vec("frame_size"), Pivot = r.Vec("pivot"), Loop = r.Bool("loop"),
			FrameFiles = files, DurationsMs = durations, Alpha = alpha, Blend = blend, Layer = layer,
			TriggerEvent = triggerEvent, TriggerOffsetMs = offset, AnchorSpace = space, AnchorPoints = points, starts = starts
		};
	}

	/// <summary>Carrega os quadros listados em <c>frame_files</c> e confere o tamanho de cada textura.</summary>
	public void LoadTextures(string directory)
	{
		Textures = [.. FrameFiles.Select(file => LoadTexture($"{directory}/{file}", FrameSize))];
	}

	public static Texture2D LoadTexture(string path, Vector2 expectedSize)
	{
		var texture = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : null;
		if (texture == null)
			throw new InvalidOperationException($"Missing VFX texture '{path}'.");
		if (new Vector2(texture.GetWidth(), texture.GetHeight()) != expectedSize)
			throw new InvalidOperationException($"VFX texture '{path}' does not match frame_size.");
		return texture;
	}

	/// <summary>Índice do quadro no instante dado, ou -1 quando a animação sem laço já terminou.</summary>
	public int FrameAt(double ms)
	{
		if (ms < 0)
			return -1;
		if (Loop)
			ms %= DurationMs;
		else if (ms >= DurationMs)
			return -1;
		int frame = 0;
		while (frame + 1 < starts.Length && ms >= starts[frame + 1])
			frame++;
		return frame;
	}

	public Vector2 AnchorFor(int frame) => AnchorPoints.Length == 1 ? AnchorPoints[0] : AnchorPoints[frame];
}
