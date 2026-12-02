using Godot;

[Tool]
public partial class ManaCrystal : Control
{
    /// <summary>Desenha as quatro faces do cristal proporcionalmente ao espaço reservado para o ícone.</summary>
    public override void _Draw()
    {
        Vector2 top = new(Size.X / 2, 1), bottom = new(Size.X / 2, Size.Y - 1);
        Vector2 left = new(2, Size.Y * 0.57f), right = new(Size.X - 2, Size.Y * 0.57f);
        Vector2 center = Size * new Vector2(0.55f, 0.62f);
        DrawColoredPolygon([top, right, center], new Color("9ff9ed"));
        DrawColoredPolygon([top, center, left], new Color("52bcca"));
        DrawColoredPolygon([left, center, bottom], new Color("287b9d"));
        DrawColoredPolygon([center, right, bottom], new Color("57d8d1"));
    }
}
