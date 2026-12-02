using Godot;

[Tool]
public partial class CardEtching : Control
{
    private Color tint = new("dbb276");
    [Export]
    public Color Tint
    {
        get => tint;
        set { tint = value; QueueRedraw(); }
    }

    /// <summary>Desenha a gravura com a cor da espécie, adaptando a moldura ao tamanho da carta.</summary>
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), tint.Darkened(0.82f));
        var ink = new Color(tint, 0.22f);
        DrawArc(Size / 2, 39, 0, Mathf.Tau, 40, ink, 1, true);
        DrawArc(Size / 2, 35, 0, Mathf.Tau, 40, ink, 1, true);
        foreach (var corner in new Vector2[] { new(2, 2), new(Size.X - 2, 2), new(2, Size.Y - 2), Size - new Vector2(2, 2) })
        {
            var inward = (Size / 2 - corner).Sign();
            DrawPolyline([corner + new Vector2(inward.X * 12, 0), corner, corner + new Vector2(0, inward.Y * 12)], tint);
        }
        for (int i = 0; i < 14; i++)
            DrawCircle(new(8 + i * 47 % 129, 8 + i * i * 7 % 79), 1, ink.Lightened(0.15f));
    }
}
