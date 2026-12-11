/// <summary>Aplica às unidades aliadas vivas os efeitos das sinergias do catálogo e os desfaz ao fim do combate.</summary>
internal sealed class CombatSynergies(IEnumerable<SynergyDefinition> definitions)
{
	private readonly SynergyDefinition[] catalog = [.. definitions];
	private readonly List<(SynergyDefinition Synergy, List<CreatureState> Recipients)> applied = [];

	public bool Started { get; private set; }

	/// <summary>Verdadeiro quando a sinergia foi fixada no combate para pelo menos um destinatário.</summary>
	public bool IsActive(string id) =>
		applied.Any(entry => entry.Synergy.Id == id && entry.Recipients.Count != 0);

	/// <summary>Fixa os efeitos para os integrantes vivos da formação até o resultado do combate.</summary>
	public void Begin(IReadOnlyList<CreatureState> army, IReadOnlyDictionary<string, int> races,
		IReadOnlyDictionary<string, int> classes)
	{
		if (Started)
			return;
		Started = true;

		foreach (var synergy in catalog)
		{
			var counts = synergy.Category == TraitCategory.Race ? races : classes;
			if (counts.GetValueOrDefault(synergy.Trait) < synergy.Threshold)
				continue;
			var recipients = new List<CreatureState>();
			foreach (var unit in army)
			{
				if (!unit.IsAlive || unit.IsEnemy || TraitOf(unit.Definition, synergy.Category) != synergy.Trait)
					continue;
				Apply(synergy, unit);
				recipients.Add(unit);
			}
			applied.Add((synergy, recipients));
		}
	}

	public void Clear()
	{
		foreach (var (synergy, recipients) in applied)
			foreach (var unit in recipients)
				Revert(synergy, unit);
		applied.Clear();
		Started = false;
	}

	private static string TraitOf(CreatureDefinition definition, TraitCategory category) =>
		category == TraitCategory.Race ? definition.Race : definition.ClassName;

	private static void Apply(SynergyDefinition synergy, CreatureState unit)
	{
		switch (synergy.Effect)
		{
			case SynergyEffect.MaxHealthFlat:
				unit.MaxHealth += (int)synergy.Value;
				break;
			case SynergyEffect.AttackMultiplier:
				unit.AttackMultiplier *= synergy.Value;
				break;
			case SynergyEffect.PowerMultiplier:
				unit.PowerMultiplier *= synergy.Value;
				break;
			case SynergyEffect.HunterShot:
				unit.Hunter = new HunterShotState(synergy);
				break;
		}
	}

	private static void Revert(SynergyDefinition synergy, CreatureState unit)
	{
		switch (synergy.Effect)
		{
			case SynergyEffect.MaxHealthFlat:
				unit.MaxHealth -= (int)synergy.Value;
				unit.Health = Math.Min(unit.Health, unit.MaxHealth);
				break;
			case SynergyEffect.AttackMultiplier:
				unit.AttackMultiplier = 1;
				break;
			case SynergyEffect.PowerMultiplier:
				unit.PowerMultiplier = 1;
				break;
			case SynergyEffect.HunterShot:
				unit.Hunter = null;
				break;
		}
	}
}
