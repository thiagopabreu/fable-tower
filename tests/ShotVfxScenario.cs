using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;

/// <summary>
/// Valida o VFX cinematografico dos disparos fisicos (Cacador e Disparo Preciso): perfis, geometria, orcamento, ReducedMotion,
/// dissipacao e que a simulacao nao muda. Roda em headless com um campo de combate controlado (sem Arena nem renderizador).
/// </summary>
public partial class ShotVfxScenario : Node
{
	private const string HunterPath = "res://art/vfx/hunter-shot/hunter-shot.fx.json";
	private const string PrecisePath = "res://art/vfx/precise-shot/precise-shot.fx.json";
	private const double Step = 1.0 / 60;

	private SynergyDefinition hunterRule;
	private GameRules rules;
	private CreatureDefinition archer, foeDefinition, mage, ranged;

	public override void _Ready()
	{
		int exitCode = 0;
		try
		{
			rules = GD.Load<GameRules>("res://balance/GameRules.tres");
			var allies = GD.Load<CreatureRoster>("res://balance/AlliedCreatures.tres");
			var enemies = GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres");
			archer = allies.Species.Single(s => s.SpeciesId == "tower_archer");
			mage = allies.Species.Single(s => s.Ability is { ProjectileFlight: > 0 });
			foeDefinition = enemies.Species[0];
			hunterRule = rules.Synergies.Single(s => s.Id == "hunter");
			// Fixtures: nenhuma criatura nova entra no jogo. Um Cacador sem Visuals (atlas) e um Mago com Visuals e sinergia.
			ranged = (CreatureDefinition)foeDefinition.Duplicate();
			(ranged.ClassName, ranged.HunterShotDuration, ranged.AttackRange, ranged.Ability, ranged.Visuals) = ("Hunter", 0.56, 3, null, null);
			var fixtureMage = (CreatureDefinition)mage.Duplicate();
			(fixtureMage.ClassName, fixtureMage.HunterShotDuration) = ("Hunter", 0.56);
			mage = fixtureMage;
			CheckProfiles();
			CheckRejections();
			CheckGeometry();
			CheckPresentation();
			CheckHunter(archer, "archer", enemy: false, distance: 1);
			CheckHunter(archer, "archer", enemy: false, distance: 5);
			CheckHunter(ranged, "non-archer without Visuals", enemy: false, distance: 3);
			CheckHunter(mage, "non-archer with Visuals", enemy: false, distance: 5);
			CheckHunter(ranged, "enemy caster, opposite direction", enemy: true, distance: 4);
			CheckHunterReady();
			CheckSimultaneous();
			CheckReducedMotion();
			CheckDissipation();
			CheckPrecise(distance: 1, killTarget: false);
			CheckPrecise(distance: 3, killTarget: false);
			CheckPrecise(distance: 2, killTarget: false, absorb: true);
			CheckPrecise(distance: 2, killTarget: true);
			CheckPreciseDoesNotBindOthers();
			CheckPreciseEdges();
			CheckBindingValidation();
			CheckAim();
			CheckSimulationUntouched();
			GD.Print("PASS: shot VFX profiles, geometry, presentation limits, Hunter on archer and non-archer creatures, ranges, budget, reduced motion, dissipation, Precise hit and miss, simulation untouched.");
		}
		catch (Exception error)
		{
			exitCode = 1;
			GD.Print($"FAIL: {error.Message}");
			GD.PushError(error.ToString());
		}
		if (DisplayServer.GetName() == "headless")
			GetTree().Quit(exitCode);
	}

	private static string ReadText(string path)
	{
		using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
		return file.GetAsText();
	}

	// ---------------------------------------------------------------- profiles

	private static void CheckProfiles()
	{
		var hunter = FxProfile.Parse(ReadText(HunterPath), "hunter");
		var precise = FxProfile.Parse(ReadText(PrecisePath), "precise");
		foreach (var (profile, name) in new[] { (hunter, "hunter"), (precise, "precise") })
		{
			Require(profile.IsShot && profile.Limits.AdditiveCap <= FxProfile.HardAdditiveCap && profile.Limits.AdditiveCap <= 0.6f + 1e-6 &&
				profile.Limits.FlashCap <= 0.75f + 1e-6 && Near(profile.Limits.ReducedCap, 0.45), $"{name}: caps stay under the 0.60 ceiling (flash 0.75, reduced 0.45).");
			foreach (var phase in new[] { FxPhase.Ready, FxPhase.Charge, FxPhase.Release, FxPhase.Trajectory, FxPhase.Impact, FxPhase.Dissipation, FxPhase.Cancel, FxPhase.Dissipated })
				Require(profile.Layers.Any(l => l.Phase == phase) || (phase == FxPhase.Ready && false), $"{name}: the {phase} phase needs layers.");
			Require(profile.Layers.Count(l => l.Kind == FxKind.Bolt) >= 2 && profile.Layers.All(l => l.Kind != FxKind.Bolt || l.Reduced == FxReducedMode.Keep),
				$"{name}: the bolt must survive reduced motion.");
			Require(profile.PeakParticles() <= profile.Limits.MaxParticles, $"{name}: particle cap.");
			Require(profile.Layers.Where(l => l.Kind == FxKind.Flash).All(l => l.DurMs <= 50), $"{name}: flashes are short.");
			Require(profile.Layers.Where(l => l.Kind is FxKind.Burst or FxKind.Wisp or FxKind.Distortion).All(l => l.Reduced == FxReducedMode.Off),
				$"{name}: particles, wisps and distortion are off in reduced motion.");
			Require(profile.Limits.MaxInstances == 3, $"{name}: at most three modern instances.");
		}
		Require(Near(hunter.Limits.HoldMs, 33) && Near(hunter.Limits.HoldAtMs, 20) && Near(hunter.Limits.ShakePx, 2) && Near(hunter.Limits.ShakeMs, 60) &&
			hunter.Limits.ShakeSteps.SequenceEqual([2, 1, 0]), "Hunter: hitstop 33 ms at 20 ms, shake 2/1/0 in 60 ms.");
		Require(Near(precise.Limits.HoldMs, 17) && Near(precise.Limits.HoldAtMs, 10) && Near(precise.Limits.ShakePx, 0), "Precise: hitstop 17 ms, no shake.");
		Require(!hunter.Layers.Any(l => l.Kind == FxKind.Light) && precise.Layers.Count(l => l.Kind == FxKind.Light) == 1, "Hunter has no light; Precise has a single impact light.");
		Require(precise.Limits.MaxDistortions == 0 && !precise.Layers.Any(l => l.Kind == FxKind.Distortion) && hunter.Layers.Count(l => l.Kind == FxKind.Distortion) == 2,
			"Only the Hunter distorts.");
		Require(precise.Layers.Where(l => l.Kind == FxKind.Light).All(l => l.Phase == FxPhase.Impact && l.DurMs <= 70), "The Precise light lasts 70 ms at the impact only.");
		Require(precise.Layers.Single(l => l.Id == "rel-flash").Params.Col("color_core", Colors.Black) == Colors.White &&
			precise.Layers.Where(l => l.Id != "rel-flash" && l.Kind is FxKind.Glow or FxKind.Flash).All(l => l.Params.Col("color_core", Colors.White) != Colors.White),
			"Pure white only in the Precise release flash.");
		Require(hunter.ChargeMs == 220 && precise.ChargeMs == 400 && Near(hunter.ImpactMs, 300) && Near(precise.ImpactMs, 210), "Animator windows: charge 220/400 ms, flight 300/210 ms.");
		Require(Near(precise.Shot.SpacingA, 0.25) && Near(precise.Shot.AdjacentSpacingA, -0.4) && Near(hunter.Shot.SpacingA, 1.2), "Animator spacing.");
		var bindings = VfxReader.Root(ReadText("res://art/vfx/shots.bindings.json"), "bindings");
		Require(bindings.Str("hunter_shot") == HunterPath && bindings.List("abilities").Single().Str("ability") == "Disparo Preciso" &&
			bindings.List("abilities").Single().Str("profile") == PrecisePath, "The bindings tie the profiles to abilities, never to species.");
		// O schema da Bola de Fogo segue valido e nao aceita tipos exclusivos dos disparos.
		var fire = FxProfile.Parse(ReadText("res://art/vfx/fireball/fireball.fx.json"), "fire");
		Require(!fire.IsShot && fire.TailAfterImpactMs == 0 && fire.StopFadeMs == 60, "The fireball profile keeps its schema and fade.");
	}

	private static void CheckRejections()
	{
		FxProfile.Parse(ReadText(PrecisePath), "baseline");
		Reject("bolt that hides in reduced motion", Edit(n => Layer(n, "fly-bolt")["reduced_motion"] = "off"));
		Reject("additive cap above the 0.60 ceiling", Edit(n => n["limits"]["additive_cap"] = 0.7));
		Reject("too many particles", Edit(n => n["limits"]["max_particles"] = 8));
		Reject("charge layer past the release", Edit(n => Layer(n, "chg-spike")["dur_ms"] = 60));
		Reject("impact layer anchored on the release", Edit(n => Layer(n, "imp-flash")["anchor"] = "release"));
		Reject("wisp kept in reduced motion", Edit(n => n["layers"].AsArray().Add(JsonNode.Parse("{\"id\":\"w\",\"phase\":\"trajectory\",\"kind\":\"wisp\",\"anchor\":\"release\",\"at\":\"head\",\"start_ms\":0,\"dur_ms\":100,\"curve\":\"linear\",\"reduced_motion\":\"keep\",\"role\":\"invalid wisp layer\",\"params\":{}}"))));
		Reject("no trajectory bolt", Edit(n => n["layers"].AsArray().Remove(Layer(n, "fly-bolt"))));
		Reject("fireball schema with a bolt", ReadText("res://art/vfx/fireball/fireball.fx.json").Replace("\"kind\": \"vortex\"", "\"kind\": \"bolt\""));
		Reject("shake step above the ceiling", Edit(n => n["limits"]["shake_steps"] = new JsonArray(9)));
	}

	private static JsonNode Layer(JsonNode root, string id) => root["layers"].AsArray().First(l => (string)l["id"] == id);

	private static string Edit(Action<JsonNode> change)
	{
		var node = JsonNode.Parse(ReadText(PrecisePath));
		change(node);
		return node.ToJsonString();
	}

	private static void Reject(string what, string json)
	{
		try
		{
			FxProfile.Parse(json, "case");
		}
		catch (InvalidOperationException)
		{
			return;
		}
		throw new InvalidOperationException($"Invalid shot profile was accepted: {what}.");
	}

	// ---------------------------------------------------------------- geometry and presentation rules

	private static void CheckGeometry()
	{
		foreach (float a in new[] { -0.4f, 0f, 0.25f, 1.2f })
		{
			Require(Near(ShotGeometry.Spacing(0, a), 0) && Near(ShotGeometry.Spacing(1, a), 1), "p(0) = 0 and p(1) = 1.");
			Require(Near(ShotGeometry.Speed(0, a), 1 + a) && Near(ShotGeometry.Speed(1, a), 1), "Initial speed 1 + a, final speed 1.");
			float previous = -1;
			for (int i = 0; i <= 1000; i++)
			{
				float p = ShotGeometry.Spacing(i / 1000f, a);
				Require(p >= previous, $"The spacing must be monotonic for a = {a}.");
				previous = p;
			}
		}
		Require(ShotGeometry.Spacing(0.1f, 1.2f) > 0.19f, "The Hunter shot starts violently (about 20% of the distance early).");
		var precise = FxProfile.Parse(ReadText(PrecisePath), "p").Shot;
		var hunter = FxProfile.Parse(ReadText(HunterPath), "h").Shot;
		Require(ShotGeometry.Build(Vector2.Zero, new Vector2(60, 0), 0.5f, precise, 210).Arc == 0, "The Precise shot flies straight.");
		float arc = ShotGeometry.Build(Vector2.Zero, new Vector2(400, 0), 0.5f, hunter, 300).Arc;
		Require(Near(arc, 24) && Near(ShotGeometry.Build(Vector2.Zero, new Vector2(20, 0), 0.5f, hunter, 300).Arc, 4), "Arc height is clamp(0.12·d, 4, 24).");
		foreach (var path in new[] { ShotGeometry.Build(new Vector2(3, 9), new Vector2(200, -40), 1, hunter, 300), ShotGeometry.Build(new Vector2(3, 9), new Vector2(200, -40), 1, precise, 210) })
			Require(path.At(path.Q).DistanceTo(path.Target) < 1e-3f, "The head must be exactly on the target at u = 1.");
	}

	private static void CheckPresentation()
	{
		var limits = FxProfile.Parse(ReadText(HunterPath), "h").Limits;
		double hold = limits.HoldAtMs + limits.HoldMs;
		for (int seed = 1; seed <= 20; seed++)
		{
			var axis = new Vector2(1, 0.1f);
			Require(FxPresentation.Shake(hold - 1, seed, limits, false, axis) == Vector2.Zero, "Freeze first, then shake.");
			var steps = new[] { 0.5, 1.5, 2.5 }.Select(q => FxPresentation.Shake(hold + q * 20, seed, limits, false, axis)).ToArray();
			Require(Near(Math.Abs(steps[0].X) / limits.ShakeGridPx, 2) && Math.Max(Math.Abs(steps[1].X), Math.Abs(steps[1].Y)) / limits.ShakeGridPx > 0.99 && steps[2] == Vector2.Zero,
				"The shake is 2, 1, 0 native pixels.");
			Require(steps[0].X > 0 && Math.Abs(steps[0].Y) < 1e-4 && steps[1].X < 0, "The shake pushes along the shot axis and recoils back.");
			Require(FxPresentation.Shake(hold + 20, seed, limits, true, axis) == Vector2.Zero && FxPresentation.Shake(hold + 61, seed, limits, false, axis) == Vector2.Zero, "Reduced motion and the end of the window have no shake.");
		}
		var precise = FxProfile.Parse(ReadText(PrecisePath), "p").Limits;
		Require(FxPresentation.Shake(40, 3, precise, false, Vector2.Right) == Vector2.Zero, "The Precise shot never shakes.");
		Require(Near(FxPresentation.LayerMs(FxKind.Bolt, FxAnchor.Impact, 50, limits, false), 50) && Near(FxPresentation.LayerMs(FxKind.Glow, FxAnchor.Impact, 50, limits, false), limits.HoldAtMs),
			"The hitstop never freezes the bolt or the flash.");
		var plan0 = FxBudget.ShotPlan(0, limits);
		var plan2 = FxBudget.ShotPlan(2, limits);
		Require(plan0.Enabled && plan0.Distortion && Near(plan0.ParticleScale, 1) && plan2.Enabled && Near(plan2.ParticleScale, 0.5f) && !FxBudget.ShotPlan(3, limits).Enabled,
			"Budget: three modern instances, particles halve on the third, the rest keeps the simple arrow.");
	}

	// ---------------------------------------------------------------- combat field

	private sealed class Field
	{
		public readonly List<CreatureState> Army = [], Foes = [];
		private readonly List<AttackTrace> traces = [];
		public IReadOnlyList<AttackTrace> Traces => traces;
		public readonly CombatSimulation Combat;

		public Field(GameRules rules) => Combat = new CombatSimulation(rules, new BoardLayout(rules), rules.MovementSpeed);

		public CreatureState Add(CreatureDefinition definition, Vector2 cell, bool enemy, int health = 5000)
		{
			var unit = new CreatureState
			{
				Definition = definition, IsEnemy = enemy, Home = cell, Position = cell, StepOrigin = cell, MaxHealth = health, Health = health,
				Damage = definition.BaseDamage, AttackInterval = definition.AttackInterval, Cooldown = 1000
			};
			(enemy ? Foes : Army).Add(unit);
			return unit;
		}

		/// <summary>Alvo parado: alcance enorme (nao anda) e nunca ataca.</summary>
		public CreatureState Dummy(Vector2 cell, bool enemy = true)
		{
			var stationary = (CreatureDefinition)Template().Duplicate();
			(stationary.AttackRange, stationary.Ability) = (20, null);
			return Add(stationary, cell, enemy);
		}

		public static CreatureDefinition Template() => (CreatureDefinition)GD.Load<EnemyRoster>("res://balance/EnemyCreatures.tres").Species[0];

		public void Tick()
		{
			Combat.ClearProjectileEvents();
			Combat.Tick(Step, Army, Foes, traces);
		}

		public ShotSim Sim => new(Army, Foes, Combat.Projectiles, Combat.ProjectileEvents, Combat.SimTime, traces, Combat.HunterAims);
	}

	private static Vector2 Iso(CreatureState unit) => new((unit.Position.X - unit.Position.Y) * 72, (unit.Position.X + unit.Position.Y) * 34);

	private (ShotVfx Vfx, Node2D Layer) NewVfx()
	{
		var layer = new Node2D();
		AddChild(layer);
		return (ShotVfx.Load(layer, Iso), layer);
	}

	private CreatureState Shooter(Field field, CreatureDefinition definition, Vector2 cell, bool enemy, bool pending = true)
	{
		var unit = field.Add(definition, cell, enemy);
		unit.Hunter = new HunterShotState(hunterRule);
		if (pending)
			unit.Hunter.Advance(hunterRule.Interval);
		unit.Cooldown = 0;
		return unit;
	}

	private sealed record HunterRun(double ReleaseClock, double ImpactClock, bool HeadOnTarget, bool SawBolt, bool SawImpact, bool SawShake,
		bool SawDistortion, int MaxHosts, double FlashHold, int MaxParticles);

	/// <summary>Um disparo do Cacador do inicio ao fim, com o alvo a <paramref name="distance"/> celulas na direcao oposta ao exercito.</summary>
	private void CheckHunter(CreatureDefinition definition, string label, bool enemy, int distance)
	{
		var run = RunHunter(definition, enemy, distance, reduced: false, withVfx: true);
		Require(run.ReleaseClock >= 0 && Near(run.ImpactClock, run.ReleaseClock), $"{label} d={distance}: the shot must release and impact.");
		Require(run.HeadOnTarget, $"{label} d={distance}: the head must reach the target exactly at the impact.");
		Require(run.SawBolt && run.SawImpact && run.MaxHosts == 1, $"{label} d={distance}: bolt, impact layers and a single host.");
		Require(run.SawShake && Near(run.FlashHold, 0.033), $"{label} d={distance}: shake on the axis and a 33 ms hitstop tint.");
		Require(run.MaxParticles <= 24, $"{label} d={distance}: particle cap.");
	}

	private HunterRun RunHunter(CreatureDefinition definition, bool enemy, int distance, bool reduced, bool withVfx)
	{
		var field = new Field(rules);
		var (vfx, layer) = NewVfx();
		var cell = new Vector2(3, 3);
		var direction = enemy ? Vector2.Right : Vector2.Left;
		var shooter = Shooter(field, definition, cell, enemy);
		var target = field.Dummy(cell + direction * distance, !enemy);
		(shooter.AttackInterval, shooter.Hunter) = (1000, shooter.Hunter);
		double clock = 0, releaseClock = -1, impactClock = -1, flashHold = 0;
		bool onTarget = false, bolt = false, impact = false, shake = false, distortion = false;
		int maxHosts = 0, maxParticles = 0;
		for (int i = 0; i < 90; i++)
		{
			field.Tick();
			clock += Step;
			foreach (var e in field.Combat.ProjectileEvents)
			{
				if (e.Kind == ProjectileEventKind.Released && releaseClock < 0)
					releaseClock = clock;
				if (e.Kind == ProjectileEventKind.Impacted && impactClock < 0)
					impactClock = clock;
			}
			if (!withVfx)
				continue;
			vfx.Observe(field.Sim, clock, inCombat: true, reduced);
			var fx = vfx.Hunter;
			maxHosts = Math.Max(maxHosts, fx.ActiveHosts);
			bolt |= fx.Hosts.Any(h => h.Nodes.Any(n => n.Shown && n.Spec.Kind == FxKind.Bolt && n.Spec.Phase == FxPhase.Trajectory));
			Require(!bolt || releaseClock >= 0, "The Hunter bolt must appear only after the aim.");
			impact |= fx.VisibleLayers(FxPhase.Impact) > 0;
			shake |= vfx.Shake != Vector2.Zero;
			distortion |= fx.Distortion.Visible;
			flashHold = Math.Max(flashHold, vfx.FlashHoldSeconds(target, clock, reduced));
			maxParticles = Math.Max(maxParticles, fx.Hosts.Sum(h => h.Nodes.Where(n => n.Shown && n.Spec.Kind == FxKind.Burst).Sum(n => n.Spec.Params.Int("count"))));
			if (impactClock >= 0 && Near(clock, impactClock) && fx.Hosts.FirstOrDefault(h => h.InUse && !double.IsNaN(h.ImpactStartClock)) is { } host)
			{
				var contact = ShotGeometry.BodyPoint(Iso(target), target.Definition, 0.3f);
				onTarget = host.Path.Valid && Near(host.Path.Q, 1) && host.Head.DistanceTo(contact) < 1e-3f;
			}
			if (impactClock >= 0 && clock - impactClock > 0.8)
				break;
		}
		if (withVfx)
		{
			for (int i = 0; i < 90; i++)
				vfx.Observe(field.Sim, clock += Step, true, reduced);
			Require(vfx.Hunter.ActiveHosts == 0 && vfx.Shake == Vector2.Zero && !vfx.Hunter.Distortion.Visible && vfx.Hunter.VisibleLayers(FxPhase.Impact) == 0,
				"Every layer of the shot must expire.");
		}
		layer.QueueFree();
		return new HunterRun(releaseClock, impactClock, onTarget, bolt, impact, shake, distortion, maxHosts, flashHold, maxParticles);
	}

	/// <summary>Pendente: a espera abre, a carga entra nos ultimos 220 ms antes do slot e se cancela sem tremor se o disparo deixar de valer.</summary>
	private void CheckHunterReady()
	{
		var field = new Field(rules);
		var (vfx, layer) = NewVfx();
		var shooter = Shooter(field, archer, new Vector2(3, 3), false);
		var target = field.Dummy(new Vector2(1, 3));
		shooter.Cooldown = 0.5;
		double clock = 0;
		bool ready = false, charge = false, early = false;
		for (int i = 0; i < 24; i++)
		{
			field.Tick();
			clock += Step;
			vfx.Observe(field.Sim, clock, true, false);
			ready |= vfx.Hunter.VisibleLayers(FxPhase.Ready) > 0;
			bool charging = vfx.Hunter.VisibleLayers(FxPhase.Charge) > 0;
			charge |= charging;
			early |= charging && shooter.Cooldown * 1000 > 221;
			if (shooter.Attack != null)
				break;
		}
		Require(ready && charge && !early, "Ready opens at once and the charge only inside the 220 ms before the slot.");
		// Cancelamento: o conjurador morre antes do slot.
		var other = new Field(rules);
		var (vfx2, layer2) = NewVfx();
		var unit = Shooter(other, archer, new Vector2(3, 3), false);
		other.Dummy(new Vector2(1, 3));
		unit.Cooldown = 2;
		clock = 0;
		for (int i = 0; i < 10; i++)
		{
			other.Tick();
			vfx2.Observe(other.Sim, clock += Step, true, false);
		}
		Require(vfx2.Hunter.ActiveHosts == 1 && vfx2.Hunter.VisibleLayers(FxPhase.Ready) > 0 && vfx2.Hunter.VisibleLayers(FxPhase.Charge) == 0, "A far slot shows only the ready layers.");
		unit.Health = 0;
		bool cancel = false;
		for (int i = 0; i < 12; i++)
		{
			other.Tick();
			vfx2.Observe(other.Sim, clock += Step, true, false);
			cancel |= vfx2.Hunter.VisibleLayers(FxPhase.Cancel) > 0;
			Require(vfx2.Shake == Vector2.Zero && vfx2.Hunter.VisibleLayers(FxPhase.Impact) == 0, "A cancelled shot never shakes or impacts.");
		}
		for (int i = 0; i < 12; i++)
			vfx2.Observe(other.Sim, clock += Step, true, false);
		Require(cancel && vfx2.Hunter.ActiveHosts == 0 && vfx2.Hunter.VisibleLayers(FxPhase.Ready) == 0, "The cancel fades the ready layers and frees the host.");
		layer.QueueFree();
		layer2.QueueFree();
	}

	/// <summary>Quatro Cacadores soltam no mesmo quadro: tres modernos (o resto so a flecha simples), uma distorcao e um tremor.</summary>
	private void CheckSimultaneous()
	{
		var field = new Field(rules);
		var (vfx, layer) = NewVfx();
		var shooters = Enumerable.Range(0, 4).Select(i => Shooter(field, archer, new Vector2(4, i), false)).ToArray();
		foreach (var shooter in shooters)
			field.Dummy(new Vector2(1, shooter.Position.Y));
		double clock = 0;
		int maxHosts = 0, maxDistortions = 0, simpleOnly = 0, released = 0;
		bool shakeSeen = false;
		var traceSeen = new HashSet<AttackTrace>();
		var traceHidden = new HashSet<AttackTrace>();
		for (int i = 0; i < 80; i++)
		{
			field.Tick();
			clock += Step;
			vfx.Observe(field.Sim, clock, true, false);
			foreach (var trace in field.Traces)
			{
				// So os rastros dos impactos do Cacador (os ataques basicos mantem o seu).
				if (!field.Combat.ProjectileEvents.Any(e => e.Kind == ProjectileEventKind.Impacted && e.From == trace.Origin && e.To == trace.Target) && !traceSeen.Contains(trace))
					continue;
				traceSeen.Add(trace);
				if (vfx.SuppressesTrace(trace))
					traceHidden.Add(trace);
			}
			maxHosts = Math.Max(maxHosts, vfx.Hunter.ActiveHosts);
			maxDistortions = Math.Max(maxDistortions, vfx.Hunter.Distortion.Visible ? 1 : 0);
			shakeSeen |= vfx.Shake != Vector2.Zero;
			if (released == 0 && field.Combat.HunterAims.Count == 4)
			{
				released = 4;
				simpleOnly = field.Combat.HunterAims.Count(p => !vfx.HasModernHunter(p.Id));
			}
			Require(vfx.Hunter.Hosts.Length == 3, "The pool is pre-created with three hosts.");
		}
		Require(released == 4 && maxHosts == 3 && simpleOnly == 1, "Four simultaneous shots: three modern, the excess keeps the simple arrow.");
		Require(maxDistortions <= 1 && shakeSeen, "A single global distortion and one shake.");
		Require(traceSeen.Count == 4 && traceHidden.Count == 3, $"The legacy trace is suppressed under the modern VFX (3 of 4) and kept as the fallback for the simple shot (saw {traceSeen.Count}, hidden {traceHidden.Count}).");
		Require(vfx.Hunter.Hosts.All(h => !h.InUse), "The pool is free after the shots.");
		layer.QueueFree();
	}

	private void CheckReducedMotion()
	{
		var field = new Field(rules);
		var (vfx, layer) = NewVfx();
		var shooter = Shooter(field, archer, new Vector2(4, 3), false);
		var target = field.Dummy(new Vector2(1, 3));
		shooter.Cooldown = 0.3;
		double clock = 0;
		bool bolt = false, marker = false, ready = false;
		for (int i = 0; i < 80; i++)
		{
			field.Tick();
			vfx.Observe(field.Sim, clock += Step, true, reducedMotion: true);
			ready |= vfx.Hunter.VisibleLayers(FxPhase.Ready) > 0;
			bolt |= vfx.Hunter.Hosts.Any(h => h.Nodes.Any(n => n.Shown && n.Spec.Kind == FxKind.Bolt));
			marker |= vfx.Hunter.Hosts.Any(h => h.Nodes.Any(n => n.Shown && n.Spec.Id == "imp-arc"));
			Require(vfx.Shake == Vector2.Zero && !vfx.Hunter.Distortion.Visible && vfx.FlashHoldSeconds(target, clock, true) == 0, "Reduced motion: no shake, hitstop or distortion.");
			Require(vfx.Hunter.Hosts.All(h => h.Nodes.All(n => !n.Shown || n.Spec.Kind is not (FxKind.Burst or FxKind.Wisp or FxKind.Distortion))), "Reduced motion: no particles, wisps or distortion.");
		}
		Require(bolt && marker, "Reduced motion keeps the bolt and the static impact marker.");
		layer.QueueFree();
	}

	private void CheckDissipation()
	{
		var field = new Field(rules);
		var (vfx, layer) = NewVfx();
		var shooter = Shooter(field, archer, new Vector2(4, 3), false);
		var target = field.Dummy(new Vector2(1, 3));
		double clock = 0;
		bool moved = false, puff = false;
		for (int i = 0; i < 80; i++)
		{
			field.Tick();
			vfx.Observe(field.Sim, clock += Step, true, false);
			if (!moved && field.Combat.HunterAims.Count > 0)
			{
				target.Position = new Vector2(-9, 3);
				moved = true;
			}
			puff |= vfx.Hunter.VisibleLayers(FxPhase.Dissipated) > 0;
			Require(vfx.Hunter.VisibleLayers(FxPhase.Impact) == 0 && vfx.Shake == Vector2.Zero, "A voided shot has no impact, shake or hitstop.");
		}
		Require(moved && puff && vfx.Hunter.ActiveHosts == 0, "A voided shot dissipates briefly and frees the host.");
		layer.QueueFree();
	}

	// ---------------------------------------------------------------- Precise shot

	private void CheckPrecise(int distance, bool killTarget, bool absorb = false)
	{
		var field = new Field(rules);
		var (vfx, layer) = NewVfx();
		var unit = field.Add(archer, new Vector2(4, 3), false);
		var target = field.Dummy(new Vector2(4 - distance, 3));
		if (absorb)
			Require(field.Combat.AddShield(target, 30, 10), "The shield must be active before the Precise Shot.");
		unit.BasicHitsSinceSpecial = 2;
		unit.Cooldown = 0.45;
		double clock = 0;
		bool ready = false, charge = false, bolt = false, impact = false, dissipated = false, shake = false, light = false, headOnTarget = false;
		double hold = 0;
		bool traceHidden = false;
		for (int i = 0; i < 80; i++)
		{
			field.Tick();
			vfx.Observe(field.Sim, clock += Step, true, false);
			foreach (var trace in field.Traces)
				traceHidden |= vfx.SuppressesTrace(trace);
			var fx = vfx.PreciseFor("Disparo Preciso");
			ready |= fx.VisibleLayers(FxPhase.Ready) > 0;
			charge |= fx.VisibleLayers(FxPhase.Charge) > 0;
			bolt |= fx.Hosts.Any(h => h.Nodes.Any(n => n.Shown && n.Spec.Kind == FxKind.Bolt && n.Spec.Phase == FxPhase.Trajectory));
			impact |= fx.VisibleLayers(FxPhase.Impact) > 0;
			dissipated |= fx.VisibleLayers(FxPhase.Dissipated) > 0;
			shake |= vfx.Shake != Vector2.Zero;
			light |= fx.Hosts.Any(h => h.HasLight && h.Light.Visible);
			hold = Math.Max(hold, vfx.FlashHoldSeconds(target, clock, false));
			if (unit.Attack is { Kind: AttackKind.Ability } attack)
			{
				Require(vfx.HasModernPrecise(unit) || attack.Elapsed == 0, "The modern Precise shot replaces the primitive arrow.");
				if (killTarget && attack.Elapsed > 0.05 && target.IsAlive)
					target.Health = 0;
				var host = fx.Hosts.FirstOrDefault(h => h.InUse && h.Released);
				if (host != null && !double.IsNaN(host.ImpactStartClock) && Near(host.Path.Q, 1))
					headOnTarget = host.Head.DistanceTo(ShotGeometry.BodyPoint(Iso(target), target.Definition, 0.3f)) < 1e-3f;
			}
		}
		Require(ready && charge && bolt, $"Precise d={distance}: ready, charge and flight must show.");
		Require(!shake && vfx.Shake == Vector2.Zero, $"Precise d={distance}: never shakes.");
		if (killTarget)
			Require(dissipated && !impact && !light && hold == 0, "A dead target: dissipated version, without impact, light or hitstop.");
		else
			Require(impact && !dissipated && light && Near(hold, 0.017) && headOnTarget, $"Precise d={distance}: a hit shows the impact, the 70 ms light, a 17 ms tint hold and the head on the target.");
		Require(target.IsAlive == !killTarget, "Sanity: the target state matches the scenario.");
		if (absorb)
			Require(target.HitVersion == 1 && target.AbsorbedVersion == 1 && target.DamageVersion == 0,
				"The shield must fully absorb the displayed hit.");
		Require(traceHidden == !killTarget, $"Precise d={distance}: the legacy trace is hidden under a modern hit and kept otherwise.");
		layer.QueueFree();
	}

	/// <summary>Leva um Preciso ate o meio do voo (cabeca solta, sem contato) e devolve o estado para os casos de borda.</summary>
	private (Field Field, ShotVfx Vfx, Node2D Layer, CreatureState Unit, CreatureState Target, double Clock) MidFlight()
	{
		var field = new Field(rules);
		var (vfx, layer) = NewVfx();
		var unit = field.Add(archer, new Vector2(4, 3), false);
		var target = field.Dummy(new Vector2(2, 3));
		unit.BasicHitsSinceSpecial = 2;
		unit.Cooldown = 0.45;
		double clock = 0;
		for (int i = 0; i < 120 && !(unit.Attack is { Kind: AttackKind.Ability } a && a.Elapsed >= a.Contact * 0.5); i++)
		{
			field.Tick();
			vfx.Observe(field.Sim, clock += Step, true, false);
		}
		Require(unit.Attack is { Kind: AttackKind.Ability } mid && mid.Elapsed < mid.Contact, "Sanity: the Precise reached mid-flight.");
		return (field, vfx, layer, unit, target, clock);
	}

	private FxLayerHost PreciseHost(ShotVfx vfx) => vfx.PreciseFor("Disparo Preciso").Hosts.First(h => h.InUse && h.Released);

	/// <summary>Fim do combate, ataque interrompido e cast visto so depois do contato: nunca forcam impacto, luz ou hitstop.</summary>
	private void CheckPreciseEdges()
	{
		// Fim do combate antes do contato: dissipa onde a cabeca esta.
		var (field, vfx, layer, unit, target, clock) = MidFlight();
		var host = PreciseHost(vfx);
		float progress = host.Progress;
		vfx.Observe(field.Sim, clock += Step, false, false);
		Require(host.Stopped && double.IsNaN(host.ImpactStartClock) && host.Progress == progress && progress < 1,
			"Combat end before contact dissipates at the current head position, without forcing the impact.");
		Require(vfx.FlashHoldSeconds(target, clock, false) == 0, "No hitstop after a combat-end dissipation.");
		layer.QueueFree();

		// Ataque interrompido antes do contato: sem impacto, luz nem hitstop.
		(field, vfx, layer, unit, target, clock) = MidFlight();
		host = PreciseHost(vfx);
		progress = host.Progress;
		unit.Attack = null;
		vfx.Observe(field.Sim, clock += Step, true, false);
		Require(host.Stopped && double.IsNaN(host.ImpactStartClock) && host.Progress == progress,
			"An interrupted attack dissipates in place, with no impact.");
		var fx = vfx.PreciseFor("Disparo Preciso");
		Require(!fx.Hosts.Any(h => h.HasLight && h.Light.Visible) && vfx.FlashHoldSeconds(target, clock, false) == 0, "No light or hitstop after an interruption.");
		layer.QueueFree();

		// Cast observado pela primeira vez depois do contato: resultado desconhecido, so a cauda neutra.
		field = new Field(rules);
		(vfx, layer) = NewVfx();
		unit = field.Add(archer, new Vector2(4, 3), false);
		target = field.Dummy(new Vector2(2, 3));
		unit.BasicHitsSinceSpecial = 2;
		unit.Cooldown = 0.45;
		clock = 0;
		for (int i = 0; i < 120 && !(unit.Attack is { Kind: AttackKind.Ability } a && a.Elapsed > a.Contact + 0.02); i++)
		{
			field.Tick();
			clock += Step;
		}
		Require(unit.Attack is { Kind: AttackKind.Ability } late && late.Elapsed > late.Contact && target.DamageVersion > 0, "Sanity: the hit landed before the first observation.");
		vfx.Observe(field.Sim, clock, true, false);
		fx = vfx.PreciseFor("Disparo Preciso");
		Require(!fx.Hosts.Any(h => h.InUse && !double.IsNaN(h.ImpactStartClock)) && vfx.FlashHoldSeconds(target, clock, false) == 0,
			"A cast first seen after the contact has an unknown result: neutral tail, no impact or hitstop.");
		layer.QueueFree();
	}

	/// <summary>Uma ligacao por nome para uma habilidade com projetil (ProjectileFlight &gt; 0) falha na validacao.</summary>
	private void CheckBindingValidation()
	{
		var (vfx, layer) = NewVfx();
		vfx.Validate([archer, mage]);
		var bad = (CreatureDefinition)mage.Duplicate();
		bad.Ability = (AbilityDefinition)mage.Ability.Duplicate();
		bad.Ability.Name = "Disparo Preciso";
		bool failed = false;
		try
		{
			vfx.Validate([bad]);
		}
		catch (InvalidOperationException)
		{
			failed = true;
		}
		Require(failed, "A binding to an ability with ProjectileFlight > 0 must fail.");
		layer.QueueFree();
	}

	private static readonly Vector2 NoShift = Vector2.Zero;

	private static Vector2 Snap(Vector2 p) => new Vector2(MathF.Round(p.X / HunterAim.Local), MathF.Round(p.Y / HunterAim.Local)) * HunterAim.Local;

	private CreatureDefinition WithSprite(float size)
	{
		var copy = (CreatureDefinition)ranged.Duplicate();
		copy.SpriteSize = size;
		return copy;
	}

	/// <summary>Marca de garra do Cacador: classe, posicao sob o alvo, um marca por alvo, estatica alem de tres, ReducedMotion, presa perdida e dissipacao.</summary>
	private void CheckAim()
	{
		Require(HunterAim.ClassForWidth(27) == 0 && HunterAim.ClassForWidth(28) == 1 && HunterAim.ClassForWidth(44) == 1 && HunterAim.ClassForWidth(45) == 2,
			"Size classes: below 28 S, 28 to 44 M, above 44 L.");
		var hunterLimits = FxProfile.Parse(ReadText(HunterPath), "h").Limits;
		var holdAim = HunterAim.Load(Iso);
		Require(Near(holdAim.HoldAtMs, hunterLimits.HoldAtMs) && Near(holdAim.HoldMs, hunterLimits.HoldMs) && Near(holdAim.HoldMs, 33), "The mark freezes on the hitstop read from the Hunter profile.");
		// Tabela de deslocamentos do manifesto (clamp s <= 1): a formula reproduz todas as entradas.
		using (var doc = System.Text.Json.JsonDocument.Parse(ReadText("res://art/vfx/hunter-shot/hunter-aim-mark.json")))
			for (int c = 0; c < 3; c++)
				foreach (var entry in doc.RootElement.GetProperty("classes").GetProperty(new[] { "S", "M", "L" }[c]).GetProperty("outer_offset_table").EnumerateObject())
				{
					var (dx, dy) = holdAim.OuterOffset(c, float.Parse(entry.Name, System.Globalization.CultureInfo.InvariantCulture));
					Require(dx == entry.Value[0].GetInt32() && dy == entry.Value[1].GetInt32(), $"Offset table class {c} s={entry.Name}: ({dx},{dy}) vs manifest.");
				}
		// Posicao e classe, aliado e inimigo, S/M/L (alvos sem arte: a largura vem do tamanho do sprite).
		foreach (bool enemyShooter in new[] { false, true })
			for (int k = 0; k < 3; k++)
			{
				var targetDef = WithSprite(new[] { 50f, 80f, 120f }[k]);
				var field = new Field(rules);
				var aim = HunterAim.Load(Iso);
				var shooter = Shooter(field, archer, new Vector2(4, 3), enemyShooter);
				var target = field.Add(targetDef, new Vector2(2, 3), !enemyShooter);
				target.Definition = targetDef;
				(target.AttackInterval, target.Cooldown) = (1000, 1000);
				double clock = 0;
				HunterAim.Mark mark = null;
				for (int i = 0; i < 30 && mark == null; i++)
				{
					field.Tick();
					aim.Update(field.Sim, clock += Step, false);
					mark = aim.MarkOf(target);
				}
				Require(mark != null && mark.Class == k && aim.ClassFor(targetDef) == k, $"Class {k} for a target of sprite {targetDef.SpriteSize}.");
				field.Tick();
				aim.Update(field.Sim, clock += Step, false);
				var dir = Iso(shooter) - Iso(target);
				float side = dir.X > 0 ? 1 : -1;
				Require(mark.Center == Snap(Iso(target) + new Vector2(side * 2 * HunterAim.Local, 0)),
					$"The mark sits on the target's ground point, 2 px toward the shooter (shooter enemy: {enemyShooter}).");
				Require(mark.AxisB == (Math.Abs(dir.Normalized().Dot(new Vector2(2, 1).Normalized())) < Math.Abs(dir.Normalized().Dot(new Vector2(2, -1).Normalized()))),
					"The axis is the one most perpendicular to the shot.");
			}
		// Dois atiradores no mesmo alvo: uma marca, duas referencias, X sobre o central.
		{
			var field = new Field(rules);
			var aim = HunterAim.Load(Iso);
			Shooter(field, archer, new Vector2(4, 3), false);
			Shooter(field, archer, new Vector2(4, 4), false);
			var target = field.Dummy(new Vector2(2, 3));
			double clock = 0;
			bool crossed = false;
			for (int i = 0; i < 60; i++)
			{
				field.Tick();
				aim.Update(field.Sim, clock += Step, false);
				crossed |= aim.MarkOf(target) is { Refs: 2, XPart: 5 };
			}
			Require(crossed && aim.Marks.Count(m => m.Target == target && m.Stage != 0) <= 1, "One mark per target, with a reference count and the X for the second shot.");
		}
		// Muitos alvos: ate 3 animadas, as demais estaticas, todas visiveis (a marca nunca some por orcamento).
		{
			var field = new Field(rules);
			var aim = HunterAim.Load(Iso);
			var targets = new List<CreatureState>();
			for (int i = 0; i < 5; i++)
			{
				Shooter(field, archer, new Vector2(4, i), false);
				targets.Add(field.Dummy(new Vector2(2, i)));
			}
			double clock = 0;
			int animated = 0, visible = 0;
			for (int i = 0; i < 60; i++)
			{
				field.Tick();
				aim.Update(field.Sim, clock += Step, false);
				if (aim.Marks.Count(m => m.Stage != 0) == 5)
				{
					animated = Math.Max(animated, aim.Marks.Count(m => m.Stage != 0 && m.IsAnimated));
					visible = Math.Max(visible, aim.Marks.Count(m => m.Stage != 0 && m.Visible));
				}
			}
			Require(animated == HunterAim.MaxAnimated && visible == 5, $"At most three animated marks, the rest static but visible (animated {animated}, visible {visible}).");
		}
		// ReducedMotion, fluxo completo e dissipacao.
		foreach (bool reduced in new[] { false, true })
		{
			var field = new Field(rules);
			var aim = HunterAim.Load(Iso);
			Shooter(field, archer, new Vector2(4, 3), false);
			var target = field.Dummy(new Vector2(2, 3));
			double clock = 0, firstAlpha = -1, maxAlpha = 0;
			bool rip = false, hot = false, lock0 = false, ended = false, seen = false;
			float minS = 9, maxS = 0;
			for (int i = 0; i < 90; i++)
			{
				field.Tick();
				aim.Update(field.Sim, clock += Step, reduced);
				var m = aim.MarkOf(target);
				if (m == null)
				{
					ended |= seen;
					continue;
				}
				seen = true;
				rip |= m.CentralPart == 4;
				hot |= m.CentralPart == 3;
				lock0 |= m.CentralPart == 2;
				maxAlpha = Math.Max(maxAlpha, m.Alpha);
				if (m.Stage == HunterAim.Stage.Flight)
				{
					firstAlpha = firstAlpha < 0 ? m.Alpha : firstAlpha;
					minS = Math.Min(minS, m.S);
					maxS = Math.Max(maxS, m.S);
				}
			}
			if (reduced)
				Require(Near(minS, 0.75) && Near(maxS, 0.75) && Near(firstAlpha, 0.7) && !rip && !lock0 && hot && maxAlpha <= 0.9f + 1e-6 && ended,
					"ReducedMotion: s fixed 0.75, alpha 0.7, hot step 0.9, no rip or overshoot, alpha <= 0.9, ends.");
			else
				Require(lock0 && hot && rip && ended && maxS >= 1 && minS <= 0.65f, "Full motion: overshoot, latch heat, rip at the impact and a dissipation that ends.");
		}
		// Presa perdida: o alvo morre em voo; dessaturada, sem rasgo, e termina em 117 ms.
		{
			var field = new Field(rules);
			var aim = HunterAim.Load(Iso);
			Shooter(field, archer, new Vector2(4, 3), false);
			var target = field.Dummy(new Vector2(2, 3));
			double clock = 0, lostAt = -1, goneAt = -1;
			bool rip = false;
			for (int i = 0; i < 90; i++)
			{
				field.Tick();
				aim.Update(field.Sim, clock += Step, false);
				if (field.Combat.HunterAims.Count > 0 && target.IsAlive && field.Combat.HunterAims[0].TimeLeft < 0.2)
				{
					target.Health = 0;
					lostAt = clock;
				}
				var m = aim.MarkOf(target);
				rip |= m?.CentralPart == 4;
				if (lostAt > 0 && m == null && goneAt < 0)
					goneAt = clock;
			}
			Require(lostAt > 0 && !rip && goneAt > 0 && goneAt - lostAt <= 0.2, "A lost prey opens and dissolves without ripping.");
		}
		// Fallback: sem o VFX moderno a marca continua (HunterAim nao depende de ShotVfx).
		{
			var field = new Field(rules);
			var aim = HunterAim.Load(Iso);
			Shooter(field, archer, new Vector2(4, 3), false);
			var target = field.Dummy(new Vector2(2, 3));
			double clock = 0;
			bool shown = false;
			for (int i = 0; i < 40; i++)
			{
				field.Tick();
				aim.Update(field.Sim, clock += Step, false);
				shown |= aim.MarkOf(target) is { Visible: true };
			}
			Require(shown, "The mark does not depend on the modern VFX or its budget.");
		}
	}

	/// <summary>Uma habilidade sem perfil ligado (ex.: Bola de Fogo, ou o basico) nunca ganha o Disparo Preciso.</summary>
	private void CheckPreciseDoesNotBindOthers()
	{
		var field = new Field(rules);
		var (vfx, layer) = NewVfx();
		var caster = field.Add(mage, new Vector2(4, 3), false);
		field.Dummy(new Vector2(2, 3));
		caster.Mana = mage.Ability.MaxMana;
		caster.Cooldown = 0;
		double clock = 0;
		for (int i = 0; i < 40; i++)
		{
			field.Tick();
			vfx.Observe(field.Sim, clock += Step, true, false);
		}
		Require(vfx.PreciseFor("Bola de Fogo") == null && vfx.Channels.All(c => c.ActiveHosts == 0 || c == vfx.Hunter) && !vfx.HasModernPrecise(caster),
			"Only bound abilities receive a shot profile.");
		layer.QueueFree();
	}

	/// <summary>A mesma luta com e sem a apresentacao tem o mesmo estado da simulacao a cada passo.</summary>
	private void CheckSimulationUntouched()
	{
		string Trace(bool withVfx)
		{
			var field = new Field(rules);
			var (vfx, layer) = NewVfx();
			var shooter = Shooter(field, archer, new Vector2(4, 3), false);
			shooter.BasicHitsSinceSpecial = 2;
			var target = field.Dummy(new Vector2(1, 3));
			double clock = 0;
			var log = new List<string>();
			for (int i = 0; i < 240; i++)
			{
				field.Tick();
				if (withVfx)
					vfx.Observe(field.Sim, clock += Step, true, i > 120);
				log.Add($"{target.Health:F4}|{target.DamageVersion}|{shooter.Cooldown:F5}|{shooter.Attack?.Elapsed:F5}|{shooter.Hunter?.Elapsed:F5}|{field.Combat.HunterAims.Count}|{field.Combat.ProjectileEvents.Count}|{shooter.Hits}|{shooter.BasicHitsSinceSpecial}");
			}
			layer.QueueFree();
			return string.Join('\n', log);
		}
		string plain = Trace(false), shown = Trace(true);
		Require(plain == shown, "The VFX must not change the simulation state.");
		Require(plain.Split('\n').Select(l => l.Split('|')[1]).Distinct().Count() > 2, "Sanity: the fight actually dealt damage.");
	}

	private static bool Near(double a, double b, double tolerance = 1e-5) => Math.Abs(a - b) <= tolerance;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
