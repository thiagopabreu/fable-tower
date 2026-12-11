using Godot;

public partial class BoardInteraction : Node
{
    [Export] private Arena Board { get; set; }
    [Signal] public delegate void UnitInspectedEventHandler(CreatureState unit);
    [Signal] public delegate void PlacementRequestedEventHandler(CreatureState unit, Vector2 cell);
    [Signal] public delegate void InspectionClosedEventHandler();
    /// <summary>Emitido quando o jogador seleciona uma criatura viva durante a mira.</summary>
    [Signal] public delegate void TargetPickedEventHandler(CreatureState unit);
    /// <summary>Durante a mira, o clique esquerdo seleciona um alvo.</summary>
    public bool Aiming => aimTargets.Count > 0;
    private IReadOnlyList<CreatureState> aimTargets = [];
    private RuneDefinition aimedRune;
    private CreatureState pressedUnit;
    private Vector2 pressPoint, grabOffset;
    public void BeginAim(IReadOnlyList<CreatureState> targets, RuneDefinition rune = null)
    {
        ClearDrag();
        aimTargets = targets;
        aimedRune = rune;
    }

    public void ClearAim()
    {
        aimTargets = [];
        aimedRune = null;
    }

    internal static bool ShieldCapFor(RuneDefinition rune, CreatureState unit) =>
        rune is { Effect: RuneEffect.Shield } && unit is { IsAlive: true, IsEnemy: false } &&
        unit.Effects.CheckShield((float)rune.Amount) is ShieldCheck.AtInstanceCap or ShieldCheck.AtTotalCap;

    public bool ShieldCapForAim(CreatureState unit) => ShieldCapFor(aimedRune, unit);

    /// <summary>Desenha o contorno dos candidatos na arena. Âmbar sinaliza um alvo que rejeita o escudo.</summary>
    public void DrawAimTargets()
    {
        foreach (var unit in aimTargets)
        {
            var feet = Board.Screen(unit.Position);
            var outline = new Rect2(feet - new Vector2(24, 66), new Vector2(48, 71));
            Color color = ShieldCapForAim(unit) ? new Color(1f, 0.68f, 0.30f) : new Color(0.56f, 0.94f, 0.79f);
            Board.DrawRect(outline, color, filled: false, width: 2f);
        }
    }

    /// <summary>Seleciona a criatura mais à frente quando várias silhuetas cobrem o ponto clicado.</summary>
    private CreatureState HitTest(Vector2 point, IEnumerable<CreatureState> units = null)
    {
        CreatureState front = null;
        float depth = float.NegativeInfinity;
        foreach (var unit in units ?? Board.Run.Army.Concat(Board.Run.Foes))
        {
            var feet = Board.Screen(unit.Position);
            if (unit.IsAlive && feet.Y > depth && new Rect2(feet - new Vector2(23, 68), new Vector2(46, 75)).HasPoint(point))
            {
                front = unit;
                depth = feet.Y;
            }
        }
        return front;
    }

    /// <summary>Inicia a seleção no tabuleiro depois que os controles da HUD tiveram a oportunidade de receber o clique.</summary>
    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            ClearDrag();
            EmitSignal(SignalName.InspectionClosed);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (Board.Run == null || Board.Phase == ExpeditionPhase.Ascent ||
            input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click) return;
        var point = Board.GetGlobalTransformWithCanvas().AffineInverse() * click.Position;
        if (Aiming)
        {
            if ((HitTest(point, aimTargets) ?? HitTest(point)) is { } target)
            {
                EmitSignal(SignalName.TargetPicked, target);
                GetViewport().SetInputAsHandled();
            }
            return;
        }
        pressedUnit = HitTest(point);
        if (pressedUnit == null) return;
        pressPoint = point;
        grabOffset = Board.Screen(pressedUnit.Position) - point;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Acompanha o gesto e usa a distância percorrida para distinguir um clique de inspeção de um arraste.</summary>
    public override void _Input(InputEvent input)
    {
        if (Aiming && input is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            EmitSignal(SignalName.InspectionClosed);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (pressedUnit == null || input is not InputEventMouse mouse) return;
        var point = Board.GetGlobalTransformWithCanvas().AffineInverse() * mouse.Position;
        if (input is InputEventMouseMotion)
        {
            if (Board.Phase == ExpeditionPhase.Preparation && !pressedUnit.IsEnemy && point.DistanceTo(pressPoint) > 5)
                Board.Dragged = pressedUnit;
            if (Board.Dragged != null) Board.DragPosition = point + grabOffset;
            return;
        }
        if (input is not InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }) return;
        if (Board.Dragged != null)
        {
            var occupant = HitTest(point);
            var cell = occupant != null && !occupant.IsEnemy && occupant != pressedUnit ? occupant.Home : Board.CellAt(point);
            EmitSignal(SignalName.PlacementRequested, pressedUnit, cell);
        }
        else if (point.DistanceTo(pressPoint) <= 5)
            EmitSignal(SignalName.UnitInspected, pressedUnit);
        ClearDrag();
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Descarta o arraste se a janela perder o foco antes de o botão do mouse ser solto.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut) ClearDrag();
    }

    public void ClearDrag()
    {
        pressedUnit = null;
        Board.Dragged = null;
    }
}
