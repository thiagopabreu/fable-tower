using Godot;

internal sealed class CombatSimulation(GameRules rules, BoardLayout layout, double movementSpeed)
{
	private static readonly Vector2[] Directions = [Vector2.Up, Vector2.Left, Vector2.Right, Vector2.Down];
	private readonly HashSet<Vector2> occupied = [];
	private readonly Queue<Vector2> frontier = new();
	private readonly System.Collections.Generic.Dictionary<Vector2, Vector2> firstSteps = new();
	private readonly List<CreatureState> allies = [];
	private readonly List<CreatureState> opponents = [];
	private readonly List<PendingProjectile> projectiles = [];
	private readonly List<ProjectileEvent> projectileEvents = [];
	private const double TickTolerance = 1e-9;
	/// <summary>Distância máxima, em células, entre o mago e o alvo para o projétil ainda acertar.</summary>
	private const double ProjectileImpactRange = 3;
	/// <summary>Folga de ponto flutuante na distância, para o limite de 3 células valer de forma inclusiva. Não há epsilon de distância no projeto.</summary>
	private const double RangeTolerance = 1e-6;
	private int nextProjectileId = 1;

	/// <summary>Segundos simulados desde o último <see cref="Reset"/>.</summary>
	public double SimTime { get; private set; }
	public IReadOnlyList<PendingProjectile> Projectiles => projectiles;
	/// <summary>Eventos acumulados até o chamador limpar com <see cref="ClearProjectileEvents"/>.</summary>
	public IReadOnlyList<ProjectileEvent> ProjectileEvents => projectileEvents;

	public void ClearProjectileEvents() => projectileEvents.Clear();

	/// <summary>Encerra os projéteis em voo sem dano, emitindo <see cref="ProjectileEventKind.Dissipated"/> para a apresentação.</summary>
	public void DissipatePending()
	{
		foreach (var projectile in projectiles)
			projectileEvents.Add(new ProjectileEvent(ProjectileEventKind.Dissipated, projectile.Id, projectile.Caster,
				projectile.Target, projectile.Caster.Position, projectile.Target.Position, SimTime));
		projectiles.Clear();
	}

	/// <summary>Descarta projéteis, eventos e o relógio ao iniciar ou reiniciar um combate ou andar.</summary>
	public void Reset()
	{
		projectiles.Clear();
		projectileEvents.Clear();
		SimTime = 0;
		nextProjectileId = 1;
	}

	/// <summary>Confere a casa de formação e a presença no exército antes de conceder a defesa frontal.</summary>
	public bool IsFrontline(CreatureState unit, IList<CreatureState> army) =>
		!unit.IsEnemy && unit.Home.Y == layout.FrontRow && army.Contains(unit);

	/// <summary>Reserva as casas dos dois times antes de processar o movimento e os ataques de cada peça.</summary>
	public void Tick(double dt, List<CreatureState> army, List<CreatureState> foes, List<AttackTrace> traces)
	{
		SimTime += dt;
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
		UpdateProjectiles(dt, traces);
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
		double range = Math.Max(1, unit.Definition.AttackRange);
		if (unit.Attack is { } attack)
		{
			UpdateAttack(unit, attack, targets, traces, range, dt);
			return;
		}
		var nearest = Nearest(unit, targets);
		if (nearest == null)
			return;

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

		var timedAttack = unit.Definition.TimedAttack;
		if (unit.Cooldown > (timedAttack == null ? 0 : 1e-9))
			return;
		unit.Cooldown = unit.AttackInterval;
		if (timedAttack != null)
		{
			unit.Attack = new TimedAttack(nearest, unit.IsSpecialReady(timedAttack), timedAttack);
			return;
		}
		unit.Hits++;
		NormalStrike(unit, nearest, unit.EffectiveAttack, traces);
		var ability = unit.Definition;
		if (ability.BellStrikeInterval > 0 && unit.Hits % ability.BellStrikeInterval == 0)
			foreach (var target in targets)
				if (target != nearest && target.IsAlive)
					Strike(unit, target, ability.BellStrikeDamage, traces);
	}

	/// <summary>Alvo vivo mais próximo. Em empate de distância vence o primeiro da lista, a ordem da formação.</summary>
	private static CreatureState Nearest(CreatureState unit, List<CreatureState> targets)
	{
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
		return nearest;
	}

	private void UpdateAttack(CreatureState unit, TimedAttack attack, List<CreatureState> targets, List<AttackTrace> traces,
		double range, double dt)
	{
		var target = attack.Target;
		var timed = unit.Definition.TimedAttack;
		if (attack.IsSpecial && timed.SpecialProjectileFlight > 0)
		{
			// Só a morte do conjurador interrompe a carga. O alvo é escolhido na soltura.
			if (attack.Advance(dt, targetValid: true))
			{
				var chosen = Nearest(unit, targets);
				if (chosen == null)
					projectileEvents.Add(new ProjectileEvent(ProjectileEventKind.Cancelled, nextProjectileId++, unit, null,
						unit.Position, unit.Position, SimTime));
				else
				{
					attack.Target = chosen;
					unit.BasicHitsSinceSpecial = 0;
					unit.Mana = 0;
					unit.Hits++;
					Release(unit, chosen, SpecialDamage(unit, timed), timed.SpecialProjectileFlight);
				}
			}
			if (attack.Finished)
				unit.Attack = null;
			return;
		}
		if (attack.Advance(dt, target.IsAlive && unit.Position.DistanceTo(target.Position) <= range))
		{
			double damage;
			if (attack.IsSpecial)
			{
				unit.BasicHitsSinceSpecial = 0;
				unit.Mana = 0;
				damage = SpecialDamage(unit, timed);
			}
			else
			{
				if (unit.UsesMana)
					unit.Mana = Math.Min(unit.Definition.MaxMana, unit.Mana + unit.Definition.ManaPerHit);
				else
					unit.BasicHitsSinceSpecial++;
				damage = unit.EffectiveAttack;
			}
			unit.Hits++;
			NormalStrike(unit, target, damage, traces);
		}
		if (attack.Finished)
			unit.Attack = null;
	}

	private void Release(CreatureState caster, CreatureState target, double damage, double flight)
	{
		var projectile = new PendingProjectile
			{ Id = nextProjectileId++, Caster = caster, Target = target, Damage = damage, TimeLeft = flight };
		projectiles.Add(projectile);
		projectileEvents.Add(new ProjectileEvent(ProjectileEventKind.Released, projectile.Id, caster, target,
			caster.Position, target.Position, SimTime));
	}

	/// <summary>Avança os projéteis em ordem de criação; impacta se o alvo vive e está a até 3 células do mago.</summary>
	private void UpdateProjectiles(double dt, List<AttackTrace> traces)
	{
		for (int i = 0; i < projectiles.Count; i++)
		{
			var projectile = projectiles[i];
			projectile.TimeLeft -= dt;
			if (projectile.TimeLeft > TickTolerance)
				continue;
			projectiles.RemoveAt(i--);
			var (caster, target) = (projectile.Caster, projectile.Target);
			bool hit = target.IsAlive && caster.Position.DistanceTo(target.Position) <= ProjectileImpactRange + RangeTolerance;
			if (hit)
				NormalStrike(caster, target, projectile.Damage, traces, trace: false);
			projectileEvents.Add(new ProjectileEvent(hit ? ProjectileEventKind.Impacted : ProjectileEventKind.Dissipated,
				projectile.Id, caster, target, caster.Position, target.Position, SimTime));
		}
	}

	/// <summary>Parte fixa mais o coeficiente sobre o Ataque efetivo (Física) ou o Poder efetivo (Magia).</summary>
	private static double SpecialDamage(CreatureState unit, TimedAttackDefinition attack) =>
		attack.SpecialDamage + attack.SpecialRatio *
		(attack.SpecialScaling == SpecialScaling.Magic ? unit.EffectivePower : unit.EffectiveAttack);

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
	private static void Strike(CreatureState attacker, CreatureState target, double damage, List<AttackTrace> traces,
		bool trace = true)
	{
		target.Health = Math.Max(0, target.Health - damage);
		target.Flash = 0.22;
		if (damage > 0)
			target.DamageVersion++;
		if (!target.IsAlive)
			target.Attack = null;
		if (trace)
			traces.Add(new AttackTrace { Origin = attacker.Position, Target = target.Position });
	}

	private void NormalStrike(CreatureState attacker, CreatureState target, double damage, List<AttackTrace> traces,
		bool trace = true)
	{
		double multiplier = IsFrontline(target, allies) ? 1 - rules.FrontDamageReduction : 1;
		Strike(attacker, target, damage * multiplier, traces, trace);
	}
}
