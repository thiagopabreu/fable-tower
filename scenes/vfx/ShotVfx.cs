using Godot;

/// <summary>Vista minima da simulacao que a apresentacao dos disparos le (uma corrida real ou um campo de teste).</summary>
internal readonly record struct ShotSim(IReadOnlyList<CreatureState> Army, IReadOnlyList<CreatureState> Foes,
	IReadOnlyList<PendingProjectile> Projectiles, IReadOnlyList<ProjectileEvent> Events, double SimTime, IReadOnlyList<AttackTrace> Traces = null)
{
	public static ShotSim Of(ExpeditionRun run) => new(run.Army, run.Foes, run.Projectiles, run.ProjectileEvents, run.CombatSimTime, run.Traces);
}

/// <summary>
/// Apresentacao cinematografica dos disparos fisicos. Le eventos e estado da simulacao e aciona os <see cref="ShotFx"/>; nunca
/// altera a simulacao. O disparo do Cacador e da HABILIDADE (origem HunterShot, sinergia), logo vale para qualquer criatura que
/// a receba. O Disparo Preciso e associado por dado (<c>shots.bindings.json</c>: nome da habilidade para perfil).
/// Limitacao do Preciso: nao ha evento de contato; o acerto e inferido na apresentacao (mudanca de
/// <c>target.DamageVersion</c> no quadro em que o ataque cruza o contato). Dano de outra fonte nesse quadro conta como acerto
/// (falso positivo residual); se o cast so e visto depois do contato o resultado e desconhecido e mostra so a cauda neutra.
/// Oportunidade (precisa de aprovacao do GD): a simulacao emitir um evento de contato.
/// </summary>
internal sealed class ShotVfx
{
	private const string BindingsPath = "res://art/vfx/shots.bindings.json";
	private const int PreciseIdBase = 1_000_000;

	private sealed class PreciseCast
	{
		public TimedAttack Attack;
		public CreatureState Caster;
		public FxLayerHost Host;
		public int LastVersion;
		public bool Contacted;
		/// <summary>Observado pela primeira vez depois do contato: o resultado e desconhecido, so a cauda neutra e curta.</summary>
		public bool Unknown;
	}

	private readonly ShotFx hunter;
	private readonly Dictionary<string, ShotFx> byAbility;
	private readonly ShotFx[] all;
	private readonly Dictionary<CreatureDefinition, ShotFx> boundByDefinition = [];
	private readonly Dictionary<CreatureState, PreciseCast> casts = [];
	private readonly HashSet<long> seen = [];
	private readonly List<CreatureState> finished = [];
	private readonly AttackTrace[] suppressed = new AttackTrace[8];
	private int suppressedNext;
	private IReadOnlyList<AttackTrace> liveTraces;
	private double lastSim;
	private int nextPreciseId = PreciseIdBase;

	private ShotVfx(ShotFx hunter, Dictionary<string, ShotFx> byAbility)
	{
		(this.hunter, this.byAbility) = (hunter, byAbility);
		all = [hunter, .. byAbility.Values];
	}

	public IReadOnlyList<ShotFx> Channels => all;
	public ShotFx Hunter => hunter;
	public ShotFx PreciseFor(string ability) => byAbility.GetValueOrDefault(ability);
	/// <summary>Maior tremor entre os canais (nunca soma). Zero em ReducedMotion.</summary>
	public Vector2 Shake { get; private set; }

	/// <summary>Le os perfis ligados em <c>shots.bindings.json</c> e cria os pools sob <paramref name="layer"/>.</summary>
	public static ShotVfx Load(Node2D layer, Func<CreatureState, Vector2> piecePosition, bool prewarm = false,
		IEnumerable<CreatureDefinition> species = null)
	{
		using var file = Godot.FileAccess.Open(BindingsPath, Godot.FileAccess.ModeFlags.Read) ??
			throw new InvalidOperationException($"Missing VFX bindings '{BindingsPath}'.");
		var reader = VfxReader.Root(file.GetAsText(), "shots.bindings.json");
		if (reader.Str("schema") != "fable-tower/shot-bindings@1")
			throw reader.Fail("schema must be 'fable-tower/shot-bindings@1'");
		var hunter = ShotFx.Load(reader.Str("hunter_shot"), layer, piecePosition, prewarm);
		var byAbility = new Dictionary<string, ShotFx>(StringComparer.Ordinal);
		foreach (var item in reader.List("abilities"))
			byAbility[item.Str("ability")] = ShotFx.Load(item.Str("profile"), layer, piecePosition, prewarm);
		var shots = new ShotVfx(hunter, byAbility);
		if (species != null)
			shots.Validate(species);
		return shots;
	}

	/// <summary>Uma ligacao por nome so vale para acerto direto: habilidade com projetil (<c>ProjectileFlight</c> &gt; 0) tem o proprio VFX e falha aqui.</summary>
	public void Validate(IEnumerable<CreatureDefinition> species)
	{
		foreach (var definition in species)
			if (definition.Ability is { ProjectileFlight: > 0 } ability && byAbility.ContainsKey(ability.Name))
				throw new InvalidOperationException($"Shot binding '{ability.Name}' needs a direct hit (ProjectileFlight 0) but has {ability.ProjectileFlight}.");
	}

	public void Reset()
	{
		foreach (var fx in all)
			fx.Reset();
		casts.Clear();
		seen.Clear();
		Array.Clear(suppressed);
		Shake = Vector2.Zero;
		lastSim = 0;
	}

	public double FlashHoldSeconds(CreatureState unit, double clock, bool reducedMotion)
	{
		double hold = 0;
		foreach (var fx in all)
			hold = Math.Max(hold, fx.FlashHoldSeconds(unit, clock, reducedMotion));
		return hold;
	}

	/// <summary>Verdadeiro se o disparo de Cacador tem a versao moderna ativa (senao a Arena desenha a flecha simples).</summary>
	public bool HasModernHunter(int projectileId) => hunter.ShotHost(projectileId) != null;

	/// <summary>Verdadeiro se o Disparo Preciso em curso do conjurador recebeu a versao moderna (mesmo depois de ela terminar).</summary>
	public bool HasModernPrecise(CreatureState unit) => casts.TryGetValue(unit, out var cast) && cast.Host != null;

	/// <summary>Consome os eventos novos e atualiza todos os disparos. Chamar uma vez por quadro, depois de <c>Observe</c> da Bola de Fogo.</summary>
	public void Observe(in ShotSim sim, double clock, bool inCombat, bool reducedMotion, bool distortionBlocked = false)
	{
		if (sim.SimTime < lastSim)
			seen.Clear();
		lastSim = sim.SimTime;
		liveTraces = sim.Traces;
		for (int i = 0; i < sim.Events.Count; i++)
		{
			var e = sim.Events[i];
			if (e.Origin == ProjectileOrigin.HunterShot && seen.Add((long)e.Id * 4 + (int)e.Kind))
				ApplyHunterEvent(e, clock - (sim.SimTime - e.SimTime), sim);
		}
		ObserveHunterReady(sim.Army, sim, clock, inCombat);
		ObserveHunterReady(sim.Foes, sim, clock, inCombat);
		foreach (var host in hunter.Hosts)
			if (host.InUse && host.Released && double.IsNaN(host.ImpactStartClock) && !host.Stopped)
				host.Progress = HunterProgress(host.ProjectileId, sim);
		ObservePrecise(sim.Army, sim, clock, inCombat);
		ObservePrecise(sim.Foes, sim, clock, inCombat);
		var shake = Vector2.Zero;
		bool blocked = distortionBlocked;
		foreach (var fx in all)
		{
			fx.Update(clock, reducedMotion, blocked);
			blocked |= fx.Distortion.Visible;
			if (fx.Shake.LengthSquared() > shake.LengthSquared())
				shake = fx.Shake;
		}
		Shake = shake;
	}

	private void ApplyHunterEvent(ProjectileEvent e, double start, in ShotSim sim)
	{
		switch (e.Kind)
		{
			case ProjectileEventKind.Released:
				var host = hunter.ReadyHost(e.Caster) ?? hunter.BeginAtRelease(e.Caster, start);
				if (host == null)
					return;
				host.SetRelease(e.Id, e.Target, start);
				hunter.Replan(host);
				host.FlightMs = FlightSeconds(e, sim) * 1000;
				host.Progress = 0;
				break;
			case ProjectileEventKind.Impacted:
				if (hunter.ShotHost(e.Id) is { } hit)
				{
					hit.Progress = 1;
					hit.SetImpact(start);
					SuppressTrace(e, sim);
				}
				break;
			case ProjectileEventKind.Dissipated:
				hunter.ShotHost(e.Id)?.Dissipate(start);
				break;
		}
	}

	/// <summary>Marca o rastro legado deste impacto (mesmas celulas do evento): com o VFX moderno ativo a Arena nao o desenha.</summary>
	private void SuppressTrace(in ProjectileEvent e, in ShotSim sim) => SuppressTrace(sim.Traces, e.From, e.To);

	private void SuppressTrace(IReadOnlyList<AttackTrace> traces, Vector2 from, Vector2 to)
	{
		if (traces == null)
			return;
		for (int i = 0; i < traces.Count; i++)
			if (traces[i].Origin == from && traces[i].Target == to)
				suppressed[suppressedNext++ % suppressed.Length] = traces[i];
	}

	/// <summary>Verdadeiro se o rastro legado e de um disparo de Cacador coberto pelo VFX moderno (senao permanece como fallback).</summary>
	public bool SuppressesTrace(AttackTrace trace)
	{
		for (int i = 0; i < suppressed.Length; i++)
			if (ReferenceEquals(suppressed[i], trace))
				return true;
		return false;
	}

	private double FlightSeconds(ProjectileEvent e, in ShotSim sim)
	{
		for (int i = 0; i < sim.Projectiles.Count; i++)
			if (sim.Projectiles[i].Id == e.Id)
				return sim.Projectiles[i].Flight;
		return e.Caster.Hunter?.Rule.AimTime ?? hunter.Profile.ImpactMs / 1000;
	}

	private static float HunterProgress(int id, in ShotSim sim)
	{
		for (int i = 0; i < sim.Projectiles.Count; i++)
		{
			var projectile = sim.Projectiles[i];
			if (projectile.Id == id)
				return projectile.Flight <= 0 ? 1 : Math.Clamp(1 - (float)(projectile.TimeLeft / projectile.Flight), 0f, 1f);
		}
		return 1;
	}

	private void ObserveHunterReady(IReadOnlyList<CreatureState> team, in ShotSim sim, double clock, bool inCombat)
	{
		for (int i = 0; i < team.Count; i++)
		{
			var unit = team[i];
			bool want = inCombat && unit.IsAlive && unit.Attack == null && unit.Hunter is { Pending: true };
			Windup(hunter, unit, want, clock, sim);
		}
	}

	/// <summary>Espera e carga de um disparo pronto: abre, atualiza o tempo ate o slot a cada quadro e cancela quando deixa de valer.</summary>
	private void Windup(ShotFx fx, CreatureState unit, bool want, double clock, in ShotSim sim)
	{
		var host = fx.ReadyHost(unit);
		if (!want)
		{
			host?.Cancel(clock);
			return;
		}
		host ??= fx.BeginReady(unit, clock);
		host?.SetWindup(clock, unit.IsMoving ? double.NaN : Math.Max(0, unit.Cooldown) * 1000, AimAt(unit, sim));
	}

	/// <summary>Direcao do conjurador para o oponente vivo mais proximo (so para orientar a espera, que ainda nao tem alvo).</summary>
	private Vector2 AimAt(CreatureState unit, in ShotSim sim)
	{
		var foes = unit.IsEnemy ? sim.Army : sim.Foes;
		var feet = unit.Position;
		float best = float.PositiveInfinity;
		var aim = Vector2.Zero;
		for (int i = 0; i < foes.Count; i++)
		{
			var foe = foes[i];
			float d = feet.DistanceSquaredTo(foe.Position);
			if (foe.IsAlive && d < best)
				(best, aim) = (d, foe.Position - feet);
		}
		// A direcao da grade (celulas) vira direcao de tela pela mesma projecao isometrica da Arena.
		return new Vector2((aim.X - aim.Y) * 72, (aim.X + aim.Y) * 34).Normalized();
	}

	private void ObservePrecise(IReadOnlyList<CreatureState> team, in ShotSim sim, double clock, bool inCombat)
	{
		for (int i = 0; i < team.Count; i++)
		{
			var unit = team[i];
			var fx = BoundFx(unit.Definition);
			if (fx == null)
				continue;
			var ability = unit.Definition.Ability;
			if (!inCombat)
			{
				// Fim do combate: o tiro ainda sem contato se dissipa onde a cabeca esta, sem forcar o impacto.
				if (casts.Remove(unit, out var ended) && !ended.Contacted)
					Abort(ended, clock);
				Windup(fx, unit, false, clock, sim);
				continue;
			}
			if (unit.Attack is { Kind: AttackKind.Ability } attack)
			{
				if (!casts.TryGetValue(unit, out var cast) || cast.Attack != attack)
					casts[unit] = cast = Release(fx, unit, attack, clock);
				Advance(cast, attack, clock);
				continue;
			}
			if (casts.TryGetValue(unit, out var done))
			{
				// Passou do contato sem a apresentacao o ver (quadro longo): resolve agora. Interrompido antes do contato:
				// dissipa na posicao atual, sem impacto, luz nem hitstop.
				if (!done.Contacted)
				{
					if (done.Attack.Elapsed + 1e-9 >= done.Attack.Contact)
						Contact(done, done.Attack, clock);
					else
						Abort(done, clock);
				}
				casts.Remove(unit);
			}
			bool want = inCombat && unit.IsAlive && unit.Attack == null && unit.IsSpecialReady(ability) && unit.Hunter is not { Pending: true };
			Windup(fx, unit, want, clock, sim);
		}
	}

	private PreciseCast Release(ShotFx fx, CreatureState unit, TimedAttack attack, double clock)
	{
		double start = clock - attack.Elapsed;
		var host = fx.ReadyHost(unit) ?? fx.BeginAtRelease(unit, start);
		if (host != null)
		{
			host.SetRelease(nextPreciseId++, attack.Target, start);
			fx.Replan(host);
			host.FlightMs = attack.Contact * 1000;
			host.Progress = 0;
		}
		return new PreciseCast { Caster = unit, Attack = attack, Host = host, LastVersion = attack.Target.DamageVersion, Unknown = attack.Elapsed + 1e-9 >= attack.Contact };
	}

	private void Advance(PreciseCast cast, TimedAttack attack, double clock)
	{
		if (cast.Host is { InUse: true } host && !cast.Contacted)
			host.Progress = (float)Math.Clamp(attack.Elapsed / Math.Max(attack.Contact, 1e-6), 0, 1);
		if (!cast.Contacted && attack.Elapsed + 1e-9 >= attack.Contact)
			Contact(cast, attack, clock - (attack.Elapsed - attack.Contact));
		cast.LastVersion = attack.Target.DamageVersion;
	}

	/// <summary>Contato: acerto se o alvo recebeu dano neste quadro; senao a versao dissipada (alvo morto, fora de alcance).</summary>
	private void Contact(PreciseCast cast, TimedAttack attack, double at)
	{
		cast.Contacted = true;
		if (cast.Host is not { InUse: true } host)
			return;
		host.Progress = 1;
		if (!cast.Unknown && attack.Target.DamageVersion != cast.LastVersion)
		{
			host.SetImpact(at);
			SuppressTrace(liveTraces, cast.Caster.Position, attack.Target.Position);
		}
		else
			host.Dissipate(at);
	}

	/// <summary>Sem contato (combate encerrado ou ataque interrompido): dissipa na posicao atual da cabeca, sem avancar o progresso.</summary>
	private static void Abort(PreciseCast cast, double clock)
	{
		cast.Contacted = true;
		if (cast.Host is { InUse: true } host)
			host.Dissipate(clock);
	}

	private ShotFx BoundFx(CreatureDefinition definition)
	{
		if (!boundByDefinition.TryGetValue(definition, out var fx))
		{
			var ability = definition.Ability;
			fx = ability is { ProjectileFlight: <= 0 } && byAbility.TryGetValue(ability.Name, out var bound) ? bound : null;
			boundByDefinition[definition] = fx;
		}
		return fx;
	}
}
