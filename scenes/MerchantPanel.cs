using Godot;

public partial class MerchantPanel : VBoxContainer
{
    [Signal] public delegate void PurchaseRequestedEventHandler(int slot);
    [Signal] public delegate void LeaveRequestedEventHandler();
    private VBoxContainer stock;
    private readonly List<Button> slots = [];

    public override void _Ready() => stock = GetNode<VBoxContainer>("Stock");

    public void Present(RewardNode node, Inventory inventory)
    {
        Visible = node is { State: NodeState.Open, Kind: NodeKind.Merchant };
        if (!Visible) return;
        while (slots.Count < node.Stock.Count)
        {
            int slot = slots.Count;
            var button = new Button { MouseDefaultCursorShape = CursorShape.PointingHand };
            button.Pressed += () => EmitSignal(SignalName.PurchaseRequested, slot);
            stock.AddChild(button);
            slots.Add(button);
        }
        for (int index = 0; index < slots.Count; index++)
        {
            var button = slots[index];
            button.Visible = index < node.Stock.Count && !node.Stock[index].Sold;
            if (!button.Visible) continue;
            var item = node.Stock[index].Item;
            string blocker = inventory.PurchaseBlocker(item);
            button.Text = $"{item.DisplayName}  ·  {item.Price} coins";
            button.TooltipText = Describe(item) + (blocker == null ? "" : $"\n{blocker}");
            button.Disabled = blocker != null;
        }
    }

    internal static string Describe(ItemDefinition item) => item.Effect switch
    {
        ItemEffect.FrontlineMaxHealth => FormattableString.Invariant(
            $"Frontline allies gain +{item.Amount:P0} maximum health in combat, without healing."),
        ItemEffect.HealFraction => FormattableString.Invariant(
            $"Heals {item.Amount:P0} of a living ally's base maximum health outside combat."),
        _ => "Fully heals a living ally outside combat."
    };

    private void RequestLeave() => EmitSignal(SignalName.LeaveRequested);
}
