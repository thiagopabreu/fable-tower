using Godot;

public partial class PhasePanel : Control
{
    [Signal] public delegate void RewardChosenEventHandler(bool mana);
    [Signal] public delegate void RestartRequestedEventHandler();
    private Label eyebrow, heading, summary, detail, liftSummary, ending;
    private Button discover, mana, restart;
    private ProgressBar progress;

    public override void _Ready()
    {
        eyebrow = GetNode<Label>("Eyebrow");
        heading = GetNode<Label>("Heading");
        summary = GetNode<Label>("Summary");
        detail = GetNode<Label>("Detail");
        liftSummary = GetNode<Label>("LiftSummary");
        ending = GetNode<Label>("Ending");
        discover = GetNode<Button>("Discover");
        mana = GetNode<Button>("Mana");
        restart = GetNode<Button>("Restart");
        progress = GetNode<ProgressBar>("Progress");
    }

    private void SelectDiscovery() => EmitSignal(SignalName.RewardChosen, false);
    private void SelectMana() => EmitSignal(SignalName.RewardChosen, true);
    private void RequestRestart() => EmitSignal(SignalName.RestartRequested);
    public void SetProgress(double value) => progress.Value = value;

    /// <summary>Exibe os controles de recompensa, subida ou resultado final conforme a fase da partida.</summary>
    public void Present(ExpeditionPhase phase, ExpeditionRun run, int losses, bool inspecting)
    {
        Visible = !inspecting && phase is not (ExpeditionPhase.Preparation or ExpeditionPhase.Combat);
        if (!Visible) return;
        bool lift = phase == ExpeditionPhase.Ascent;
        bool reward = phase == ExpeditionPhase.Reward;
        eyebrow.Text = lift ? "LIFT" : "RESULT";
        heading.Text = phase switch
        {
            ExpeditionPhase.Ascent => $"Ascending to floor {run.Floor + 1:D2}",
            ExpeditionPhase.Reward => "Floor cleared",
            ExpeditionPhase.Victory => "The tower is yours",
            ExpeditionPhase.Stalemate => "Combat stalled",
            _ => "Your formation fell"
        };
        summary.Text = phase == ExpeditionPhase.Stalemate
            ? $"No winner   ·   {run.CombatTicks:N0} ticks"
            : $"{run.Army.Count} survivors   ·   {losses} casualties";
        liftSummary.Visible = lift;
        summary.Visible = !lift;
        detail.Visible = reward;
        detail.Text = $"Ascending grants +{run.Rules.ManaPerFloor} mana. Survivors keep their remaining health.\nChoose your reward.";
        ending.Visible = !reward && !lift;
        ending.Text = phase switch
        {
            ExpeditionPhase.Victory => "The bell fell silent on the final floor.",
            ExpeditionPhase.Stalemate => "Neither side prevailed. Restart the expedition from floor 1.",
            _ => $"Your expedition ended on floor {run.Floor}."
        };
        progress.Visible = lift;
        if (lift) progress.Value = 0;
        discover.Visible = reward && run.UndiscoveredCount > 0;
        mana.Visible = reward;
        mana.Text = $"Gain +{run.Rules.BonusMana} bonus mana and ascend";
        restart.Visible = !reward && !lift;
    }
}
