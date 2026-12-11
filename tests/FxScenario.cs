using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;

/// <summary>
/// Valida a camada cinematografica do fireball: easing, janelas de fase, portao do ReducedMotion, orcamento, rejeicao de JSON
/// invalido, ordem das camadas da Arena e o comportamento ao vivo (eventos reais da simulacao). Roda em headless.
/// </summary>
public partial class FxScenario : Node
{
	private const string ProfilePath = "res://art/vfx/fireball/fireball.fx.json";
	private const string ParamsPath = "res://art/vfx/fireball/fireball.vfx.json";
	private const double Step = 1.0 / 60;

	public override void _Ready()
	{
		int exitCode = 0;
		try
		{
			CheckTimeline();
			var profile = CheckProfile();
			CheckPresentation(profile.Limits);
			CheckBudget(profile.Limits);
			CheckRejections();
			CheckArenaLayers();
			CheckLiveCasts();
			CheckBudgetPool();
			CheckPrewarm();
			GD.Print("PASS: cinematic FX timeline, phases, reduced-motion gate, budget, parsing, layer order and live casts.");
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

	private static void CheckTimeline()
	{
		foreach (FxCurve curve in Enum.GetValues<FxCurve>())
		{
			Require(Near(FxTimeline.Ease(curve, 0), 0) && Near(FxTimeline.Ease(curve, 1), 1), $"{curve} must map 0 to 0 and 1 to 1.");
			float previous = 0;
			for (int i = 1; i <= 1000; i++)
			{
				float value = FxTimeline.Ease(curve, i / 1000f);
				Require(value >= previous - 1e-6f && value <= 1 + 1e-6f, $"{curve} must be monotonic within [0, 1].");
				previous = value;
			}
		}
		Require(FxTimeline.Ease(FxCurve.EaseInExpo, 0.5f) < 0.05f && FxTimeline.Ease(FxCurve.EaseOutExpo, 0.5f) > 0.9f, "Expo curves must be sharp.");
		Require(!FxTimeline.Evaluate(79.9, 80, 250, FxCurve.Linear).Active && FxTimeline.Evaluate(80, 80, 250, FxCurve.Linear).Active &&
			FxTimeline.Evaluate(329.9, 80, 250, FxCurve.Linear).Active && !FxTimeline.Evaluate(330, 80, 250, FxCurve.Linear).Active,
			"A layer must be active only within [start, start + dur).");
		Require(Near(FxTimeline.Evaluate(205, 80, 250, FxCurve.Linear).Raw, 0.5f), "Raw progress must be linear in time.");
		Require(!FxTimeline.Evaluate(double.NaN, 0, 100, FxCurve.Linear).Active, "An anchor that has not happened must never activate a layer.");
	}

	private static FxProfile CheckProfile()
	{
		var profile = FxProfile.Parse(ReadText(ProfilePath), "fx");
		var vfx = FireballParams.Parse(ReadText(ParamsPath), "params");
		Require(Near(profile.ReleaseMs, vfx.ReleaseMs) && Near(profile.ImpactMs, vfx.ReleaseMs + vfx.FlightMs),
			"The FX anchors must match the release and impact of fireball.vfx.json.");
		Require(profile.Element == "fire" && profile.Layers.Length >= 20, "The fire profile must declare its layers.");
		foreach (var layer in profile.Layers)
		{
			Require(layer.Role.Length >= 8, $"Layer {layer.Id} needs a declared role.");
			Require(layer.StartMs >= 0, $"Layer {layer.Id} must not start before its anchor.");
			double abs = profile.AnchorMs(layer.Anchor) + layer.StartMs, end = profile.AnchorMs(layer.Anchor) + layer.EndMs;
			switch (layer.Phase)
			{
				case FxPhase.Convergence:
				case FxPhase.Compression:
					Require(layer.Anchor == FxAnchor.CasterClipStart && abs >= 80 && end <= 480,
						$"{layer.Id}: convergence/compression must fit inside [80, 480] ms of the windup.");
					break;
				case FxPhase.Trajectory:
					Require(abs >= 480 && end <= 780, $"{layer.Id}: trajectory must stay between release and impact.");
					break;
				case FxPhase.Impact:
				case FxPhase.Dissipation:
					Require(layer.Anchor == FxAnchor.Impact && abs >= profile.ImpactMs, $"{layer.Id}: nothing of the impact may precede the impact anchor.");
					Require(layer.Phase != FxPhase.Dissipation || (abs >= 900 && end <= 1200), $"{layer.Id}: dissipation must stay within [900, 1200] ms.");
					break;
				case FxPhase.Cancel:
				case FxPhase.Dissipated:
					Require(layer.DurMs <= 80 && layer.Anchor is FxAnchor.Cancel or FxAnchor.Dissipate, $"{layer.Id}: short versions must last at most 80 ms.");
					break;
			}
		}
		foreach (var phase in new[] { FxPhase.Convergence, FxPhase.Compression, FxPhase.Release, FxPhase.Trajectory, FxPhase.Impact, FxPhase.Dissipation })
			Require(profile.Layers.Any(l => l.Phase == phase), $"The {phase} phase must have layers.");
		Require(profile.PeakParticles() <= profile.Limits.MaxParticles && profile.PeakParticles() > 0, "Simultaneous particles must respect the cap.");
		Require(profile.PeakConcurrent(FxKind.Distortion) <= profile.Limits.MaxDistortions, "At most one distortion at a time.");
		Require(profile.Layers.Where(l => l.Kind == FxKind.Distortion).All(l => l.Params.Num("size") <= profile.Limits.MaxDistortionPx),
			"The distortion rect must stay within the limit.");
		var limits = profile.Limits;
		Require(limits.AdditiveCap <= FxProfile.HardAdditiveCap && limits.MaxFireballs <= 3, "Limits must stay within the hard ceilings.");
		Require(Near(limits.AdditiveCap, 0.60) && Near(limits.FlashCap, 0.75) && Near(limits.ReducedCap, 0.45) && Near(limits.CreatureLightShare, 0.5),
			"The approved caps are 0.60 (flash 0.75 for one frame, reduced 0.45) and creature light <= 50%.");
		Require(Near(limits.HoldMs, 33) && Near(limits.HoldAtMs, 30) && Near(limits.ShakePx, 2), "Hold is 33 ms at 30 ms; shake is 2 native px.");
		Require(profile.Layers.Where(l => l.Kind == FxKind.Flash).All(l => l.DurMs <= 50), "Flashes are short.");
		var impFlash = profile.Layers.Single(l => l.Id == "imp-flash");
		Require(impFlash.Params.Num("size_from") <= 36 && impFlash.Params.Num("offset_caster") >= 10 && impFlash.Params.Col("color_core", Colors.White) != Colors.White,
			"The impact flash is small, off the target face and not pure white.");
		var impLight = profile.Layers.Single(l => l.Id == "imp-light");
		var disLight = profile.Layers.Single(l => l.Id == "dis-light");
		Require(Near(disLight.Params.Num("energy_from"), impLight.Params.Num("energy_to")), "The dissipation light must continue from the impact light (no re-spike).");
		Require(impLight.Params.Num("energy_from") <= 0.8f && profile.Layers.Where(l => l.Kind == FxKind.Light).All(l => l.Params.Num("energy_from") <= 1.0f),
			"Light energies stay within the approved range.");
		foreach (string id in new[] { "dis-smoke", "dis-light" })
			Require(profile.AnchorMs(FxAnchor.Impact) + profile.Layers.Single(l => l.Id == id).EndMs <= 1140 + 1e-6, $"{id} must end by ~1140 ms.");
		Require(profile.Layers.Single(l => l.Id == "dis-embers").Params.Int("count") == 5, "Five dissipation embers.");
		Require(profile.Layers.Where(l => l.Kind == FxKind.Light).All(l => l.Params.Col("color", Colors.White) == profile.Palette["amber"]), "Lights use the desaturated amber.");
		Require(profile.Layers.Single(l => l.Id == "imp-shock").Reduced == FxReducedMode.Reduced && profile.Layers.Single(l => l.Id == "rel-light").Reduced == FxReducedMode.Reduced,
			"The impact ring and the release light stay in reduced motion (static / halved).");
		Require(profile.Layers.Single(l => l.Id == "imp-core").Params.Has("flash_scaled"), "The impact core follows the reduced flash scale.");
		Require(profile.Layers.Where(l => l.Kind is FxKind.Burst or FxKind.Distortion).All(l => l.Reduced == FxReducedMode.Off),
			"Particles and distortion must be off in reduced motion.");
		return profile;
	}

	private static void CheckPresentation(FxLimits limits)
	{
		foreach (FxKind kind in Enum.GetValues<FxKind>())
			foreach (FxReducedMode declared in Enum.GetValues<FxReducedMode>())
			{
				Require(FxPresentation.Resolve(kind, declared, false) == FxMode.Full, "Without reduced motion every layer is full.");
				var mode = FxPresentation.Resolve(kind, declared, true);
				if (kind is FxKind.Distortion or FxKind.Burst)
					Require(mode == FxMode.Hidden, $"{kind} must be hidden in reduced motion.");
				if (kind is FxKind.Light or FxKind.Vortex or FxKind.Trail)
					Require(mode != FxMode.Full, $"{kind} must never be animated in reduced motion.");
				if (declared == FxReducedMode.Off)
					Require(mode == FxMode.Hidden, "A layer declared off must be hidden in reduced motion.");
			}
		Require(Near(FxPresentation.FlashScale(limits, false), 1) && Near(FxPresentation.FlashScale(limits, true), 0.5f), "Reduced flash must be 0.5x.");
		Require(Near(FxPresentation.HoldMs(limits, true), 0) && FxPresentation.HoldMs(limits, false) > 0, "Hold must be zero in reduced motion.");
		double previous = -1;
		for (int ms = 0; ms <= 400; ms += 5)
		{
			double held = FxPresentation.ApplyHold(ms, limits, false);
			Require(held >= previous && Near(FxPresentation.ApplyHold(ms, limits, true), ms), "Hold must be monotonic and absent in reduced motion.");
			previous = held;
		}
		Require(Near(FxPresentation.ApplyHold(limits.HoldAtMs + limits.HoldMs / 2, limits, false), limits.HoldAtMs) &&
			Near(FxPresentation.ApplyHold(200, limits, false), 200 - limits.HoldMs), "The impact time must hold at the peak, then resume.");
		// Tetos: AdditiveCap, flash no 1o quadro, ReducedCap global.
		Require(Near(FxPresentation.Cap(limits, FxKind.Glow, 0, false), 0.60) && Near(FxPresentation.Cap(limits, FxKind.Flash, 0, false), 0.75) &&
			Near(FxPresentation.Cap(limits, FxKind.Flash, 10, false), 0.75) && Near(FxPresentation.Cap(limits, FxKind.Flash, 20, false), 0.60),
			"The flash may exceed the cap only for one frame.");
		foreach (FxKind kind in Enum.GetValues<FxKind>())
			Require(Near(FxPresentation.Cap(limits, kind, 0, true), 0.45), "Reduced motion caps everything at 0.45.");
		// O hitstop segura as camadas de impacto, nunca o flash branco.
		Require(Near(FxPresentation.LayerMs(FxKind.Flash, FxAnchor.Impact, 50, limits, false), 50) &&
			Near(FxPresentation.LayerMs(FxKind.Glow, FxAnchor.Impact, 50, limits, false), limits.HoldAtMs) &&
			Near(FxPresentation.LayerMs(FxKind.Glow, FxAnchor.Release, 50, limits, false), 50), "The hold must not freeze the flash or other anchors.");
		// Tremor: comeca no fim do hitstop, passos 2-1-1-0 em pixels nativos inteiros.
		double hold = limits.HoldAtMs + limits.HoldMs, quarter = limits.ShakeMs / 4;
		for (int seed = 1; seed <= 30; seed++)
		{
			Require(FxPresentation.Shake(hold - 1, seed, limits, false) == Vector2.Zero, "Freeze first: no shake during the hold.");
			var steps = new[] { 0.5, 1.5, 2.5, 3.5 }.Select(q => FxPresentation.Shake(hold + q * quarter, seed, limits, false)).ToArray();
			int[] expected = [2, 1, 1, 0];
			for (int i = 0; i < 4; i++)
			{
				float units = Math.Max(Math.Abs(steps[i].X), Math.Abs(steps[i].Y)) / limits.ShakeGridPx;
				Require(Near(units, expected[i]) || (expected[i] == 1 && Near(units, 1)), $"Shake step {i} must be {expected[i]} native px, got {units}.");
			}
			for (double ms = -10; ms <= 260; ms += 3)
			{
				var shake = FxPresentation.Shake(ms, seed, limits, false);
				Require(shake == FxPresentation.Shake(ms, seed, limits, false), "The shake must be deterministic per seed.");
				Require(FxPresentation.Shake(ms, seed, limits, true) == Vector2.Zero, "The shake must be zero in reduced motion.");
				Require(Math.Abs(shake.X) <= limits.ShakePx * limits.ShakeGridPx && Math.Abs(shake.Y) <= limits.ShakePx * limits.ShakeGridPx, "The shake must stay within the amplitude.");
				Require(ms < hold + limits.ShakeMs || shake == Vector2.Zero, "The shake must end.");
				Require(shake / limits.ShakeGridPx == (shake / limits.ShakeGridPx).Round(), "The shake must be whole native pixels.");
			}
		}
	}

	private static void CheckBudget(FxLimits limits)
	{
		var first = FxBudget.Plan(0, limits);
		var second = FxBudget.Plan(1, limits);
		var third = FxBudget.Plan(2, limits);
		Require(first.Enabled && first.Distortion && Near(first.ParticleScale, 1), "The first fireball gets everything.");
		Require(second.Enabled && !second.Distortion && Near(second.ParticleScale, 1), "Degradation starts with the distortion.");
		Require(third.Enabled && !third.Distortion && Near(third.ParticleScale, 0.5f), "Then the particles shrink.");
		Require(!FxBudget.Plan(limits.MaxFireballs, limits).Enabled, "Beyond the cap the fireball keeps only the pixel layers.");
		Require(FxBudget.ScaledCount(1, 0.5f) == 1 && FxBudget.ScaledCount(16, 0.5f) == 8, "Scaled particle counts must stay valid.");
	}

	private static void CheckRejections()
	{
		var good = ReadText(ProfilePath);
		FxProfile.Parse(good, "baseline");
		Reject("invalid JSON", "{ not json");
		Reject("wrong schema", Edit(n => n["schema"] = "other@1"));
		Reject("anchors out of order", Edit(n => n["anchors_ms"]["release"] = 50));
		Reject("additive cap above the ceiling", Edit(n => n["limits"]["additive_cap"] = 0.99));
		Reject("too many particles", Edit(n => n["limits"]["max_particles"] = 25));
		Reject("too many fireballs", Edit(n => n["limits"]["max_fireballs"] = 4));
		Reject("distortion rect too large", Edit(n => n["limits"]["max_distortion_px"] = 200));
		Reject("distortion layer above the rect", Edit(n => Layer(n, "imp-distort")["params"]["size"] = 170));
		Reject("additive cap above 0.60", Edit(n => n["limits"]["additive_cap"] = 0.7));
		Reject("flash cap above 0.75", Edit(n => n["limits"]["flash_cap"] = 0.8));
		Reject("flash cap below the additive cap", Edit(n => n["limits"]["flash_cap"] = 0.5));
		Reject("reduced cap above 0.45", Edit(n => n["limits"]["reduced_cap"] = 0.5));
		Reject("creature light above 50%", Edit(n => n["limits"]["creature_light_share"] = 0.6));
		Reject("missing flash cap", Edit(n => n["limits"].AsObject().Remove("flash_cap")));
		Reject("hold too long", Edit(n => n["limits"]["hold_ms"] = 80));
		Reject("shake too strong", Edit(n => n["limits"]["shake_px"] = 10));
		Reject("reduced flash scale above 0.5", Edit(n => n["limits"]["flash_reduced_scale"] = 1));
		Reject("negative start", Edit(n => Layer(n, "conv-vortex")["start_ms"] = -5));
		Reject("zero duration", Edit(n => Layer(n, "conv-vortex")["dur_ms"] = 0));
		Reject("unknown curve", Edit(n => Layer(n, "conv-vortex")["curve"] = "bounce"));
		Reject("unknown kind", Edit(n => Layer(n, "conv-vortex")["kind"] = "laser"));
		Reject("missing role", Edit(n => Layer(n, "conv-vortex").AsObject().Remove("role")));
		Reject("empty role", Edit(n => Layer(n, "conv-vortex")["role"] = "x"));
		Reject("convergence before 80 ms", Edit(n => Layer(n, "conv-vortex")["start_ms"] = 20));
		Reject("compression past the release", Edit(n => Layer(n, "comp-core")["dur_ms"] = 400));
		Reject("impact layer anchored on the release", Edit(n => Layer(n, "imp-flash")["anchor"] = "release"));
		Reject("dissipation before 900 ms", Edit(n => Layer(n, "dis-smoke")["start_ms"] = 50));
		Reject("particles kept in reduced motion", Edit(n => Layer(n, "imp-sparks")["reduced_motion"] = "keep"));
		Reject("distortion kept in reduced motion", Edit(n => Layer(n, "fly-distort")["reduced_motion"] = "reduced"));
		Reject("too many simultaneous particles", Edit(n => Layer(n, "imp-sparks")["params"]["count"] = 30));
		Reject("particle lifetime beyond the layer", Edit(n => Layer(n, "imp-sparks")["params"]["life_max"] = 2.0));
		Reject("missing kind param", Edit(n => Layer(n, "conv-vortex")["params"].AsObject().Remove("size_from")));
		Reject("unknown palette color", Edit(n => Layer(n, "conv-vortex")["params"]["color_core"] = "nope"));
		Reject("duplicate layer id", Edit(n => Layer(n, "conv-light")["id"] = "conv-vortex"));
		Reject("two simultaneous distortions", Edit(n => Layer(n, "imp-distort")["anchor"] = "release"));
	}

	private static JsonNode Layer(JsonNode root, string id) => root["layers"].AsArray().First(l => (string)l["id"] == id);

	private static string Edit(Action<JsonNode> change)
	{
		var node = JsonNode.Parse(ReadText(ProfilePath));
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
		throw new InvalidOperationException($"Invalid FX profile was accepted: {what}.");
	}

	private void CheckArenaLayers()
	{
		var game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
		try
		{
			AddChild(game);
			var arena = game.Board;
			int last = arena.GetChildCount() - 1;
			Require(arena.GetChild(last).Name == "BarsLayer", "The bars layer must be the last child of the Arena (above everything, unlit).");
			Require(arena.GetChild(last - 1).Name == "FxLayer" && arena.GetChild(last - 2).Name == "AdditiveLayer",
				"The order must be ... additive, fx, bars.");
			var fxLayer = (Node2D)arena.GetChild(last - 1);
			var lights = Descendants(fxLayer).OfType<PointLight2D>().ToList();
			Require(lights.Count == 6, "Two PointLight2D (floor and creatures) per allowed fireball.");
			Require(fxLayer.GetChildren().OfType<Sprite2D>().Count(n => n.Name == "FxDistortion") == 1, "A single shared distortion sprite.");
			Require(arena.LightMask == FxLightPulse.CreatureMask && arena.Ground.LightMask == FxLightPulse.FloorMask,
				"The Arena (creatures) and the floor must receive the fireball light on separate masks.");
			Require(lights.Count(l => l.RangeItemCullMask == FxLightPulse.FloorMask) == 3 && lights.Count(l => l.RangeItemCullMask == FxLightPulse.CreatureMask) == 3,
				"Each fireball has one floor light and one creature light.");
			foreach (var light in lights)
			{
				Require(light.RangeItemCullMask is FxLightPulse.FloorMask or FxLightPulse.CreatureMask, "The light must reach only the floor or the Arena mask, never HUD, bars, additive or FX layers.");
				Require(light.BlendMode == Light2D.BlendModeEnum.Add && !light.ShadowEnabled && !light.Visible, "Lights start off, additive, shadowless.");
			}
			foreach (string name in new[] { "AdditiveLayer", "FxLayer", "BarsLayer" })
				Require((((CanvasItem)arena.GetNode(name)).LightMask & (FxLightPulse.FloorMask | FxLightPulse.CreatureMask)) == 0, $"{name} must stay unlit.");
			// Tremor: o mundo desloca e a camada de barras compensa exatamente (sem jitter de 1 px).
			var bars = (Node2D)arena.GetNode("BarsLayer");
			var barsBefore = bars.GlobalPosition;
			var basePosition = arena.Position;
			foreach (var shake in new[] { new Vector2(2.5f, -1.25f), new Vector2(-1.25f, 1.25f), new Vector2(1.25f, 0), Vector2.Zero })
			{
				arena.ApplyShake(shake);
				Require(bars.GlobalPosition == barsBefore, "The bars layer must not move while the world shakes.");
				Require(arena.Position == basePosition + shake, "The world must move by exactly the shake.");
			}
			Require(arena.Position == basePosition && bars.Position == Vector2.Zero,
				"The shake must restore the exact base positions.");
			Require(arena.GetChildren().OfType<CanvasModulate>().Count() == 0, "No CanvasModulate darkening the scene.");
		}
		finally
		{
			RemoveChild(game);
			game.Free();
		}
	}

	private static IEnumerable<Node> Descendants(Node node)
	{
		foreach (var child in node.GetChildren())
		{
			yield return child;
			foreach (var inner in Descendants(child))
				yield return inner;
		}
	}

	private sealed record CastResult(double ReleaseAt, double ImpactAt, int MaxCasts, bool SawShake, bool SawDistortion, bool SawConvergence,
		bool SawCompression, bool SawRing, bool SawImpact, bool SawLight, bool SawDissipated, int MaxParticles, int MaxLights);

	private void CheckLiveCasts()
	{
		var game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
		try
		{
			var plain = RunCast(game, withFx: false, reduced: false, voidTarget: false);
			var full = RunCast(game, withFx: true, reduced: false, voidTarget: false);
			Require(Near(plain.ReleaseAt, full.ReleaseAt) && Near(plain.ImpactAt, full.ImpactAt),
				"The FX must not change the simulation: release and impact times must be identical.");
			Require(full.MaxCasts == 1 && full.SawConvergence && full.SawCompression && full.SawImpact && full.SawLight, "A full cast must show every phase.");
			Require(full.SawShake && full.SawDistortion, "The normal presentation must shake and distort.");
			Require(full.MaxParticles <= 24 && full.MaxLights <= 1, "A fireball must respect the particle and light caps.");
			var reduced = RunCast(game, withFx: true, reduced: true, voidTarget: false);
			Require(Near(reduced.ImpactAt, full.ImpactAt), "Reduced motion must not change the timing.");
			Require(!reduced.SawShake && !reduced.SawDistortion && reduced.MaxParticles == 0, "Reduced motion: no shake, distortion or particles.");
			Require(reduced.SawLight && reduced.SawImpact && reduced.SawRing && full.SawRing, "Reduced motion keeps the simplified light, impact and a static ring.");
			var voided = RunCast(game, withFx: true, reduced: false, voidTarget: true);
			Require(!voided.SawShake && !voided.SawImpact && voided.SawDissipated, "A voided hit dissipates briefly, without impact or shake.");
			CheckCancel(game);
		}
		finally
		{
			game.Free();
		}
	}

	private CastResult RunCast(ExpeditionController game, bool withFx, bool reduced, bool voidTarget)
	{
		var layer = new Node2D();
		AddChild(layer);
		var vfx = FireballVfx.Load(unit => unit.Position * 10);
		FireballFx fx = null;
		if (withFx)
		{
			fx = FireballFx.Load(layer);
			vfx.AttachFx(fx);
		}
		vfx.ReducedMotion = reduced;
		var run = new ExpeditionRun(CombatManaScenario.ReferenceRules(game.Rules), game.Allies, game.Enemies, 1711);
		var mage = run.Army.Single(unit => FireballVfx.Casts(unit.Definition));
		mage.Mana = mage.Definition.Ability.MaxMana;
		run.BeginCombat();
		double clock = 0, releaseAt = -1, impactAt = -1, impactClock = -1, elapsedMs = 0;
		int maxCasts = 0, maxParticles = 0, maxLights = 0;
		bool ring = false, shake = false, distortion = false, convergence = false, compression = false, impact = false, light = false, dissipated = false, voided = false;
		for (int i = 0; i < 400; i++)
		{
			if (run.AdvanceCombat(Step))
				break;
			clock += Step;
			if (voidTarget && !voided && run.Projectiles.Count > 0)
			{
				run.Projectiles[0].Target.Position = mage.Position + new Vector2(5, 0);
				voided = true;
			}
			elapsedMs = mage.Attack is { IsSpecial: true } attack ? attack.Elapsed * 1000 : elapsedMs + Step * 1000;
			foreach (var e in run.ProjectileEvents)
			{
				if (e.Kind == ProjectileEventKind.Released)
					releaseAt = e.SimTime;
				else if (e.Kind == ProjectileEventKind.Impacted && impactAt < 0)
					(impactAt, impactClock) = (e.SimTime, clock);
			}
			vfx.Observe(run, clock);
			if (fx == null)
			{
				if (impactClock >= 0 && clock - impactClock > 0.6)
					break;
				continue;
			}
			double sinceStart = elapsedMs;
			maxCasts = Math.Max(maxCasts, fx.ActiveCasts);
			shake |= fx.Shake != Vector2.Zero;
			distortion |= fx.Distortion.Visible;
			int conv = fx.VisibleLayers(FxPhase.Convergence), comp = fx.VisibleLayers(FxPhase.Compression);
			convergence |= conv > 0;
			compression |= comp > 0;
			if (conv > 0)
				Require(sinceStart >= 80 - 17 && sinceStart <= 330 + 17, $"Convergence is visible outside its window ({sinceStart:F0} ms).");
			if (comp > 0)
				Require(sinceStart >= 330 - 17 && sinceStart <= 480 + 34, $"Compression is visible outside its window ({sinceStart:F0} ms).");
			int hits = fx.VisibleLayers(FxPhase.Impact) + fx.VisibleLayers(FxPhase.Dissipation);
			Require(impactAt >= 0 || hits == 0, "No impact layer may show before the impact event.");
			impact |= hits > 0;
			dissipated |= fx.VisibleLayers(FxPhase.Dissipated) > 0;
			maxParticles = Math.Max(maxParticles, fx.Hosts.Sum(h => h.Nodes.Where(n => n.Shown && n.Spec.Kind == FxKind.Burst).Sum(n => n.Spec.Params.Int("count"))));
			int lit = fx.Hosts.Count(h => h.Light.Visible);
			maxLights = Math.Max(maxLights, lit);
			light |= lit > 0;
			Require(fx.Hosts.All(h => !h.Light.Visible || (h.Light.CullMask & 1) == 0), "A visible light must not reach the default mask.");
			if (impactClock >= 0 && (clock - impactClock) * 1000 > 63 + 90 + 20)
				Require(fx.Shake == Vector2.Zero, "The shake must have ended by 173 ms.");
			ring |= fx.Hosts.Any(h => h.Nodes.Any(n => n.Shown && n.Spec.Id == "imp-shock"));
			if (impactClock >= 0 && clock - impactClock > 0.6 || voidTarget && dissipated && fx.ActiveCasts == 0)
				break;
		}
		if (fx != null)
		{
			for (int i = 0; i < 120; i++)
			{
				clock += Step;
				vfx.Observe(run, clock);
			}
			Require(fx.ActiveCasts == 0 && fx.Shake == Vector2.Zero && fx.VisibleLayers(FxPhase.Impact) == 0 && !fx.Distortion.Visible,
				"Every FX layer must expire after the cast.");
		}
		layer.QueueFree();
		return new CastResult(releaseAt, impactAt, maxCasts, shake, distortion, convergence, compression, ring, impact, light, dissipated, maxParticles, maxLights);
	}

	private void CheckCancel(ExpeditionController game)
	{
		var layer = new Node2D();
		AddChild(layer);
		var vfx = FireballVfx.Load(unit => unit.Position * 10);
		var fx = FireballFx.Load(layer);
		vfx.AttachFx(fx);
		var run = new ExpeditionRun(CombatManaScenario.ReferenceRules(game.Rules), game.Allies, game.Enemies, 1711);
		var mage = run.Army.Single(unit => FireballVfx.Casts(unit.Definition));
		mage.Mana = mage.Definition.Ability.MaxMana;
		run.BeginCombat();
		double clock = 0;
		for (int i = 0; i < 600 && !(mage.Attack is { IsSpecial: true, Elapsed: > 0.2 }); i++)
		{
			run.AdvanceCombat(Step);
			clock += Step;
			vfx.Observe(run, clock);
		}
		Require(fx.ActiveCasts == 1 && fx.VisibleLayers(FxPhase.Convergence) > 0, "The charge must be showing before the cancel.");
		mage.Health = 0;
		bool puff = false;
		for (int i = 0; i < 20; i++)
		{
			run.AdvanceCombat(Step);
			clock += Step;
			vfx.Observe(run, clock);
			puff |= fx.VisibleLayers(FxPhase.Cancel) > 0;
			Require(fx.Shake == Vector2.Zero && fx.VisibleLayers(FxPhase.Impact) == 0, "A cancelled charge has no impact or shake.");
		}
		Require(puff && fx.VisibleLayers(FxPhase.Convergence) == 0 && fx.ActiveCasts == 0, "A cancel must show a short puff, stop the windup layers and free the host.");
		layer.QueueFree();
	}

	/// <summary>O pre-aquecimento dos shaders desenha as camadas por alguns quadros e termina sem deixar nada visivel.</summary>
	private void CheckPrewarm()
	{
		var layer = new Node2D();
		AddChild(layer);
		var game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
		try
		{
			var vfx = FireballVfx.Load(unit => unit.Position * 10);
			var fx = FireballFx.Load(layer, prewarm: true);
			vfx.AttachFx(fx);
			var run = new ExpeditionRun(CombatManaScenario.ReferenceRules(game.Rules), game.Allies, game.Enemies, 1711);
			bool lit = false;
			for (int i = 0; i < 6; i++)
			{
				vfx.Observe(run, i * Step);
				lit |= fx.Hosts.Any(h => h.Light.Visible);
				Require(i >= 3 || fx.Hosts[0].Nodes.Any(n => n.Shown), "The prewarm must draw the layers on the first frames.");
			}
			Require(lit, "The prewarm must exercise the lit canvas path.");
			Require(fx.ActiveCasts == 0 && fx.Hosts.All(h => !h.Light.Visible && h.Nodes.All(n => !n.Shown)) && !fx.Distortion.Visible,
				"After the prewarm nothing may stay visible.");
		}
		finally
		{
			layer.QueueFree();
			game.Free();
		}
	}

	/// <summary>Quatro conjuracoes ao mesmo tempo: a quarta fica so com o pixel art (orcamento de 3).</summary>
	private void CheckBudgetPool()
	{
		var game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
		try
		{
			var layer = new Node2D();
			AddChild(layer);
			var fx = FireballFx.Load(layer);
			var run = new ExpeditionRun(CombatManaScenario.ReferenceRules(game.Rules), game.Allies, game.Enemies, 1711);
			var mage = run.Army.Single(unit => FireballVfx.Casts(unit.Definition));
			var units = Enumerable.Range(0, 4).Select(_ => new CreatureState { Definition = mage.Definition }).ToArray();
			foreach (var unit in units)
				fx.OnCharge(unit, 0);
			Require(fx.ActiveCasts == 3, "At most three simultaneous fireballs.");
			Require(fx.Hosts.Count(h => h.InUse) == 3, "Hosts are pooled, never created on demand.");
			fx.Reset();
			Require(fx.ActiveCasts == 0, "Reset must free every host.");
			layer.QueueFree();
		}
		finally
		{
			game.Free();
		}
	}

	private static bool Near(double a, double b, double tolerance = 1e-5) => Math.Abs(a - b) <= tolerance;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
