using Godot;

public partial class SummonCard : Control
{
    [Signal] public delegate void InspectRequestedEventHandler(int slot);
    [Signal] public delegate void SummonRequestedEventHandler(int slot);
    private Button frame, summon;
    private Label nameLabel, cost, trait;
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
        etching = GetNode<CardEtching>("Etching");
        portrait = GetNode<TextureRect>("Portrait");
        border = GetNode<ColorRect>("Border");
        frameStyle = (StyleBoxFlat)frame.GetThemeStylebox("normal").Duplicate();
        frame.AddThemeStyleboxOverride("normal", frameStyle);
    }

    private void RequestInspection() => EmitSignal(SignalName.InspectRequested, GetIndex());
    private void RequestSummon() => EmitSignal(SignalName.SummonRequested, GetIndex());

    /// <summary>Atualiza retrato, custo e disponibilidade da oferta.</summary>
    public void Present(CreatureState card, Texture2D texture, bool canAfford, bool hasFormationSpace)
    {
        foreach (Control child in GetChildren()) child.Visible = card != null || child == nameLabel;
        if (card == null)
        {
            nameLabel.Text = "Summoned";
            return;
        }
        var species = card.Definition;
        var edge = species.CardTint.Darkened(0.23f);
        frameStyle.BorderColor = edge;
        frame.TooltipText = $"Inspect {species.DisplayName}";
        etching.Tint = species.CardTint;
        portrait.Texture = texture;
        border.Color = edge;
        nameLabel.Text = species.DisplayName;
        cost.Text = $"◆ {species.ManaCost}";
        trait.Text = species.Race;
        trait.AddThemeColorOverride("font_color", edge.Lightened(0.35f));
        summon.Disabled = !canAfford || !hasFormationSpace;
        summon.Text = canAfford && !hasFormationSpace ? "Formation full" : "Summon";
    }
}
