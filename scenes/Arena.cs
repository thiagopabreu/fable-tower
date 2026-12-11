using Godot;

public partial class Arena : Node2D
{
    public ExpeditionRun Run;
    public CreatureState Dragged;
    public Vector2 DragPosition;
    public float Ascent, ArrivalShade, Clock;
    public ExpeditionPhase Phase;
    [Export] public TileMapLayer Ground { get; set; }
    [Export] public Marker2D StartingCell { get; set; }
    [Export] private Node2D Sky { get; set; }
    public int FloorNumber => paintedFloor;
    [Export] public BoardInteraction Interaction { get; set; }
    private readonly List<CreatureState> visibleUnits = new();
    private readonly List<Rect2> usedBars = new();
    private readonly Dictionary<int, AtlasTexture> portraits = new();
    private readonly Dictionary<CreatureState, CreatureAnimationPlayback> animations = new();
    private readonly Dictionary<CreatureState, (int Hit, int Absorbed, float At, bool Shielded)> hitFeedback = [];
    private FireballVfx fireball;
    private ShotVfx shots;
    private Node2D additiveLayer, fxLayer, barsLayer, shotLayer;
    private HunterAim aim;
    private Vector2 groundOrigin, origin, basePosition;
    private ExpeditionRun animatedRun;
    private int animatedFloor;
    private double battleEndedAt = double.PositiveInfinity;
    private int paintedFloor;
    private readonly Dictionary<Vector2I, Vector2I> tiles = [];
    private readonly Texture2D atlas = GD.Load<Texture2D>("res://art/prototype/creature-atlas.png");
    private static readonly Color HitFlash = new(1.45f, 1.32f, 1.21f);
    /// <summary>Troca os efeitos por versões estáticas, sem alterar o tempo da simulação.</summary>
    public bool ReducedMotion { get; set; }
    private Vector2 LiftOffset => new(0, -18 * Mathf.Sin(Ascent * Mathf.Pi));
    /// <summary>Confere as poses do atlas e as casas jogáveis antes de apresentar a expedição.</summary>
    public void ValidateAssets(ExpeditionRun run)
    {
        int size = CreatureDefinition.AtlasCellSize;
        if (atlas == null || atlas.GetHeight() < 2 * size)
            throw new InvalidOperationException("The creature atlas must contain at least two rows.");
        foreach (var definition in run.Species)
        {
            if (definition.Visuals != null)
                CreatureAnimationPlayback.Validate(definition);
            else if (definition.AtlasColumn >= atlas.GetWidth() / size)
                throw new InvalidOperationException($"Atlas column is out of range for '{definition.SpeciesId}'.");
        }
        if (fireball == null && run.Species.Any(FireballVfx.Casts))
        {
            fireball = FireballVfx.Load(PiecePosition);
            fireball.AttachFx(FireballFx.Load(fxLayer, prewarm: true));
        }
        foreach (var definition in run.Species)
            if (FireballVfx.Casts(definition))
                fireball.Validate(definition);
        // Disparos fisicos (Cacador e Disparo Preciso): perfis ligados por dado, independentes da especie.
        // A mira do Cacador (marca de garra) e leitura de gameplay: independe do VFX moderno e do orcamento.
        aim ??= HunterAim.Load(PiecePosition);
        shots ??= ShotVfx.Load(shotLayer, PiecePosition, prewarm: true, run.Species);
        var toGround = Ground.Transform.AffineInverse();
        for (int y = 0; y < run.Layout.Size.Y; y++)
            for (int x = 0; x < run.Layout.Size.X; x++)
                if (Ground.GetCellSourceId(Ground.LocalToMap(toGround * Screen(new Vector2(x, y)))) == -1)
                    throw new InvalidOperationException($"The arena is missing a floor tile at ({x}, {y}).");
    }

    /// <summary>Recorta a coluna da espécie no atlas e reutiliza o retrato nas cartas e na ficha.</summary>
    public AtlasTexture Portrait(CreatureDefinition definition)
    {
        if (definition.Visuals != null)
            return definition.Visuals.Portrait;
        int column = definition.AtlasColumn;
        if (!portraits.TryGetValue(column, out var texture))
            portraits[column] = texture = new AtlasTexture { Atlas = atlas, Region = SpriteRegion(column, 0) };
        return texture;
    }
    private static Rect2 SpriteRegion(int column, int frame)
    {
        int size = CreatureDefinition.AtlasCellSize;
        return new Rect2(column * size, frame * size, size, size);
    }

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        StartingCell.GetNode<Sprite2D>("Preview").Hide();
        groundOrigin = Ground.Position;
        basePosition = Position;
        // Somente a Arena (criaturas, bit 8) e o chao (bit 4) recebem a luz do fireball; HUD, barras e camadas aditivas/FX ficam de fora.
        LightMask = FxLightPulse.CreatureMask;
        Ground.LightMask = FxLightPulse.FloorMask;
        origin = groundOrigin + Ground.MapToLocal(Vector2I.Zero);
        foreach (var c in Ground.GetUsedCells())
            if (Ground.GetCellSourceId(c) == 0) tiles[c] = Ground.GetCellAtlasCoords(c);
        // Camadas dos disparos fisicos ficam ABAIXO dos halos aditivos e da camada de FX da Bola de Fogo (a ordem dessas tres e das barras nao muda).
        shotLayer = new Node2D { Name = "ShotFxLayer", TextureFilter = TextureFilterEnum.Linear };
        AddChild(shotLayer);
        additiveLayer = new Node2D { Name = "AdditiveLayer", Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
        AddChild(additiveLayer);
        additiveLayer.Draw += () => fireball?.DrawAdditive(additiveLayer);
        // Camada cinematografica experimental: acima dos halos aditivos, abaixo das barras (que ficam sempre por ultimo).
        fxLayer = new Node2D { Name = "FxLayer", TextureFilter = TextureFilterEnum.Linear };
        AddChild(fxLayer);
        barsLayer = new Node2D { Name = "BarsLayer" };
        AddChild(barsLayer);
        barsLayer.Draw += DrawBars;
    }
    /// <summary>Desloca o piso com o elevador e troca a variante dos tiles quando muda o andar.</summary>
    public void UpdateFloor()
    {
        Ground.Position = groundOrigin + LiftOffset;
        if (paintedFloor == Run.Floor) return;
        paintedFloor = Run.Floor;
        foreach (var (c, id) in tiles)
            Ground.SetCell(c, 0, new((id.X + paintedFloor - 1) % 3, id.Y), Ground.GetCellAlternativeTile(c));
    }
    /// <summary>Converte uma posição da grade em coordenadas locais da arena, incluindo o deslocamento do elevador.</summary>
    public Vector2 Screen(Vector2 cell) => origin + LiftOffset + new Vector2((cell.X - cell.Y) * 72, (cell.X + cell.Y) * 34);
    /// <summary>Converte um ponto local da arena na casa isométrica mais próxima durante a preparação.</summary>
    public Vector2 CellAt(Vector2 p)
    {
        var d = (p - origin) / new Vector2(72, 34);
        return new Vector2((d.X + d.Y) / 2, (d.Y - d.X) / 2).Round();
    }
    public override void _Process(double delta)
    {
        float dt = (float)delta;
        Clock += dt;
        if (Phase != ExpeditionPhase.Ascent) ArrivalShade = Mathf.MoveToward(ArrivalShade, 0, dt * 3.6f);
        if (Run != null)
        {
            UpdateFloor();
            UpdateAnimations(Phase == ExpeditionPhase.Combat);
            if (fireball != null)
            {
                fireball.ReducedMotion = ReducedMotion;
                fireball.Observe(Run, Clock);
            }
        }
        if (Run != null)
            aim?.Update(ShotSim.Of(Run), Clock, ReducedMotion, Phase == ExpeditionPhase.Combat);
        if (shots != null && Run != null)
            shots.Observe(ShotSim.Of(Run), Clock, Phase == ExpeditionPhase.Combat, ReducedMotion, fireball?.DistortionActive ?? false);
        var shake = fireball?.Shake ?? Vector2.Zero;
        // O tremor dos disparos e o da Bola de Fogo nunca se somam: vale o maior.
        if (shots != null && shots.Shake.LengthSquared() > shake.LengthSquared())
            shake = shots.Shake;
        ApplyShake(shake);
        additiveLayer.QueueRedraw();
        barsLayer.QueueRedraw();
        Sky.QueueRedraw();
        QueueRedraw();
    }
    /// <summary>
    /// Tremor do impacto: so apresentacao. Desloca a Arena (chao, criaturas, efeitos) e compensa a camada de barras, que fica parada.
    /// Nao toca na simulacao nem no relogio da Arena.
    /// </summary>
    internal void ApplyShake(Vector2 shake)
    {
        if (Position == basePosition + shake)
            return;
        Position = basePosition + shake;
        barsLayer.Position = -shake;
    }
    private static Vector2[] Diamond(Vector2 p, float w, float h) =>
        [p + Vector2.Up * h, p + Vector2.Right * w, p + Vector2.Down * h, p + Vector2.Left * w];
    private Vector2 PiecePosition(CreatureState a) => a == Dragged ? DragPosition : Screen(a.Position);

    /// <summary>Captura a animação das baixas antes de a expedição resolver a batalha e retirar as peças.</summary>
    internal void EndBattle()
    {
        UpdateAnimations(inCombat: false);
        battleEndedAt = Clock;
        // Consome os projéteis descartados no fim do combate antes de a liquidação limpar os eventos.
        fireball?.Observe(Run, Clock);
        shots?.Observe(ShotSim.Of(Run), Clock, inCombat: false, ReducedMotion);
        aim?.Update(ShotSim.Of(Run), Clock, ReducedMotion, inCombat: false);
    }

    private double AfterBattle => Math.Max(0, Clock - battleEndedAt);

    private void UpdateAnimations(bool inCombat)
    {
        if (animatedRun != Run || animatedFloor != Run.Floor)
        {
            animations.Clear();
            hitFeedback.Clear();
            fireball?.Reset();
            shots?.Reset();
            aim?.Reset();
            animatedRun = Run;
            animatedFloor = Run.Floor;
            battleEndedAt = double.PositiveInfinity;
        }
        ObserveTeam(Run.Army, inCombat);
        ObserveTeam(Run.Foes, inCombat);
    }

    private void ObserveTeam(IReadOnlyList<CreatureState> team, bool inCombat)
    {
        foreach (var unit in team)
        {
            hitFeedback.TryGetValue(unit, out var previous);
            if (unit.HitVersion != previous.Hit)
                hitFeedback[unit] = (unit.HitVersion, unit.AbsorbedVersion, Clock, unit.AbsorbedVersion != previous.Absorbed);
            if (unit.Definition.Visuals is not { } visuals) continue;
            if (!animations.TryGetValue(unit, out var animation))
                animations[unit] = animation = new CreatureAnimationPlayback(visuals, Clock);
            animation.Observe(unit, Clock, AfterBattle, inCombat);
        }
    }
    /// <summary>
    /// Tint do HitFlash. O fireball estende o tint do alvo pelo hitstop (só a cor; o sprite e a simulação seguem normais).
    /// </summary>
    private bool Flashing(CreatureState a)
    {
        if (!hitFeedback.TryGetValue(a, out var hit))
            return false;
        // O hitstop da Bola de Fogo e o dos disparos nao se somam: vale a maior extensao.
        double hold = Math.Max(fireball?.FlashHoldSeconds(a) ?? 0, shots?.FlashHoldSeconds(a, Clock, ReducedMotion) ?? 0);
        return Clock - hit.At < 0.22 + hold;
    }
    /// <summary>Escolhe o quadro da animação e desenha a sombra, a criatura e sua marca.</summary>
    private void DrawPiece(CreatureState a)
    {
        var p = PiecePosition(a);
        float lift = a == Dragged ? 7 : 0;
        if (a.IsAlive)
        {
            DrawSetTransform(p, 0, new Vector2(1, 0.31f));
            DrawCircle(Vector2.Zero, 23, new Color("252736"));
            DrawSetTransform(Vector2.Zero);
        }
        // Marca de garra: acima do piso e da sombra, abaixo do sprite.
        aim?.DrawGround(this, a);
        if (hitFeedback.TryGetValue(a, out var hit) && hit.Shielded && Clock - hit.At < 0.22f)
        {
            var absorption = new Color("78dcff");
            absorption.A = 1 - (Clock - hit.At) / 0.22f;
            DrawArc(p + Vector2.Up * a.Definition.SpriteSize * 0.42f, a.Definition.SpriteSize * 0.31f,
                0, Mathf.Tau, 24, absorption, 2, true);
        }
        float side = a.Definition.SpriteSize;
        if (a.Definition.Visuals is { } visuals)
        {
            var texture = animations.TryGetValue(a, out var playback) ? playback.TextureFor(a, Clock, AfterBattle) : visuals.Portrait;
            // A arena pode usar escala fracionaria via ResponsiveLayout. Alinhar o retângulo
            // à grade de pixels locais evita amostragem instável dos sprites nearest.
            var topLeft = (p - visuals.Pivot * (side / CreatureDefinition.AtlasCellSize) - new Vector2(0, lift)).Round();
            var box = new Rect2(topLeft, Vector2.One * side);
            DrawTextureRect(texture, box, false, Flashing(a) ? HitFlash : Colors.White);
        }
        else
        {
            float bob = Math.Abs(Mathf.Sin(Clock * 2.1f + a.Definition.AtlasColumn)) * 2;
            var topLeft = (p - new Vector2(side / 2, side - 5 + bob + lift)).Round();
            var box = new Rect2(topLeft, Vector2.One * side);
            int frame = Phase == ExpeditionPhase.Combat && a.Hits > 0 && a.Cooldown > a.AttackInterval - 0.28f ? 1 : 0;
            DrawTextureRectRegion(atlas, box, SpriteRegion(a.Definition.AtlasColumn, frame), Flashing(a) ? HitFlash : Colors.White);
        }
    }
    /// <summary>Ordena as peças vivas pela profundidade de desenho, preservando a ordem da formação nos empates.</summary>
    private void CollectVisibleUnits(IReadOnlyList<CreatureState> team)
    {
        foreach (var unit in team)
            if (unit.IsAlive) InsertVisibleUnit(unit);
    }

    private void InsertVisibleUnit(CreatureState unit)
    {
        float depth = Screen(unit.Position).Y;
        int index = visibleUnits.Count;
        while (index > 0 && Screen(visibleUnits[index - 1].Position).Y > depth) index--;
        visibleUnits.Insert(index, unit);
    }

    /// <summary>Desenha a plataforma, as criaturas, os ataques e as barras de vida na ordem de sobreposição.</summary>
    public override void _Draw()
    {
        if (Run == null) return;
        if (Phase == ExpeditionPhase.Preparation)
        {
            var hoveredCell = CellAt(GetLocalMousePosition());
            foreach (var cell in Run.Layout.AlliedCells)
            {
                if (hoveredCell != cell && Dragged?.Home != cell) continue;
                var outline = Diamond(Screen(cell), 67.5f, 31.2f);
                DrawColoredPolygon(outline, new Color(.6f, .89f, .79f, .14f));
                DrawPolyline([.. outline, outline[0]], new Color("a4dac3"), 2, true);
            }
        }
        float height = Screen(Run.Layout.Center).Y;
        foreach (int side in new[] { -1, 1 })
        {
            Vector2 tip = new(origin.X + side * 284, height), anchor = new(origin.X + side * 299, height - 27);
            DrawLine(anchor, tip, new Color("292634"), 6, true);
            DrawLine(anchor, tip, new Color("aa9575"), 2, true);
            DrawCircle(anchor, 5, new Color("6f6057"));
            DrawCircle(anchor, 2, new Color("ead9ad"));
        }
        fireball?.BeginDraw();
        fireball?.DrawGround(this);
        visibleUnits.Clear();
        CollectVisibleUnits(Run.Army);
        CollectVisibleUnits(Run.Foes);
        if (animatedRun == Run && animatedFloor == Run.Floor)
            foreach (var unit in animations.Keys)
                if (!unit.IsAlive) InsertVisibleUnit(unit);
        foreach (var a in visibleUnits)
        {
            if (a != Dragged) DrawPiece(a);
            fireball?.DrawAttached(this, a);
        }
        if (Dragged != null) DrawPiece(Dragged);
        fireball?.DrawAir(this);
        HunterShotOverlay.Draw(this, Run, shots, aim);
        for (int i = 0; i < Run.Traces.Count; i++)
        {
            var r = Run.Traces[i];
            // O rastro do disparo de Caçador cede ao VFX moderno; sem ele (orçamento, sem ligação) continua como fallback.
            if (shots?.SuppressesTrace(r) == true) continue;
            DrawLine(Screen(r.Origin) + Vector2.Up * 24, Screen(r.Target) + Vector2.Up * 24, new Color(1, .85f, .68f, (float)(r.TimeLeft * 4)), 2, true);
        }
        Interaction?.DrawAimTargets();
    }

    /// <summary>Barras de vida e sombra de chegada, na camada mais alta, acima dos halos aditivos.</summary>
    private void DrawBars()
    {
        if (Run == null) return;
        var c = barsLayer;
        usedBars.Clear();
        foreach (var a in visibleUnits)
        {
            if (!a.IsAlive) continue;
            bool hasShield = a.ShieldAmount > 0;
            var bar = new Rect2((PiecePosition(a) + new Vector2(-24, -Mathf.Round(a.Definition.SpriteSize * 0.9f + 10))).Round(), new Vector2(48, 8));
            var bounds = new Rect2(bar.Position, bar.Size + new Vector2(0, hasShield ? 7 : 0));
            while (usedBars.Any(r => r.Intersects(bounds.Grow(1)))) bounds.Position += Vector2.Up * 10;
            bar.Position = bounds.Position;
            usedBars.Add(bounds);
            c.DrawRect(bar, new Color("0d1020"));
            var fill = bar.Grow(-2);
            c.DrawRect(fill, new Color(a.IsEnemy ? "502b39" : "273e44"));
            fill.Size = new(Math.Max(1, Mathf.Round((float)(fill.Size.X * a.Health / a.MaxHealth))), fill.Size.Y);
            c.DrawRect(fill, new Color(a.IsEnemy ? "ff655e" : "7bd6b2"));
            bool shieldCap = a.ShieldAtCap || Interaction?.ShieldCapForAim(a) == true;
            if (hasShield)
            {
                var shield = new Rect2(bar.Position + new Vector2(0, 9), new Vector2(bar.Size.X, 6));
                c.DrawRect(shield, new Color("0d1020"));
                var shieldFill = shield.Grow(-1);
                c.DrawRect(shieldFill, new Color("234052"));
                float fraction = Mathf.Clamp((float)(a.ShieldAmount / CombatCaps.MaxShieldTotal), 0, 1);
                shieldFill.Size = new(Math.Max(1, Mathf.Round(shieldFill.Size.X * fraction)), shieldFill.Size.Y);
                c.DrawRect(shieldFill, new Color("78dcff"));
            }
            if (shieldCap || a.SlowAtCap)
            {
                var color = new Color(shieldCap ? "78dcff" : "cfb6ff");
                c.DrawString(ThemeDB.FallbackFont, bar.Position + new Vector2(0, -3),
                    shieldCap && a.SlowAtCap ? "Shield + slow cap" : shieldCap ? "Shield at cap" : "Slow at cap",
                    fontSize: 11, modulate: color);
            }
            if (a.IsEnemy) c.DrawColoredPolygon(Diamond(bar.Position + new Vector2(-4, 4), 3, 4), new Color("ff8272"));
        }
        if (ArrivalShade > 0) c.DrawRect(new Rect2(-300, -200, 2400, 1500), new Color(.07f, .09f, .15f, ArrivalShade * .87f));
    }
}
