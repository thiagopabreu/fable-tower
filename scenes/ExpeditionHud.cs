using System.Globalization;
using Godot;

public partial class ExpeditionHud : Control
{
    [Signal] public delegate void StartRequestedEventHandler();
    /// <summary>Pedido para jogar a carta da mão: invocar a criatura ou iniciar a conjuração da Runa.</summary>
    [Signal] public delegate void PlayRequestedEventHandler(int index);
    [Signal] public delegate void InspectRequestedEventHandler(CreatureState unit);
    [Signal] public delegate void InspectRuneRequestedEventHandler(int slot);
    [Signal] public delegate void AimConsumableRequestedEventHandler(string itemId);
    [Signal] public delegate void CloseAimRequestedEventHandler();
    [Signal] public delegate void RestartWithSeedRequestedEventHandler(string seed);
    [Export] public PackedScene CardScene { get; set; }
    public PhasePanel Panel { get; private set; }
    private HBoxContainer hand;
    private Label floorLabel, manaLabel, message, compositionCounts, coins, seedLabel, artifacts;
    private Label runeName, runeDetails;
    private LineEdit seedInput;
    private Control runePreview;
    private VBoxContainer consumables;
    private readonly Dictionary<string, Button> consumableButtons = new(StringComparer.Ordinal);
    private Control composition;
    private RewardMapPanel routeMap;
    private Vector2 routeMapHome;
    private CreatureSheet sheet;
    private Button start, cancelAim, closeRune;
    private bool preparing;
    private readonly List<SummonCard> cards = [];
    /// <summary>A escala conserva a mão inteira e os controles na composição de 1.152 px.</summary>
    private const float CardScale = 0.73f;
    private int previewSlot = -1;
    private int displayedLivingAllies;
    private ExpeditionRun run;
    private Arena board;

    public override void _Ready()
    {
        hand = GetNode<HBoxContainer>("Base/Hand");
        floorLabel = GetNode<Label>("Header/Floor");
        coins = GetNode<Label>("Header/Coins");
        seedLabel = GetNode<Label>("Header/Seed");
        seedInput = GetNode<LineEdit>("Header/SeedInput");
        manaLabel = GetNode<Label>("Base/Controls/Reserve/Mana");
        message = GetNode<Label>("Message");
        start = GetNode<Button>("Base/Controls/Start");
        artifacts = GetNode<Label>("Base/Controls/Artifacts");
        consumables = GetNode<VBoxContainer>("Base/Controls/Consumables");
        cancelAim = GetNode<Button>("Base/Controls/CancelAim");
        runePreview = GetNode<Control>("RunePreview");
        runeName = runePreview.GetNode<Label>("Name");
        runeDetails = runePreview.GetNode<Label>("Details");
        closeRune = runePreview.GetNode<Button>("Close");
        sheet = GetNode<CreatureSheet>("CreatureSheet");
        Panel = GetNode<PhasePanel>("PhasePanel");
        routeMap = GetNode<RewardMapPanel>("RouteMap");
        routeMapHome = routeMap.Position;
        routeMap.NodeSelected += Panel.RequestOpen;
        composition = GetNode<Control>("TeamComposition");
        compositionCounts = composition.GetNode<Label>("Counts");
    }

    /// <summary>Carta da mão na posição indicada, ou nulo se ainda não existir.</summary>
    public SummonCard CardAt(int slot) => slot >= 0 && slot < cards.Count ? cards[slot] : null;

    /// <summary>Cria as cartas que faltam, cada uma dentro de um espaço do tamanho reduzido que ocupa na mão.</summary>
    private void EnsureCards(int count)
    {
        while (cards.Count < count)
        {
            var card = CardScene.Instantiate<SummonCard>();
            var space = new Control { CustomMinimumSize = card.CustomMinimumSize * CardScale, MouseFilter = MouseFilterEnum.Ignore };
            space.AddChild(card);
            card.Scale = Vector2.One * CardScale;
            card.Slot = cards.Count;
            card.InspectRequested += InspectSlot;
            card.SummonRequested += PlaySlot;
            hand.AddChild(space);
            cards.Add(card);
        }
    }

    /// <summary>Abre a ficha apropriada à carta.</summary>
    private void InspectSlot(int slot)
    {
        if (run == null || slot < 0 || slot >= run.Hand.Count) return;
        if (run.Hand[slot].IsRune)
            EmitSignal(SignalName.InspectRuneRequested, slot);
        else if (run.PreviewCreature(slot) is { } preview)
            EmitSignal(SignalName.InspectRequested, preview);
    }
    private void PlaySlot(int slot) => EmitSignal(SignalName.PlayRequested, slot);
    private void RequestStart() => EmitSignal(SignalName.StartRequested);
    private void CloseSheet() => EmitSignal(SignalName.InspectRequested, default(Variant));
    private void CancelAim() => EmitSignal(SignalName.CloseAimRequested);
    private void ApplySeed() => EmitSignal(SignalName.RestartWithSeedRequested, seedInput.Text);

    public void PresentSeedChoice(long configuredSeed) =>
        seedInput.Text = configuredSeed < 0 ? string.Empty : configuredSeed.ToString(CultureInfo.InvariantCulture);

    /// <summary>Atualiza os controles da HUD conforme a fase, a seleção e o saldo da partida.</summary>
    public void Present(ExpeditionRun currentRun, Arena arena, ExpeditionPhase phase, CreatureState inspected,
        string note, int losses, int aimingSlot = -1, int inspectedRuneSlot = -1, bool aimingConsumable = false)
    {
        run = currentRun;
        board = arena;
        preparing = phase == ExpeditionPhase.Preparation;
        bool inCombat = phase == ExpeditionPhase.Combat;
        previewSlot = aimingSlot >= 0 ? aimingSlot : inspectedRuneSlot;
        seedLabel.Text = $"Seed {run.Seed.ToString(CultureInfo.InvariantCulture)}";
        coins.Text = $"Coins {run.Coins}/{run.Inventory.MaximumCoins}";
        floorLabel.Text = $"Floor {run.Floor:D2} / {run.Map.FinalFloor:D2}";
        manaLabel.Text = run.Mana.ToString();
        message.Text = note;
        composition.Visible = inspected == null && previewSlot < 0 && (preparing || inCombat);
        cancelAim.Visible = aimingConsumable;
        start.Visible = preparing;
        start.Disabled = aimingConsumable || aimingSlot >= 0;
        hand.Visible = preparing || inCombat;
        sheet.Present(run, inspected, board);
        Panel.Present(phase, run, losses, inspected != null);
        routeMap.Visible = inspected == null && previewSlot < 0 && !aimingConsumable;
        routeMap.Position = preparing || inCombat ? routeMapHome
            : new Vector2(Panel.Position.X - routeMap.Size.X - 16, routeMapHome.Y);
        routeMap.Present(run, phase == ExpeditionPhase.Reward && routeMap.Visible);
        UpdateComposition(run.Army.Count(unit => unit.IsAlive));
        PresentItems(preparing || phase == ExpeditionPhase.Reward);
        if (hand.Visible) PresentHand(aimingSlot);
        PresentRunePreview(aimingSlot >= 0);
    }

    /// <summary>Apresenta a mão inteira (sem paginação). Criaturas só ficam habilitadas na preparação; Runas, nas duas fases.</summary>
    private void PresentHand(int aimingSlot)
    {
        int count = run.Hand.Count;
        EnsureCards(count);
        for (int slot = 0; slot < cards.Count; slot++)
        {
            var card = cards[slot];
            card.GetParent<Control>().Visible = slot < count;
            if (slot >= count) continue;
            var entry = run.Hand[slot];
            bool canAfford = run.Mana >= entry.ManaCost;
            if (entry.IsRune) card.PresentRune(entry.Rune, canAfford, aimingSlot == slot, ShieldCapCount(entry.Rune));
            else card.PresentCreature(entry.Creature, board.Portrait(entry.Creature), canAfford, run.HasFormationSpace, preparing);
        }
    }

    private void PresentItems(bool canUseConsumables)
    {
        var heldArtifacts = run.Rules.Items.Where(item => run.Inventory.HasArtifact(item.Id)).ToArray();
        artifacts.Visible = heldArtifacts.Length > 0;
        artifacts.Text = string.Join(", ", heldArtifacts.Select(item => item.DisplayName));
        artifacts.TooltipText = string.Join("\n", heldArtifacts.Select(item => MerchantPanel.Describe(item)));

        consumables.Visible = canUseConsumables && run.Inventory.TotalConsumables > 0;
        if (!consumables.Visible) return;
        foreach (var button in consumableButtons.Values)
            button.Hide();
        foreach (var item in run.Rules.Items)
        {
            int count = run.Inventory.ConsumableCount(item.Id);
            if (count == 0) continue;
            if (!consumableButtons.TryGetValue(item.Id, out var button))
            {
                button = new Button { MouseDefaultCursorShape = CursorShape.PointingHand };
                string itemId = item.Id;
                button.Pressed += () => EmitSignal(SignalName.AimConsumableRequested, itemId);
                consumableButtons.Add(itemId, button);
                consumables.AddChild(button);
            }
            button.Show();
            button.Text = $"{item.DisplayName}  ×{count}";
            button.TooltipText = MerchantPanel.Describe(item);
        }
    }

    private int ShieldCapCount(RuneDefinition rune)
    {
        if (rune.Effect != RuneEffect.Shield) return 0;
        int count = 0;
        foreach (var target in run.Army)
            if (BoardInteraction.ShieldCapFor(rune, target)) count++;
        return count;
    }

    private void PresentRunePreview(bool aiming)
    {
        var rune = previewSlot >= 0 && previewSlot < run.Hand.Count ? run.Hand[previewSlot].Rune : null;
        runePreview.Visible = rune != null;
        if (!runePreview.Visible) return;
        runeName.Text = rune.DisplayName;
        closeRune.Text = aiming ? "Cancel aim" : "Close";
        int caps = ShieldCapCount(rune);
        string target = rune.Target == RuneTarget.Ally ? "living ally" : "living enemy";
        string description = $"{SummonCard.Describe(rune)}   ·   {rune.ManaCost} mana\nTarget: {target}\nEthereal: removed from the deck when cast.";
        if (caps > 0)
            description += $"\nShield at cap for {caps} target(s).";
        if (runeDetails.Text != description) runeDetails.Text = description;
    }

    public void UpdateCombat(CreatureState inspected)
    {
        int livingAllies = run.Army.Count(unit => unit.IsAlive);
        if (livingAllies != displayedLivingAllies)
            UpdateComposition(livingAllies);
        if (inspected != null) sheet.UpdateStats(run, inspected);
        for (int slot = 0; slot < run.Hand.Count; slot++)
            if (run.Hand[slot].Rune is { Effect: RuneEffect.Shield } rune)
                cards[slot].PresentRuneCaps(ShieldCapCount(rune));
        if (previewSlot >= 0) PresentRunePreview(aiming: false);
    }

    private void UpdateComposition(int livingAllies)
    {
        displayedLivingAllies = livingAllies;
        var (races, classes) = run.CountComposition();
        var rows = new List<string>();
        foreach (var synergy in run.Rules.Synergies.OrderBy(rule => rule.Category).ThenBy(rule => rule.Trait, StringComparer.Ordinal))
        {
            var traits = synergy.Category == TraitCategory.Race ? races : classes;
            int count = traits.GetValueOrDefault(synergy.Trait);
            bool active = run.Synergies.IsActive(synergy.Id);
            if (count == 0 && !active) continue;
            int missing = Math.Max(0, synergy.Threshold - count);
            string status = active ? "Active this battle" : missing == 0 ? "Ready for battle" : $"Need {missing} more";
            rows.Add($"{synergy.Trait}   {count}/{synergy.Threshold} species\n{status} · {DescribeCompositionEffect(synergy)}");
        }
        compositionCounts.Text = rows.Count == 0 ? "No synergy traits in formation." : string.Join("\n\n", rows);
    }

    private static string DescribeCompositionEffect(SynergyDefinition synergy) => FormattableString.Invariant(synergy.Effect switch
    {
        SynergyEffect.MaxHealthFlat => $"+{synergy.Value:0} max health",
        SynergyEffect.AttackMultiplier => $"Attack ×{synergy.Value:0.##}",
        SynergyEffect.PowerMultiplier => $"Power ×{synergy.Value:0.##}",
        _ => $"Hunter shot charges in {synergy.Interval:0.##} s"
    });
}
