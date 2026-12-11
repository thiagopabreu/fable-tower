using Godot;

/// <summary>Aliados em formação: posicionamento nas casas aliadas, troca de peças e contagem de composição.</summary>
internal sealed class Formation(BoardLayout layout)
{
	/// <summary>Aliados na ordem de entrada na formação. A expedição e o combate compartilham esta lista.</summary>
	internal List<CreatureState> Units { get; } = [];

	internal bool HasSpace => Units.Count < layout.AlliedCapacity;

	/// <summary>O primeiro aliado ocupa a casa inicial e os demais as primeiras casas aliadas livres, na ordem da grade.</summary>
	internal void PlaceStartingAllies(IEnumerable<string> speciesIds, Vector2 firstCell,
		Func<string, Vector2, CreatureState> createUnit)
	{
		var free = layout.AlliedCells.Where(cell => cell != firstCell).GetEnumerator();
		var cell = firstCell;
		foreach (string speciesId in speciesIds)
		{
			Units.Add(createUnit(speciesId, cell));
			free.MoveNext();
			cell = free.Current;
		}
	}

	internal CreatureState AtCell(Vector2 cell) => Units.FirstOrDefault(unit => unit.Home == cell);

	/// <summary>Move um aliado para uma casa válida. Se ela estiver ocupada, troca as duas peças.</summary>
	internal bool TryPlace(CreatureState unit, Vector2 cell)
	{
		if (!layout.IsAlliedCell(cell) || !Units.Contains(unit))
			return false;
		var occupant = AtCell(cell);
		if (occupant != null)
			occupant.Position = occupant.Home = unit.Home;
		unit.Position = unit.Home = cell;
		return true;
	}

	/// <summary>Primeira casa aliada livre, na ordem da grade.</summary>
	internal bool TryFindFreeCell(out Vector2 freeCell)
	{
		foreach (var cell in layout.AlliedCells)
		{
			if (AtCell(cell) != null)
				continue;
			freeCell = cell;
			return true;
		}
		freeCell = default;
		return false;
	}

	/// <summary>Posiciona a unidade na casa e a adiciona à formação.</summary>
	internal void Add(CreatureState unit, Vector2 cell)
	{
		unit.Position = unit.Home = cell;
		Units.Add(unit);
	}

	/// <summary>Conta raças e classes por espécie aliada viva distinta.</summary>
	internal (Dictionary<string, int> Races, Dictionary<string, int> Classes) CountComposition(
		HashSet<string> allyIds, IReadOnlyDictionary<string, CreatureDefinition> catalog)
	{
		var speciesSeen = new HashSet<string>(StringComparer.Ordinal);
		var races = new Dictionary<string, int>(StringComparer.Ordinal);
		var classes = new Dictionary<string, int>(StringComparer.Ordinal);

		foreach (var unit in Units)
		{
			if (!unit.IsAlive || unit.IsEnemy || unit.Definition?.SpeciesId is not { } speciesId ||
				!allyIds.Contains(speciesId) || !speciesSeen.Add(speciesId))
				continue;

			var species = catalog[speciesId];
			CountTrait(races, species.Race);
			CountTrait(classes, species.ClassName);
		}

		return (races, classes);

		static void CountTrait(Dictionary<string, int> counts, string trait)
		{
			if (!string.IsNullOrWhiteSpace(trait))
				counts[trait] = counts.GetValueOrDefault(trait) + 1;
		}
	}
}
