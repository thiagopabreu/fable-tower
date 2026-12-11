using Godot;

public sealed class ExpeditionRun
{
	public GameRules Rules { get; }
	public EnemyRoster Enemies { get; }
	public BoardLayout Layout { get; }
	public long Seed { get; }
	public IReadOnlyList<CreatureDefinition> Species { get; }
	public IReadOnlyList<CreatureState> Army { get; }
	public IReadOnlyList<CreatureState> Foes { get; }
	public IReadOnlyList<CreatureState> Offers { get; }
	public IReadOnlyList<AttackTrace> Traces { get; }
	/// <summary>Projéteis em voo, em ordem de criação.</summary>
	public IReadOnlyList<PendingProjectile> Projectiles => combat.Projectiles;
	/// <summary>Eventos de projétil ocorridos na última chamada de <c>AdvanceCombat</c>.</summary>
	public IReadOnlyList<ProjectileEvent> ProjectileEvents => combat.ProjectileEvents;
	/// <summary>Segundos simulados do combate atual, na mesma escala de <see cref="ProjectileEvent.SimTime"/>.</summary>
	public double CombatSimTime => combat.SimTime;
	public IReadOnlyList<string> Deck { get; }
	public int UndiscoveredCount => undiscovered.Count;
	public bool HasFormationSpace => army.Count < Layout.AlliedCapacity;
	public IReadOnlyList<string> MarkNames { get; } = Array.AsReadOnly(new[] { "", "Vital", "Astral", "Swift" });
	public IReadOnlyList<string> MarkDescriptions { get; }
	public int Floor { get; private set; } = 1;
	public int Mana { get; private set; }
	public int CombatTicks { get; private set; }
	public bool CombatStalemate { get; private set; }
	internal CombatSynergies Synergies { get; }

	private const double CombatStep = 1.0 / 60;
	internal const int MaximumCombatTicks = 3600;
	private const double MaximumMovementSpeed = 1 / CombatStep;
	private readonly CombatSimulation combat;
	private readonly RandomNumberGenerator random = new();
	private readonly Dictionary<string, CreatureDefinition> catalog;
	private readonly HashSet<string> allyIds;
	private readonly CreatureDefinition[] enemySpecies;
	private readonly List<CreatureState> army = [];
	private readonly List<CreatureState> foes = [];
	private readonly List<CreatureState> offers = [];
	private readonly List<AttackTrace> traces = [];
	private readonly List<string> deck;
	private readonly List<string> undiscovered;
	private double combatTime;
	private bool combatFinished;

	public ExpeditionRun(GameRules rules, CreatureRoster allies, EnemyRoster enemies, long? seed = null,
		Vector2? startingCell = null)
	{
		Rules = rules;
		Enemies = enemies;
		Layout = new BoardLayout(rules);
		double movementSpeed = rules.MovementSpeed;
		ValidateMovementSpeed(movementSpeed, Layout);
		Seed = seed ?? Random.Shared.NextInt64();
		random.Seed = unchecked((ulong)Seed);

		ValidateSynergies(rules.Synergies);
		Synergies = new CombatSynergies(rules.Synergies);
		var definitions = allies.Species.Concat(enemies.Species).ToArray();
		catalog = ValidateCatalog(definitions);
		ValidateHunterShots(rules.Synergies, allies.Species);
		Species = Array.AsReadOnly(definitions);
		allyIds = allies.Species.Select(species => species.SpeciesId).ToHashSet(StringComparer.Ordinal);
		if (rules.StartingAllyIds.Length == 0 || rules.StartingAllyIds.Any(id => !allyIds.Contains(id)) ||
			rules.StartingDeck.Any(id => !allyIds.Contains(id)))
			throw new ArgumentException("The starting allies and deck must reference allied species.");
		if (rules.StartingAllyIds.Length > Layout.AlliedCapacity)
			throw new ArgumentException("The starting allies must fit in the allied formation cells.");
		if (!enemies.Species.Any(species => species.SpeciesId == enemies.FinalBossId))
			throw new ArgumentException("The final boss ID must reference an enemy species.");
		enemySpecies = enemies.Species.Where(species => species.SpeciesId != enemies.FinalBossId)
			.OrderBy(species => species.SpeciesId, StringComparer.Ordinal).ToArray();
		if (!enemySpecies.Any(species => species.FirstEncounterFloor == 1))
			throw new ArgumentException("At least one regular enemy must be available on the first floor.");

		deck = [.. rules.StartingDeck];
		undiscovered = allyIds.Except(deck, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
		Army = army.AsReadOnly();
		Foes = foes.AsReadOnly();
		Offers = offers.AsReadOnly();
		Traces = traces.AsReadOnly();
		Deck = deck.AsReadOnly();
		MarkDescriptions = Array.AsReadOnly(new[] { "No special mark.", $"+{Rules.VitalHealthBonus} maximum health.",
			$"+{Rules.AstralDamageBonus} base attack.",
			FormattableString.Invariant($"Attack interval × {Rules.SwiftIntervalMultiplier:F2}.") });

		combat = new CombatSimulation(Rules, Layout, movementSpeed);
		Mana = Rules.StartingMana;
		var home = Layout.ClampToFormation(startingCell ?? new Vector2(1, Layout.FrontRow));
		PlaceStartingAllies(rules.StartingAllyIds, home);
		PrepareFloor();
	}

	/// <summary>O primeiro aliado ocupa a casa inicial e os demais as primeiras casas aliadas livres, na ordem da grade.</summary>
	private void PlaceStartingAllies(IEnumerable<string> speciesIds, Vector2 firstCell)
	{
		var free = Layout.AlliedCells.Where(cell => cell != firstCell).GetEnumerator();
		var cell = firstCell;
		foreach (string speciesId in speciesIds)
		{
			army.Add(CreateUnit(speciesId, cell, false));
			free.MoveNext();
			cell = free.Current;
		}
	}

	private static void ValidateMovementSpeed(double speed, BoardLayout layout)
	{
		float furthestCoordinate = Math.Max(layout.Size.X, layout.Size.Y) - 1;
		// O passo precisa cobrir a distância entre floats adjacentes no ponto de menor precisão da grade.
		double minimumSpeed = (MathF.BitIncrement(furthestCoordinate) - furthestCoordinate) / CombatStep;
		if (!double.IsFinite(speed) || speed < minimumSpeed || speed > MaximumMovementSpeed)
			throw new ArgumentOutOfRangeException(nameof(GameRules.MovementSpeed), speed,
				FormattableString.Invariant(
					$"MovementSpeed must be finite and between {minimumSpeed:R} and {MaximumMovementSpeed:R} cells per second for a {layout.Size.X}x{layout.Size.Y} board."));
	}

	/// <summary>Valida o catálogo de sinergias: identificadores e pares categoria e traço únicos, limite e valor do efeito.</summary>
	private static void ValidateSynergies(IReadOnlyList<SynergyDefinition> synergies)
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

	/// <summary>Exige que o clipe do disparo de Caçador cubra a mira em todas as espécies do traço da sinergia.</summary>
	private static void ValidateHunterShots(IReadOnlyList<SynergyDefinition> synergies, IEnumerable<CreatureDefinition> definitions)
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
	private static Dictionary<string, CreatureDefinition> ValidateCatalog(IEnumerable<CreatureDefinition> definitions)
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

	/// <summary>Cria uma criatura com estado próprio e aplica os atributos da marca e do andar.</summary>
	internal CreatureState CreateUnit(string speciesId, Vector2 cell, bool hostile, int mark = 0)
	{
		var definition = catalog[speciesId];
		int health = definition.BaseHealth + (hostile ? (Floor - 1) * Enemies.HealthPerFloor : 0)
			+ (mark == 1 ? Rules.VitalHealthBonus : 0);
		return new CreatureState
		{
			Definition = definition, IsEnemy = hostile, Mark = mark,
			Home = cell, Position = cell, StepOrigin = cell,
			MaxHealth = health, Health = health,
			Power = definition.BasePower,
			Damage = definition.BaseDamage + (mark == 2 ? Rules.AstralDamageBonus : 0)
				+ (hostile ? Floor * Enemies.DamagePerFloor : 0),
			AttackInterval = definition.AttackInterval * (mark == 3 ? Rules.SwiftIntervalMultiplier : 1),
			Cooldown = random.RandfRange(0.2f, 0.8f)
		};
	}

	/// <summary>Sorteia inimigos e ofertas. Os aliados recuperam as posições de formação e mantêm a vida restante.</summary>
	private void PrepareFloor()
	{
		foes.Clear();
		combat.Reset();
		combatTime = 0;
		CombatTicks = 0;
		CombatStalemate = false;
		combatFinished = false;
		Synergies.Clear();
		var cells = Layout.EnemySpawnCells.ToList();
		Shuffle(cells);
		var available = enemySpecies.Where(species => species.FirstEncounterFloor <= Floor).ToArray();
		int count = Math.Min(cells.Count, 1 + Floor / 3);
		for (int i = 0; i < count; i++)
		{
			string speciesId = Floor == Rules.FinalFloor && i == 0
				? Enemies.FinalBossId : available[random.RandiRange(0, available.Length - 1)].SpeciesId;
			foes.Add(CreateUnit(speciesId, cells[i], true));
		}
		foreach (var unit in army)
		{
			unit.Position = unit.Home;
			unit.IsMoving = false;
			unit.Cooldown = 0.4;
			unit.Attack = null;
			unit.BasicHitsSinceSpecial = 0;
			unit.Mana = 0;
			unit.DamageVersion = 0;
			if (unit.Definition.Visuals != null)
				unit.Flash = 0;
		}
		DrawHand();
	}

	/// <summary>Embaralha com o mesmo gerador usado nos demais sorteios da expedição.</summary>
	private void Shuffle<T>(List<T> items)
	{
		for (int i = items.Count - 1; i > 0; i--)
		{
			int j = random.RandiRange(0, i);
			(items[i], items[j]) = (items[j], items[i]);
		}
	}

	/// <summary>Embaralha uma cópia do baralho e sorteia a marca de cada oferta.</summary>
	private void DrawHand()
	{
		var pool = deck.ToList();
		Shuffle(pool);
		offers.Clear();
		foreach (string speciesId in pool.Take(Rules.HandLimit))
		{
			int mark = random.Randf() < Rules.MarkChance ? random.RandiRange(1, 3) : 0;
			offers.Add(CreateUnit(speciesId, Vector2.Zero, false, mark));
		}
	}

	/// <summary>Cobra a renovação e substitui a mão quando há mana suficiente e cartas no baralho.</summary>
	public bool Reroll()
	{
		if (Mana < Rules.RerollCost || deck.Count == 0)
			return false;
		Mana -= Rules.RerollCost;
		DrawHand();
		return true;
	}

	public CreatureState AtCell(Vector2 cell) => army.FirstOrDefault(unit => unit.Home == cell);

	/// <summary>Move um aliado para uma casa válida. Se ela estiver ocupada, troca as duas peças.</summary>
	public bool TryPlaceAlly(CreatureState unit, Vector2 cell)
	{
		if (!Layout.IsAlliedCell(cell) || !army.Contains(unit))
			return false;
		var occupant = AtCell(cell);
		if (occupant != null)
			occupant.Position = occupant.Home = unit.Home;
		unit.Position = unit.Home = cell;
		return true;
	}

	/// <summary>Invoca a oferta na primeira casa aliada livre. A compra só consome mana depois de encontrar espaço.</summary>
	public string Buy(int index)
	{
		if (index < 0 || index >= offers.Count)
			return "This offer is unavailable.";
		var card = offers[index];
		if (card == null)
			return "This card has already been summoned.";
		if (Mana < card.Definition.ManaCost)
			return "Not enough mana to summon this creature.";
		foreach (var cell in Layout.AlliedCells)
		{
			if (AtCell(cell) != null)
				continue;
			Mana -= card.Definition.ManaCost;
			card.Position = card.Home = cell;
			army.Add(card);
			offers[index] = null;
			return $"{card.Definition.DisplayName} joined the formation.";
		}
		return "All allied cells are occupied.";
	}

	internal (Dictionary<string, int> Races, Dictionary<string, int> Classes) CountComposition()
	{
		var speciesSeen = new HashSet<string>(StringComparer.Ordinal);
		var races = new Dictionary<string, int>(StringComparer.Ordinal);
		var classes = new Dictionary<string, int>(StringComparer.Ordinal);

		foreach (var unit in army)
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

	public bool IsFrontline(CreatureState unit) => combat.IsFrontline(unit, army);

	internal void BeginCombat()
	{
		if (Synergies.Started || combatFinished)
			return;
		var (races, classes) = CountComposition();
		Synergies.Begin(army, races, classes);
	}

	/// <summary>Acumula o tempo entre quadros e simula passos fixos até decidir o combate.</summary>
	internal bool AdvanceCombat(double delta)
	{
		if (combatFinished)
			return true;
		BeginCombat();
		combat.ClearProjectileEvents();
		combatTime += delta;
		while (combatTime + 1e-9 >= CombatStep)
		{
			if (!army.Any(unit => unit.IsAlive) || !foes.Any(unit => unit.IsAlive))
				return FinishCombat();
			combatTime -= CombatStep;
			combat.Tick(CombatStep, army, foes, traces);
			CombatTicks++;
			if (CombatTicks >= MaximumCombatTicks && army.Any(unit => unit.IsAlive) && foes.Any(unit => unit.IsAlive))
			{
				CombatStalemate = true;
				return FinishCombat();
			}
		}
		return (!army.Any(unit => unit.IsAlive) || !foes.Any(unit => unit.IsAlive)) && FinishCombat();
	}

	private bool FinishCombat()
	{
		combatFinished = true;
		combat.DissipatePending();
		Synergies.Clear();
		return true;
	}

	/// <summary>Remove as baixas e, quando disponível, uma cópia da espécie de cada aliado derrotado.</summary>
	internal (int Losses, int CopiesRemoved) Settle()
	{
		int losses = 0;
		int copiesRemoved = 0;
		for (int i = army.Count - 1; i >= 0; i--)
		{
			var unit = army[i];
			if (unit.IsAlive)
				continue;
			army.RemoveAt(i);
			if (deck.Remove(unit.Definition.SpeciesId))
				copiesRemoved++;
			losses++;
		}
		traces.Clear();
		combat.Reset();
		return (losses, copiesRemoved);
	}

	/// <summary>Aplica a recompensa e a renda até o limite de mana, depois prepara o andar seguinte.</summary>
	internal string Advance(bool extraMana)
	{
		string message = "The survivors reached the next floor.";
		if (!extraMana && undiscovered.Count > 0)
		{
			int index = random.RandiRange(0, undiscovered.Count - 1);
			string speciesId = undiscovered[index];
			undiscovered.RemoveAt(index);
			deck.Add(speciesId);
			message = $"{catalog[speciesId].DisplayName} joined the summon deck.";
		}
		Mana = Math.Min(Rules.MaximumMana, Mana + Rules.ManaPerFloor + (extraMana ? Rules.BonusMana : 0));
		Floor++;
		PrepareFloor();
		return message;
	}
}
