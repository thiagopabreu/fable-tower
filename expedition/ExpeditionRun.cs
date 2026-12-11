using Godot;

/// <summary>Carta da mão: uma espécie aliada ou uma Runa, resolvida pelo id do deck.</summary>
public sealed record HandCard(string Id, CreatureDefinition Creature, RuneDefinition Rune)
{
	public bool IsRune => Rune != null;
	public string DisplayName => Rune?.DisplayName ?? Creature.DisplayName;
	public int ManaCost => Rune?.ManaCost ?? Creature.ManaCost;
}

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
	/// <summary>Mão atual do deck: criaturas e Runas na mesma lista. Os índices mudam quando uma carta sai ou a mão é reposta.</summary>
	public IReadOnlyList<HandCard> Hand { get; }
	public IReadOnlyList<AttackTrace> Traces { get; }
	/// <summary>Projéteis em voo, em ordem de criação.</summary>
	public IReadOnlyList<PendingProjectile> Projectiles => combat.Projectiles;
	internal IReadOnlyList<HunterAimState> HunterAims => combat.HunterAims;
	/// <summary>Eventos de projétil ocorridos na última chamada de <c>AdvanceCombat</c>.</summary>
	public IReadOnlyList<ProjectileEvent> ProjectileEvents => combat.ProjectileEvents;
	/// <summary>Segundos simulados do combate atual, na mesma escala de <see cref="ProjectileEvent.SimTime"/>.</summary>
	public double CombatSimTime => combat.SimTime;
	public int DrawPileCount => deck.DrawCount;
	public int DiscardPileCount => deck.DiscardCount;
	/// <summary>Runas usadas: removidas do deck pelo resto da expedição (decisão 065).</summary>
	public int ExhaustedCount => deck.ExhaustedCount;
	public int DeckSize => deck.TotalCount;
	/// <summary>Reembaralhamentos já feitos; é o sal do próximo sorteio do stream Deck e faz parte do estado da run.</summary>
	public int ReshuffleCount => deck.ReshuffleCount;
	public Inventory Inventory { get; }
	public int Coins => Inventory.Coins;
	public RewardMap Map { get; }
	/// <summary>Faixas escolhidas, em ordem de subida. O índice zero corresponde à recompensa do andar 1.</summary>
	public IReadOnlyList<int> Route { get; }
	/// <summary>Parada escolhida no andar vencido, ou nulo enquanto o jogador ainda não escolheu.</summary>
	public RewardNode CurrentNode { get; private set; }
	/// <summary>Moedas que o loot do último combate vencido realmente adicionou ao inventário (após o teto).</summary>
	public int LootCoins { get; private set; }
	public bool HasFormationSpace => formation.HasSpace;
	/// <summary>Verdadeiro até o combate começar. Só nessa janela é possível invocar criaturas.</summary>
	public bool InPreparation => !combatStarted && !combatFinished;
	public bool InCombat => combatStarted && !combatFinished;
	public int Floor { get; private set; } = 1;
	public int Mana { get; private set; }
	public int CombatTicks { get; private set; }
	public bool CombatStalemate { get; private set; }
	internal CombatSynergies Synergies { get; }

	internal const double CombatStep = 1.0 / 60;
	internal const int MaximumCombatTicks = 3600;
	private readonly CombatSimulation combat;
	/// <summary>
	/// Stream Cooldown do andar atual, consumido na ordem de criação: aliados iniciais (só no andar 1), inimigos e, por último, invocações.
	/// Essa ordem mantém o cooldown dos inimigos independente das ações do jogador: as unidades invocadas depois, durante a
	/// preparação, só consomem o stream depois de os inimigos do andar já terem sido criados.
	/// </summary>
	private RunRandom cooldownRandom;
	private readonly Dictionary<string, CreatureDefinition> catalog;
	private readonly Dictionary<string, RuneDefinition> runes;
	private readonly DeckState deck;
	private readonly Dictionary<string, ItemDefinition> items;
	/// <summary>Espécies que o jogador já possui: as do deck inicial, a criatura inicial e as obtidas em baús. O baú só entrega outras.</summary>
	private readonly HashSet<string> ownedSpecies;
	private readonly CombatArtifacts artifacts = new();
	private readonly List<HandCard> hand = [];
	private readonly List<int> route = [];
	private readonly HashSet<string> allyIds;
	private readonly CreatureDefinition[] enemySpecies;
	private readonly Formation formation;
	private readonly List<CreatureState> army;
	private readonly List<CreatureState> foes = [];
	private readonly List<AttackTrace> traces = [];
	private double combatTime;
	private bool combatStarted;
	private bool combatFinished;
	private bool floorSettled;
	/// <summary>Espaço de sal por andar no stream Loot: o sal de cada inimigo é andar * stride + índice de criação.</summary>
	private const int LootSaltStride = 1000;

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
		runes = RunValidator.ValidateRunes(rules.Runes, catalog);
		RunValidator.ValidateItems(rules.Items);
		RunValidator.ValidateRewardNodes(rules, allyIds);
		Map = new RewardMap(rules, Seed);
		Route = route.AsReadOnly();
		items = rules.Items.ToDictionary(item => item.Id, StringComparer.Ordinal);
		if (rules.HandLimit < 1 || rules.MaximumCoins < 0)
			throw new ArgumentException("The hand limit must be positive and the coin cap non-negative.");
		if (rules.StartingDeck.Any(id => !allyIds.Contains(id) && !runes.ContainsKey(id)))
			throw new ArgumentException("The starting deck must reference allied species or runes.");
		var opening = ChooseOpening(rules);
		ownedSpecies = rules.StartingDeck.Concat(opening).Where(allyIds.Contains).ToHashSet(StringComparer.Ordinal);
		if (opening.Length > Layout.AlliedCapacity)
			throw new ArgumentException("The starting allies must fit in the allied formation cells.");
		if (!enemies.Species.Any(species => species.SpeciesId == enemies.FinalBossId))
			throw new ArgumentException("The final boss ID must reference an enemy species.");
		enemySpecies = enemies.Species.Where(species => species.SpeciesId != enemies.FinalBossId)
			.OrderBy(species => species.SpeciesId, StringComparer.Ordinal).ToArray();
		if (!enemySpecies.Any(species => species.FirstEncounterFloor == 1))
			throw new ArgumentException("At least one regular enemy must be available on the first floor.");

		// O embaralhamento inicial usa o sal 0 do stream Deck; cada reembaralhamento seguinte usa o contador do DeckState.
		deck = new DeckState(rules.StartingDeck, RunRandom.ForStream(Seed, RngStream.Deck));
		Army = army.AsReadOnly();
		Foes = foes.AsReadOnly();
		Hand = hand.AsReadOnly();
		Traces = traces.AsReadOnly();
		Inventory = new Inventory(rules.MaximumCoins, rules.MaximumConsumables);

		combat = new CombatSimulation(Rules, Layout, movementSpeed);
		Mana = Rules.StartingMana;
		var home = Layout.ClampToFormation(startingCell ?? new Vector2(1, Layout.FrontRow));
		formation.PlaceStartingAllies(opening, home, (speciesId, cell) => CreateUnit(speciesId, cell, false));
		PrepareFloor();
	}

	/// <summary>
	/// A formação inicial: o override de QA, se houver, ou a espécie sorteada pela seed no stream Opening (decisões 072 e 079).
	/// O pool é ordenado para que a ordem do Resource não altere o sorteio.
	/// </summary>
	private string[] ChooseOpening(GameRules rules)
	{
		if (rules.OpeningOverrideIds.Length > 0)
		{
			if (rules.OpeningOverrideIds.Any(id => !allyIds.Contains(id)))
				throw new ArgumentException("The opening override must reference allied species.");
			return rules.OpeningOverrideIds;
		}
		var pool = rules.OpeningPoolIds.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
		if (pool.Length == 0 || pool.Any(id => !allyIds.Contains(id)))
			throw new ArgumentException("The opening pool must be non-empty and reference allied species.");
		return [pool[RunRandom.ForStream(Seed, RngStream.Opening).NextInt(pool.Length)]];
	}

	/// <summary>Cria uma criatura com estado próprio e os atributos do andar. Consome o stream Cooldown.</summary>
	internal CreatureState CreateUnit(string speciesId, Vector2 cell, bool hostile) =>
		BuildUnit(catalog[speciesId], cell, hostile, 0.2 + 0.6 * cooldownRandom.NextDouble());

	/// <summary>Estado de uma criatura da mão para inspeção, sem consumir sorteios. Nulo se o índice não for uma criatura.</summary>
	public CreatureState PreviewCreature(int handIndex) =>
		handIndex >= 0 && handIndex < hand.Count && hand[handIndex].Creature is { } definition
			? BuildUnit(definition, Vector2.Zero, false, 0) : null;

	private CreatureState BuildUnit(CreatureDefinition definition, Vector2 cell, bool hostile, double cooldown)
	{
		int health = definition.BaseHealth + (hostile ? (Floor - 1) * Enemies.HealthPerFloor : 0);
		return new CreatureState
		{
			Definition = definition, IsEnemy = hostile,
			Home = cell, Position = cell, StepOrigin = cell,
			MaxHealth = health, Health = health,
			Power = definition.BasePower,
			Damage = definition.BaseDamage + (hostile ? Floor * Enemies.DamagePerFloor : 0),
			AttackInterval = definition.AttackInterval,
			Cooldown = cooldown
		};
	}

	/// <summary>Sorteia inimigos e repõe a mão. Os aliados recuperam as posições de formação e mantêm a vida restante.</summary>
	private void PrepareFloor()
	{
		foes.Clear();
		combat.Reset();
		combatTime = 0;
		CombatTicks = 0;
		CombatStalemate = false;
		combatStarted = false;
		combatFinished = false;
		floorSettled = false;
		CurrentNode = null;
		LootCoins = 0;
		ClearCombatBonuses();
		var encounter = RunRandom.ForStream(Seed, RngStream.Encounter, Floor);
		var cells = Layout.EnemySpawnCells.ToList();
		encounter.Shuffle(cells);
		var available = enemySpecies.Where(species => species.FirstEncounterFloor <= Floor).ToArray();
		int count = Math.Min(cells.Count, 1 + Floor / 3);
		for (int i = 0; i < count; i++)
		{
			string speciesId = Floor == Map.FinalFloor && i == 0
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
			unit.HitVersion = 0;
			unit.AbsorbedVersion = 0;
			if (unit.Definition.Visuals != null)
				unit.Flash = 0;
		}
		RefillHand();
	}

	/// <summary>
	/// Repõe a mão até <see cref="GameRules.HandLimit"/>. O sorteio de um reembaralhamento usa o stream Deck com o contador
	/// de reembaralhamentos do deck como sal, então depende só das ações anteriores e nunca do tempo, do combate ou dos inimigos.
	/// </summary>
	private void RefillHand(bool allowReshuffle = true)
	{
		deck.Refill(Rules.HandLimit, allowReshuffle, RunRandom.ForStream(Seed, RngStream.Deck, deck.ReshuffleCount + 1));
		SyncHand();
	}

	/// <summary>Reconstrói as cartas visíveis a partir da mão do deck.</summary>
	private void SyncHand()
	{
		hand.Clear();
		foreach (string id in deck.Hand)
			hand.Add(runes.TryGetValue(id, out var rune)
				? new HandCard(id, null, rune) : new HandCard(id, catalog[id], null));
	}

	public CreatureState AtCell(Vector2 cell) => formation.AtCell(cell);

	/// <summary>Move um aliado para uma casa válida. Se ela estiver ocupada, troca as duas peças.</summary>
	public bool TryPlaceAlly(CreatureState unit, Vector2 cell) => formation.TryPlace(unit, cell);

	/// <summary>
	/// Joga uma carta de criatura da mão na primeira casa aliada livre. Só na preparação. A cópia vai ao tabuleiro e a carta ao
	/// descarte; a mão é reposta. O mana só é gasto depois de validar tudo, então uma rejeição não altera o estado.
	/// </summary>
	public ActionResult PlayCreature(int handIndex)
	{
		if (!InPreparation)
			return ActionResult.Fail("Creatures can only be summoned during preparation.");
		if (handIndex < 0 || handIndex >= hand.Count)
			return ActionResult.Fail("This card is unavailable.");
		var card = hand[handIndex];
		if (card.Creature == null)
			return ActionResult.Fail("This card is not a creature.");
		if (Mana < card.ManaCost)
			return ActionResult.Fail("Not enough mana to summon this creature.");
		if (!formation.TryFindFreeCell(out var cell))
			return ActionResult.Fail("All allied cells are occupied.");
		Mana -= card.ManaCost;
		deck.PlayToDiscard(handIndex);
		formation.Add(CreateUnit(card.Id, cell, false), cell);
		RefillHand();
		return ActionResult.Success($"{card.DisplayName} joined the formation.");
	}

	/// <summary>Criaturas vivas que a Runa da mão aceita como alvo. Vazio se a carta não for uma Runa ou se ela não puder ser usada agora.</summary>
	public IReadOnlyList<CreatureState> ValidTargets(int handIndex)
	{
		if (!(InPreparation || InCombat) || handIndex < 0 || handIndex >= hand.Count || hand[handIndex].Rune is not { } rune)
			return [];
		return (rune.Target == RuneTarget.Ally ? army : foes).Where(unit => unit.IsAlive).ToList();
	}

	/// <summary>
	/// Conjura a Runa da mão, na preparação ou em combate (decisão 073). A validação é atômica: índice, tipo, momento, mana e alvo
	/// são conferidos antes de qualquer mudança. Com alvos válidos em campo, um alvo inválido ou acima do teto de escudo é
	/// rejeitado sem custo. Sem nenhum alvo válido em campo, a conjuração gasta a mana e a carta etérea (decisão 076); o alvo é ignorado.
	/// Cancelar a mira nunca chega aqui. Na preparação a mão é reposta; em combate ela não é (decisão 064).
	/// </summary>
	public ActionResult CastRune(int handIndex, CreatureState target)
	{
		if (!(InPreparation || InCombat))
			return ActionResult.Fail("Runes can only be cast during preparation or combat.");
		if (handIndex < 0 || handIndex >= hand.Count)
			return ActionResult.Fail("This card is unavailable.");
		if (hand[handIndex].Rune is not { } rune)
			return ActionResult.Fail("This card is not a Rune.");
		if (Mana < rune.ManaCost)
			return ActionResult.Fail("Not enough mana to cast this Rune.");
		var candidates = ValidTargets(handIndex);
		string message;
		if (candidates.Count == 0)
			message = $"{rune.DisplayName} found no target and was lost.";
		else if (target == null || !candidates.Contains(target))
			return ActionResult.Fail(rune.Target == RuneTarget.Ally ? "Choose a living ally." : "Choose a living enemy.");
		else if (!ApplyRune(rune, target))
			return ActionResult.Fail(rune.Effect == RuneEffect.Shield ? "The target's shield is at its cap." : "The Rune had no effect.");
		else
			message = $"{rune.DisplayName} was cast on {target.Definition.DisplayName}.";
		Mana -= rune.ManaCost;
		deck.Exhaust(handIndex);
		if (InPreparation)
			RefillHand();
		else
			SyncHand();
		return ActionResult.Success(message);
	}

	/// <summary>Aplica o efeito pela API da simulação. Falso, sem alterar o estado, quando a simulação o recusa (tetos).</summary>
	private bool ApplyRune(RuneDefinition rune, CreatureState target) => rune.Effect switch
	{
		RuneEffect.DirectDamage => combat.ApplyDirectDamage(target, (float)rune.Amount),
		RuneEffect.Shield => combat.AddShield(target, (float)rune.Amount, (float)rune.Duration),
		RuneEffect.Slow => combat.AddSlow(target, (float)rune.Amount, (float)rune.Duration),
		_ => false
	};

	internal (Dictionary<string, int> Races, Dictionary<string, int> Classes) CountComposition() =>
		formation.CountComposition(allyIds, catalog);

	public bool IsFrontline(CreatureState unit) => combat.IsFrontline(unit, army);

	internal void BeginCombat()
	{
		if (combatFinished)
			return;
		combatStarted = true;
		if (Synergies.Started)
			return;
		var (races, classes) = CountComposition();
		Synergies.Begin(army, races, classes);
		artifacts.Begin(Inventory.Artifacts.Select(id => items[id]), army, IsFrontline);
	}

	/// <summary>Desfaz os bônus temporários do combate (sinergias e artefatos). Cada um reverte só o que aplicou.</summary>
	private void ClearCombatBonuses()
	{
		Synergies.Clear();
		artifacts.Clear();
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
		ClearCombatBonuses();
		// Fim do combate: a mão é reposta e o reembaralhamento volta a ser permitido (decisão 064).
		RefillHand();
		return true;
	}

	/// <summary>
	/// Remove as baixas do tabuleiro e devolve quantas caíram. O deck não muda: a carta da criatura já está no descarte (decisão 071).
	/// Numa vitória concluída, sorteia o loot de moedas uma vez e libera a escolha de rota nos andares de recompensa.
	/// </summary>
	internal int Settle()
	{
		int losses = army.RemoveAll(unit => !unit.IsAlive);
		traces.Clear();
		combat.Reset();
		if (combatFinished && !floorSettled && !CombatStalemate && army.Count > 0 && foes.All(foe => !foe.IsAlive))
		{
			floorSettled = true;
			LootCoins = Inventory.AddCoins(RollLoot());
		}
		return losses;
	}

	/// <summary>
	/// Moedas soltas pelos inimigos mortos (decisão 069). Cada inimigo tem o próprio sorteio no stream Loot, com o andar e o índice
	/// de criação no encontro como sal: o resultado não depende da ordem das mortes nem de quem matou, inclusive Runas.
	/// </summary>
	private int RollLoot()
	{
		int drops = 0;
		for (int index = 0; index < foes.Count; index++)
			if (!foes[index].IsAlive &&
				RunRandom.ForStream(Seed, RngStream.Loot, Floor * LootSaltStride + index).NextDouble() < Rules.LootChance)
				drops++;
		return drops;
	}

	/// <summary>Cria a visita escolhida. A carga do baú usa o stream Chest com o andar como sal.</summary>
	private RewardNode CreateNode(NodeKind kind)
	{
		switch (kind)
		{
			case NodeKind.Chest:
				var random = RunRandom.ForStream(Seed, RngStream.Chest, Floor);
				// As moedas saem primeiro: o valor delas não depende de haver espécie elegível.
				int coins = Rules.ChestMinCoins + random.NextInt(Rules.ChestMaxCoins - Rules.ChestMinCoins + 1);
				var pool = Rules.DiscoverableIds.Where(id => !ownedSpecies.Contains(id)).Order(StringComparer.Ordinal).ToArray();
				string species = pool.Length == 0 ? null : pool[random.NextInt(pool.Length)];
				return new RewardNode(Floor, kind)
				{
					ChestCoins = coins, ChestSpeciesId = species, ChestMana = species == null ? Rules.ChestFallbackMana : 0
				};
			case NodeKind.Merchant:
				return new RewardNode(Floor, kind)
				{
					Stock = Rules.MerchantItemIds.Select(id => new MerchantSlot(items[id])).ToArray()
				};
			default:
				return new RewardNode(Floor, kind);
		}
	}

	private bool HasReward => floorSettled && Floor < Map.FinalFloor;

	/// <summary>Consulta se o nó indicado pode ser escolhido neste momento, sem alterar a rota.</summary>
	public bool CanOpenNode(int floor, int lane) => HasReward && CurrentNode == null && floor == Floor &&
		Map.HasConnection(floor - 1, route.Count == 0 ? RewardMap.AnchorLane : route[^1], lane);

	/// <summary>Confirma a escolha de rota e abre o nó indicado, deixando a recompensa pronta para resolver.</summary>
	public ActionResult OpenNode(int floor, int lane)
	{
		if (!CanOpenNode(floor, lane))
			return ActionResult.Fail("This stop is unavailable.");
		CurrentNode = CreateNode(Map.KindAt(floor, lane));
		route.Add(lane);
		return ActionResult.Success("Route chosen. Resolve this stop to ascend.");
	}

	/// <summary>Motivo pelo qual a ação do nó é rejeitada, ou nulo se o nó é do tipo certo e está aberto.</summary>
	private string NodeBlocker(NodeKind kind)
	{
		if (CurrentNode == null)
			return "There is no reward node.";
		if (CurrentNode.Kind != kind)
			return "This action does not belong to the current node.";
		return CurrentNode.State == NodeState.Resolved ? "This node is already resolved." : null;
	}

	/// <summary>
	/// Reivindica o baú aberto: a espécie elegível vai ao descarte do deck (uma cópia por espécie por expedição) ou, sem espécie
	/// elegível, a mana de reserva (até o teto); as moedas entram até o teto do inventário.
	/// </summary>
	public ActionResult ClaimChest()
	{
		if (NodeBlocker(NodeKind.Chest) is { } reason)
			return ActionResult.Fail(reason);
		var node = CurrentNode;
		int coins = Inventory.AddCoins(node.ChestCoins);
		string message;
		if (node.ChestSpeciesId is { } species)
		{
			deck.AddToDiscard(species);
			ownedSpecies.Add(species);
			message = $"{catalog[species].DisplayName} joined your deck.";
		}
		else
		{
			int added = AddMana(node.ChestMana);
			message = $"No new species to find: +{added} mana.";
		}
		node.State = NodeState.Resolved;
		return ActionResult.Success($"{message} +{coins} coins.");
	}

	/// <summary>Reivindica a mana bônus do nó aberto, até o teto. A renda base da subida continua em <see cref="Advance"/>.</summary>
	public ActionResult ClaimBonusMana()
	{
		if (NodeBlocker(NodeKind.BonusMana) is { } reason)
			return ActionResult.Fail(reason);
		int added = AddMana(Rules.BonusMana);
		CurrentNode.State = NodeState.Resolved;
		return ActionResult.Success($"+{added} bonus mana.");
	}

	/// <summary>
	/// Compra o item do slot do Mercador aberto, só com moedas. A validação é atômica (slot, estoque, limite por run, capacidade e saldo)
	/// e o slot fica esgotado até a próxima visita.
	/// </summary>
	public ActionResult BuyItem(int slot)
	{
		if (NodeBlocker(NodeKind.Merchant) is { } reason)
			return ActionResult.Fail(reason);
		var stock = CurrentNode.Stock;
		if (slot < 0 || slot >= stock.Count)
			return ActionResult.Fail("This slot is unavailable.");
		if (stock[slot].Sold)
			return ActionResult.Fail("Sold out.");
		var result = Inventory.TryPurchase(stock[slot].Item);
		if (result.Ok)
			stock[slot].Sold = true;
		return result;
	}

	/// <summary>
	/// Sai do Mercador e resolve o nó. Baús e mana bônus são resolvidos na coleta.
	/// </summary>
	public ActionResult Leave()
	{
		if (NodeBlocker(NodeKind.Merchant) is { } reason)
			return ActionResult.Fail(reason);
		CurrentNode.State = NodeState.Resolved;
		return ActionResult.Success("You left the merchant.");
	}

	/// <summary>
	/// Usa um consumível de cura num aliado (decisões 060, 061 e 080). Só na preparação ou na fase de recompensa, só em aliado vivo
	/// com vida abaixo da máxima base. Cura sem passar da vida base e não ressuscita. A unidade só é gasta se a cura acontece.
	/// </summary>
	public ActionResult UseConsumable(string itemId, CreatureState target)
	{
		if (!(InPreparation || HasReward))
			return ActionResult.Fail("Healing is only possible outside combat.");
		if (itemId == null || !items.TryGetValue(itemId, out var item) || item.Kind != ItemKind.Consumable)
			return ActionResult.Fail("This item is unavailable.");
		if (Inventory.ConsumableCount(itemId) == 0)
			return ActionResult.Fail("You have none of this item.");
		if (target == null || !army.Contains(target))
			return ActionResult.Fail("Choose a living ally.");
		if (item.HealBlocker(target, inCombat: false) is { } reason)
			return ActionResult.Fail(reason);
		double healed = item.HealAmount(target);
		target.Health += healed;
		Inventory.TryConsume(itemId);
		return ActionResult.Success($"{target.Definition.DisplayName} recovered {healed:0.#} health.");
	}

	/// <summary>
	/// Aplica a renda de subida (<see cref="GameRules.ManaPerFloor"/>, até o limite de mana) e prepara o andar seguinte. Só com o nó do
	/// andar resolvido; caso contrário a ação é rejeitada sem alterar o estado.
	/// </summary>
	internal ActionResult Advance()
	{
		if (Floor >= Map.FinalFloor)
			return ActionResult.Fail("The final floor has no ascent.");
		if (!HasReward)
			return ActionResult.Fail("The floor has not been cleared.");
		if (CurrentNode?.State != NodeState.Resolved)
			return ActionResult.Fail("Resolve the floor's node before ascending.");
		AddMana(Rules.ManaPerFloor);
		Floor++;
		cooldownRandom = RunRandom.ForStream(Seed, RngStream.Cooldown, Floor);
		PrepareFloor();
		return ActionResult.Success("The survivors reached the next floor.");
	}

	private int AddMana(int amount)
	{
		int prior = Mana;
		Mana = (int)Math.Min(Rules.MaximumMana, (long)Mana + amount);
		return Mana - prior;
	}
}
