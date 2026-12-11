using Godot;

public partial class PhasePanel : Control
{
    [Signal] public delegate void OpenRequestedEventHandler();
    [Signal] public delegate void ClaimRequestedEventHandler();
    [Signal] public delegate void AscendRequestedEventHandler();
    [Signal] public delegate void RestartRequestedEventHandler();
    private Label eyebrow, heading, summary, detail, liftSummary, ending;
    private Button open, claim, ascend, restart;
    private MerchantPanel merchant;
    private ColorRect backdrop;
    private ProgressBar progress;

    public override void _Ready()
    {
        eyebrow = GetNode<Label>("Eyebrow");
        heading = GetNode<Label>("Heading");
        summary = GetNode<Label>("Summary");
        detail = GetNode<Label>("Detail");
        liftSummary = GetNode<Label>("LiftSummary");
        ending = GetNode<Label>("Ending");
        open = GetNode<Button>("Open");
        claim = GetNode<Button>("Claim");
        ascend = GetNode<Button>("Ascend");
        restart = GetNode<Button>("Restart");
        merchant = GetNode<MerchantPanel>("Merchant");
        backdrop = GetNode<ColorRect>("Backdrop");
        merchant.Resized += FitBackdrop;
        progress = GetNode<ProgressBar>("Progress");
    }

    private void RequestOpen() => EmitSignal(SignalName.OpenRequested);
    private void RequestClaim() => EmitSignal(SignalName.ClaimRequested);
    private void RequestAscend() => EmitSignal(SignalName.AscendRequested);
    private void RequestRestart() => EmitSignal(SignalName.RestartRequested);
    public void SetProgress(double value) => progress.Value = value;

    /// <summary>Exibe os controles do nó, da subida ou do resultado conforme a fase da partida.</summary>
    public void Present(ExpeditionPhase phase, ExpeditionRun run, int losses, bool inspecting)
    {
        Visible = !inspecting && phase is not (ExpeditionPhase.Preparation or ExpeditionPhase.Combat);
        if (!Visible) return;
        bool lift = phase == ExpeditionPhase.Ascent;
        bool reward = phase == ExpeditionPhase.Reward;
        var node = reward ? run.CurrentNode : null;
        eyebrow.Text = lift ? "LIFT" : reward ? "FLOOR CLEARED" : "RESULT";
        heading.Text = phase switch
        {
            ExpeditionPhase.Ascent => $"Ascending to floor {run.Floor + 1:D2}",
            ExpeditionPhase.Reward => node?.Kind switch
            {
                NodeKind.Chest => "Chest",
                NodeKind.Merchant => "Merchant",
                NodeKind.BonusMana => "Bonus mana",
                _ => "Floor cleared"
            },
            ExpeditionPhase.Victory => "The tower is yours",
            ExpeditionPhase.Stalemate => "Combat stalled",
            _ => "Your formation fell"
        };
        summary.Text = phase == ExpeditionPhase.Stalemate
            ? $"No winner   ·   {run.CombatTicks:N0} ticks"
            : $"{run.Army.Count} survivors   ·   {losses} casualties" +
                (run.LootCoins > 0 ? $"   ·   +{run.LootCoins} coins" : "");
        liftSummary.Visible = lift;
        summary.Visible = !lift;
        detail.Visible = reward;
        detail.Text = node?.State switch
        {
            NodeState.Resolved => "Survivors keep their remaining health.",
            NodeState.Open => node.Kind switch
            {
                NodeKind.Chest when node.ChestSpeciesId != null =>
                    $"{run.Species.First(species => species.SpeciesId == node.ChestSpeciesId).DisplayName} to discard  +  {node.ChestCoins} coins",
                NodeKind.Chest => $"+{node.ChestMana} mana  +  {node.ChestCoins} coins",
                NodeKind.BonusMana => $"Gain +{run.Rules.BonusMana} mana.",
                _ => DescribeMerchantBalance(node, run.Coins)
            },
            _ => ""
        };
        ending.Visible = !reward && !lift;
        ending.Text = phase switch
        {
            ExpeditionPhase.Victory => "The bell fell silent on the final floor.",
            ExpeditionPhase.Stalemate => "Neither side prevailed. Restart the expedition from floor 1.",
            _ => $"Your expedition ended on floor {run.Floor}."
        };
        progress.Visible = lift;
        if (lift) progress.Value = 0;
        open.Visible = node?.State == NodeState.Closed;
        open.Text = node?.Kind == NodeKind.Merchant ? "Visit merchant" : "Open reward";
        claim.Visible = node is { State: NodeState.Open, Kind: not NodeKind.Merchant };
        claim.Text = node?.Kind == NodeKind.Chest ? "Collect chest contents" : "Collect bonus mana";
        ascend.Visible = node?.State == NodeState.Resolved;
        ascend.Text = $"Ascend  ·  +{run.Rules.ManaPerFloor} mana";
        merchant.Present(node, run.Inventory);
        FitBackdrop();
        restart.Visible = !reward && !lift;
    }

    private void FitBackdrop()
    {
        backdrop.OffsetBottom = merchant.Visible
            ? Math.Max(Size.Y, merchant.Position.Y + merchant.Size.Y + 24)
            : Size.Y;
    }

    private static string DescribeMerchantBalance(RewardNode node, int coins)
    {
        var available = node.Stock.Where(slot => !slot.Sold).ToArray();
        string balance = $"Available coins: {coins}";
        return available.Length > 0 && available.All(slot => slot.Item.Price > coins)
            ? $"{balance} · No affordable items"
            : balance;
    }
}
