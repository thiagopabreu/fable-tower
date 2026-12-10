using Godot;

public partial class CreatureSheet : Control
{
    private Label caption, nameLabel, stats, trait, description, effect;
    private TextureRect portrait;
    private HBoxContainer origin;

    public override void _Ready()
    {
        caption = GetNode<Label>("Caption");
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
        caption.Text = definition.Level > 0 ? $"CREATURE SHEET  ·  LEVEL {definition.Level}" : "CREATURE SHEET";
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
        if (definition.TimedAttack is { } timed)
            effect.Text = DescribeSpecial(definition, timed);
        else if (definition.BellStrikeInterval > 0)
            effect.Text = $"Every {definition.BellStrikeInterval} attacks, the bell deals {definition.BellStrikeDamage} damage\nto the other opponents.";
        else if (unit.IsEnemy)
            effect.Text = "Attacks the nearest living opponent.";
        UpdateStats(run, unit);
    }

    private static string DescribeSpecial(CreatureDefinition definition, TimedAttackDefinition timed)
    {
        string trigger = definition.MaxMana > 0
            ? $"When mana reaches {definition.MaxMana} (+{definition.ManaPerHit} per basic hit),\nthe next attack"
            : $"After {timed.BasicHitsPerSpecial} basic hits, the next attack";
        string attribute = timed.SpecialScaling == SpecialScaling.Magic ? "Power" : "Attack";
        string fixedPart = timed.SpecialDamage > 0 ? $"{timed.SpecialDamage} + " : "";
        return FormattableString.Invariant($"{timed.SpecialName}\n{trigger}\ndeals {fixedPart}{timed.SpecialRatio:0.##} x {attribute} to one target.");
    }

    private void AddBadge(CreatureState unit, string tag, string category)
    {
        var badge = new SynergyBadge();
        origin.AddChild(badge);
        var explanation = unit.IsEnemy ? "Trait of this enemy creature." : "Counts once per living species with this trait.";
        if (!unit.IsEnemy)
            explanation += (category, tag) switch
            {
                ("Race", CombatSynergies.Human) =>
                    $"\n{CombatSynergies.Threshold} Human species: +{CombatSynergies.HumanMaxHealthBonus} maximum health without healing for Human allies during combat.",
                ("Class", CombatSynergies.Warrior) =>
                    FormattableString.Invariant($"\n{CombatSynergies.Threshold} Warrior species: +{CombatSynergies.WarriorAttackMultiplier - 1:P0} Attack (and physical skill damage) for Warrior allies during combat."),
                ("Class", CombatSynergies.Mage) =>
                    FormattableString.Invariant($"\n{CombatSynergies.Threshold} Mage species: +{CombatSynergies.MagePowerMultiplier - 1:P0} Power for Mage allies during combat."),
                _ => ""
            };
        badge.Configure(tag, category, explanation);
    }

    /// <summary>Exibe os atributos efetivos do momento, incluindo vida, defesa frontal e ataque.</summary>
    public void UpdateStats(ExpeditionRun run, CreatureState unit)
    {
        var definition = unit.Definition;
        var defense = run.IsFrontline(unit) ? Math.Round(100 * run.Rules.FrontDamageReduction) : 0;
        string cost = unit.IsEnemy ? "—" : $"{definition.ManaCost} mana";
        string power = unit.Power > 0 ? FormattableString.Invariant($"       Power   {unit.EffectivePower:F1}") : "";
        string mana = definition.MaxMana > 0 ? $"       Mana   {unit.Mana} / {definition.MaxMana}" : "";
        stats.Text = FormattableString.Invariant($"Health   {Math.Ceiling(unit.Health)} / {unit.MaxHealth}       Cost   {cost}\nAttack   {unit.EffectiveAttack:F1}{power}\nInterval   {unit.AttackInterval:F2} s       Range   {Math.Max(1, definition.AttackRange):F1} cells\nMovement   {run.Rules.MovementSpeed:F2} cells/s{mana}\nFrontline damage reduction   {defense}%");
    }
}
