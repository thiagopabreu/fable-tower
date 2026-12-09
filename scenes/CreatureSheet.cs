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
        AddBadge(unit, definition.Race, "Race");
        AddBadge(unit, definition.ClassName, "Class");
        trait.Text = unit.Mark == 0 ? "Common trait" : "✦  " + run.MarkNames[unit.Mark];
        description.Text = run.MarkDescriptions[unit.Mark];
        effect.Text = "Race and class count toward team composition.";
        if (definition.BellStrikeInterval > 0)
            effect.Text = $"Every {definition.BellStrikeInterval} attacks, the bell deals {definition.BellStrikeDamage} damage\nto the other opponents.";
        else if (unit.IsEnemy)
            effect.Text = "Attacks the nearest living opponent.";
        UpdateStats(run, unit);
    }

    private void AddBadge(CreatureState unit, string tag, string category)
    {
        var badge = new SynergyBadge();
        origin.AddChild(badge);
        badge.Configure(tag, category, unit.IsEnemy
            ? "Trait of this enemy creature." : "Counts once per living species with this trait.");
    }

    /// <summary>Exibe os atributos efetivos do momento, incluindo vida, defesa frontal e ataque.</summary>
    public void UpdateStats(ExpeditionRun run, CreatureState unit)
    {
        var definition = unit.Definition;
        var defense = run.IsFrontline(unit) ? Math.Round(100 * run.Rules.FrontDamageReduction) : 0;
        string cost = unit.IsEnemy ? "—" : $"{definition.ManaCost} mana";
        stats.Text = FormattableString.Invariant($"Health   {Math.Ceiling(unit.Health)} / {unit.MaxHealth}       Cost   {cost}\nAttack   {unit.Damage:F1}\nInterval   {unit.AttackInterval:F2} s       Range   {Math.Max(1, definition.AttackRange):F1} cells\nMovement   {run.Rules.MovementSpeed:F2} cells/s\nFrontline damage reduction   {defense}%");
    }
}
