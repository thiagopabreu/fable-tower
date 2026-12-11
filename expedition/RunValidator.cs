/// <summary>Valida as configurações recebidas por <see cref="ExpeditionRun"/> antes de criar a expedição.</summary>
internal static class RunValidator
{
	private const double MaximumMovementSpeed = 1 / ExpeditionRun.CombatStep;

	internal static void ValidateMovementSpeed(double speed, BoardLayout layout)
	{
		float furthestCoordinate = Math.Max(layout.Size.X, layout.Size.Y) - 1;
		// O passo precisa cobrir a distância entre floats adjacentes no ponto de menor precisão da grade.
		double minimumSpeed = (MathF.BitIncrement(furthestCoordinate) - furthestCoordinate) / ExpeditionRun.CombatStep;
		if (!double.IsFinite(speed) || speed < minimumSpeed || speed > MaximumMovementSpeed)
			throw new ArgumentOutOfRangeException(nameof(GameRules.MovementSpeed), speed,
				FormattableString.Invariant(
					$"MovementSpeed must be finite and between {minimumSpeed:R} and {MaximumMovementSpeed:R} cells per second for a {layout.Size.X}x{layout.Size.Y} board."));
	}

	/// <summary>Valida o catálogo de sinergias: identificadores e pares categoria e traço únicos, limite e valor do efeito.</summary>
	internal static void ValidateSynergies(IReadOnlyList<SynergyDefinition> synergies)
	{
		var ids = new HashSet<string>(StringComparer.Ordinal);
		var traits = new HashSet<(TraitCategory, string)>();
		foreach (var synergy in synergies)
		{
			if (synergy == null || string.IsNullOrWhiteSpace(synergy.Id) || !ids.Add(synergy.Id) ||
				!Enum.IsDefined(synergy.Category) || !Enum.IsDefined(synergy.Effect) ||
				string.IsNullOrWhiteSpace(synergy.Trait) || !traits.Add((synergy.Category, synergy.Trait)) ||
				synergy.Threshold < 1 || !double.IsFinite(synergy.Value) || synergy.Value <= 0 ||
				synergy.Effect == SynergyEffect.MaxHealthFlat && synergy.Value != Math.Truncate(synergy.Value) ||
				synergy.Effect == SynergyEffect.HunterShot && !(double.IsFinite(synergy.Interval) && synergy.Interval > 0 &&
					double.IsFinite(synergy.RangeBonus) && synergy.RangeBonus >= 0 &&
					double.IsFinite(synergy.AimTime) && synergy.AimTime > 0))
				throw new ArgumentException($"Invalid synergy '{synergy?.Id}'.");
		}
	}

	/// <summary>Valida o catálogo de Runas: ids únicos e distintos dos das criaturas, efeito, alvo, custo, quantidade e duração.</summary>
	internal static Dictionary<string, RuneDefinition> ValidateRunes(IEnumerable<RuneDefinition> runes,
		IReadOnlyDictionary<string, CreatureDefinition> creatures)
	{
		var byId = new Dictionary<string, RuneDefinition>(StringComparer.Ordinal);
		foreach (var rune in runes)
		{
			if (rune == null || string.IsNullOrWhiteSpace(rune.Id) || creatures.ContainsKey(rune.Id) || !byId.TryAdd(rune.Id, rune) ||
				!Enum.IsDefined(rune.Effect) || !Enum.IsDefined(rune.Target) || rune.ManaCost < 0 ||
				!double.IsFinite(rune.Amount) || rune.Amount <= 0 ||
				rune.Effect == RuneEffect.Slow && rune.Amount > 1 ||
				rune.Effect != RuneEffect.DirectDamage && !(double.IsFinite(rune.Duration) && rune.Duration > 0) ||
				(rune.Effect == RuneEffect.Shield) != (rune.Target == RuneTarget.Ally))
				throw new ArgumentException($"Invalid rune '{rune?.Id}'.");
		}
		return byId;
	}

	/// <summary>Valida o catálogo de itens: ids únicos, tipo coerente com o efeito, preço, limite e fração do efeito.</summary>
	internal static void ValidateItems(IEnumerable<ItemDefinition> items)
	{
		var ids = new HashSet<string>(StringComparer.Ordinal);
		foreach (var item in items)
		{
			if (item == null || string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) ||
				!Enum.IsDefined(item.Kind) || !Enum.IsDefined(item.Effect) || item.Price < 0 || item.PurchaseLimit < 0 ||
				!double.IsFinite(item.Amount) || item.Amount < 0 ||
				(item.Effect == ItemEffect.FrontlineMaxHealth) != (item.Kind == ItemKind.Artifact) ||
				item.Effect != ItemEffect.HealFull && item.Amount <= 0 ||
				item.Effect == ItemEffect.HealFraction && item.Amount > 1)
				throw new ArgumentException($"Invalid item '{item?.Id}'.");
		}
	}

	/// <summary>Valida os nós de recompensa: pesos, moedas do baú, loot, capacidade de consumíveis e os ids dos slots do Mercador.</summary>
	internal static void ValidateRewardNodes(GameRules rules, IReadOnlySet<string> allyIds)
	{
		long totalWeight = (long)rules.ChestWeight + rules.MerchantWeight + rules.BonusManaWeight;
		var itemIds = rules.Items.Where(item => item != null).Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
		if (rules.ChestWeight < 0 || rules.MerchantWeight < 0 || rules.BonusManaWeight < 0 || totalWeight is <= 0 or > int.MaxValue ||
			rules.ChestMinCoins < 0 || rules.ChestMaxCoins < rules.ChestMinCoins || rules.ChestFallbackMana < 0 ||
			(long)rules.ChestMaxCoins - rules.ChestMinCoins + 1 > int.MaxValue ||
			rules.BonusMana < 0 || !double.IsFinite(rules.LootChance) || rules.LootChance < 0 || rules.LootChance > 1 ||
			rules.MaximumConsumables < 0 || rules.MerchantItemIds.Any(id => !itemIds.Contains(id)) ||
			rules.DiscoverableIds.Any(id => !allyIds.Contains(id)) ||
			rules.DiscoverableIds.Distinct(StringComparer.Ordinal).Count() != rules.DiscoverableIds.Length ||
			rules.MerchantWeight > 0 && (rules.MerchantItemIds.Length != 3 ||
				rules.MerchantItemIds.Distinct(StringComparer.Ordinal).Count() != 3))
			throw new ArgumentException("Invalid reward node, chest, loot or merchant settings.");
	}

	/// <summary>Exige que o clipe do disparo de Caçador cubra a mira em todas as espécies do traço da sinergia.</summary>
	internal static void ValidateHunterShots(IReadOnlyList<SynergyDefinition> synergies, IEnumerable<CreatureDefinition> definitions)
	{
		foreach (var synergy in synergies.Where(synergy => synergy.Effect == SynergyEffect.HunterShot))
			foreach (var definition in definitions)
			{
				string trait = synergy.Category == TraitCategory.Race ? definition.Race : definition.ClassName;
				if (trait == synergy.Trait && !(definition.HunterShotDuration >= synergy.AimTime))
					throw new ArgumentException($"'{definition.SpeciesId}' needs a hunter shot duration of at least {synergy.AimTime} s.");
			}
	}

	/// <summary>Valida referências únicas e atributos necessários para criar e simular as criaturas.</summary>
	internal static Dictionary<string, CreatureDefinition> ValidateCatalog(IEnumerable<CreatureDefinition> definitions)
	{
		var byId = new Dictionary<string, CreatureDefinition>(StringComparer.Ordinal);
		var columns = new HashSet<int>();
		foreach (var definition in definitions)
		{
			if (definition == null || string.IsNullOrWhiteSpace(definition.SpeciesId) ||
				!byId.TryAdd(definition.SpeciesId, definition))
				throw new ArgumentException("Each creature must have a unique, non-empty species ID.");
			if (definition.Visuals == null && (definition.AtlasColumn < 0 || !columns.Add(definition.AtlasColumn)))
				throw new ArgumentException($"Atlas column must be non-negative and unique for '{definition.SpeciesId}'.");
			if (!float.IsFinite(definition.SpriteSize) || definition.SpriteSize <= 0 ||
				definition.BaseHealth <= 0 || definition.BaseDamage < 0 || definition.BasePower < 0 ||
				definition.ManaCost < 0 || !double.IsFinite(definition.HunterShotDuration) || definition.HunterShotDuration < 0 ||
				!double.IsFinite(definition.AttackInterval) || definition.AttackInterval <= 0 ||
				!double.IsFinite(definition.AttackRange) || definition.AttackRange <= 0 ||
				definition.FirstEncounterFloor < 1 || definition.BellStrikeInterval < 0 || definition.BellStrikeDamage < 0 ||
				(definition.BellStrikeInterval == 0) != (definition.BellStrikeDamage == 0) ||
				definition.Level < 0 || definition.Ability is { } ability &&
				!(ability.IsValid() && AbilityDefinition.IsValidTiming(definition.BasicContact, definition.BasicDuration)))
				throw new ArgumentException($"Invalid creature attributes for '{definition.SpeciesId}'.");
		}
		return byId;
	}
}
