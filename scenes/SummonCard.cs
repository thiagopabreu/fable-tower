using Godot;

public partial class SummonCard : Control
{
    [Signal] public delegate void InspectRequestedEventHandler(int slot);
    [Signal] public delegate void SummonRequestedEventHandler(int slot);
    private Button frame, summon;
    private Label nameLabel, cost, trait, runeCap;
    private CardEtching etching;
    private ColorRect border;
    private TextureRect portrait;
    private StyleBoxFlat frameStyle;

    /// <summary>Prepara os controles e uma moldura própria para que a cor de uma carta não altere as demais.</summary>
    public override void _Ready()
    {
        frame = GetNode<Button>("Frame");
        summon = GetNode<Button>("Summon");
        nameLabel = GetNode<Label>("Name");
        cost = GetNode<Label>("Cost");
        trait = GetNode<Label>("Trait");
        runeCap = GetNode<Label>("RuneCap");
        etching = GetNode<CardEtching>("Etching");
        portrait = GetNode<TextureRect>("Portrait");
        border = GetNode<ColorRect>("Border");
        frameStyle = (StyleBoxFlat)frame.GetThemeStylebox("normal").Duplicate();
        frame.AddThemeStyleboxOverride("normal", frameStyle);
    }

    /// <summary>Posição da carta na mão, definida pela HUD. Substitui o índice entre os irmãos, pois a carta fica dentro de um espaço próprio.</summary>
    public int Slot { get; set; }

    private void RequestInspection() => EmitSignal(SignalName.InspectRequested, Slot);
    private void RequestSummon() => EmitSignal(SignalName.SummonRequested, Slot);

    /// <summary>Atualiza retrato, custo e disponibilidade da carta de criatura. Fora da preparação ela fica desabilitada.</summary>
    public void PresentCreature(CreatureDefinition species, Texture2D texture, bool canAfford, bool hasFormationSpace, bool preparing)
    {
        runeCap.Hide();
        var edge = species.CardTint.Darkened(0.23f);
        frameStyle.BorderColor = edge;
        frame.TooltipText = $"Inspect {species.DisplayName}";
        etching.Tint = species.CardTint;
        etching.SetRune(null);
        portrait.Texture = texture;
        border.Color = edge;
        nameLabel.Text = species.DisplayName;
        cost.Text = $"◆ {species.ManaCost}";
        trait.Text = species.Race;
        trait.AddThemeColorOverride("font_color", edge.Lightened(0.35f));
        summon.Disabled = !preparing || !canAfford || !hasFormationSpace;
        summon.Text = !preparing ? "Preparation" : canAfford && !hasFormationSpace ? "Formation full" : "Summon";
    }

    /// <summary>Apresenta uma Runa. Ela pode ser conjurada na preparação e em combate, desde que haja mana.</summary>
    public void PresentRune(RuneDefinition rune, bool canAfford, bool aiming, int caps)
    {
        var tint = new Color(0.55f, 0.42f, 0.85f);
        var edge = tint.Darkened(0.23f);
        frameStyle.BorderColor = aiming ? tint.Lightened(0.5f) : edge;
        frame.TooltipText = $"Inspect {rune.DisplayName}";
        etching.Tint = tint;
        etching.SetRune(rune);
        portrait.Texture = null;
        border.Color = edge;
        nameLabel.Text = rune.DisplayName;
        cost.Text = $"◆ {rune.ManaCost}";
        trait.Text = Describe(rune);
        trait.AddThemeColorOverride("font_color", edge.Lightened(0.35f));
        summon.Disabled = !canAfford;
        summon.Text = aiming ? "Aiming…" : "Cast";
        PresentRuneCaps(caps);
    }

    public void PresentRuneCaps(int count)
    {
        bool visible = count > 0;
        if (runeCap.Visible != visible) runeCap.Visible = visible;
        string text = visible ? $"Shield at cap: {count}" : "";
        if (runeCap.Text != text) runeCap.Text = text;
    }

    internal static string Describe(RuneDefinition rune) => FormattableString.Invariant(rune.Effect switch
    {
        RuneEffect.DirectDamage => $"{rune.Amount:0.##} damage",
        RuneEffect.Shield => $"Shield {rune.Amount:0.##} / {rune.Duration:0.##} s",
        _ => $"Slow x{rune.Amount:0.##} / {rune.Duration:0.##} s"
    });
}
