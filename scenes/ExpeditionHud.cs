using Godot;

public partial class ExpeditionHud : Control
{
    [Signal] public delegate void StartRequestedEventHandler();
    [Signal] public delegate void RerollRequestedEventHandler();
    [Signal] public delegate void PurchaseRequestedEventHandler(int index);
    [Signal] public delegate void InspectRequestedEventHandler(CreatureState unit);
    [Export] public PackedScene CardScene { get; set; }
    public PhasePanel Panel { get; private set; }
    private HBoxContainer hand, pager;
    private Label floorLabel, manaLabel, message, pageLabel, synergyTitle, tooltipText, compositionCounts;
    private Control synergyGroup, tooltip;
    private VBoxContainer badges;
    private CreatureSheet sheet;
    private Button start, reroll, previous, next;
    private int page;
    private const int PageSize = 5;
    private const int CompositionThreshold = 2;
    private int displayedLivingAllies;
    private Dictionary<string, int> displayed = new(), counts = new();
    private bool synergiesInitialized;
    private ExpeditionRun run;
    private Arena board;

    public override void _Ready()
    {
        hand = GetNode<HBoxContainer>("Base/Hand");
        pager = GetNode<HBoxContainer>("Base/Controls/Pages");
        previous = pager.GetNode<Button>("Previous");
        next = pager.GetNode<Button>("Next");
        pageLabel = pager.GetNode<Label>("Index");
        floorLabel = GetNode<Label>("Header/Floor");
        manaLabel = GetNode<Label>("Base/Controls/Reserve/Mana");
        message = GetNode<Label>("Message");
        start = GetNode<Button>("Base/Controls/Start");
        reroll = GetNode<Button>("Base/Controls/Reroll");
        sheet = GetNode<CreatureSheet>("CreatureSheet");
        Panel = GetNode<PhasePanel>("PhasePanel");
        synergyGroup = GetNode<Control>("Synergies");
        synergyTitle = synergyGroup.GetNode<Label>("Title");
        badges = synergyGroup.GetNode<VBoxContainer>("List");
        compositionCounts = synergyGroup.GetNode<Label>("Composition/Counts");
        tooltip = GetNode<Control>("SynergyTooltip");
        tooltipText = tooltip.GetNode<Label>("Margin/Text");
        foreach (SummonCard card in hand.GetChildren()) BindCard(card);
    }

    /// <summary>Conecta inspeção e compra tanto para as cartas da cena quanto para as instanciadas durante a partida.</summary>
    private void BindCard(SummonCard card)
    {
        card.InspectRequested += InspectSlot;
        card.SummonRequested += BuySlot;
    }
    /// <summary>Converte a posição visível na página em um índice de oferta antes de abrir a ficha.</summary>
    private void InspectSlot(int slot)
    {
        int index = page * PageSize + slot;
        if (index < 0 || index >= run.Offers.Count) return;
        var offer = run.Offers[index];
        if (offer != null) EmitSignal(SignalName.InspectRequested, offer);
    }
    private void BuySlot(int slot) => EmitSignal(SignalName.PurchaseRequested, page * PageSize + slot);
    private void RequestStart() => EmitSignal(SignalName.StartRequested);
    private void RequestReroll() => EmitSignal(SignalName.RerollRequested);
    private void CloseSheet() => EmitSignal(SignalName.InspectRequested, default(Variant));
    private void PreviousPage() { page--; PresentHand(); }
    private void NextPage() { page++; PresentHand(); }
    public void ResetPage() => page = 0;

    /// <summary>Atualiza os controles da HUD conforme a fase, a seleção e o saldo da partida.</summary>
    public void Present(ExpeditionRun currentRun, Arena arena, ExpeditionPhase phase, CreatureState inspected,
        string note, int losses)
    {
        run = currentRun;
        board = arena;
        bool preparing = phase == ExpeditionPhase.Preparation;
        floorLabel.Text = $"Floor {run.Floor:D2} / {run.Rules.FinalFloor:D2}";
        manaLabel.Text = run.Mana.ToString();
        message.Text = note;
        tooltip.Hide();
        synergyGroup.Visible = inspected == null && (preparing || phase == ExpeditionPhase.Combat);
        start.Visible = reroll.Visible = hand.Visible = preparing;
        pager.Hide();
        sheet.Present(run, inspected, board);
        Panel.Present(phase, run, losses, inspected != null);
        UpdateSynergies();
        UpdateComposition(run.Army.Count(unit => unit.IsAlive));
        if (preparing) PresentHand();
    }

    /// <summary>Calcula a página válida e reaproveita os controles de carta para apresentar as ofertas disponíveis.</summary>
    private void PresentHand()
    {
        reroll.Text = $"Reroll  ·  {run.Rules.RerollCost} mana";
        reroll.Disabled = run.Mana < run.Rules.RerollCost || run.Deck.Count == 0;
        int pages = Math.Max(1, (run.Offers.Count + PageSize - 1) / PageSize);
        page = Math.Clamp(page, 0, pages - 1);
        pager.Visible = pages > 1;
        previous.Disabled = page == 0;
        next.Disabled = page == pages - 1;
        pageLabel.Text = $"{page + 1} / {pages}";
        int count = Math.Min(PageSize, run.Offers.Count - page * PageSize);
        while (hand.GetChildCount() < count)
        {
            var card = CardScene.Instantiate<SummonCard>();
            hand.AddChild(card);
            BindCard(card);
        }
        for (int slot = 0; slot < hand.GetChildCount(); slot++)
        {
            var card = hand.GetChild<SummonCard>(slot);
            card.Visible = slot < count;
            if (!card.Visible) continue;
            var offer = run.Offers[page * PageSize + slot];
            bool canAfford = offer != null && run.Mana >= offer.Definition.ManaCost;
            card.Present(offer, offer == null ? null : board.Portrait(offer.Definition),
                offer == null ? "" : run.MarkNames[offer.Mark], canAfford, run.HasFormationSpace);
        }
    }

    /// <summary>Atualiza os vínculos e a ficha aberta enquanto o combate altera as posições e os atributos.</summary>
    public void UpdateCombat(CreatureState inspected)
    {
        UpdateSynergies();
        int livingAllies = run.Army.Count(unit => unit.IsAlive);
        if (livingAllies != displayedLivingAllies)
            UpdateComposition(livingAllies);
        if (inspected != null) sheet.UpdateStats(run, inspected);
    }

    private void UpdateComposition(int livingAllies)
    {
        displayedLivingAllies = livingAllies;
        var (races, classes) = run.CountComposition();
        var rows = races.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => $"Race: {pair.Key}  {pair.Value}/{CompositionThreshold}")
            .Concat(classes.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => $"Class: {pair.Key}  {pair.Value}/{CompositionThreshold}"));
        compositionCounts.Text = races.Count + classes.Count == 0
            ? "No composition traits present."
            : string.Join("\n", rows);
    }

    /// <summary>Compara as contagens atuais com as exibidas e reconstrói os emblemas apenas quando elas mudam.</summary>
    private void UpdateSynergies()
    {
        run.CountSynergies(counts);
        if (synergiesInitialized && displayed.Count == counts.Count &&
            counts.All(pair => displayed.TryGetValue(pair.Key, out int count) && count == pair.Value)) return;
        synergiesInitialized = true;
        (displayed, counts) = (counts, displayed);
        tooltip.Hide();
        foreach (Node child in badges.GetChildren())
        {
            badges.RemoveChild(child);
            child.QueueFree();
        }
        synergyTitle.Text = $"Active synergies   ·   {displayed.Count}";
        foreach (string tag in displayed.Keys.Order(StringComparer.Ordinal))
        {
            var badge = new SynergyBadge();
            badges.AddChild(badge);
            string category = run.Species.Any(species => species.Race == tag) ? "Race" : "Class";
            badge.Configure(tag, category, displayed[tag],
                SynergyBadge.Describe(run.Rules, tag) + $"\n{displayed[tag]} allies currently linked.");
            string text = badge.TooltipText;
            badge.TooltipText = "";
            badge.MouseEntered += () => ShowDetails(badge, text);
            badge.MouseExited += tooltip.Hide;
        }
    }

    /// <summary>Posiciona a descrição à esquerda do emblema e limita sua posição vertical à área da HUD.</summary>
    private void ShowDetails(Control badge, string text)
    {
        tooltipText.Text = text;
        tooltip.ResetSize();
        var row = GetGlobalTransform().AffineInverse() * badge.GlobalPosition;
        tooltip.Position = new Vector2(Math.Max(0, row.X - tooltip.Size.X - 12),
            Mathf.Clamp(row.Y, 0, Math.Max(0, Size.Y - tooltip.Size.Y)));
        tooltip.Show();
    }
}
