using Godot;

public partial class SummonCard : Control
{
    [Signal] public delegate void InspectRequestedEventHandler(int slot);
    [Signal] public delegate void SummonRequestedEventHandler(int slot);
    private Button frame, summon;
    private Label nameLabel, cost, trait;
    private CardEtching etching;
    private ColorRect border, glow;
    private TextureRect portrait;
    private StyleBoxFlat frameStyle;
    private Tween pulse;
    private CreatureState previous;

    /// <summary>Prepara os controles e uma moldura própria para que a cor de uma carta não altere as demais.</summary>
    public override void _Ready()
    {
        frame = GetNode<Button>("Frame");
        summon = GetNode<Button>("Summon");
        nameLabel = GetNode<Label>("Name");
        cost = GetNode<Label>("Cost");
        trait = GetNode<Label>("Trait");
        etching = GetNode<CardEtching>("Etching");
        portrait = GetNode<TextureRect>("Portrait");
        border = GetNode<ColorRect>("Border");
        glow = GetNode<ColorRect>("Glow");
        frameStyle = (StyleBoxFlat)frame.GetThemeStylebox("normal").Duplicate();
        frame.AddThemeStyleboxOverride("normal", frameStyle);
    }

    private void RequestInspection() => EmitSignal(SignalName.InspectRequested, GetIndex());
    private void RequestSummon() => EmitSignal(SignalName.SummonRequested, GetIndex());

    /// <summary>Atualiza retrato, custo e disponibilidade. Inicia o brilho quando uma nova oferta marcada ocupa a carta.</summary>
    public void Present(CreatureState card, Texture2D texture, string markName, bool canAfford, bool hasFormationSpace)
    {
        bool changed = card != previous;
        previous = card;
        if (changed) pulse?.Kill();
        foreach (Control child in GetChildren()) child.Visible = card != null || child == nameLabel;
        glow.Visible = card != null && card.Mark != 0;
        if (card == null)
        {
            nameLabel.Text = "Summoned";
            return;
        }
        var species = card.Definition;
        var edge = card.Mark != 0 ? new Color("edc18b") : species.CardTint.Darkened(0.23f);
        frameStyle.BorderColor = edge;
        frame.TooltipText = $"Inspect {species.DisplayName}";
        etching.Tint = species.CardTint;
        portrait.Texture = texture;
        border.Color = edge;
        nameLabel.Text = species.DisplayName;
        cost.Text = $"◆ {species.ManaCost}";
        trait.Text = card.Mark != 0 ? "✦ " + markName : species.Race;
        trait.AddThemeColorOverride("font_color", edge.Lightened(0.35f));
        summon.Disabled = !canAfford || !hasFormationSpace;
        summon.Text = canAfford && !hasFormationSpace ? "Formation full" : "Summon";
        if (card.Mark == 0 || !changed) return;
        var material = (ShaderMaterial)glow.Material;
        material.SetShaderParameter("progress", 0f);
        pulse = CreateTween();
        var update = Callable.From<float>(value => material.SetShaderParameter("progress", value));
        pulse.TweenMethod(update, 0f, 1f, 0.85);
        pulse.TweenInterval(0.2);
        pulse.TweenMethod(update, 0f, 1f, 0.75);
    }
}
