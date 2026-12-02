using Godot;

public partial class BoardInteraction : Node
{
    [Export] private Arena Board { get; set; }
    [Signal] public delegate void UnitInspectedEventHandler(CreatureState unit);
    [Signal] public delegate void PlacementRequestedEventHandler(CreatureState unit, Vector2 cell);
    [Signal] public delegate void InspectionClosedEventHandler();
    private CreatureState pressedUnit;
    private Vector2 pressPoint, grabOffset;
    /// <summary>Seleciona a criatura mais à frente quando várias silhuetas cobrem o ponto clicado.</summary>
    private CreatureState HitTest(Vector2 point)
    {
        CreatureState front = null;
        float depth = float.NegativeInfinity;
        foreach (var unit in Board.Run.Army.Concat(Board.Run.Foes))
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
            return;
        }
        if (Board.Run == null || Board.Phase == ExpeditionPhase.Ascent ||
            input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click) return;
        var point = Board.GetGlobalTransformWithCanvas().AffineInverse() * click.Position;
        pressedUnit = HitTest(point);
        if (pressedUnit == null) return;
        pressPoint = point;
        grabOffset = Board.Screen(pressedUnit.Position) - point;
        GetViewport().SetInputAsHandled();
    }

    /// <summary>Acompanha o gesto e usa a distância percorrida para distinguir um clique de inspeção de um arraste.</summary>
    public override void _Input(InputEvent input)
    {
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
