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
    private Label floorLabel, manaLabel, message, pageLabel, synergyTitle, tooltipText;
    private Control synergyGroup, tooltip;
    private VBoxContainer badges;
    private CreatureSheet sheet;
    private Button start, reroll, previous, next;
    private int page;
    private const int PageSize = 5;
    private Dictionary<string, int> displayed = new(), counts = new();
    private bool synergiesInitialized;
    private ExpeditionRun run;
    private Arena board;

    public override void _Ready()
    {
        hand = GetNode<HBoxContainer>("Base/Mao");
        pager = GetNode<HBoxContainer>("Base/Controles/Paginas");
        previous = pager.GetNode<Button>("Anterior");
        next = pager.GetNode<Button>("Proxima");
        pageLabel = pager.GetNode<Label>("Indice");
        floorLabel = GetNode<Label>("Cabecalho/Andar");
        manaLabel = GetNode<Label>("Base/Controles/Reserva/Mana");
        message = GetNode<Label>("Mensagem");
        start = GetNode<Button>("Base/Controles/Iniciar");
        reroll = GetNode<Button>("Base/Controles/Renovar");
        sheet = GetNode<CreatureSheet>("Ficha");
        Panel = GetNode<PhasePanel>("Dinamico");
        synergyGroup = GetNode<Control>("Sinergias");
        synergyTitle = synergyGroup.GetNode<Label>("Titulo");
        badges = synergyGroup.GetNode<VBoxContainer>("Lista");
        tooltip = GetNode<Control>("DicaSinergia");
        tooltipText = tooltip.GetNode<Label>("Margem/Texto");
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
        var offer = run.Offers[page * PageSize + slot];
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
        floorLabel.Text = $"Andar {run.Floor:D2} / {run.Rules.FinalFloor:D2}";
        manaLabel.Text = run.Mana.ToString();
        message.Text = note;
        tooltip.Hide();
        synergyGroup.Visible = inspected == null && (preparing || phase == ExpeditionPhase.Combat);
        start.Visible = reroll.Visible = hand.Visible = preparing;
        pager.Hide();
        sheet.Present(run, inspected, board);
        Panel.Present(phase, run, losses, inspected != null);
        UpdateSynergies();
        if (preparing) PresentHand();
    }

    /// <summary>Calcula a página válida e reaproveita os controles de carta para apresentar as ofertas disponíveis.</summary>
    private void PresentHand()
    {
        reroll.Text = $"Renovar  ·  {run.Rules.RerollCost} mana";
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
            card.Present(offer, offer == null ? null : board.Portrait(offer.Kind),
                offer == null ? "" : run.MarkNames[offer.Mark],
                offer != null && run.Mana >= offer.Definition.ManaCost && run.Army.Count < 8);
        }
    }

    /// <summary>Atualiza os vínculos e a ficha aberta enquanto o combate altera as posições e os atributos.</summary>
    public void UpdateCombat(CreatureState inspected)
    {
        UpdateSynergies();
        if (inspected != null) sheet.UpdateStats(run, inspected);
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
        synergyTitle.Text = $"Sinergias ativas   ·   {displayed.Count}";
        foreach (string tag in displayed.Keys.Order(StringComparer.Ordinal))
        {
            var badge = new SynergyBadge();
            badges.AddChild(badge);
            string category = run.Species.Any(species => species.Race == tag) ? "Raça" : "Classe";
            badge.Configure(tag, category, displayed[tag],
                SynergyBadge.Describe(run.Rules, tag) + $"\n{displayed[tag]} aliados vinculados agora.");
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
