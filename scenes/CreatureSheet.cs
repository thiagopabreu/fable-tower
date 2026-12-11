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
        if (definition.Visuals is { Placeholder: true })
            caption.Text += " · PLACEHOLDER ART";
        nameLabel.Text = definition.DisplayName;
        foreach (Node child in origin.GetChildren())
        {
            origin.RemoveChild(child);
            child.QueueFree();
        }
        AddBadge(run, unit, definition.Race, TraitCategory.Race);
        AddBadge(run, unit, definition.ClassName, TraitCategory.Class);
        trait.Text = unit.Mark == 0 ? "Common trait" : "✦  " + run.MarkNames[unit.Mark];
        description.Text = run.MarkDescriptions[unit.Mark];
        effect.Text = "Race and class count toward team composition.";
        if (definition.Ability is { } ability)
            effect.Text = DescribeSpecial(ability);
        else if (definition.BellStrikeInterval > 0)
            effect.Text = $"Every {definition.BellStrikeInterval} attacks, the bell deals {definition.BellStrikeDamage} damage\nto the other opponents.";
        else if (unit.IsEnemy)
            effect.Text = "Attacks the nearest living opponent.";
        UpdateStats(run, unit);
    }

    private static string DescribeSpecial(AbilityDefinition ability)
    {
        string trigger = ability.MaxMana > 0
            ? $"When mana reaches {ability.MaxMana} (+{ability.ManaPerHit} per basic hit),\nthe next attack"
            : $"After {ability.BasicHitsRequired} basic hits, the next attack";
        string attribute = ability.Scaling == SpecialScaling.Magic ? "Power" : "Attack";
        string fixedPart = ability.FixedDamage > 0 ? $"{ability.FixedDamage} + " : "";
        return FormattableString.Invariant($"{ability.Name}\n{trigger}\ndeals {fixedPart}{ability.Ratio:0.##} x {attribute} to one target.");
    }

    private void AddBadge(ExpeditionRun run, CreatureState unit, string tag, TraitCategory category)
    {
        var badge = new SynergyBadge();
        origin.AddChild(badge);
        var explanation = unit.IsEnemy ? "Trait of this enemy creature." : "Counts once per living species with this trait.";
        if (!unit.IsEnemy && run.Rules.Synergies.FirstOrDefault(s => s.Category == category && s.Trait == tag) is { } synergy)
            explanation += DescribeSynergy(synergy);
        badge.Configure(tag, category.ToString(), explanation);
    }

    private static string DescribeSynergy(SynergyDefinition synergy)
    {
        string prefix = $"\n{synergy.Threshold} {synergy.Trait} species: ";
        return synergy.Effect switch
        {
            SynergyEffect.MaxHealthFlat =>
                $"{prefix}+{(int)synergy.Value} maximum health without healing for {synergy.Trait} allies during combat.",
            SynergyEffect.AttackMultiplier =>
                FormattableString.Invariant($"{prefix}+{synergy.Value - 1:P0} Attack (and physical skill damage) for {synergy.Trait} allies during combat."),
            SynergyEffect.PowerMultiplier =>
                FormattableString.Invariant($"{prefix}+{synergy.Value - 1:P0} Power for {synergy.Trait} allies during combat."),
            SynergyEffect.HunterShot =>
                FormattableString.Invariant($"{prefix}every {synergy.Interval:0.##} s, the next attack becomes a {synergy.Value:P0} Attack shot at the enemy with the lowest maximum health within {synergy.RangeBonus:0.##} extra cells, aimed for {synergy.AimTime * 1000:0} ms."),
            _ => ""
        };
    }

    /// <summary>Exibe os atributos efetivos do momento, incluindo vida, defesa frontal e ataque.</summary>
    public void UpdateStats(ExpeditionRun run, CreatureState unit)
    {
        var definition = unit.Definition;
        var defense = run.IsFrontline(unit) ? Math.Round(100 * run.Rules.FrontDamageReduction) : 0;
        string cost = unit.IsEnemy ? "—" : $"{definition.ManaCost} mana";
        string power = unit.Power > 0 ? FormattableString.Invariant($"       Power   {unit.EffectivePower:F1}") : "";
        string mana = unit.UsesMana ? $"       Mana   {unit.Mana} / {definition.Ability.MaxMana}" : "";
        stats.Text = FormattableString.Invariant($"Health   {Math.Ceiling(unit.Health)} / {unit.MaxHealth}       Cost   {cost}\nAttack   {unit.EffectiveAttack:F1}{power}\nInterval   {unit.AttackInterval:F2} s       Range   {Math.Max(1, definition.AttackRange):F1} cells\nMovement   {run.Rules.MovementSpeed:F2} cells/s{mana}\nFrontline damage reduction   {defense}%");
    }
}
