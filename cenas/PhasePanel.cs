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
        eyebrow.Text = lift ? "ELEVADOR" : "RESULTADO";
        heading.Text = phase switch
        {
            ExpeditionPhase.Ascent => $"Rumo ao andar {run.Floor + 1:D2}",
            ExpeditionPhase.Reward => "Andar conquistado",
            ExpeditionPhase.Victory => "A torre é sua",
            _ => "A formação caiu"
        };
        summary.Text = $"{run.Army.Count} sobreviventes   ·   {losses} baixas";
        liftSummary.Visible = lift;
        summary.Visible = !lift;
        detail.Visible = reward;
        detail.Text = $"Ao subir: +{run.Rules.ManaPerFloor} mana. A vida restante é mantida.\nEscolha sua recompensa.";
        ending.Visible = !reward && !lift;
        ending.Text = phase == ExpeditionPhase.Victory ? "O sino silenciou no último andar." : $"Sua expedição terminou no andar {run.Floor}.";
        progress.Visible = lift;
        if (lift) progress.Value = 0;
        discover.Visible = reward && run.Undiscovered.Count > 0;
        mana.Visible = reward;
        mana.Text = $"Receber +{run.Rules.BonusMana} mana extra e subir";
        restart.Visible = !reward && !lift;
    }
}
