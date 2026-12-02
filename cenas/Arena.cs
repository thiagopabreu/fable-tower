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
    private Vector2 groundOrigin, origin;
    private int paintedFloor;
    private readonly Dictionary<Vector2I, Vector2I> tiles = [];
    private readonly Texture2D atlas = GD.Load<Texture2D>("res://art/criaturas.png");
    private Vector2 LiftOffset => new(0, -18 * Mathf.Sin(Ascent * Mathf.Pi));
    /// <summary>Recorta a coluna da espécie no atlas e reutiliza o retrato nas cartas e na ficha.</summary>
    public AtlasTexture Portrait(int kind)
    {
        if (!portraits.TryGetValue(kind, out var texture))
            portraits[kind] = texture = new AtlasTexture { Atlas = atlas, Region = new Rect2(kind * 64, 0, 64, 64) };
        return texture;
    }
    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        StartingCell.GetNode<Sprite2D>("Previa").Hide();
        groundOrigin = Ground.Position;
        origin = groundOrigin + Ground.MapToLocal(Vector2I.Zero);
        foreach (var c in Ground.GetUsedCells())
            if (Ground.GetCellSourceId(c) == 0) tiles[c] = Ground.GetCellAtlasCoords(c);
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
        if (Run != null) UpdateFloor();
        Sky.QueueRedraw();
        QueueRedraw();
    }
    private static Vector2[] Diamond(Vector2 p, float w, float h) =>
        [p + Vector2.Up * h, p + Vector2.Right * w, p + Vector2.Down * h, p + Vector2.Left * w];
    private Vector2 PiecePosition(CreatureState a) => a == Dragged ? DragPosition : Screen(a.Position);
    /// <summary>Escolhe o quadro da animação e desenha a sombra, a criatura e sua marca.</summary>
    private void DrawPiece(CreatureState a)
    {
        var p = PiecePosition(a);
        float lift = a == Dragged ? 7 : 0;
        DrawSetTransform(p, 0, new Vector2(1, 0.31f));
        DrawCircle(Vector2.Zero, 23, new Color("252736"));
        DrawSetTransform(Vector2.Zero);
        float bob = Math.Abs(Mathf.Sin(Clock * 2.1f + a.Kind)) * 2;
        float side = a.Kind == 9 ? 94.4f : 80;
        var box = new Rect2(p - new Vector2(side / 2, side - 5 + bob + lift), Vector2.One * side);
        int frame = Phase == ExpeditionPhase.Combat && a.Hits > 0 && a.Cooldown > a.AttackInterval - 0.28f ? 1 : 0;
        DrawTextureRectRegion(atlas, box, new Rect2(a.Kind * 64, frame * 64, 64, 64), a.Flash > 0 ? new Color(1.45f, 1.32f, 1.21f) : Colors.White);
        if (a.Mark != 0) DrawColoredPolygon(Diamond(p + new Vector2(22, -15 - lift), 3, 5), new Color("ffe3ab"));
    }
    /// <summary>Ordena as peças vivas pela profundidade de desenho, preservando a ordem da formação nos empates.</summary>
    private void CollectVisibleUnits(Godot.Collections.Array<CreatureState> team)
    {
        foreach (var unit in team)
        {
            if (!unit.IsAlive) continue;
            float depth = Screen(unit.Position).Y;
            int index = visibleUnits.Count;
            while (index > 0 && Screen(visibleUnits[index - 1].Position).Y > depth) index--;
            visibleUnits.Insert(index, unit);
        }
    }

    /// <summary>Desenha a plataforma, as criaturas, os ataques e as barras de vida na ordem de sobreposição.</summary>
    public override void _Draw()
    {
        if (Run == null) return;
        if (Phase == ExpeditionPhase.Preparation)
            for (int y = 2; y < 4; y++)
                for (int x = 0; x < 4; x++)
                {
                    Vector2 c = new(x, y);
                    if (CellAt(GetLocalMousePosition()) != c && Dragged?.Home != c) continue;
                    var outline = Diamond(Screen(c), 67.5f, 31.2f);
                    DrawColoredPolygon(outline, new Color(.6f, .89f, .79f, .14f));
                    DrawPolyline([.. outline, outline[0]], new Color("a4dac3"), 2, true);
                }
        float height = Screen(new(1.5f, 1.5f)).Y;
        foreach (int side in new[] { -1, 1 })
        {
            Vector2 tip = new(origin.X + side * 284, height), anchor = new(origin.X + side * 299, height - 27);
            DrawLine(anchor, tip, new Color("292634"), 6, true);
            DrawLine(anchor, tip, new Color("aa9575"), 2, true);
            DrawCircle(anchor, 5, new Color("6f6057"));
            DrawCircle(anchor, 2, new Color("ead9ad"));
        }
        visibleUnits.Clear();
        CollectVisibleUnits(Run.Army);
        CollectVisibleUnits(Run.Foes);
        foreach (var a in visibleUnits) if (a != Dragged) DrawPiece(a);
        if (Dragged != null) DrawPiece(Dragged);
        foreach (var r in Run.Traces)
            DrawLine(Screen(r.Origin) + Vector2.Up * 24, Screen(r.Target) + Vector2.Up * 24, new Color(1, .85f, .68f, (float)(r.TimeLeft * 4)), 2, true);
        usedBars.Clear();
        foreach (var a in visibleUnits)
        {
            var bar = new Rect2((PiecePosition(a) + new Vector2(-24, a.Kind == 9 ? -95 : -82)).Round(), new Vector2(48, 8));
            while (usedBars.Any(r => r.Intersects(bar.Grow(1)))) bar.Position += Vector2.Up * 10;
            usedBars.Add(bar);
            DrawRect(bar, new Color("0d1020"));
            var fill = bar.Grow(-2);
            DrawRect(fill, new Color(a.IsEnemy ? "502b39" : "273e44"));
            fill.Size = new(Math.Max(1, Mathf.Round((float)(fill.Size.X * a.Health / a.MaxHealth))), fill.Size.Y);
            DrawRect(fill, new Color(a.IsEnemy ? "ff655e" : "7bd6b2"));
            if (a.IsEnemy) DrawColoredPolygon(Diamond(bar.Position + new Vector2(-4, 4), 3, 4), new Color("ff8272"));
        }
        if (ArrivalShade > 0) DrawRect(new Rect2(-300, -200, 2400, 1500), new Color(.07f, .09f, .15f, ArrivalShade * .87f));
    }
}
