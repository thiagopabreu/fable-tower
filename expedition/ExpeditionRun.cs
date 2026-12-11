using Godot;

public sealed class ExpeditionRun
{
	public GameRules Rules { get; }
	public EnemyRoster Enemies { get; }
	public BoardLayout Layout { get; }
	/// <summary>Seed efetiva da run (inteiro não negativo). Todos os sorteios derivam dela por <see cref="RngStream"/>.</summary>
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
	public bool HasFormationSpace => formation.HasSpace;
	public int Floor { get; private set; } = 1;
	public int Mana { get; private set; }
	public int CombatTicks { get; private set; }
	public bool CombatStalemate { get; private set; }
	internal CombatSynergies Synergies { get; }

	internal const double CombatStep = 1.0 / 60;
	internal const int MaximumCombatTicks = 3600;
	private readonly CombatSimulation combat;
	/// <summary>
	/// Stream Cooldown do andar atual, consumido na ordem de criação: aliados iniciais (só no andar 1), inimigos e, por último, ofertas.
	/// Essa ordem mantém o cooldown dos inimigos independente das ações do jogador: criar qualquer unidade antes do laço
	/// de inimigos em <see cref="PrepareFloor"/> faria compras e descobertas deslocarem esses sorteios.
	/// </summary>
	private RunRandom cooldownRandom;
	private int handDraws;
	private readonly Dictionary<string, CreatureDefinition> catalog;
	private readonly HashSet<string> allyIds;
	private readonly CreatureDefinition[] enemySpecies;
	private readonly Formation formation;
	private readonly List<CreatureState> army;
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
		formation = new Formation(Layout);
		army = formation.Units;
		double movementSpeed = rules.MovementSpeed;
		RunValidator.ValidateMovementSpeed(movementSpeed, Layout);
		if (seed < 0)
			throw new ArgumentOutOfRangeException(nameof(seed), seed, "The run seed must be a non-negative integer.");
		Seed = seed ?? RunSeed.NewRandom();
		cooldownRandom = RunRandom.ForStream(Seed, RngStream.Cooldown, Floor);

		RunValidator.ValidateSynergies(rules.Synergies);
		Synergies = new CombatSynergies(rules.Synergies);
		var definitions = allies.Species.Concat(enemies.Species).ToArray();
		catalog = RunValidator.ValidateCatalog(definitions);
		RunValidator.ValidateHunterShots(rules.Synergies, allies.Species);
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

		combat = new CombatSimulation(Rules, Layout, movementSpeed);
		Mana = Rules.StartingMana;
		var home = Layout.ClampToFormation(startingCell ?? new Vector2(1, Layout.FrontRow));
		formation.PlaceStartingAllies(rules.StartingAllyIds, home, (speciesId, cell) => CreateUnit(speciesId, cell, false));
		PrepareFloor();
	}

	/// <summary>Cria uma criatura com estado próprio e aplica os atributos da marca e do andar.</summary>
	internal CreatureState CreateUnit(string speciesId, Vector2 cell, bool hostile)
	{
		var definition = catalog[speciesId];
		int health = definition.BaseHealth + (hostile ? (Floor - 1) * Enemies.HealthPerFloor : 0);
		return new CreatureState
		{
			Definition = definition, IsEnemy = hostile,
			Home = cell, Position = cell, StepOrigin = cell,
			MaxHealth = health, Health = health,
			Power = definition.BasePower,
			Damage = definition.BaseDamage + (hostile ? Floor * Enemies.DamagePerFloor : 0),
			AttackInterval = definition.AttackInterval,
			Cooldown = 0.2 + 0.6 * cooldownRandom.NextDouble()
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
		var encounter = RunRandom.ForStream(Seed, RngStream.Encounter, Floor);
		var cells = Layout.EnemySpawnCells.ToList();
		encounter.Shuffle(cells);
		var available = enemySpecies.Where(species => species.FirstEncounterFloor <= Floor).ToArray();
		int count = Math.Min(cells.Count, 1 + Floor / 3);
		for (int i = 0; i < count; i++)
		{
			string speciesId = Floor == Rules.FinalFloor && i == 0
				? Enemies.FinalBossId : available[encounter.NextInt(available.Length)].SpeciesId;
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

	/// <summary>Embaralha uma cópia do baralho e forma as ofertas da mão. Cada mão usa o próximo sal do stream Deck.</summary>
	private void DrawHand()
	{
		var pool = deck.ToList();
		RunRandom.ForStream(Seed, RngStream.Deck, handDraws++).Shuffle(pool);
		offers.Clear();
		foreach (string speciesId in pool.Take(Rules.HandLimit))
		{
			offers.Add(CreateUnit(speciesId, Vector2.Zero, false));
		}
	}

	public CreatureState AtCell(Vector2 cell) => formation.AtCell(cell);

	/// <summary>Move um aliado para uma casa válida. Se ela estiver ocupada, troca as duas peças.</summary>
	public bool TryPlaceAlly(CreatureState unit, Vector2 cell) => formation.TryPlace(unit, cell);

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
		if (!formation.TryFindFreeCell(out var cell))
			return "All allied cells are occupied.";
		Mana -= card.Definition.ManaCost;
		formation.Add(card, cell);
		offers[index] = null;
		return $"{card.Definition.DisplayName} joined the formation.";
	}

	internal (Dictionary<string, int> Races, Dictionary<string, int> Classes) CountComposition() =>
		formation.CountComposition(allyIds, catalog);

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
			int index = RunRandom.ForStream(Seed, RngStream.Chest, Floor).NextInt(undiscovered.Count);
			string speciesId = undiscovered[index];
			undiscovered.RemoveAt(index);
			deck.Add(speciesId);
			message = $"{catalog[speciesId].DisplayName} joined the summon deck.";
		}
		Mana = Math.Min(Rules.MaximumMana, Mana + Rules.ManaPerFloor + (extraMana ? Rules.BonusMana : 0));
		Floor++;
		cooldownRandom = RunRandom.ForStream(Seed, RngStream.Cooldown, Floor);
		PrepareFloor();
		return message;
	}
}
