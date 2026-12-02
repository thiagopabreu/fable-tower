using Godot;
using Godot.Collections;

public partial class ExpeditionRun : RefCounted
{
	public GameRules Rules { get; }
	public EnemyRoster Enemies { get; }
	public Array<CreatureDefinition> Species { get; } = [];
	public Array<CreatureState> Army { get; } = [];
	public Array<CreatureState> Foes { get; } = [];
	public Array<CreatureState> Offers { get; } = [];
	public Array<AttackTrace> Traces { get; } = [];
	public Array<int> Deck { get; } = [0, 1, 2, 0];
	public Array<int> Undiscovered { get; } = [3, 4, 5];
	public string[] MarkNames { get; } = ["", "Vital", "Astral", "Veloz"];
	public string[] MarkDescriptions { get; }
	public int Floor { get; private set; } = 1;
	public int Mana { get; private set; }
	private readonly CombatSimulation combat;

	public ExpeditionRun() : this(GD.Load<GameRules>("res://balance/GameRules.tres"),
		GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres"),
		GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres")) { }

	public ExpeditionRun(GameRules rules, CreatureRoster allies, EnemyRoster enemies)
	{
		Rules = rules;
		Enemies = enemies;
		Species.AddRange(allies.Species);
		Species.AddRange(Enemies.Species);
		combat = new CombatSimulation(Rules, Enemies);
		Mana = Rules.StartingMana;
		MarkDescriptions = ["Sem marca especial.", $"+{Rules.VitalHealthBonus} de vida máxima.",
			$"+{Rules.AstralDamageBonus} de ataque base.",
			FormattableString.Invariant($"Intervalo entre ataques × {Rules.SwiftIntervalMultiplier:F2}.")];
		Army.Add(CreateUnit(0, new Vector2(1, 2), false));
		PrepareFloor();
	}

	/// <summary>Cria uma criatura com estado próprio e aplica os atributos da marca e do andar.</summary>
	public CreatureState CreateUnit(int kind, Vector2 cell, bool hostile, int mark = 0)
	{
		var definition = Species[kind];
		int health = definition.BaseHealth + (hostile ? (Floor - 1) * Enemies.HealthPerFloor : 0)
			+ (mark == 1 ? Rules.VitalHealthBonus : 0);
		return new CreatureState
		{
			Kind = kind, Definition = definition, IsEnemy = hostile, Mark = mark,
			Home = cell, Position = cell, StepOrigin = cell,
			MaxHealth = health, Health = health,
			Damage = definition.BaseDamage + (mark == 2 ? Rules.AstralDamageBonus : 0)
				+ (hostile ? Floor * Enemies.DamagePerFloor : 0),
			AttackInterval = definition.AttackInterval * (mark == 3 ? Rules.SwiftIntervalMultiplier : 1),
			Cooldown = GD.RandRange(0.2, 0.8)
		};
	}

	/// <summary>Sorteia inimigos e ofertas do novo andar. Os aliados voltam às casas de formação com a vida que restou.</summary>
	public void PrepareFloor()
	{
		Foes.Clear();
		Array<Vector2> cells = [new(1, 0), new(3, 1), new(0, 1), new(2, 0)];
		cells.Shuffle();
		for (int i = 0; i < Math.Min(4, 1 + Floor / 3); i++)
		{
			int kind = Floor == Rules.FinalFloor && i == 0 ? 9 : GD.RandRange(6, Math.Min(8, 5 + Floor));
			Foes.Add(CreateUnit(kind, cells[i], true));
		}
		foreach (var unit in Army)
		{
			unit.Position = unit.Home;
			unit.IsMoving = false;
			unit.Cooldown = 0.4;
		}
		DrawHand();
	}

	/// <summary>Embaralha uma cópia do baralho e sorteia a marca de cada oferta.</summary>
	private void DrawHand()
	{
		var pool = Deck.Duplicate();
		pool.Shuffle();
		Offers.Clear();
		foreach (int kind in pool.Take(Rules.HandLimit))
		{
			int mark = GD.Randf() < Rules.MarkChance ? GD.RandRange(1, 3) : 0;
			Offers.Add(CreateUnit(kind, Vector2.Zero, false, mark));
		}
	}

	/// <summary>Cobra a renovação e substitui a mão quando há mana suficiente e cartas no baralho.</summary>
	public bool Reroll()
	{
		if (Mana < Rules.RerollCost || Deck.Count == 0)
			return false;
		Mana -= Rules.RerollCost;
		DrawHand();
		return true;
	}

	public CreatureState AtCell(Vector2 cell) => Army.FirstOrDefault(unit => unit.Home == cell);

	/// <summary>Move um aliado para uma casa válida da formação. Se ela estiver ocupada, troca a posição das duas peças.</summary>
	public bool TryPlaceAlly(CreatureState unit, Vector2 cell)
	{
		if (!Army.Contains(unit) || cell != cell.Round() || !new Rect2(0, 2, 4, 2).HasPoint(cell))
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
		var card = Offers[index];
		if (card == null)
			return "Esta carta já foi invocada.";
		if (Mana < card.Definition.ManaCost)
			return "Mana insuficiente para esta invocação.";
		for (int y = 2; y < 4; y++)
			for (int x = 0; x < 4; x++)
			{
				var cell = new Vector2(x, y);
				if (AtCell(cell) != null)
					continue;
				Mana -= card.Definition.ManaCost;
				card.Position = card.Home = cell;
				Army.Add(card);
				Offers[index] = null;
				return $"{card.Definition.DisplayName} entrou na formação.";
			}
		return "As oito casas aliadas estão ocupadas.";
	}

	public Godot.Collections.Dictionary<string, int> ActiveSynergies()
	{
		var result = new Godot.Collections.Dictionary<string, int>();
		combat.CountSynergies(Army, result);
		return result;
	}

	internal void CountSynergies(IDictionary<string, int> counts) => combat.CountSynergies(Army, counts);
	public bool IsLinked(CreatureState unit) => combat.IsLinked(unit, Army);
	public double AttackPower(CreatureState unit) => combat.AttackPower(unit, Army);
	public bool IsFrontline(CreatureState unit) => CombatSimulation.IsFrontline(unit, Army);
	public void Tick(double delta) => combat.Tick(delta, Army, Foes, Traces);

	/// <summary>Remove as baixas e uma cópia da espécie de cada aliado derrotado do baralho. Devolve o número de perdas.</summary>
	public int Settle()
	{
		int losses = 0;
		for (int i = Army.Count - 1; i >= 0; i--)
		{
			var unit = Army[i];
			if (unit.IsAlive)
				continue;
			Army.RemoveAt(i);
			Deck.Remove(unit.Kind);
			losses++;
		}
		Traces.Clear();
		return losses;
	}

	/// <summary>Aplica a recompensa e a renda até o limite de mana, depois prepara o andar seguinte.</summary>
	public string Advance(bool extraMana)
	{
		string message = "Os sobreviventes chegaram ao próximo andar.";
		if (!extraMana && Undiscovered.Count > 0)
		{
			int kind = Undiscovered.PickRandom();
			Undiscovered.Remove(kind);
			Deck.Add(kind);
			message = $"{Species[kind].DisplayName} entrou no baralho de invocação.";
		}
		Mana = Math.Min(Rules.MaximumMana, Mana + Rules.ManaPerFloor + (extraMana ? Rules.BonusMana : 0));
		Floor++;
		PrepareFloor();
		return message;
	}
}
