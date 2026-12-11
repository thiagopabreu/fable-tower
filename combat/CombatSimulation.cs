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
	private readonly List<HunterAimState> hunterAims = [];
	private readonly List<ProjectileEvent> projectileEvents = [];
	private const double TickTolerance = 1e-9;
	/// <summary>Folga de ponto flutuante na distância, para o alcance do projétil valer de forma inclusiva. Não há epsilon de distância no projeto.</summary>
	private const double RangeTolerance = 1e-6;
	private readonly List<CreatureState> affected = [];
	private int nextProjectileId = 1;

	/// <summary>Segundos simulados desde o último <see cref="Reset"/>.</summary>
	public double SimTime { get; private set; }
	public IReadOnlyList<PendingProjectile> Projectiles => projectiles;
	public IReadOnlyList<HunterAimState> HunterAims => hunterAims;
	/// <summary>Eventos acumulados até o chamador limpar com <see cref="ClearProjectileEvents"/>.</summary>
	public IReadOnlyList<ProjectileEvent> ProjectileEvents => projectileEvents;

	public void ClearProjectileEvents() => projectileEvents.Clear();

	/// <summary>Encerra os projéteis em voo sem dano, emitindo <see cref="ProjectileEventKind.Dissipated"/> para a apresentação.</summary>
	public void DissipatePending()
	{
		foreach (var projectile in projectiles)
			projectileEvents.Add(new ProjectileEvent(ProjectileEventKind.Dissipated, projectile.Id, projectile.Caster,
				projectile.Target, projectile.Caster.Position, projectile.Target.Position, SimTime, projectile.Origin));
		projectiles.Clear();
		foreach (var aim in hunterAims)
			EmitHunterEvent(aim, ProjectileEventKind.Dissipated);
		hunterAims.Clear();
	}

	/// <summary>Descarta projéteis, eventos e o relógio ao iniciar ou reiniciar um combate ou andar.</summary>
	public void Reset()
	{
		projectiles.Clear();
		hunterAims.Clear();
		projectileEvents.Clear();
		SimTime = 0;
		nextProjectileId = 1;
		// Escudos e lentidões não persistem entre combates; a vida e o demais estado dos sobreviventes não são tocados.
		foreach (var unit in affected)
			unit.Effects.Clear();
		affected.Clear();
	}

	/// <summary>
	/// Dano direto de efeito (Runa): sem atacante, projétil, alcance nem redução de linha de frente. Passa pelo escudo e pelo
	/// mesmo ponto de dano dos golpes. Devolve falso, sem alterar o estado, se o alvo for nulo ou morto ou o valor não for positivo e finito.
	/// </summary>
	public bool ApplyDirectDamage(CreatureState target, float amount)
	{
		if (target is not { IsAlive: true } || !float.IsFinite(amount) || amount <= 0)
			return false;
		Strike(null, target, amount, null, trace: false);
		return true;
	}

	/// <summary>
	/// Consulta pura dos tetos de escudo (decisão 086), sem alterar estado. A camada superior bloqueia a conjuração, sem gastar
	/// mana nem carta, quando o resultado não for <see cref="ShieldCheck.Allowed"/>; a interface exibe "no teto".
	/// </summary>
	public ShieldCheck CheckShield(CreatureState target, float amount) =>
		target is not { IsAlive: true } || !IsPositive(amount) ? ShieldCheck.Invalid : target.Effects.CheckShield(amount);

	public bool CanAddShield(CreatureState target, float amount) => CheckShield(target, amount) == ShieldCheck.Allowed;

	/// <summary>
	/// Soma uma instância de escudo que expira sozinha após <paramref name="duration"/> segundos simulados (decisão 074).
	/// Rejeita, sem alterar o estado, o que ultrapassaria os tetos (decisão 086; ver <see cref="CheckShield"/>).
	/// </summary>
	public bool AddShield(CreatureState target, float amount, float duration)
	{
		if (!IsPositive(duration) || !CanAddShield(target, amount))
			return false;
		target.Effects.AddShield(amount, duration);
		Track(target);
		return true;
	}

	/// <summary>Soma uma lentidão com fator em (0, 1] sobre a velocidade de movimento e de ataque. As instâncias compõem por produto.</summary>
	public bool AddSlow(CreatureState target, float factor, float duration)
	{
		if (target is not { IsAlive: true } || !IsPositive(factor) || factor > 1 || !IsPositive(duration))
			return false;
		target.Effects.AddSlow(factor, duration);
		Track(target);
		return true;
	}

	private static bool IsPositive(float value) => float.IsFinite(value) && value > 0;

	private void Track(CreatureState unit)
	{
		if (!affected.Contains(unit))
			affected.Add(unit);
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
		UpdatePendingShots(dt, traces);
		foreach (var unit in allies)
			UpdateUnit(unit, opponents, traces, dt);
		foreach (var unit in opponents)
			UpdateUnit(unit, allies, traces, dt);
		// Ao fim do passo: um efeito de duração D vale por exatamente D segundos de passos.
		foreach (var unit in affected)
			unit.Effects.Advance(dt);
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
		double range = Math.Max(1, unit.Definition.AttackRange);
		// Lentidão (decisão 075): escala o tempo do movimento, da recarga, do disparo de Caçador e do ataque em andamento.
		// Sem lentidão o fator é exatamente 1 e o passo permanece idêntico. Projéteis já lançados não são afetados.
		double pace = dt * unit.Effects.SlowFactor;
		if (!unit.IsAlive)
		{
			// Só o ataque que resolve após a morte do atacante continua a ser processado.
			if (unit.Attack is { SurvivesDeath: true } survivor)
				UpdateAttack(unit, survivor, targets, traces, range, pace);
			return;
		}
		unit.Cooldown -= pace;
		unit.Hunter?.Advance(pace);
		if (unit.Attack is { } attack)
		{
			UpdateAttack(unit, attack, targets, traces, range, pace);
			return;
		}
		var nearest = Nearest(unit, targets);
		if (nearest == null)
			return;

		// O disparo de Caçador pendente fixa o alvo agora e dispensa o movimento (decisão 039).
		var shot = unit.Hunter is { Pending: true } && !unit.IsMoving ? PickHunterTarget(unit, targets, range) : null;
		if (shot == null && !unit.IsMoving && unit.Position.DistanceTo(nearest.Position) > range)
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
			unit.Position = unit.Position.MoveToward(unit.Destination, (float)(pace * movementSpeed));
			if (unit.Position == unit.Destination)
			{
				occupied.Remove(unit.StepOrigin);
				unit.IsMoving = false;
			}
			return;
		}

		var ability = unit.Definition.Ability;
		if (unit.Cooldown > (ability == null ? 0 : 1e-9))
			return;
		unit.Cooldown = unit.AttackInterval;
		if (shot != null)
		{
			// Decisão 048: o disparo de Caçador tem prioridade sobre a habilidade individual.
			StartHunterShot(unit, shot, range);
			return;
		}
		if (ability != null)
		{
			unit.Attack = new TimedAttack(nearest, unit.IsSpecialReady(ability), unit.Definition);
			return;
		}
		unit.Hits++;
		NormalStrike(unit, nearest, unit.EffectiveAttack, traces);
		var definition = unit.Definition;
		if (definition.BellStrikeInterval > 0 && unit.Hits % definition.BellStrikeInterval == 0)
			foreach (var target in targets)
				if (target != nearest && target.IsAlive)
					Strike(unit, target, definition.BellStrikeDamage, traces);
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

	/// <summary>
	/// Alvo do disparo de Caçador: vivo até alcance + bônus, de menor vida máxima, depois menor vida atual.
	/// PROVISIONAL (P1): o empate residual vai para a menor distância e, depois, para a ordem da lista.
	/// </summary>
	private static CreatureState PickHunterTarget(CreatureState unit, List<CreatureState> targets, double range)
	{
		double reach = range + unit.Hunter.Rule.RangeBonus + RangeTolerance;
		CreatureState best = null;
		float bestDistance = 0;
		foreach (var target in targets)
		{
			if (!target.IsAlive)
				continue;
			float distance = unit.Position.DistanceSquaredTo(target.Position);
			if (distance > reach * reach)
				continue;
			if (best == null || target.MaxHealth < best.MaxHealth ||
				target.MaxHealth == best.MaxHealth && (target.Health < best.Health ||
				target.Health == best.Health && distance < bestDistance))
			{
				best = target;
				bestDistance = distance;
			}
		}
		return best;
	}

	/// <summary>
	/// Consome o disparo em t0, fixa o dano e inicia a mira. A soltura e o impacto ocorrem no fim da mira.
	/// </summary>
	private void StartHunterShot(CreatureState unit, CreatureState target, double range)
	{
		var rule = unit.Hunter.Rule;
		unit.Hunter.Consume();
		unit.Attack = new TimedAttack(target, unit.Definition, rule.AimTime);
		// PROVISIONAL (P5): o disparo de Caçador conta para a habilidade individual já em t0.
		if (unit.Definition.Ability is { MaxMana: 0 } ability)
			unit.BasicHitsSinceSpecial = Math.Min(unit.BasicHitsSinceSpecial + 1, ability.BasicHitsRequired);
		unit.Hits++;
		var aim = new HunterAimState(nextProjectileId++, unit, target, rule.Value * unit.EffectiveAttack,
			rule.AimTime, range + rule.RangeBonus, unit.Position);
		hunterAims.Add(aim);
		EmitHunterEvent(aim, ProjectileEventKind.AimStarted);
	}

	private void UpdateAttack(CreatureState unit, TimedAttack attack, List<CreatureState> targets, List<AttackTrace> traces,
		double range, double dt)
	{
		var target = attack.Target;
		var ability = unit.Definition.Ability;
		if (attack.Kind == AttackKind.HunterShot)
		{
			// The aim resolves before unit actions, in the order the shots started.
			attack.Advance(dt, targetValid: true);
			if (attack.Finished)
				unit.Attack = null;
			return;
		}
		if (attack.IsSpecial && ability.ProjectileFlight > 0)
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
					Release(unit, chosen, SpecialDamage(unit, ability), ability.ProjectileFlight, ability.ProjectileRange,
						ProjectileOrigin.Ability);
				}
			}
			if (attack.Finished)
				unit.Attack = null;
			return;
		}
		bool hit = attack.Advance(dt, target.IsAlive && unit.Position.DistanceTo(target.Position) <= range);
		if (!hit && attack.ContactReached && attack.IsSpecial && ability.ConsumeOnInvalidContact)
			// PROVISIONAL (P2): contato sem alvo válido consome a habilidade, sem dano e sem troca de alvo.
			unit.BasicHitsSinceSpecial = 0;
		if (hit)
		{
			double damage;
			if (attack.IsSpecial)
			{
				unit.BasicHitsSinceSpecial = 0;
				unit.Mana = 0;
				damage = SpecialDamage(unit, ability);
			}
			else
			{
				if (unit.UsesMana)
					unit.Mana = Math.Min(ability.MaxMana, unit.Mana + ability.ManaPerHit);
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

	private void Release(CreatureState caster, CreatureState target, double damage, double flight, double range,
		ProjectileOrigin origin)
	{
		var projectile = new PendingProjectile
		{
			Id = nextProjectileId++, Caster = caster, Target = target, Damage = damage, TimeLeft = flight,
			Flight = flight, Range = range, Origin = origin, CasterCell = caster.Position
		};
		projectiles.Add(projectile);
		projectileEvents.Add(new ProjectileEvent(ProjectileEventKind.Released, projectile.Id, caster, target,
			caster.Position, target.Position, SimTime, origin));
	}

	/// <summary>Avança projéteis e miras na ordem de criação compartilhada, antes das ações das unidades.</summary>
	private void UpdatePendingShots(double dt, List<AttackTrace> traces)
	{
		int projectileIndex = 0, aimIndex = 0;
		while (projectileIndex < projectiles.Count || aimIndex < hunterAims.Count)
		{
			bool nextIsProjectile = projectileIndex < projectiles.Count &&
				(aimIndex == hunterAims.Count || projectiles[projectileIndex].Id < hunterAims[aimIndex].Id);
			if (nextIsProjectile)
			{
				var projectile = projectiles[projectileIndex];
				projectile.TimeLeft -= dt;
				if (projectile.TimeLeft > TickTolerance)
				{
					projectileIndex++;
					continue;
				}
				projectiles.RemoveAt(projectileIndex);
				ResolveProjectile(projectile, traces);
			}
			else
			{
				var aim = hunterAims[aimIndex];
				aim.TimeLeft -= dt * aim.Caster.SlowFactor;
				if (aim.TimeLeft > TickTolerance)
				{
					aimIndex++;
					continue;
				}
				hunterAims.RemoveAt(aimIndex);
				ResolveHunterAim(aim, traces);
			}
		}
	}

	private void ResolveProjectile(PendingProjectile projectile, List<AttackTrace> traces)
	{
		var (caster, target) = (projectile.Caster, projectile.Target);
		bool hit = target.IsAlive && caster.Position.DistanceTo(target.Position) <= projectile.Range + RangeTolerance;
		if (hit)
			NormalStrike(caster, target, projectile.Damage, traces, trace: false);
		projectileEvents.Add(new ProjectileEvent(hit ? ProjectileEventKind.Impacted : ProjectileEventKind.Dissipated,
			projectile.Id, caster, target, caster.Position, target.Position, SimTime, projectile.Origin));
	}

	private void ResolveHunterAim(HunterAimState aim, List<AttackTrace> traces)
	{
		if (!aim.Target.IsAlive || aim.From.DistanceTo(aim.Target.Position) > aim.Range + RangeTolerance)
		{
			EmitHunterEvent(aim, ProjectileEventKind.Dissipated);
			return;
		}
		EmitHunterEvent(aim, ProjectileEventKind.Released);
		NormalStrike(aim.Caster, aim.Target, aim.Damage, traces);
		EmitHunterEvent(aim, ProjectileEventKind.Impacted);
	}

	private void EmitHunterEvent(HunterAimState aim, ProjectileEventKind kind) =>
		projectileEvents.Add(new ProjectileEvent(kind, aim.Id, aim.Caster, aim.Target, aim.From,
			aim.Target.Position, SimTime, ProjectileOrigin.HunterShot));

	/// <summary>Parte fixa mais o coeficiente sobre o Ataque efetivo (Física) ou o Poder efetivo (Magia).</summary>
	private static double SpecialDamage(CreatureState unit, AbilityDefinition ability) =>
		ability.FixedDamage + ability.Ratio *
		(ability.Scaling == SpecialScaling.Magic ? unit.EffectivePower : unit.EffectiveAttack);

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

	/// <summary>Ponto único de dano: o escudo absorve primeiro, a vida perde o restante até zero e o golpe registra o efeito visual.</summary>
	private static void Strike(CreatureState attacker, CreatureState target, double damage, List<AttackTrace> traces,
		bool trace = true)
	{
		double incoming = damage;
		damage = target.Effects.Absorb(damage);
		target.Health = Math.Max(0, target.Health - damage);
		target.Flash = 0.22;
		// Decisão 089: todo golpe é um acerto, mesmo totalmente absorvido; DamageVersion continua só quando sobra dano.
		target.HitVersion++;
		if (damage < incoming)
			target.AbsorbedVersion++;
		if (damage > 0)
			target.DamageVersion++;
		if (!target.IsAlive && target.Attack is not { SurvivesDeath: true })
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
