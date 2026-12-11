using Godot;

public partial class RewardMapPanel : Control
{
    private const int TextSize = 14;
    private static readonly Color FrameColor = new("625343");
    private static readonly Color FutureEdgeColor = new("606b7e");
    private static readonly Color AvailableColor = new("f0cc90");
    private static readonly Color RouteColor = new("9fdec9");
    private Button[,] stops;
    private Button start, guardian;
    private ExpeditionRun run;
    private bool canChoose;

    private readonly StyleBoxFlat futureStyle = StopStyle("202a3b", "627086");
    private readonly StyleBoxFlat visitedStyle = StopStyle("24443e", "9fdec9");
    private readonly StyleBoxFlat availableStyle = StopStyle("765832", "f0cc90");
    private readonly StyleBoxFlat hoverStyle = StopStyle("8c6339", "ffe4b1");
    private readonly StyleBoxFlat endpointStyle = StopStyle("30293a", "ad8d66");

    public event Action<int, int> NodeSelected;

    public override void _Ready()
    {
        start = CreateMarker("Start", "Start", 76, visitedStyle);
        guardian = CreateMarker("Guardian", "Bell Guardian", 135, endpointStyle);
        Resized += LayoutStops;
    }

    public void Present(ExpeditionRun currentRun, bool choose)
    {
        if (run != currentRun)
        {
            run = currentRun;
            BuildStops();
        }
        canChoose = choose;
        for (int floor = 1; floor < run.Map.FinalFloor; floor++)
        {
            for (int lane = 0; lane < RewardMap.LaneCount; lane++)
            {
                var button = stops[floor - 1, lane];
                bool visited = WasChosen(floor, lane);
                string kind = KindName(run.Map.KindAt(floor, lane));
                button.Text = visited ? $"✓ {kind}" : kind;
                button.Disabled = !CanChoose(floor, lane);
                button.MouseDefaultCursorShape = button.Disabled ? CursorShape.Arrow : CursorShape.PointingHand;
                button.AddThemeStyleboxOverride("disabled", visited ? visitedStyle : futureStyle);
            }
        }
        guardian.AddThemeStyleboxOverride("disabled", run.Floor == run.Map.FinalFloor ? visitedStyle : endpointStyle);
        QueueRedraw();
    }

    private void BuildStops()
    {
        if (stops != null)
        {
            foreach (var button in stops)
            {
                RemoveChild(button);
                button.QueueFree();
            }
        }
        stops = new Button[run.Map.FinalFloor - 1, RewardMap.LaneCount];
        for (int floor = 1; floor < run.Map.FinalFloor; floor++)
        {
            for (int lane = 0; lane < RewardMap.LaneCount; lane++)
                stops[floor - 1, lane] = CreateStop(floor, lane);
        }
        LayoutStops();
    }

    private Button CreateStop(int floor, int lane)
    {
        string kind = KindName(run.Map.KindAt(floor, lane));
        var button = CreateMarker($"Stop_{floor:D2}_{lane}", kind, 88, futureStyle);
        button.TooltipText = $"After floor {floor:D2} · {kind}";
        button.FocusMode = FocusModeEnum.All;
        button.AddThemeStyleboxOverride("normal", availableStyle);
        button.AddThemeStyleboxOverride("hover", hoverStyle);
        button.AddThemeStyleboxOverride("pressed", availableStyle);
        button.Pressed += () => NodeSelected?.Invoke(floor, lane);
        return button;
    }

    private Button CreateMarker(string name, string caption, float width, StyleBoxFlat style)
    {
        var button = new Button
        {
            Name = name,
            Text = caption,
            Disabled = true,
            FocusMode = FocusModeEnum.None,
            Size = new Vector2(width, 23)
        };
        button.AddThemeFontSizeOverride("font_size", TextSize);
        button.AddThemeColorOverride("font_disabled_color", new Color("e0e3ec"));
        button.AddThemeStyleboxOverride("disabled", style);
        AddChild(button);
        return button;
    }

    private void LayoutStops()
    {
        if (run == null) return;
        int anchor = RewardMap.AnchorLane;
        start.Position = NodeCenter(0, anchor) - start.Size / 2;
        guardian.Position = NodeCenter(run.Map.FinalFloor, anchor) - guardian.Size / 2;
        for (int floor = 1; floor < run.Map.FinalFloor; floor++)
        {
            for (int lane = 0; lane < RewardMap.LaneCount; lane++)
            {
                var button = stops[floor - 1, lane];
                button.Position = NodeCenter(floor, lane) - button.Size / 2;
            }
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (run == null) return;
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0.07f, 0.10f, 0.16f, 0.95f));
        DrawLine(Vector2.Zero, new Vector2(Size.X, 0), FrameColor);
        var font = GetThemeDefaultFont();
        DrawString(font, new Vector2(18, 29), "Tower route", fontSize: 19, modulate: AvailableColor);
        for (int floor = 1; floor <= run.Map.FinalFloor; floor++)
        {
            Color color = floor == run.Floor ? AvailableColor : new Color("adb8c8");
            DrawString(font, new Vector2(18, NodeCenter(floor, 0).Y + 5), $"{floor:D2}", fontSize: TextSize, modulate: color);
        }
        DrawConnections(highlighted: false);
        DrawConnections(highlighted: true);
    }

    private void DrawConnections(bool highlighted)
    {
        for (int floor = 0; floor < run.Map.FinalFloor; floor++)
        {
            for (int lane = 0; lane < RewardMap.LaneCount; lane++)
            {
                for (int nextLane = 0; nextLane < RewardMap.LaneCount; nextLane++)
                {
                    if (!run.Map.HasConnection(floor, lane, nextLane)) continue;
                    bool fromRoute = WasChosen(floor, lane);
                    bool traveled = fromRoute && WasChosen(floor + 1, nextLane);
                    bool available = fromRoute && CanChoose(floor + 1, nextLane);
                    if ((traveled || available) != highlighted) continue;
                    Color color = traveled ? RouteColor : available ? AvailableColor : FutureEdgeColor;
                    DrawLine(NodeCenter(floor, lane), NodeCenter(floor + 1, nextLane), color, highlighted ? 2.5f : 1.25f, true);
                }
            }
        }
    }

    private Vector2 NodeCenter(int floor, int lane)
    {
        float x = Size.X * 0.5f + 10 + (lane - RewardMap.AnchorLane) * 98;
        float y = 53 + (Size.Y - 73) * (run.Map.FinalFloor - floor) / run.Map.FinalFloor;
        return new Vector2(x, y);
    }

    private bool WasChosen(int floor, int lane)
    {
        if (floor == 0)
            return lane == RewardMap.AnchorLane;
        if (floor == run.Map.FinalFloor)
            return lane == RewardMap.AnchorLane && run.Floor == floor;
        return floor <= run.Route.Count && run.Route[floor - 1] == lane;
    }

    private bool CanChoose(int floor, int lane) => canChoose && run.CanOpenNode(floor, lane);

    private static string KindName(NodeKind kind) => kind switch
    {
        NodeKind.Chest => "Chest",
        NodeKind.Merchant => "Merchant",
        _ => "Bonus mana"
    };

    private static StyleBoxFlat StopStyle(string fill, string outline) => new()
    {
        BgColor = new Color(fill),
        BorderColor = new Color(outline),
        BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
        CornerRadiusTopLeft = 5, CornerRadiusTopRight = 5, CornerRadiusBottomLeft = 5, CornerRadiusBottomRight = 5
    };
}
