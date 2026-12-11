using Godot;

/// <summary>
/// Trajetoria de um disparo fisico: corda lancamento-alvo mais um arco opcional (altura <see cref="Arc"/>, para cima na tela).
/// <see cref="Q"/> e o progresso de POSICAO (0..1) da cabeca, <see cref="Speed"/> a velocidade relativa p'(u) do espacamento e
/// <see cref="FlightMs"/> o voo total. Valido so quando <c>FlightMs &gt; 0</c>.
/// </summary>
internal readonly record struct FxPath(Vector2 Launch, Vector2 Target, float Arc, float Q, float Speed, float FlightMs)
{
	public bool Valid => FlightMs > 0;
	public float Length => Launch.DistanceTo(Target);

	public Vector2 At(float q)
	{
		q = Math.Clamp(q, 0f, 1f);
		return Launch.Lerp(Target, q) - new Vector2(0, Arc * MathF.Sin(MathF.PI * q));
	}

	/// <summary>Tangente unitaria da trajetoria em q (a orientacao da flecha).</summary>
	public Vector2 Tangent(float q)
	{
		var d = Target - Launch - new Vector2(0, Arc * MathF.PI * MathF.Cos(MathF.PI * Math.Clamp(q, 0f, 1f)));
		return d.LengthSquared() > 1e-6f ? d.Normalized() : Vector2.Right;
	}
}

/// <summary>Dados do quadro entregues a uma camada ativa. Posicao ja resolvida (mao, cabeca ou alvo).</summary>
internal readonly record struct FxFrame(Vector2 Position, Vector2 Direction, float Distance, FxSample Sample, FxMode Mode, float Fade,
	float FlashScale, float Time, float Seed, int SeedInt, FxBudgetPlan Plan, bool Reduced = false, Vector2 TowardCaster = default,
	FxPath Path = default);

/// <summary>Componente fino de uma camada: guarda os nos da Godot e aplica o quadro. Sem regra de combate.</summary>
internal abstract class FxLayerNode(FxLayerSpec spec, FxLimits limits)
{
	public FxLayerSpec Spec { get; } = spec;
	public bool Shown { get; protected set; }
	protected FxLimits Limits { get; } = limits;
	protected FxParams P => Spec.Params;
	public abstract void Show(in FxFrame frame);
	public abstract void Hide();
	/// <summary>Limpeza total ao devolver o host ao pool (inclui particulas ainda vivas). Por padrao igual a Hide.</summary>
	public virtual void Reset() => Hide();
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

	protected void Place(in FxFrame f, float size, float aspect, float yOffset = 0, float rotation = 0)
	{
		Sprite.Position = f.Position + new Vector2(0, yOffset);
		Sprite.Rotation = rotation;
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
		Place(f with { Position = f.Position + f.TowardCaster * P.Num("offset_caster") + f.Direction * P.Num("offset_along") }, Lerp(P.Num("size_from"), P.Num("size_to"), e), P.Num("aspect", 1f));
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

/// <summary>
/// Anel de pressao em expansao. Fica oculto em ReducedMotion (declarado no JSON). Extensoes dos disparos fisicos: <c>rotate</c>
/// (elipse com o eixo curto ao longo do tiro) e <c>arc_deg</c> (meia-lua aberta na direcao do tiro).
/// </summary>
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
		float aspect = P.Num("aspect", 1f);
		float arc = P.Num("arc_deg");
		// O arco vale no espaco local do sprite, onde o eixo Y e achatado por aspect: a direcao do tiro e convertida para la.
		var local = new Vector2(f.Direction.X, f.Direction.Y / Math.Max(aspect, 0.05f)).Normalized();
		Material.SetShaderParameter(FxUniform.ArcHalf, arc > 0 ? Mathf.DegToRad(arc) / 2 : 3.2f);
		Material.SetShaderParameter(FxUniform.ArcDir, local);
		Material.SetShaderParameter(FxUniform.Progress, e);
		Material.SetShaderParameter(FxUniform.Thickness, P.Num("thickness", 0.14f));
		float intensity = full ? P.Num("intensity", 1f) : P.Num("reduced_alpha", P.Num("intensity", 1f) * 0.4f);
		Material.SetShaderParameter(FxUniform.Intensity, intensity * f.Fade);
		// Rotacionada: o eixo local Y (comprimido por aspect) fica ao longo do tiro.
		float rotation = P.Int("rotate") > 0 ? MathF.Atan2(f.Direction.Y, f.Direction.X) - MathF.PI / 2 : 0;
		Place(f, Lerp(P.Num("size_from"), P.Num("size_to"), e), aspect, 0, rotation);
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
		Place(f with { Position = f.Position + f.Direction * (P.Num("slide_px") * e) }, Lerp(P.Num("size_from"), P.Num("size_to"), e), 1f,
			-P.Num("rise_px") * e);
	}
}

/// <summary>
/// Rastro: Line2D atras da cabeca, com shader de dissolucao. Estatico se simplificado. Tres modos: reto atras da cabeca (Bola de
/// Fogo), sobre a trajetoria de um disparo fisico (comprimento por velocidade: clamp(v·tau, min, max), no maximo 0,45·D e a
/// distancia percorrida + 6 px; <c>retract</c> recolhe a cauda) e segmento (<c>segment</c> = back|fwd, deslizando por
/// <c>slide_from..slide_to</c>, deslocado <c>side_px</c> do eixo).
/// </summary>
internal sealed class FxTrailLayer : FxLayerNode
{
	private readonly Line2D line;
	private readonly ShaderMaterial material;
	private readonly int points;
	private readonly int segment;
	private readonly bool retract;
	private readonly float grid, wavelength;

	public FxTrailLayer(FxLayerSpec spec, FxLimits limits, Node parent, float gridPx = 0) : base(spec, limits)
	{
		grid = gridPx;
		wavelength = P.Num("wavelength_px");
		points = Math.Clamp(P.Int("points", 16), 4, 32);
		segment = P.Str("segment") switch { "back" => 1, "fwd" => 2, _ => 0 };
		retract = P.Int("retract") > 0;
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
		// crisp: miolo de core_px e borda de edge_px em cada lado (largura total = miolo + 2 bordas), sem suavizacao.
		if (P.Int("crisp") > 0)
		{
			float core = P.Num("core_px", 2f), edge = P.Num("edge_px", 1f);
			material.SetShaderParameter(FxUniform.Crisp, 1f);
			material.SetShaderParameter(FxUniform.CoreFrac, core / (core + 2 * edge));
		}
	}

	/// <summary>Vertices na grade de pixels nativa (so disparos fisicos), sem suavizacao sub-pixel.</summary>
	private Vector2 Snap(Vector2 p) => grid > 0 ? (p / grid).Round() * grid : p;

	public override void Show(in FxFrame f)
	{
		bool full = f.Mode == FxMode.Full;
		var side = new Vector2(-f.Direction.Y, f.Direction.X);
		float amplitude = full ? P.Num("undulation") : 0;
		if (segment != 0)
			ShowSegment(f, side, full);
		else if (f.Path.Valid)
		{
			if (!ShowPath(f, side, amplitude))
			{
				Hide();
				return;
			}
		}
		else
		{
			float length = Math.Min(P.Num("length_max"), f.Distance);
			if (length < 2)
			{
				Hide();
				return;
			}
			for (int i = 0; i < points; i++)
			{
				float u = i / (points - 1f);
				float wave = MathF.Sin(f.Time * 9f + u * 7f + f.Seed) * amplitude * u;
				line.SetPointPosition(i, f.Position - f.Direction * (u * length) + side * wave);
			}
		}
		float intensity = P.Num("intensity", 1f);
		if (P.Has("intensity_to"))
			intensity = Lerp(intensity, P.Num("intensity_to"), full ? f.Sample.Eased : 0f);
		material.SetShaderParameter(FxUniform.Dissolve, full ? Lerp(P.Num("dissolve_from"), P.Num("dissolve_to", 0.15f), f.Sample.Eased) : 0.1f);
		material.SetShaderParameter(FxUniform.Intensity, intensity * f.Fade);
		material.SetShaderParameter(FxUniform.Time, full ? f.Time : 0f);
		material.SetShaderParameter(FxUniform.Seed, f.Seed);
		material.SetShaderParameter(FxUniform.Cap, Cap(f));
		line.Visible = Shown = true;
	}

	private void ShowSegment(in FxFrame f, Vector2 side, bool full)
	{
		float along = Lerp(P.Num("slide_from"), P.Num("slide_to"), full ? f.Sample.Raw : 0.5f);
		var origin = f.Position + f.Direction * along + side * P.Num("side_px");
		var step = f.Direction * (P.Num("length_max") / (points - 1)) * (segment == 1 ? -1 : 1);
		for (int i = 0; i < points; i++)
			line.SetPointPosition(i, Snap(origin + step * i));
	}

	private bool ShowPath(in FxFrame f, Vector2 side, float amplitude)
	{
		var path = f.Path;
		float distance = path.Length;
		if (distance < 1)
			return false;
		float tau = P.Num("tau_ms");
		float length = tau > 0 ? Math.Clamp(distance * path.Speed * tau / path.FlightMs, P.Num("length_min"), P.Num("length_max")) : P.Num("length_max");
		length = Math.Min(length, Math.Min(path.Q * distance + 6, 0.45f * distance)) * P.Num("length_scale", 1f);
		if (retract)
			length *= 1 - f.Sample.Eased;
		if (length < 2)
			return false;
		float dq = length / distance;
		for (int i = 0; i < points; i++)
		{
			float u = i / (points - 1f);
			float phase = wavelength > 0 ? u * length / wavelength * MathF.Tau : u * 7f;
			float wave = MathF.Sin(f.Time * 9f + phase + f.Seed) * amplitude * u;
			line.SetPointPosition(i, Snap(path.At(path.Q - u * dq) + side * (wave + P.Num("side_px"))));
		}
		return true;
	}

	public override void Hide()
	{
		if (!Shown)
			return;
		line.Visible = Shown = false;
	}
}

/// <summary>
/// Rajada de particulas (CpuParticles2D pre-criado). Por padrao dispara uma vez por conjuracao; com <c>continuous</c> emite
/// enquanto a camada esta ativa e deixa as particulas vivas terminar. <c>dir</c> (fixed|forward|back) orienta pelo eixo do
/// tiro, <c>dir_offset_deg</c> gira, <c>up_bias</c> inclina para cima, <c>blend</c> normal|add. Sem alocacao por quadro.
/// </summary>
internal sealed class FxBurstLayer : FxLayerNode
{
	private readonly CpuParticles2D particles;
	private readonly int baseCount;
	private readonly bool continuous, flipBySeed;
	private readonly int dirMode;
	private readonly float offsetRad, upBias, along;
	private readonly Vector2 fixedDirection;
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
		continuous = P.Int("continuous") > 0;
		flipBySeed = P.Int("dir_flip_by_seed") > 0;
		dirMode = P.Str("dir") switch { "forward" => 1, "back" => 2, _ => 0 };
		offsetRad = Mathf.DegToRad(P.Num("dir_offset_deg"));
		upBias = P.Num("up_bias");
		along = P.Num("offset_along");
		float radial = P.Num("radial_accel");
		float direction = Mathf.DegToRad(P.Num("direction_deg"));
		fixedDirection = new Vector2(MathF.Cos(direction), MathF.Sin(direction));
		particles = new CpuParticles2D
		{
			Name = spec.Id, Visible = false, Emitting = false, OneShot = !continuous, LocalCoords = false, Amount = baseCount,
			Lifetime = P.Num("life_max"), LifetimeRandomness = 1 - P.Num("life_min") / P.Num("life_max"),
			Explosiveness = continuous ? 0f : P.Num("explosiveness", 1f), Randomness = 1f, Texture = streak ? FxAssets.Streak : FxAssets.Dot,
			Direction = fixedDirection, Spread = P.Num("spread_deg", 180f),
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
			Material = new CanvasItemMaterial
			{
				BlendMode = P.Str("blend") == "normal" ? CanvasItemMaterial.BlendModeEnum.Mix : CanvasItemMaterial.BlendModeEnum.Add
			},
			UseFixedSeed = true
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

	private Vector2 Orient(in FxFrame f)
	{
		var d = dirMode switch { 1 => f.Direction, 2 => -f.Direction, _ => fixedDirection };
		if (offsetRad != 0)
			d = d.Rotated(flipBySeed && (f.SeedInt & 1) == 1 ? -offsetRad : offsetRad);
		if (upBias > 0)
			d = (d * (1 - upBias) + Vector2.Up * upBias).Normalized();
		return d;
	}

	public override void Show(in FxFrame f)
	{
		if (fired && !continuous)
			return;
		var at = f.Position + f.Direction * along;
		if (!fired)
		{
			fired = true;
			particles.Amount = FxBudget.ScaledCount(baseCount, f.Plan.ParticleScale);
			particles.Seed = (uint)(f.SeedInt + 1);
			particles.Position = at;
			particles.Direction = Orient(f);
			particles.Visible = true;
			particles.Restart();
			particles.Emitting = true;
		}
		else
		{
			particles.Position = at;
			particles.Direction = Orient(f);
			particles.Emitting = true;
		}
		Shown = true;
	}

	public override void Hide()
	{
		if (continuous)
		{
			// Para de emitir; as particulas vivas terminam sozinhas (Reset as remove ao devolver o host).
			if (Shown)
				particles.Emitting = false;
			Shown = false;
			return;
		}
		if (!fired && !Shown)
			return;
		fired = Shown = false;
		particles.Emitting = false;
		particles.Visible = false;
	}

	public override void Reset()
	{
		fired = Shown = false;
		particles.Emitting = false;
		particles.Visible = false;
	}
}

/// <summary>
/// Flecha nitida (disparos fisicos): haste, ponta com contorno e penas, em mistura normal, presa a grade de pixels nativos e com
/// rotacao quantizada em 16 direcoes. No voo segue a tangente da trajetoria; ancorada no impacto, penetra o alvo
/// (<c>penetrate_px</c> em <c>penetrate_ms</c>, fica <c>hold_ms</c> e esmaece no resto). Nunca some em ReducedMotion.
/// </summary>
internal sealed class FxBoltLayer : FxLayerNode
{
	private const int Directions = 16;
	private readonly Node2D root;
	private readonly float grid;
	private readonly bool onImpact;

	public FxBoltLayer(FxLayerSpec spec, FxLimits limits, Node parent, float gridPx) : base(spec, limits)
	{
		grid = gridPx;
		onImpact = spec.Anchor == FxAnchor.Impact;
		float length = P.Num("length"), shaft = P.Num("shaft_width"), tip = P.Num("tip_length", 5f), half = Math.Max(2.2f, shaft * 1.3f);
		var outline = P.Col("color_outline", P.Col("color_tip", Colors.White));
		root = new Node2D { Name = spec.Id, Visible = false };
		root.AddChild(new Line2D { Points = [new Vector2(-length, 0), new Vector2(-tip * 0.5f, 0)], Width = shaft, DefaultColor = P.Col("color_shaft", Colors.White), Antialiased = false });
		root.AddChild(new Polygon2D { Polygon = [new Vector2(0.8f, 0), new Vector2(-tip - 0.8f, half + 0.8f), new Vector2(-tip - 0.8f, -half - 0.8f)], Color = outline });
		root.AddChild(new Polygon2D { Polygon = [new Vector2(0, 0), new Vector2(-tip, half), new Vector2(-tip, -half)], Color = P.Col("color_tip", Colors.White) });
		foreach (int sign in new[] { -1, 1 })
			root.AddChild(new Polygon2D
			{
				Polygon = [new Vector2(-length + 5, 0), new Vector2(-length + 1.5f, sign * 2.8f), new Vector2(-length - 0.5f, sign * 2.8f), new Vector2(-length + 2.5f, 0)],
				Color = P.Col("color_fletch", Colors.White)
			});
		parent.AddChild(root);
	}

	public override void Show(in FxFrame f)
	{
		var position = f.Position;
		var direction = f.Direction;
		float alpha = f.Fade;
		if (onImpact)
		{
			float ms = f.Sample.Raw * (float)Spec.DurMs, penMs = Math.Max(1f, P.Num("penetrate_ms")), hold = P.Num("hold_ms");
			position += direction * (P.Num("penetrate_px") * FxTimeline.Ease(FxCurve.EaseOutExpo, ms / penMs));
			float fadeStart = penMs + hold;
			alpha *= ms <= fadeStart ? 1f : Math.Clamp(1 - (ms - fadeStart) / Math.Max(1f, (float)Spec.DurMs - fadeStart), 0f, 1f);
		}
		else if (f.Path.Valid)
			direction = f.Path.Tangent(f.Path.Q);
		float step = MathF.Tau / Directions;
		root.Rotation = MathF.Round(MathF.Atan2(direction.Y, direction.X) / step) * step;
		root.Position = (position / grid).Round() * grid;
		root.Modulate = new Color(1, 1, 1, alpha);
		root.Visible = Shown = true;
	}

	public override void Hide()
	{
		if (!Shown)
			return;
		root.Visible = Shown = false;
	}
}

/// <summary>
/// Filamentos de ar em helice parcial em volta da cabeca (disparos fisicos): <c>strands</c> Line2D com o shader de rastro,
/// deslocados perpendicularmente por sin(fase + s·voltas·2π)·raio. O segundo fio cai na degradacao (instancia 2 em diante).
/// </summary>
internal sealed class FxWispLayer : FxLayerNode
{
	private const int Points = 12;
	private readonly Line2D[] strands;
	private readonly ShaderMaterial material;

	public FxWispLayer(FxLayerSpec spec, FxLimits limits, Node parent) : base(spec, limits)
	{
		material = new ShaderMaterial { Shader = FxAssets.Shader("fx_trail") };
		material.SetShaderParameter(FxUniform.CoreColor, P.Col("color_core", Colors.White));
		material.SetShaderParameter(FxUniform.EdgeColor, P.Col("color_edge", Colors.White));
		material.SetShaderParameter(FxUniform.Dissolve, 0.05f);
		strands = new Line2D[Math.Clamp(P.Int("strands"), 1, 2)];
		for (int s = 0; s < strands.Length; s++)
		{
			strands[s] = new Line2D { Width = P.Num("width"), Texture = FxAssets.White, TextureMode = Line2D.LineTextureMode.Stretch,
				Material = material, Visible = false, Name = $"{spec.Id}-{s}" };
			for (int i = 0; i < Points; i++)
				strands[s].AddPoint(Vector2.Zero);
			parent.AddChild(strands[s]);
		}
	}

	public override void Show(in FxFrame f)
	{
		var path = f.Path;
		float distance = path.Length;
		if (!path.Valid || distance < 1)
		{
			Hide();
			return;
		}
		float e = f.Sample.Eased, radius = Lerp(P.Num("radius_from"), P.Num("radius_to"), e);
		float length = Math.Min(P.Num("length_px"), path.Q * distance + 6), dq = length / distance, turns = P.Num("turns");
		var side = new Vector2(-f.Direction.Y, f.Direction.X);
		int count = f.Plan.Rank > 0 ? 1 : strands.Length;
		for (int s = 0; s < strands.Length; s++)
		{
			strands[s].Visible = s < count;
			for (int i = 0; i < Points && s < count; i++)
			{
				float u = i / (Points - 1f);
				float swell = Math.Min(1f, u * 4f);
				float offset = MathF.Sin(s * MathF.PI + u * turns * MathF.Tau - f.Time * 12f) * radius * swell;
				strands[s].SetPointPosition(i, path.At(path.Q - u * dq) + side * offset);
			}
		}
		material.SetShaderParameter(FxUniform.Intensity, Lerp(P.Num("intensity_from"), P.Num("intensity_to"), e) * f.Fade);
		material.SetShaderParameter(FxUniform.Time, f.Time);
		material.SetShaderParameter(FxUniform.Seed, f.Seed);
		material.SetShaderParameter(FxUniform.Cap, Cap(f));
		Shown = true;
	}

	public override void Hide()
	{
		if (!Shown)
			return;
		foreach (var strand in strands)
			strand.Visible = false;
		Shown = false;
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
	private bool offered, blocked;

	public FxDistortion(Node parent, in FxLimits limits)
	{
		maxPx = limits.MaxDistortionPx;
		sprite = new Sprite2D { Name = "FxDistortion", Texture = FxAssets.White, Material = material, Visible = false };
		parent.AddChild(sprite);
	}

	public bool Visible => sprite.Visible;
	public float SizePx => sprite.Scale.X * 32;

	/// <param name="blocked">Outra distorcao global (a da Bola de Fogo, que tem prioridade) ja ocupa o quadro.</param>
	public void Begin(bool blocked = false)
	{
		offered = false;
		this.blocked = blocked;
	}

	/// <summary>Primeiro a pedir no quadro vence; os demais sao descartados (limite global de 1).</summary>
	public bool Offer(Vector2 at, float size, float strength, float amount, float time, float seed)
	{
		if (offered || blocked)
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
