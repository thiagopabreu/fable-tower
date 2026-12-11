using Godot;

public partial class MerchantPanel : VBoxContainer
{
    [Signal] public delegate void PurchaseRequestedEventHandler(int slot);
    [Signal] public delegate void LeaveRequestedEventHandler();
    private VBoxContainer stock;
    private readonly List<(VBoxContainer Row, Button Buy, Label Effect)> slots = [];

    public override void _Ready() => stock = GetNode<VBoxContainer>("Stock");

    public void Present(RewardNode node, Inventory inventory)
    {
        Visible = node is { State: NodeState.Open, Kind: NodeKind.Merchant };
        if (!Visible) return;
        while (slots.Count < node.Stock.Count)
        {
            int slot = slots.Count;
            var row = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 1);
            var button = new Button { Name = "Buy", MouseDefaultCursorShape = CursorShape.PointingHand };
            button.Pressed += () => EmitSignal(SignalName.PurchaseRequested, slot);
            var effect = new Label
            {
                Name = "Effect",
                HorizontalAlignment = HorizontalAlignment.Center,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                MouseFilter = MouseFilterEnum.Ignore
            };
            effect.AddThemeFontSizeOverride("font_size", 13);
            effect.AddThemeColorOverride("font_color", new Color("bac2cb"));
            row.AddChild(button);
            row.AddChild(effect);
            stock.AddChild(row);
            slots.Add((row, button, effect));
        }
        for (int index = 0; index < slots.Count; index++)
        {
            var (row, button, effect) = slots[index];
            row.Visible = index < node.Stock.Count && !node.Stock[index].Sold;
            if (!row.Visible) continue;
            var item = node.Stock[index].Item;
            string blocker = inventory.PurchaseBlocker(item);
            button.Text = $"{item.DisplayName}  ·  {item.Price} coins";
            button.TooltipText = Describe(item) + (blocker == null ? "" : $"\n{blocker}");
            button.Disabled = blocker != null;
            effect.Text = Describe(item, compact: true);
        }
    }

    internal static string Describe(ItemDefinition item, bool compact = false) => item.Effect switch
    {
        ItemEffect.FrontlineMaxHealth when compact =>
            FormattableString.Invariant($"+{item.Amount:P0} max health for frontline allies in combat."),
        ItemEffect.FrontlineMaxHealth => FormattableString.Invariant(
            $"Frontline allies gain +{item.Amount:P0} maximum health in combat, without healing."),
        ItemEffect.HealFraction when compact =>
            FormattableString.Invariant($"Heals {item.Amount:P0} of base max health outside combat."),
        ItemEffect.HealFraction => FormattableString.Invariant(
            $"Heals {item.Amount:P0} of a living ally's base maximum health outside combat."),
        _ => "Fully heals a living ally outside combat."
    };

    private void RequestLeave() => EmitSignal(SignalName.LeaveRequested);
}
