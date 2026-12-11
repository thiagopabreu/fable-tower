using Godot;

[Tool]
public partial class CardEtching : Control
{
    private Color tint = new("dbb276");
    private RuneDefinition rune;
    [Export]
    public Color Tint
    {
        get => tint;
        set { tint = value; QueueRedraw(); }
    }

    internal void SetRune(RuneDefinition definition)
    {
        if (rune == definition) return;
        rune = definition;
        QueueRedraw();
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
        if (rune != null) DrawRune();
    }

    private void DrawRune()
    {
        Vector2 center = Size / 2 + Vector2.Up * 4;
        switch (rune.Effect)
        {
            case RuneEffect.Shield:
                DrawGlyph(center,
                    [new(-17, -17), new(17, -17), new(15, 5), new(9, 14), new(0, 21), new(-9, 14), new(-15, 5)],
                    new Color("8adfff"));
                break;
            case RuneEffect.Slow:
                var blue = new Color("adbdff");
                for (int y = -10; y <= 10; y += 10)
                    DrawPolyline([center + new Vector2(-18, y), center + new Vector2(-9, y - 4),
                        center + new Vector2(0, y), center + new Vector2(9, y + 4),
                        center + new Vector2(18, y)], blue, 3, true);
                break;
            case RuneEffect.DirectDamage when rune.Id == "rune_brasa":
                DrawGlyph(center,
                    [new(2, -22), new(12, -10), new(10, -2), new(17, -6), new(20, 7),
                        new(14, 16), new(0, 21), new(-12, 16), new(-17, 6), new(-13, -5), new(-9, 2)],
                    new Color("ffab79"));
                break;
            case RuneEffect.DirectDamage:
                DrawGlyph(center, [new(4, -22), new(-13, 1), new(-2, 1), new(-6, 21),
                    new(15, -5), new(3, -5)], new Color("ffe197"));
                break;
        }
    }

    private void DrawGlyph(Vector2 center, Vector2[] points, Color color)
    {
        for (int i = 0; i < points.Length; i++)
            points[i] += center;
        DrawColoredPolygon(points, new Color(color, 0.32f));
        DrawPolyline([..points, points[0]], color, 2, true);
    }
}
