using Godot;

public partial class SynergyBadge : HBoxContainer
{
    private static readonly Dictionary<string, (string Color, string Pixels)> Glyphs = new()
    {
        ["Autômato"] = ("deb879", "0011100/0100010/1101011/1000001/1101011/0100010/0011100"),
        ["Elemental"] = ("fb9466", "0001000/0011000/0011010/0111110/1101111/1100111/0111110"),
        ["Bestial"] = ("a7d899", "0100010/1010101/0101010/0001000/0011100/0111110/0110110"),
        ["Sentinela"] = ("8bcadf", "1111111/1100011/1100011/0100010/0110110/0011100/0001000"),
        ["Arcanista"] = ("b6a0ed", "0001000/0001000/0011100/1111111/0011100/0001000/0001000"),
        ["Duelista"] = ("f0c48e", "0000011/0000111/0001110/1011100/0111000/0010100/0100000"),
        ["Sombra"] = ("bc92d0", "0011100/0110000/1100000/1100000/1110001/0111110/0011100"),
        ["Executor"] = ("de8879", "0111000/0111100/0001110/0001011/0010011/0100000/1000000"),
        ["Vidente"] = ("f3ac96", "0000000/0011100/0100010/1001001/0100010/0011100/0000000"),
        ["Soberano"] = ("f1d38b", "0001000/1001001/1101011/0111110/0111110/0000000/0111110"),
        ["Chefe"] = ("eea45c", "1000001/1100011/0111110/1101011/1111111/0011100/0010100"),
    };

    /// <summary>Gera a descrição do vínculo com o alcance e o multiplicador do balanceamento atual.</summary>
    public static string Describe(GameRules rules, string tag) => FormattableString.Invariant(
        $"Dois aliados com {tag} a até {rules.SynergyRadius:F1} casas recebem +{Math.Round(100 * (rules.SynergyMultiplier - 1))}% de ataque. O bônus é aplicado uma vez por criatura.");

    /// <summary>Combina o símbolo da raça ou classe com o nome e a quantidade de aliados beneficiados.</summary>
    public void Configure(string tag, string category, int count, string description)
    {
        TooltipText = $"{category} · {tag}\n{description}";
        MouseFilter = MouseFilterEnum.Stop;
        AddThemeConstantOverride("separation", 8);
        var (color, pixels) = Glyphs.GetValueOrDefault(tag,
            ("abdace", "0001000/0010100/0100010/1000001/0100010/0010100/0001000"));
        var icon = new BadgeIcon(new Color(color), pixels.Split('/'));
        AddChild(icon);
        var caption = new Label { Text = count > 0 ? $"{tag}   ×{count}" : tag, MouseFilter = MouseFilterEnum.Ignore };
        caption.AddThemeFontSizeOverride("font_size", 15);
        AddChild(caption);
    }

    public override GodotObject _MakeCustomTooltip(string text) => new Label
    {
        Text = text, CustomMinimumSize = new Vector2(260, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart
    };

    private partial class BadgeIcon : Control
    {
        private readonly Color color;
        private readonly string[] pixels;

        public BadgeIcon(Color color, string[] pixels)
        {
            this.color = color;
            this.pixels = pixels;
            MouseFilter = MouseFilterEnum.Ignore;
            CustomMinimumSize = new Vector2(28, 28);
        }

        public override void _Draw()
        {
            var center = Size / 2;
            DrawCircle(center, 13, color.Darkened(0.77f));
            DrawArc(center, 12.5f, 0, Mathf.Tau, 28, color.Darkened(0.25f), 1, true);
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 7; x++)
                    if (pixels[y][x] == '1')
                        DrawRect(new Rect2(center + new Vector2(x * 2 - 7, y * 2 - 7), new Vector2(2, 2)), color);
        }
    }
}
