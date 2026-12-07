using Godot;

internal sealed class CombatSimulation(GameRules rules, BoardLayout layout, double movementSpeed)
{
	private static readonly Vector2[] Directions = [Vector2.Up, Vector2.Left, Vector2.Right, Vector2.Down];
	private readonly HashSet<Vector2> occupied = [];
	private readonly Queue<Vector2> frontier = new();
	private readonly System.Collections.Generic.Dictionary<Vector2, Vector2> firstSteps = new();
	private readonly List<CreatureState> allies = [];
	private readonly List<CreatureState> opponents = [];

	/// <summary>Confere a casa de formação e a presença no exército antes de conceder a defesa frontal.</summary>
	public bool IsFrontline(CreatureState unit, IList<CreatureState> army) =>
		!unit.IsEnemy && unit.Home.Y == layout.FrontRow && army.Contains(unit);

	/// <summary>Identifica raça e classe compartilhadas com vizinhos vivos. Cada vínculo conta uma vez por criatura.</summary>
	private (string Race, string Role) MatchingTags(CreatureState unit, IList<CreatureState> army)
	{
		if (unit.IsEnemy || !unit.IsAlive || !army.Contains(unit))
			return default;

		bool race = false, role = false;
		foreach (var neighbor in army)
		{
			if (neighbor == unit || !neighbor.IsAlive || unit.Position.DistanceTo(neighbor.Position) > rules.SynergyRadius)
				continue;
			race |= unit.Definition.Race == neighbor.Definition.Race;
			role |= unit.Definition.ClassName == neighbor.Definition.ClassName;
		}
		return (race ? unit.Definition.Race : null,
			role && (!race || unit.Definition.ClassName != unit.Definition.Race) ? unit.Definition.ClassName : null);
	}

	/// <summary>Preenche a coleção recebida com o total de aliados beneficiados por cada vínculo.</summary>
	public void CountSynergies(IList<CreatureState> army, IDictionary<string, int> counts)
	{
		counts.Clear();
		foreach (var unit in army)
		{
			var (race, role) = MatchingTags(unit, army);
			AddTag(counts, race);
			AddTag(counts, role);
		}
	}

	private static void AddTag(IDictionary<string, int> counts, string tag)
	{
		if (tag != null)
			counts[tag] = counts.TryGetValue(tag, out int count) ? count + 1 : 1;
	}

	public bool IsLinked(CreatureState unit, IList<CreatureState> army) => MatchingTags(unit, army) != default;

	/// <summary>Aplica um único multiplicador ao ataque se a criatura estiver vinculada.</summary>
	public double AttackPower(CreatureState unit, IList<CreatureState> army) =>
		unit.Damage * (IsLinked(unit, army) ? rules.SynergyMultiplier : 1);

	/// <summary>Reserva as casas dos dois times antes de processar o movimento e os ataques de cada peça.</summary>
	public void Tick(double dt, List<CreatureState> army, List<CreatureState> foes, List<AttackTrace> traces)
	{
		for (int i = traces.Count - 1; i >= 0; i--)
		{
			var trace = traces[i];
			trace.TimeLeft -= dt;
			if (trace.TimeLeft <= 0)
				traces.RemoveAt(i);
		}

		// Até a chegada da peça, outra criatura não pode entrar na origem nem no destino do passo.
		occupied.Clear();
		CollectTeam(army, allies);
		CollectTeam(foes, opponents);
		foreach (var unit in allies)
			UpdateUnit(unit, opponents, traces, dt);
		foreach (var unit in opponents)
			UpdateUnit(unit, allies, traces, dt);
	}

	/// <summary>Guarda a ordem das peças e reserva a origem e o destino das que estão em movimento.</summary>
	private void CollectTeam(List<CreatureState> source, List<CreatureState> team)
	{
		team.Clear();
		foreach (var unit in source)
		{
			team.Add(unit);
			if (!unit.IsAlive)
				continue;
			occupied.Add(unit.ExpectedCell);
			if (unit.IsMoving)
				occupied.Add(unit.StepOrigin);
		}
	}

	/// <summary>Seleciona o alvo vivo mais próximo e decide entre esperar, andar ou atacar conforme o alcance e a recarga.</summary>
	private void UpdateUnit(CreatureState unit, List<CreatureState> targets, List<AttackTrace> traces, double dt)
	{
		unit.Flash = Math.Max(0, unit.Flash - dt);
		if (!unit.IsAlive)
			return;
		unit.Cooldown -= dt;
		CreatureState nearest = null;
		float distance = float.PositiveInfinity;
		foreach (var target in targets)
		{
			float candidate = unit.Position.DistanceSquaredTo(target.Position);
			if (target.IsAlive && candidate < distance)
			{
				nearest = target;
				distance = candidate;
			}
		}
		if (nearest == null)
			return;

		double range = Math.Max(1, unit.Definition.AttackRange);
		if (!unit.IsMoving && unit.Position.DistanceTo(nearest.Position) > range)
		{
			if (CanAttackFrom(unit.Position, targets, range))
				return;
			if (FindFirstStep(unit.Position, targets, range) is not Vector2 next)
				return;
			unit.IsMoving = true;
			unit.StepOrigin = unit.Position;
			unit.Destination = next;
			occupied.Add(next);
		}

		if (unit.IsMoving)
		{
			unit.Position = unit.Position.MoveToward(unit.Destination, (float)(dt * movementSpeed));
			if (unit.Position == unit.Destination)
			{
				occupied.Remove(unit.StepOrigin);
				unit.IsMoving = false;
			}
			return;
		}

		if (unit.Cooldown > 0)
			return;
		unit.Cooldown = unit.AttackInterval;
		unit.Hits++;
		double multiplier = IsFrontline(nearest, allies) ? 1 - rules.FrontDamageReduction : 1;
		Strike(unit, nearest, AttackPower(unit, allies) * multiplier, traces);
		var ability = unit.Definition;
		if (ability.BellStrikeInterval > 0 && unit.Hits % ability.BellStrikeInterval == 0)
			foreach (var target in targets)
				if (target != nearest && target.IsAlive)
					Strike(unit, target, ability.BellStrikeDamage, traces);
	}

	/// <summary>Verifica se a casa permite atacar algum alvo, considerando onde ele terminará seu passo atual.</summary>
	private static bool CanAttackFrom(Vector2 cell, List<CreatureState> targets, double range)
	{
		foreach (var target in targets)
			if (target.IsAlive && cell.DistanceTo(target.ExpectedCell) <= range)
				return true;
		return false;
	}

	/// <summary>Busca em largura uma casa de ataque alcançável e devolve apenas o primeiro passo do caminho.</summary>
	private Vector2? FindFirstStep(Vector2 origin, List<CreatureState> targets, double range)
	{
		frontier.Clear();
		firstSteps.Clear();
		frontier.Enqueue(origin);
		firstSteps.Add(origin, origin);
		while (frontier.TryDequeue(out var cell))
		{
			if (cell != origin && CanAttackFrom(cell, targets, range))
				return firstSteps[cell];
			foreach (var direction in Directions)
			{
				var next = cell + direction;
				if (!layout.Contains(next) || occupied.Contains(next))
					continue;
				if (firstSteps.TryAdd(next, cell == origin ? next : firstSteps[cell]))
					frontier.Enqueue(next);
			}
		}
		return null;
	}

	/// <summary>Aplica o dano até o limite de zero de vida e registra o efeito visual do golpe.</summary>
	private static void Strike(CreatureState attacker, CreatureState target, double damage, List<AttackTrace> traces)
	{
		target.Health = Math.Max(0, target.Health - damage);
		target.Flash = 0.22;
		traces.Add(new AttackTrace { Origin = attacker.Position, Target = target.Position });
	}
}
