using Godot;

/// <summary>Texturas, shaders e nomes de uniforms compartilhados. Tudo procedural: nenhum asset de imagem novo.</summary>
internal static class FxAssets
{
	public const int LightTextureSize = 128;
	private const string ShaderRoot = "res://art/vfx/shaders";
	private static readonly Dictionary<string, Shader> Shaders = [];
	private static Texture2D white, dot, streak, light;

	public static Texture2D White => white ??= Make(32, 32, (_, _) => 1f);
	/// <summary>Ponto macio para particulas redondas (brasas).</summary>
	public static Texture2D Dot => dot ??= Make(16, 16, (x, y) => Soft(MathF.Sqrt(x * x + y * y)));
	/// <summary>Elipse vertical estreita para fagulhas alongadas, alinhadas a velocidade.</summary>
	public static Texture2D Streak => streak ??= Make(8, 32, (x, y) => Soft(MathF.Sqrt(x * x * 4 + y * y / 4)));

	/// <summary>Luz radial com queda suave, para o PointLight2D (raio total = metade da textura).</summary>
	public static Texture2D Light => light ??= new GradientTexture2D
	{
		Width = LightTextureSize, Height = LightTextureSize, Fill = GradientTexture2D.FillEnum.Radial,
		FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
		Gradient = new Gradient
		{
			Offsets = [0f, 0.35f, 0.7f, 1f],
			Colors = [Colors.White, new Color(0.55f, 0.55f, 0.55f), new Color(0.15f, 0.15f, 0.15f), Colors.Black]
		}
	};

	public static Shader Shader(string name)
	{
		if (!Shaders.TryGetValue(name, out var shader))
			Shaders[name] = shader = GD.Load<Shader>($"{ShaderRoot}/{name}.gdshader") ??
				throw new InvalidOperationException($"Missing FX shader '{name}'.");
		return shader;
	}

	private static float Soft(float r)
	{
		float s = 1 - r;
		return s <= 0 ? 0 : s * s * (3 - 2 * s);
	}

	/// <summary>Gera uma textura branca com alfa f(x, y), x e y normalizados em [-1, 1].</summary>
	private static Texture2D Make(int width, int height, Func<float, float, float> alpha)
	{
		var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
		for (int y = 0; y < height; y++)
			for (int x = 0; x < width; x++)
				image.SetPixel(x, y, new Color(1, 1, 1, Math.Clamp(alpha((x + 0.5f) / width * 2 - 1, (y + 0.5f) / height * 2 - 1), 0, 1)));
		return ImageTexture.CreateFromImage(image);
	}
}

/// <summary>Nomes de uniforms pre-alocados: evita criar um StringName por quadro.</summary>
internal static class FxUniform
{
	public static readonly StringName Intensity = "intensity", Time = "time", Seed = "seed", Cap = "cap", Progress = "progress",
		CoreColor = "core_color", EdgeColor = "edge_color", CoreSize = "core_size", Falloff = "falloff", Flicker = "flicker",
		Spin = "spin", Arms = "arms", Twist = "twist", Thickness = "thickness", Dissolve = "dissolve", Strength = "strength",
		Amount = "amount", RimColor = "rim_color", SmokeColor = "smoke_color", ArcHalf = "arc_half", ArcDir = "arc_dir", Crisp = "crisp", CoreFrac = "core_frac";
}
