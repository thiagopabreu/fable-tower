using Godot;

public partial class CreatureSheet : Control
{
    private Label nameLabel, stats, trait, description, effect;
    private TextureRect portrait;
    private HBoxContainer origin;

    public override void _Ready()
    {
        nameLabel = GetNode<Label>("Name");
        stats = GetNode<Label>("Stats");
        trait = GetNode<Label>("Trait");
        description = GetNode<Label>("Description");
        effect = GetNode<Label>("Effect");
        portrait = GetNode<TextureRect>("Portrait");
        origin = GetNode<HBoxContainer>("Tags");
    }

    /// <summary>Monta a ficha da criatura selecionada com retrato, raça, classe, marca e efeito.</summary>
    public void Present(ExpeditionRun run, CreatureState unit, Arena board)
    {
        Visible = unit != null;
        if (unit == null) return;
        var definition = unit.Definition;
        portrait.Texture = board.Portrait(definition);
        nameLabel.Text = definition.DisplayName;
        foreach (Node child in origin.GetChildren())
        {
            origin.RemoveChild(child);
            child.QueueFree();
        }
        AddBadge(run, unit, definition.Race, "Race");
        AddBadge(run, unit, definition.ClassName, "Class");
        trait.Text = unit.Mark == 0 ? "Common trait" : "✦  " + run.MarkNames[unit.Mark];
        description.Text = run.MarkDescriptions[unit.Mark];
        var bonus = Math.Round(100 * (run.Rules.SynergyMultiplier - 1));
        effect.Text = $"A nearby ally of the same race or class\ngrants a single +{bonus}% attack bonus.";
        if (definition.BellStrikeInterval > 0)
            effect.Text = $"Every {definition.BellStrikeInterval} attacks, the bell deals {definition.BellStrikeDamage} damage\nto the other opponents.";
        else if (unit.IsEnemy)
            effect.Text = "Attacks the nearest living opponent.";
        UpdateStats(run, unit);
    }

    private void AddBadge(ExpeditionRun run, CreatureState unit, string tag, string category)
    {
        var badge = new SynergyBadge();
        origin.AddChild(badge);
        badge.Configure(tag, category, 0, unit.IsEnemy
            ? "Trait of this enemy creature." : SynergyBadge.Describe(run.Rules, tag));
    }

    /// <summary>Exibe os atributos efetivos do momento, incluindo vida, defesa frontal e ataque com sinergia.</summary>
    public void UpdateStats(ExpeditionRun run, CreatureState unit)
    {
        var definition = unit.Definition;
        var defense = run.IsFrontline(unit) ? Math.Round(100 * run.Rules.FrontDamageReduction) : 0;
        string cost = unit.IsEnemy ? "—" : $"{definition.ManaCost} mana";
        string link = run.IsLinked(unit) ? "  (synergy active)" : "";
        stats.Text = FormattableString.Invariant($"Health   {Math.Ceiling(unit.Health)} / {unit.MaxHealth}       Cost   {cost}\nAttack   {run.AttackPower(unit):F1}{link}\nInterval   {unit.AttackInterval:F2} s       Range   {Math.Max(1, definition.AttackRange):F1} cells\nMovement   {run.Rules.MovementSpeed:F2} cells/s\nFrontline damage reduction   {defense}%");
    }
}
