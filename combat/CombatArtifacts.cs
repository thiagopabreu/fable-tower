/// <summary>
/// Aplica os artefatos às unidades aliadas no início do combate e os desfaz ao fim (decisão 059). Só efeitos aditivos:
/// o bônus soma à vida máxima sem curar e usa um campo próprio, para o Clear das sinergias não o apagar.
/// </summary>
internal sealed class CombatArtifacts
{
	private readonly List<CreatureState> recipients = [];

	/// <summary>Aplica o bônus de vida máxima da linha de frente por artefato possuído. Idempotente até o próximo <see cref="Clear"/>.</summary>
	public void Begin(IEnumerable<ItemDefinition> owned, IReadOnlyList<CreatureState> army, Func<CreatureState, bool> isFrontline)
	{
		if (recipients.Count != 0)
			return;
		foreach (var item in owned.Where(item => item.Effect == ItemEffect.FrontlineMaxHealth))
			foreach (var unit in army.Where(unit => unit.IsAlive && !unit.IsEnemy && isFrontline(unit)))
			{
				int bonus = (int)Math.Ceiling(unit.Definition.BaseHealth * item.Amount);
				unit.MaxHealth += bonus;
				unit.ArtifactMaxHealth += bonus;
				if (!recipients.Contains(unit))
					recipients.Add(unit);
			}
	}

	public void Clear()
	{
		foreach (var unit in recipients)
		{
			unit.MaxHealth -= unit.ArtifactMaxHealth;
			unit.ArtifactMaxHealth = 0;
			unit.Health = Math.Min(unit.Health, unit.MaxHealth);
		}
		recipients.Clear();
	}
}
