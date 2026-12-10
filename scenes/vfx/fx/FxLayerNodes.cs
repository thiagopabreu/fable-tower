using Godot;

/// <summary>Dados do quadro entregues a uma camada ativa. Posicao ja resolvida (mao, cabeca ou alvo).</summary>
internal readonly record struct FxFrame(Vector2 Position, Vector2 Direction, float Distance, FxSample Sample, FxMode Mode, float Fade,
	float FlashScale, float Time, float Seed, int SeedInt, FxBudgetPlan Plan, bool Reduced = false, Vector2 TowardCaster = default);

/// <summary>Componente fino de uma camada: guarda os nos da Godot e aplica o quadro. Sem regra de combate.</summary>
internal abstract class FxLayerNode(FxLayerSpec spec, FxLimits limits)
{
	public FxLayerSpec Spec { get; } = spec;
	public bool Shown { get; protected set; }
	protected FxLimits Limits { get; } = limits;
	protected FxParams P => Spec.Params;
	public abstract void Show(in FxFrame frame);
	public abstract void Hide();
	/// <summary>Teto de alfa aditivo do quadro: AdditiveCap, FlashCap no 1o quadro do flash, ReducedCap em ReducedMotion.</summary>
	protected float Cap(in FxFrame f) => FxPresentation.Cap(Limits, Spec.Kind, f.Sample.Raw * Spec.DurMs, f.Reduced);
	protected static float Lerp(float a, float b, float t) => a + (b - a) * t;
}

/// <summary>Base dos efeitos de Sprite2D com shader aditivo ou de mistura (glow, flash, vortice, onda, fumaca).</summary>
internal abstract class FxSpriteLayer : FxLayerNode
{
	protected readonly Sprite2D Sprite;
	protected readonly ShaderMaterial Material;

	protected FxSpriteLayer(FxLayerSpec spec, FxLimits limits, Node parent, string shader) : base(spec, limits)
	{
		Material = new ShaderMaterial { Shader = FxAssets.Shader(shader) };
		Sprite = new Sprite2D { Texture = FxAssets.White, Material = Material, Visible = false, Name = spec.Id };
		parent.AddChild(Sprite);
		Material.SetShaderParameter(FxUniform.Cap, limits.AdditiveCap);
		if (P.Has("color_core"))
		{
			Material.SetShaderParameter(FxUniform.CoreColor, P.Col("color_core", Colors.White));
			Material.SetShaderParameter(FxUniform.EdgeColor, P.Col("color_edge", Colors.White));
		}
	}

	protected void Place(in FxFrame f, float size, float aspect, float yOffset = 0)
	{
		Sprite.Position = f.Position + new Vector2(0, yOffset);
		Sprite.Scale = new Vector2(size / 32f, size * aspect / 32f);
		Sprite.Visible = Shown = true;
		Material.SetShaderParameter(FxUniform.Time, f.Time);
		Material.SetShaderParameter(FxUniform.Seed, f.Seed);
		Material.SetShaderParameter(FxUniform.Cap, Cap(f));
	}

	public override void Hide()
	{
		if (!Shown)
			return;
		Sprite.Visible = Shown = false;
	}
}

/// <summary>Brilho (bloom falso) e flash: nucleo incandescente e borda dissipada. O flash usa a escala do ReducedMotion.</summary>
internal sealed class FxGlowLayer(FxLayerSpec spec, FxLimits limits, Node parent) : FxSpriteLayer(spec, limits, parent, "fx_glow")
{
	public override void Show(in FxFrame f)
	{
		float e = f.Sample.Eased;
		bool full = f.Mode == FxMode.Full;
		float intensity = Lerp(P.Num("intensity_from"), P.Num("intensity_to"), e) * f.Fade;
		if (Spec.Kind == FxKind.Flash || P.Has("flash_scaled"))
			intensity *= f.FlashScale;
		float pulses = P.Num("pulses");
		if (full && pulses > 0)
			intensity *= 0.78f + 0.22f * MathF.Sin(MathF.Tau * pulses * f.Sample.Raw * f.Sample.Raw);
		Material.SetShaderParameter(FxUniform.Intensity, intensity);
		Material.SetShaderParameter(FxUniform.CoreSize, P.Num("core", 0.3f));
		Material.SetShaderParameter(FxUniform.Falloff, P.Num("falloff", 2f));
		Material.SetShaderParameter(FxUniform.Flicker, full ? P.Num("flicker", 0.25f) : 0f);
		// O deslocamento em direcao ao conjurador mantem o flash do impacto longe do capuz e do rosto do alvo.
		Place(f with { Position = f.Position + f.TowardCaster * P.Num("offset_caster") }, Lerp(P.Num("size_from"), P.Num("size_to"), e), P.Num("aspect", 1f));
	}
}

/// <summary>Vortice de ruido que se fecha. Simplificado (ReducedMotion): quadro estatico, sem giro nem encolhimento.</summary>
internal sealed class FxVortexLayer(FxLayerSpec spec, FxLimits limits, Node parent) : FxSpriteLayer(spec, limits, parent, "fx_vortex")
{
	public override void Show(in FxFrame f)
	{
		bool full = f.Mode == FxMode.Full;
		float e = full ? f.Sample.Eased : 0.6f;
		Material.SetShaderParameter(FxUniform.Intensity, Lerp(P.Num("intensity_from"), P.Num("intensity_to"), e) * f.Fade * (full ? 1 : 0.6f));
		Material.SetShaderParameter(FxUniform.Spin, P.Num("spin", 3f) * (full ? 1 : 0));
		Material.SetShaderParameter(FxUniform.Arms, P.Num("arms", 3f));
		Material.SetShaderParameter(FxUniform.Twist, P.Num("twist", 5f));
		Place(f, Lerp(P.Num("size_from"), P.Num("size_to"), e), 1f);
	}
}

/// <summary>Anel de pressao em expansao. Fica oculto em ReducedMotion (declarado no JSON).</summary>
internal sealed class FxShockwaveLayer(FxLayerSpec spec, FxLimits limits, Node parent) : FxSpriteLayer(spec, limits, parent, "fx_shockwave")
{
	public override void Show(in FxFrame f)
	{
		bool full = f.Mode == FxMode.Full;
		// Simplificado (ReducedMotion): um unico quadro estatico e fraco, sem expansao.
		if (!full && f.Sample.Raw * Spec.DurMs > FxPresentation.FlashPeakMs + 4)
		{
			Hide();
			return;
		}
		float e = full ? f.Sample.Eased : 0.55f;
		Material.SetShaderParameter(FxUniform.Progress, e);
		Material.SetShaderParameter(FxUniform.Thickness, P.Num("thickness", 0.14f));
		Material.SetShaderParameter(FxUniform.Intensity, P.Num("intensity", 1f) * f.Fade * (full ? 1 : 0.4f));
		Place(f, Lerp(P.Num("size_from"), P.Num("size_to"), e), P.Num("aspect", 1f));
	}
}

/// <summary>Fumaca que dissolve por ruido, com brasa na borda. Mistura normal.</summary>
internal sealed class FxSmokeLayer : FxSpriteLayer
{
	public FxSmokeLayer(FxLayerSpec spec, FxLimits limits, Node parent) : base(spec, limits, parent, "fx_dissolve")
	{
		Material.SetShaderParameter(FxUniform.RimColor, P.Col("color_rim", Colors.White));
		Material.SetShaderParameter(FxUniform.SmokeColor, P.Col("color_smoke", Colors.Gray));
	}

	public override void Show(in FxFrame f)
	{
		float e = f.Sample.Eased;
		Material.SetShaderParameter(FxUniform.Progress, e);
		Material.SetShaderParameter(FxUniform.Intensity, P.Num("intensity", 0.8f) * f.Fade);
		Place(f, Lerp(P.Num("size_from"), P.Num("size_to"), e), 1f, -P.Num("rise_px") * e);
	}
}

/// <summary>Rastro de energia: Line2D curva e ondulante atras da cabeca, com shader de dissolucao. Estatico se simplificado.</summary>
internal sealed class FxTrailLayer : FxLayerNode
{
	private readonly Line2D line;
	private readonly ShaderMaterial material;
	private readonly int points;

	public FxTrailLayer(FxLayerSpec spec, FxLimits limits, Node parent) : base(spec, limits)
	{
		points = Math.Clamp(P.Int("points", 16), 4, 32);
		material = new ShaderMaterial { Shader = FxAssets.Shader("fx_trail") };
		var taper = new Curve();
		taper.AddPoint(new Vector2(0, 1));
		taper.AddPoint(new Vector2(1, Math.Max(0.05f, P.Num("width_to") / Math.Max(1f, P.Num("width_from")))));
		line = new Line2D
		{
			Width = P.Num("width_from"), WidthCurve = taper, Texture = FxAssets.White, TextureMode = Line2D.LineTextureMode.Stretch,
			BeginCapMode = Line2D.LineCapMode.Round, EndCapMode = Line2D.LineCapMode.Round, JointMode = Line2D.LineJointMode.Round,
			Material = material, Visible = false, Name = spec.Id
		};
		for (int i = 0; i < points; i++)
			line.AddPoint(Vector2.Zero);
		parent.AddChild(line);
		material.SetShaderParameter(FxUniform.Cap, limits.AdditiveCap);
		material.SetShaderParameter(FxUniform.CoreColor, P.Col("color_core", Colors.White));
		material.SetShaderParameter(FxUniform.EdgeColor, P.Col("color_edge", Colors.White));
	}

	public override void Show(in FxFrame f)
	{
		bool full = f.Mode == FxMode.Full;
		float length = Math.Min(P.Num("length_max"), f.Distance);
		if (length < 2)
		{
			Hide();
			return;
		}
		var side = new Vector2(-f.Direction.Y, f.Direction.X);
		float amplitude = full ? P.Num("undulation") : 0;
		for (int i = 0; i < points; i++)
		{
			float u = i / (points - 1f);
			float wave = MathF.Sin(f.Time * 9f + u * 7f + f.Seed) * amplitude * u;
			line.SetPointPosition(i, f.Position - f.Direction * (u * length) + side * wave);
		}
		material.SetShaderParameter(FxUniform.Dissolve, full ? Lerp(P.Num("dissolve_from"), P.Num("dissolve_to", 0.15f), f.Sample.Eased) : 0.1f);
		material.SetShaderParameter(FxUniform.Intensity, P.Num("intensity", 1f) * f.Fade);
		material.SetShaderParameter(FxUniform.Time, full ? f.Time : 0f);
		material.SetShaderParameter(FxUniform.Seed, f.Seed);
		material.SetShaderParameter(FxUniform.Cap, Cap(f));
		line.Visible = Shown = true;
	}

	public override void Hide()
	{
		if (!Shown)
			return;
		line.Visible = Shown = false;
	}
}

/// <summary>Rajada de particulas (CpuParticles2D pre-criado, reiniciado uma vez por disparo). Sem alocacao por quadro.</summary>
internal sealed class FxBurstLayer : FxLayerNode
{
	private readonly CpuParticles2D particles;
	private readonly int baseCount;
	private bool fired;

	public FxBurstLayer(FxLayerSpec spec, FxLimits limits, Node parent) : base(spec, limits)
	{
		bool streak = P.Str("shape") == "streak";
		float intensity = Math.Min(P.Num("intensity", 1f), limits.AdditiveCap);
		var a = P.Col("color_a", Colors.White);
		var b = P.Col("color_b", Colors.White);
		var shrink = new Curve();
		shrink.AddPoint(new Vector2(0, 1));
		shrink.AddPoint(new Vector2(1, 0.15f));
		baseCount = P.Int("count");
		float radial = P.Num("radial_accel");
		float direction = Mathf.DegToRad(P.Num("direction_deg"));
		particles = new CpuParticles2D
		{
			Name = spec.Id, Visible = false, Emitting = false, OneShot = true, LocalCoords = false, Amount = baseCount,
			Lifetime = P.Num("life_max"), LifetimeRandomness = 1 - P.Num("life_min") / P.Num("life_max"),
			Explosiveness = P.Num("explosiveness", 1f), Randomness = 1f, Texture = streak ? FxAssets.Streak : FxAssets.Dot,
			Direction = new Vector2(MathF.Cos(direction), MathF.Sin(direction)), Spread = P.Num("spread_deg", 180f),
			Gravity = new Vector2(0, P.Num("gravity_y")), InitialVelocityMin = P.Num("speed_min"), InitialVelocityMax = P.Num("speed_max"),
			DampingMin = P.Num("damping") * 0.7f, DampingMax = P.Num("damping"),
			RadialAccelMin = radial * 1.2f, RadialAccelMax = radial * 0.85f,
			TangentialAccelMin = P.Num("tangential_accel") * 0.5f, TangentialAccelMax = P.Num("tangential_accel"),
			ScaleAmountMin = P.Num("size_min"), ScaleAmountMax = P.Num("size_max"), ScaleAmountCurve = shrink,
			ColorRamp = new Gradient
			{
				Offsets = [0f, 0.55f, 1f],
				Colors = [new Color(a, intensity), new Color(b, intensity * 0.8f), new Color(b, 0f)]
			},
			Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }, UseFixedSeed = true
		};
		float emit = P.Num("emit_radius");
		if (emit > 0)
		{
			particles.EmissionShape = CpuParticles2D.EmissionShapeEnum.SphereSurface;
			particles.EmissionSphereRadius = emit;
		}
		particles.SetParticleFlag(CpuParticles2D.ParticleFlags.AlignYToVelocity, streak);
		parent.AddChild(particles);
	}

	public override void Show(in FxFrame f)
	{
		if (fired)
			return;
		fired = Shown = true;
		particles.Position = f.Position;
		particles.Amount = FxBudget.ScaledCount(baseCount, f.Plan.ParticleScale);
		particles.Seed = (uint)(f.SeedInt + 1);
		particles.Visible = true;
		particles.Restart();
		particles.Emitting = true;
	}

	public override void Hide()
	{
		if (!fired && !Shown)
			return;
		fired = Shown = false;
		particles.Emitting = false;
		particles.Visible = false;
	}
}

/// <summary>
/// Luz do fireball: duas PointLight2D por conjuracao, uma para o chao (mascara 4, energia cheia) e outra para as criaturas
/// (mascara 8, no maximo CreatureLightShare = 50% da energia do chao). As camadas de luz ativas se oferecem a cada quadro e
/// vence a mais forte (nao soma). Barras, HUD, camadas aditivas e de FX ficam fora das duas mascaras. Sem sombra.
/// </summary>
internal sealed class FxLightPulse
{
	public const int FloorMask = 4, CreatureMask = 8, LightMask = FloorMask;
	private readonly PointLight2D floor, creatures;
	private readonly float creatureShare;
	private float energy, radius;
	private Vector2 position;
	private Color color;

	public FxLightPulse(Node parent, float creatureShare)
	{
		this.creatureShare = creatureShare;
		floor = Make(parent, "FxLightFloor", FloorMask);
		creatures = Make(parent, "FxLightCreatures", CreatureMask);
	}

	private static PointLight2D Make(Node parent, string name, int mask)
	{
		var light = new PointLight2D
		{
			Texture = FxAssets.Light, Name = name, Visible = false, ShadowEnabled = false, RangeItemCullMask = mask,
			BlendMode = Light2D.BlendModeEnum.Add
		};
		parent.AddChild(light);
		return light;
	}

	public bool Visible => floor.Visible;
	public float Energy => floor.Energy;
	public float CreatureEnergy => creatures.Energy;
	public int CullMask => floor.RangeItemCullMask;
	public int CreatureCullMask => creatures.RangeItemCullMask;

	public void Begin() => energy = 0;

	public void Offer(float offeredEnergy, float offeredRadius, Color offeredColor, Vector2 at)
	{
		if (offeredEnergy <= energy)
			return;
		(energy, radius, color, position) = (offeredEnergy, offeredRadius, offeredColor, at);
	}

	private void Apply(PointLight2D light, float share)
	{
		light.Energy = energy * share;
		light.Color = color;
		light.Position = position;
		light.TextureScale = radius * 2 / FxAssets.LightTextureSize;
	}

	public void Commit()
	{
		bool lit = energy > 0.002f;
		if (lit)
		{
			Apply(floor, 1f);
			Apply(creatures, creatureShare);
		}
		if (floor.Visible != lit)
			floor.Visible = creatures.Visible = lit;
	}
}

internal sealed class FxLightLayer(FxLayerSpec spec, FxLimits limits, FxLightPulse pulse) : FxLayerNode(spec, limits)
{
	public override void Show(in FxFrame f)
	{
		float e = f.Mode == FxMode.Full ? f.Sample.Eased : 0.5f;
		float raw = f.Sample.Raw;
		// Simplificado (ReducedMotion): patamar constante com subida e descida suaves, sem pico nem pulso.
		float plateau = f.Mode == FxMode.Full ? 1f : Math.Min(1f, Math.Min(raw, 1 - raw) / 0.2f);
		float reducedScale = f.Reduced ? P.Num("reduced_scale", 1f) : 1f;
		pulse.Offer(Lerp(P.Num("energy_from"), P.Num("energy_to"), e) * plateau * f.Fade * reducedScale, Lerp(P.Num("radius_from"), P.Num("radius_to"), e),
			P.Col("color", Colors.White), f.Position);
		Shown = true;
	}

	public override void Hide() => Shown = false;
}

/// <summary>
/// Distorcao de calor compartilhada (no maximo uma no jogo todo): Sprite2D com hint_screen_texture, area desenhada limitada
/// a um quadrado pequeno (ate max_distortion_px). Um BackBufferCopy em modo Rect limitaria tambem a copia da tela, mas no
/// gl_compatibility 4.7.2 ele deixou regioes pretas no efeito (testado em Rect e Viewport); sem o no, o renderer copia a tela
/// sozinho so enquanto este sprite esta visivel.
/// </summary>
internal sealed class FxDistortion
{
	private readonly Sprite2D sprite;
	private readonly ShaderMaterial material = new() { Shader = FxAssets.Shader("fx_distortion") };
	private readonly float maxPx;
	private bool offered;

	public FxDistortion(Node parent, in FxLimits limits)
	{
		maxPx = limits.MaxDistortionPx;
		sprite = new Sprite2D { Name = "FxDistortion", Texture = FxAssets.White, Material = material, Visible = false };
		parent.AddChild(sprite);
	}

	public bool Visible => sprite.Visible;
	public float SizePx => sprite.Scale.X * 32;

	public void Begin() => offered = false;

	/// <summary>Primeiro a pedir no quadro vence; os demais sao descartados (limite global de 1).</summary>
	public bool Offer(Vector2 at, float size, float strength, float amount, float time, float seed)
	{
		if (offered)
			return false;
		offered = true;
		size = Math.Min(size, maxPx);
		sprite.Position = at;
		sprite.Scale = Vector2.One * (size / 32f);
		material.SetShaderParameter(FxUniform.Strength, strength);
		material.SetShaderParameter(FxUniform.Amount, amount);
		material.SetShaderParameter(FxUniform.Time, time);
		material.SetShaderParameter(FxUniform.Seed, seed);
		return true;
	}

	public void Commit()
	{
		if (sprite.Visible != offered)
			sprite.Visible = offered;
	}
}

internal sealed class FxDistortionLayer(FxLayerSpec spec, FxLimits limits, FxDistortion distortion) : FxLayerNode(spec, limits)
{
	public override void Show(in FxFrame f)
	{
		if (!f.Plan.Distortion)
		{
			Shown = false;
			return;
		}
		float amount = 1 - f.Sample.Raw * 0.5f;
		Shown = distortion.Offer(f.Position - f.Direction * P.Num("behind_px"), P.Num("size"), P.Num("strength"), amount * f.Fade, f.Time, f.Seed);
	}

	public override void Hide() => Shown = false;
}
