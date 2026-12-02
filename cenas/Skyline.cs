using Godot;
[Tool]
public partial class Skyline : Node2D
{
    /// <summary>Desenha a torre ao fundo e desloca as correntes e travessas conforme o elevador sobe.</summary>
    public override void _Draw()
    {
        var arena = GetParent() as Arena;
        float clock = arena?.Clock ?? 0, ascent = arena?.Ascent ?? 0, travel = (arena?.Run?.Floor ?? 1) - 1 + ascent;
        DrawRect(new Rect2(0, 0, 1920, 1080), new Color("121827"));
        for (int i = 0; i < 86; i++)
            DrawCircle(new(i * 197.3f % 1152, (i * i * 5.7f + travel * 37) % 365 + 84), i % 4 == 0 ? 1.9f : 1.1f, new(.7f, .76f, .88f, .2f + .12f * Mathf.Sin(clock + i)));
        DrawCircle(new(610, 158), 39, new Color("434052"));
        DrawCircle(new(620, 150), 37, new Color("121827"));
        for (int layer = 0; layer < 2; layer++)
            for (int i = 0; i < 22; i++)
            {
                float x = i * 57 - 18 + layer * 13, y = 333 + layer * 48 + Mathf.Sin(i * 2.6f + layer) * 37 + 105 * (1 - Mathf.Exp(-travel * (.7f + layer * .4f)));
                Color color = new(layer == 0 ? "202638" : "252d40");
                DrawRect(new Rect2(x, y, 34, Math.Max(1, 1080 - y)), color);
                DrawColoredPolygon([new(x - 5, y), new(x + 17, y - 20 - i % 4 * 8), new(x + 39, y)], color);
                DrawRect(new Rect2(x + 14, y + 14, 5, 13), new Color("514653"));
            }
        foreach (int x in new[] { 66, 664 })
        {
            DrawLine(new(x, 80), new(x, 510), new Color("3b3948"), 2);
            for (int i = 0; i < 28; i++) DrawArc(new(x, 81 + i * 16 + ascent * 288 % 16), 3, 0, Mathf.Tau, 8, new Color("6c5d5e"), 1.3f, true);
            for (int i = 0; i < 4; i++)
            {
                float y = 75 + (i * 120 + travel * 480) % 480;
                var color = new Color(.53f, .46f, .37f, .72f * Mathf.SmoothStep(75, 120, y) * (1 - Mathf.SmoothStep(470, 550, y)));
                DrawLine(new(x - 8, y), new(x + 8, y), color, 3);
                DrawCircle(new(x, y), 4, color);
            }
        }
    }
}
