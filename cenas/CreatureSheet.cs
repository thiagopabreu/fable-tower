using Godot;

public partial class CreatureSheet : Control
{
    private Label nameLabel, stats, trait, description, effect;
    private TextureRect portrait;
    private HBoxContainer origin;

    public override void _Ready()
    {
        nameLabel = GetNode<Label>("Nome");
        stats = GetNode<Label>("Atributos");
        trait = GetNode<Label>("Traco");
        description = GetNode<Label>("Descricao");
        effect = GetNode<Label>("Efeito");
        portrait = GetNode<TextureRect>("Retrato");
        origin = GetNode<HBoxContainer>("Origem");
    }

    /// <summary>Monta a ficha da criatura selecionada com retrato, raça, classe, marca e efeito.</summary>
    public void Present(ExpeditionRun run, CreatureState unit, Arena board)
    {
        Visible = unit != null;
        if (unit == null) return;
        var definition = unit.Definition;
        portrait.Texture = board.Portrait(unit.Kind);
        nameLabel.Text = definition.DisplayName;
        foreach (Node child in origin.GetChildren())
        {
            origin.RemoveChild(child);
            child.QueueFree();
        }
        AddBadge(run, unit, definition.Race, "Raça");
        AddBadge(run, unit, definition.ClassName, "Classe");
        trait.Text = unit.Mark == 0 ? "Traço comum" : "✦  " + run.MarkNames[unit.Mark];
        description.Text = run.MarkDescriptions[unit.Mark];
        var bonus = Math.Round(100 * (run.Rules.SynergyMultiplier - 1));
        effect.Text = $"Um aliado próximo da mesma raça ou classe\nativa +{bonus}% de ataque uma única vez.";
        if (unit.IsEnemy)
            effect.Text = unit.Kind == 9
                ? $"A cada {run.Enemies.AttacksPerBellStrike} ataques, o sino causa {run.Enemies.BellStrikeDamage} de\ndano aos demais aliados."
                : "Ataca o adversário vivo mais próximo.";
        UpdateStats(run, unit);
    }

    private void AddBadge(ExpeditionRun run, CreatureState unit, string tag, string category)
    {
        var badge = new SynergyBadge();
        origin.AddChild(badge);
        badge.Configure(tag, category, 0, unit.IsEnemy
            ? "Característica desta criatura adversária." : SynergyBadge.Describe(run.Rules, tag));
    }

    /// <summary>Exibe os atributos efetivos do momento, incluindo vida, defesa frontal e ataque com sinergia.</summary>
    public void UpdateStats(ExpeditionRun run, CreatureState unit)
    {
        var definition = unit.Definition;
        var defense = run.IsFrontline(unit) ? Math.Round(100 * run.Rules.FrontDamageReduction) : 0;
        string cost = unit.IsEnemy ? "—" : $"{definition.ManaCost} mana";
        string link = run.IsLinked(unit) ? "  (vínculo ativo)" : "";
        stats.Text = FormattableString.Invariant($"Vida   {Math.Ceiling(unit.Health)} / {unit.MaxHealth}       Custo   {cost}\nAtaque   {run.AttackPower(unit):F1}{link}\nIntervalo   {unit.AttackInterval:F2} s       Alcance   {Math.Max(1, definition.AttackRange):F1} casas\nMovimento   {run.Rules.MovementSpeed:F2} casa/s\nRedução de dano frontal   {defense}%");
    }
}
