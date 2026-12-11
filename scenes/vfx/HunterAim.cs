using System.Text.Json;
using Godot;

/// <summary>
/// Mira do Disparo do Cacador: a Marca de Garra no chao (art/vfx/hunter-shot/hunter-aim-mark.png). E leitura de gameplay, por isso
/// nao depende do VFX moderno nem do orcamento: so le a simulacao (eventos e projeteis HunterShot) e nunca a altera. Pertence a
/// HABILIDADE (origem HunterShot), nunca a uma especie; a classe de tamanho (S/M/L) vem da largura da silhueta do alvo.
/// Uma marca por alvo com contagem de referencias, no maximo <see cref="MaxAnimated"/> animadas (as demais ficam estaticas,
/// como em ReducedMotion). Desenhada sob o sprite do alvo (<see cref="DrawGround"/>); o "V" no corpo vem em <see cref="DrawBody"/>.
/// Tempo e geometria do Animator e do Artist: docs/art/vfx/hunter-aim-timing-v1.md e hunter-aim-concept-v1.md. Sem alocacao por quadro.
/// </summary>
internal sealed class HunterAim
{
	private const string ManifestPath = "res://art/vfx/hunter-shot/hunter-aim-mark.json";
	private const string SheetPath = "res://art/vfx/hunter-shot/hunter-aim-mark.png";
	public const int MaxAnimated = 3, PoolSize = 16, MaxRefs = 8;
	public const float Local = 1.25f;
	private const string ProfilePath = "res://art/vfx/hunter-shot/hunter-shot.fx.json";

	internal const int Outer = 0, Central = 1, Over = 2, Hot = 3, Rip = 4, X = 5, OuterDesat = 6, CentralDesat = 7, RipDesat = 8, XDesat = 9,
		OuterD = 10, CentralD = 13, RipD = 16, XD = 19, PartCount = 22;
	private static readonly string[] PartNames =
	[
		"outer", "central", "central_over", "central_hot", "central_rip", "x", "outer_desat", "central_desat", "rip_desat", "x_desat",
		"outer_desat_d1", "outer_desat_d2", "outer_desat_d3", "central_desat_d1", "central_desat_d2", "central_desat_d3",
		"rip_desat_d1", "rip_desat_d2", "rip_desat_d3", "x_desat_d1", "x_desat_d2", "x_desat_d3"
	];
	private static readonly Color ShadowColor = new("5C4B4D", 0.5f);
	private static readonly float[] DissolveAlpha = [0.8f, 0.8f, 0.7f, 0.6f];

	internal enum Stage { Idle, Flight, Impact, Lost }

	internal sealed class Mark
	{
		public CreatureState Target, Shooter;
		public Stage Stage;
		public bool Animated, FlipB, Died, LatchOk, Hot;
		public int Class, Refs;
		public readonly int[] Ids = new int[MaxRefs];
		// Progresso e atirador de cada flecha pendente (para a sombra da flecha no chao).
		public readonly float[] RefU = new float[MaxRefs];
		public readonly CreatureState[] RefCaster = new CreatureState[MaxRefs];
		public Vector2 Latest, Drawn, ShooterDir;
		public double LockStart, RelockStart = double.NaN, PopStart = double.NaN, ImpactStart, LostStart, LastImpact = double.NegativeInfinity;
		public float TLeft, Flight, LostS;
		public bool Pending;
		// Pose do quadro (preenchida por Compute): partes, escala e alfa. Nunca alocada por quadro.
		public int OuterPart, CentralPart, XPart;
		public bool Near, Far, Visible;
		public float S, Alpha;
		public Vector2 Center => Drawn;
		public int ClassIndex => Class;
		public bool AxisB => FlipB;
		public bool IsAnimated => Animated;
	}

	private readonly Texture2D sheet;
	private readonly Rect2[][] regions = new Rect2[3][];
	private readonly Vector2[] boxes = new Vector2[3];
	private readonly int[] restDx = new int[3];
	private readonly Rect2 bodyRegion;
	private readonly Vector2 bodyPivot;
	private readonly Func<CreatureState, Vector2> piece;
	private readonly Mark[] marks = new Mark[PoolSize];
	private readonly Dictionary<CreatureDefinition, int> widths = [];
	private readonly float spacingA;
	private double lastSim = double.NegativeInfinity;
	/// <summary>Hitstop do Cacador, lido de hunter-shot.fx.json (hold_at_ms, hold_ms): a marca congela a pose de T+17 nesse intervalo.</summary>
	public double HoldAtMs { get; }
	public double HoldMs { get; }

	private HunterAim(Texture2D sheet, JsonElement manifest, Func<CreatureState, Vector2> piece, FxLimits limits, float spacingA)
	{
		(this.sheet, this.piece) = (sheet, piece);
		(HoldAtMs, HoldMs) = (limits.HoldAtMs, limits.HoldMs);
		this.spacingA = spacingA;
		string[] names = ["S", "M", "L"];
		for (int c = 0; c < 3; c++)
		{
			var cls = manifest.GetProperty("classes").GetProperty(names[c]);
			regions[c] = new Rect2[PartCount];
			for (int i = 0; i < PartCount; i++)
			{
				var r = cls.GetProperty("regions").GetProperty(PartNames[i]);
				regions[c][i] = new Rect2(r[0].GetInt32(), r[1].GetInt32(), r[2].GetInt32(), r[3].GetInt32());
			}
			var box = cls.GetProperty("box");
			boxes[c] = new Vector2(box[0].GetInt32(), box[1].GetInt32());
			restDx[c] = cls.GetProperty("outer_rest_offset")[0].GetInt32();
		}
		var body = manifest.GetProperty("body_v");
		var br = body.GetProperty("region");
		bodyRegion = new Rect2(br[0].GetInt32(), br[1].GetInt32(), br[2].GetInt32(), br[3].GetInt32());
		bodyPivot = new Vector2(body.GetProperty("pivot")[0].GetInt32(), body.GetProperty("pivot")[1].GetInt32());
		for (int i = 0; i < marks.Length; i++)
			marks[i] = new Mark();
	}

	public static HunterAim Load(Func<CreatureState, Vector2> piece)
	{
		using var file = Godot.FileAccess.Open(ManifestPath, Godot.FileAccess.ModeFlags.Read) ??
			throw new InvalidOperationException($"Missing aim manifest '{ManifestPath}'.");
		using var doc = JsonDocument.Parse(file.GetAsText());
		var texture = GD.Load<Texture2D>(SheetPath) ?? throw new InvalidOperationException($"Missing aim sheet '{SheetPath}'.");
		using var profile = Godot.FileAccess.Open(ProfilePath, Godot.FileAccess.ModeFlags.Read) ??
			throw new InvalidOperationException($"Missing VFX profile '{ProfilePath}'.");
		var parsed = FxProfile.Parse(profile.GetAsText(), ProfilePath);
		return new HunterAim(texture, doc.RootElement, piece, parsed.Limits, parsed.Shot.SpacingA);
	}

	public IReadOnlyList<Mark> Marks => marks;

	public int ActiveCount
	{
		get
		{
			int n = 0;
			foreach (var m in marks)
				n += m.Stage != Stage.Idle ? 1 : 0;
			return n;
		}
	}

	public Mark MarkOf(CreatureState target)
	{
		foreach (var m in marks)
			if (m.Stage != Stage.Idle && m.Target == target)
				return m;
		return null;
	}

	public void Reset()
	{
		foreach (var m in marks)
			m.Stage = Stage.Idle;
		lastSim = double.NegativeInfinity;
	}

	// ---- classe de tamanho ----

	/// <summary>Largura opaca nativa da silhueta: &lt; 28 S, 28 a 44 M, &gt; 44 L.</summary>
	public static int ClassForWidth(int nativeWidth) => nativeWidth < 28 ? 0 : nativeWidth <= 44 ? 1 : 2;

	public int ClassFor(CreatureDefinition definition) => ClassForWidth(WidthOf(definition));

	private int WidthOf(CreatureDefinition definition)
	{
		if (!widths.TryGetValue(definition, out int width))
			widths[definition] = width = SilhouetteWidth(definition);
		return width;
	}

	/// <summary>Largura opaca (px nativos) do retrato; sem arte, estima pelo tamanho do sprite. Calculada uma vez por criatura.</summary>
	public static int SilhouetteWidth(CreatureDefinition definition)
	{
		try
		{
			var image = definition.Visuals?.Portrait?.GetImage();
			if (image != null && !image.IsEmpty())
			{
				int first = image.GetWidth(), last = -1;
				for (int x = 0; x < image.GetWidth(); x++)
					for (int y = 0; y < image.GetHeight(); y++)
						if (image.GetPixel(x, y).A > 0.5f)
						{
							first = Math.Min(first, x);
							last = x;
							break;
						}
				if (last >= first)
					return last - first + 1;
			}
		}
		catch (Exception)
		{
			// Sem imagem acessivel (ex.: renderizador de teste): cai na estimativa.
		}
		return (int)(definition.SpriteSize * 0.45f);
	}

	// ---- simulacao -> estado ----

	/// <summary>Le eventos e projeteis HunterShot e avanca todas as marcas. Chamar uma vez por quadro, antes de desenhar.</summary>
	public void Update(in ShotSim sim, double clock, bool reducedMotion, bool inCombat = true)
	{
		if (sim.SimTime < lastSim)
			Reset();
		if (sim.SimTime > lastSim)
		{
			for (int i = 0; i < sim.Events.Count; i++)
				if (sim.Events[i].Origin == ProjectileOrigin.HunterShot)
					Apply(sim.Events[i], clock - (sim.SimTime - sim.Events[i].SimTime), sim);
			lastSim = sim.SimTime;
		}
		Mark nearest = null;
		foreach (var m in marks)
		{
			if (m.Stage == Stage.Idle)
				continue;
			m.Drawn = m.Latest;
			m.Latest = GroundPoint(m);
			if (m.Stage == Stage.Flight && !inCombat)
				StartLost(m, clock);
			if (m.Stage == Stage.Flight)
				TrackFlight(m, sim, clock);
			if (m.Stage == Stage.Flight && m.Pending && (nearest == null || m.TLeft < nearest.TLeft))
				nearest = m;
		}
		foreach (var m in marks)
		{
			if (m.Stage == Stage.Idle)
				continue;
			// O degrau quente do latch vai so para o impacto mais proximo; as demais ficam em alfa 0,8.
			m.Hot = m == nearest;
			Compute(m, clock, reducedMotion || !m.Animated);
		}
	}

	private void Apply(in ProjectileEvent e, double at, in ShotSim sim)
	{
		switch (e.Kind)
		{
			case ProjectileEventKind.Released:
				Release(e, at);
				break;
			case ProjectileEventKind.Impacted:
			case ProjectileEventKind.Dissipated:
				var m = MarkOf(e.Target);
				if (m == null || !RemoveRef(m, e.Id))
					break;
				if (m.Refs > 0)
				{
					// Impacto que nao e o ultimo: mini-pop, fundido se houver outro a menos de 33 ms.
					if (e.Kind == ProjectileEventKind.Impacted && (at - m.LastImpact) * 1000 >= 33)
						m.PopStart = at;
					m.LastImpact = at;
				}
				else if (e.Kind == ProjectileEventKind.Impacted)
				{
					m.Stage = Stage.Impact;
					(m.ImpactStart, m.Died) = (at, !e.Target.IsAlive);
				}
				else
					StartLost(m, at);
				break;
		}
	}

	private void Release(in ProjectileEvent e, double at)
	{
		var m = MarkOf(e.Target);
		if (m == null)
		{
			foreach (var candidate in marks)
				if (candidate.Stage == Stage.Idle)
				{
					m = candidate;
					break;
				}
			if (m == null)
				return;
			// Animadas: as 3 mais recentes por janela de 50 ms; da 4a em diante a marca aparece estatica.
			int animated = 0;
			foreach (var other in marks)
				animated += other.Stage != Stage.Idle && other.Animated && at - other.LockStart < 0.05 ? 1 : 0;
			(m.Target, m.Shooter, m.Stage, m.Animated, m.Died, m.Hot, m.LatchOk) = (e.Target, e.Caster, Stage.Flight, animated < MaxAnimated, false, false, true);
			(m.Refs, m.LockStart, m.RelockStart, m.PopStart, m.LastImpact, m.Pending) = (0, at, double.NaN, double.NaN, double.NegativeInfinity, false);
			m.Class = ClassFor(e.Target.Definition);
			var (target, shooter) = (piece(e.Target), piece(e.Caster));
			var dir = shooter - target;
			// Eixo: o iso cuja direcao de tela (2,-1) ou (2,1) tem menor |cos| com v; fixo depois do primeiro travamento.
			var v = (target - shooter).Normalized();
			float cosA = Math.Abs(v.Dot(new Vector2(2, -1).Normalized())), cosB = Math.Abs(v.Dot(new Vector2(2, 1).Normalized()));
			m.FlipB = cosB < cosA;
			m.ShooterDir = dir;
			m.Latest = m.Drawn = GroundPoint(m);
		}
		else
		{
			if (m.Stage != Stage.Flight)
				(m.Stage, m.Refs, m.LockStart, m.Died, m.LatchOk) = (Stage.Flight, 0, at, false, true);
			else if (m.Refs > 0)
				m.RelockStart = at;
		}
		if (m.Refs < MaxRefs)
			m.Ids[m.Refs++] = e.Id;
	}

	private static bool RemoveRef(Mark m, int id)
	{
		for (int i = 0; i < m.Refs; i++)
			if (m.Ids[i] == id)
			{
				m.Ids[i] = m.Ids[--m.Refs];
				return true;
			}
		return false;
	}

	private void StartLost(Mark m, double at)
	{
		(m.Stage, m.LostStart, m.LostS, m.Refs) = (Stage.Lost, at, m.S, 0);
	}

	/// <summary>Tempo restante do disparo pendente mais proximo (o que dita o tempo da marca) e perda de alvo antes do impacto.</summary>
	private void TrackFlight(Mark m, in ShotSim sim, double clock)
	{
		m.Pending = false;
		float best = float.MaxValue;
		for (int r = 0; r < m.Refs; r++)
		{
			m.RefU[r] = -1;
			for (int i = 0; i < sim.Projectiles.Count; i++)
			{
				var p = sim.Projectiles[i];
				if (p.Id != m.Ids[r])
					continue;
				(m.RefU[r], m.RefCaster[r]) = (p.Flight <= 0 ? 1 : Math.Clamp(1 - (float)(p.TimeLeft / p.Flight), 0f, 1f), p.Caster);
				if (p.TimeLeft < best)
				{
					(best, m.Flight, m.Pending) = ((float)p.TimeLeft, (float)p.Flight, true);
					m.TLeft = best;
				}
			}
		}
		if (m.Pending && m.TLeft <= 0.05f && !m.Target.IsAlive)
			m.LatchOk = false;
		if (!m.Target.IsAlive && m.Pending && !(m.TLeft <= 0.001f))
			StartLost(m, clock);
	}

	private Vector2 GroundPoint(Mark m)
	{
		// Ponto de chao do alvo, 2 px nativos para o lado do atirador, preso a grade de 1,25 px.
		float side = m.ShooterDir.X > 0 ? 1 : m.ShooterDir.X < 0 ? -1 : 0;
		var p = piece(m.Target) + new Vector2(side * 2 * Local, 0);
		return new Vector2(MathF.Round(p.X / Local), MathF.Round(p.Y / Local)) * Local;
	}

	// ---- pose ----

	private static float EaseOut(float t) => 1 - (1 - t) * (1 - t);

	private void Compute(Mark m, double clock, bool simple)
	{
		(m.Near, m.Far, m.Visible, m.XPart, m.OuterPart, m.CentralPart, m.Alpha) = (true, true, true, -1, Outer, Central, 1f);
		float s = 1;
		switch (m.Stage)
		{
			case Stage.Flight:
				ComputeFlight(m, clock, simple, ref s);
				break;
			case Stage.Impact:
				if (!ComputeImpact(m, clock, simple, ref s))
					m.Stage = Stage.Idle;
				break;
			case Stage.Lost:
				if (!ComputeLost(m, clock, simple, ref s))
					m.Stage = Stage.Idle;
				break;
		}
		m.S = s;
		m.Visible &= m.Stage != Stage.Idle;
	}

	private void ComputeFlight(Mark m, double clock, bool simple, ref float s)
	{
		float tLeft = m.Pending ? m.TLeft : 0.3f;
		if (simple)
		{
			// ReducedMotion e marcas alem das tres animadas: s fixo 0,75, alfa 0,7, degrau quente em T-33 com 0,9.
			s = 0.75f;
			m.Alpha = 0.7f;
			if (m.Hot && m.Pending && tLeft <= 0.033f && m.LatchOk)
				(m.CentralPart, m.Alpha) = (Hot, 0.9f);
			m.XPart = m.Refs >= 2 ? X : -1;
			return;
		}
		double el = (clock - m.LockStart) * 1000;
		if (el < 17)
			(m.Far, m.CentralPart, s) = (false, Over, 1f);
		else if (el < 33)
			s = 0.9f;
		else if (m.Pending)
		{
			s = 1;
			if (m.Flight >= 0.15f)
			{
				float u = 1 - tLeft / m.Flight;
				float p0 = ShotGeometry.Spacing(Math.Clamp(0.033f / m.Flight, 0, 0.5f), 1.2f);
				float phat = Math.Clamp((ShotGeometry.Spacing(Math.Clamp(u, 0, 1), 1.2f) - p0) / (1 - p0), 0, 1);
				s = 1 - 0.35f * phat;
			}
			if (tLeft <= 0.05f && m.LatchOk)
			{
				float t = Math.Clamp(1 - tLeft / 0.05f, 0, 1);
				s = Mathf.Lerp(0.65f, 0.52f, MathF.Pow(t, 1.5f));
				if (tLeft <= 0.033f && m.Hot)
					m.CentralPart = Hot;
				else if (tLeft <= 0.033f)
					m.Alpha = 0.8f;
			}
		}
		if (!double.IsNaN(m.RelockStart) && (clock - m.RelockStart) * 1000 < 33)
			(m.CentralPart, s) = (Over, s * 1.12f);
		if (!double.IsNaN(m.PopStart))
		{
			double pop = (clock - m.PopStart) * 1000;
			if (pop < 50)
				s += 0.13f * (1 - Math.Abs((float)pop - 25f) / 25f);
		}
		m.XPart = m.Refs >= 2 ? X : -1;
	}

	private bool ComputeImpact(Mark m, double clock, bool simple, ref float s)
	{
		double e = (clock - m.ImpactStart) * 1000;
		if (simple)
			return Fade(m, e, 0, 100, ref s, centralOnly: false);
		if (e < 17)
			(m.CentralPart, s, m.Alpha) = (Rip, 0.7f, 1f);
		else if (e < HoldAtMs + HoldMs)
			(m.CentralPart, s, m.Alpha) = (Rip, 0.8f, 0.8f);
		else
		{
			double window = m.Died ? 66 : 100;
			float d = (float)((e - (HoldAtMs + HoldMs)) / window);
			if (d >= 1)
				return false;
			int step = d < 0.25f ? 0 : d < 0.5f ? 1 : d < 0.75f ? 2 : 3;
			(m.OuterPart, m.CentralPart) = (step == 0 ? OuterDesat : OuterD + step - 1, step == 0 ? RipDesat : RipD + step - 1);
			(s, m.Alpha) = (Mathf.Lerp(0.8f, 1.05f, EaseOut(d)), step == 3 ? Mathf.Lerp(0.6f, 0.3f, (d - 0.75f) / 0.25f) : DissolveAlpha[step]);
		}
		return true;
	}

	/// <summary>Perda de presa: 1 quadro congelado, depois dessaturada, abrindo (+0,25) e dissolvendo de fora para dentro, sem rasgar.</summary>
	private bool ComputeLost(Mark m, double clock, bool simple, ref float s)
	{
		double e = (clock - m.LostStart) * 1000;
		if (simple)
			return Fade(m, e, 0, 100, ref s, centralOnly: false);
		if (e >= 117)
			return false;
		s = m.LostS;
		if (e < 17)
			return true;
		s = m.LostS + 0.25f * EaseOut((float)Math.Min((e - 17) / 100, 1));
		m.Alpha = 0.8f;
		m.OuterPart = e < 33 ? OuterDesat : e < 50 ? OuterD : e < 67 ? OuterD + 1 : e < 83 ? OuterD + 2 : -1;
		m.CentralPart = e < 50 ? CentralDesat : e < 67 ? CentralD : e < 83 ? CentralD + 1 : CentralD + 2;
		m.Near = m.Far = m.OuterPart >= 0;
		return true;
	}

	/// <summary>Fim simples (ReducedMotion ou marca estatica): desat e d1..d3 em 100 ms, sem rasgo nem deslocamento.</summary>
	private static bool Fade(Mark m, double e, double start, double length, ref float s, bool centralOnly)
	{
		float d = (float)((e - start) / length);
		if (d >= 1)
			return false;
		int step = d < 0.25f ? 0 : d < 0.5f ? 1 : d < 0.75f ? 2 : 3;
		(m.OuterPart, m.CentralPart, s, m.Alpha) = (step == 0 ? OuterDesat : OuterD + step - 1, step == 0 ? CentralDesat : CentralD + step - 1, 0.75f, 0.7f * (1 - d));
		return true;
	}

	// ---- desenho ----

	/// <summary>
	/// Sombra da flecha no chao (fly-shadow): ponto de 2x1 px nativos, grit a 0,5, na projecao da flecha sobre o chao entre o atirador
	/// e o centro da marca, onde termina. Camada de chao: chamar antes de desenhar as criaturas.
	/// </summary>
	public void DrawShadows(CanvasItem canvas)
	{
		foreach (var m in marks)
		{
			if (m.Stage != Stage.Flight)
				continue;
			for (int r = 0; r < m.Refs; r++)
			{
				if (m.RefU[r] < 0 || m.RefCaster[r] == null)
					continue;
				var at = piece(m.RefCaster[r]).Lerp(m.Drawn, ShotGeometry.Spacing(m.RefU[r], spacingA));
				at = new Vector2(MathF.Round(at.X / Local), MathF.Round(at.Y / Local)) * Local;
				canvas.DrawRect(new Rect2(at - new Vector2(Local, Local / 2), new Vector2(2 * Local, Local)), ShadowColor);
			}
		}
	}

	/// <summary>Marca no chao do alvo: chamar depois da sombra e antes do sprite da criatura.</summary>
	public void DrawGround(CanvasItem canvas, CreatureState unit)
	{
		var m = MarkOf(unit);
		if (m == null || !m.Visible)
			return;
		int c = m.Class;
		var (dx, dy) = OuterOffset(c, m.S);
		float sx = m.FlipB ? -1 : 1;
		var offset = new Vector2(dx * sx, dy) * Local;
		// Near e o lado voltado ao atirador.
		float nearSign = m.ShooterDir.Dot(offset) >= 0 ? 1 : -1;
		var center = m.Drawn;
		if (m.Near)
			Part(canvas, c, m.OuterPart, center + offset * nearSign, m.FlipB, m.Alpha);
		if (m.Far)
			Part(canvas, c, m.OuterPart, center - offset * nearSign, m.FlipB, m.Alpha);
		if (m.CentralPart >= 0)
			Part(canvas, c, m.CentralPart, center, m.FlipB, m.Alpha);
		if (m.XPart >= 0)
			Part(canvas, c, m.XPart, center, m.FlipB, m.Alpha);
	}

	/// <summary>Deslocamento inteiro dos rasgos externos: dx = floor(rest_dx * min(s, 1) + 0,5), dy = (dx + 1) / 2 (teto de 42% da celula).</summary>
	public (int Dx, int Dy) OuterOffset(int cls, float s)
	{
		int dx = (int)MathF.Floor(restDx[cls] * MathF.Min(s, 1f) + 0.5f);
		return (dx, (dx + 1) / 2);
	}

	private void Part(CanvasItem canvas, int cls, int part, Vector2 center, bool flip, float alpha)
	{
		var src = regions[cls][part];
		var size = boxes[cls] * Local;
		var rect = new Rect2(center - size / 2, size);
		if (flip)
			rect = new Rect2(rect.Position, new Vector2(-size.X, size.Y));
		canvas.DrawTextureRectRegion(sheet, rect, src, new Color(1, 1, 1, alpha));
	}

	/// <summary>"V" de 6x6 no corpo do alvo, no lado do atirador, por 100 ms a partir do travamento. Acima do sprite e abaixo das barras.</summary>
	public void DrawBody(CanvasItem canvas, CreatureState unit, double clock, bool reducedMotion)
	{
		var m = MarkOf(unit);
		if (m == null || m.Stage != Stage.Flight || clock - m.LockStart >= 0.1 || m.ShooterDir.X == 0)
			return;
		bool shooterRight = m.ShooterDir.X > 0;
		float side = shooterRight ? 1 : -1;
		var feet = piece(unit);
		var body = ShotGeometry.BodyPoint(feet, unit.Definition, 0.3f);
		float half = WidthOf(unit.Definition) * unit.Definition.SpriteSize / CreatureDefinition.AtlasCellSize / 2f;
		var apex = new Vector2(MathF.Round((body.X + side * (half + 1)) / Local) * Local, MathF.Round(body.Y / Local) * Local);
		var size = bodyRegion.Size * Local;
		var pivot = bodyPivot * Local;
		Rect2 rect;
		if (shooterRight)
			rect = new Rect2(apex - new Vector2(size.X - pivot.X, pivot.Y), new Vector2(-size.X, size.Y));
		else
			rect = new Rect2(apex - pivot, size);
		canvas.DrawTextureRectRegion(sheet, rect, bodyRegion, new Color(1, 1, 1, reducedMotion ? 0.9f : 1f));
	}
}
