using System;
using System.Linq;
using System.Text.Json.Nodes;
using Godot;

/// <summary>Valida manifestos, progresso do voo e a reaÃ§Ã£o do VFX aos eventos reais de combate.</summary>
public partial class FireballVfxScenario : Node
{
	private const string Root = "res://art/vfx/fireball";
	private const double Step = 1.0 / 60;

	public override void _Ready()
	{
		int exitCode = 0;
		try
		{
			CheckManifests();
			CheckFlightProgress();
			CheckEvents();
			GD.Print("PASS: Fire Ball VFX manifests, flight progress and event-driven effects.");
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

	private static void CheckManifests()
	{
		var vfx = FireballVfx.Load(_ => Vector2.Zero);
		Require(vfx != null, "The real manifests must load.");
		var charge = VfxPartManifest.Parse(ReadText($"{Root}/charge/animation.json"), "charge");
		Require(charge.FrameFiles.Length == 7 && Near(charge.DurationMs, 400) && charge.Blend == VfxBlend.Normal &&
			charge.TriggerEvent == "caster_clip_start" && Near(charge.TriggerOffsetMs, 80) && charge.AnchorPoints.Length == 7 &&
			charge.FrameAt(0) == 0 && charge.FrameAt(399) == 6 && charge.FrameAt(400) == -1,
			"The charge manifest was parsed incorrectly.");
		var smoke = VfxPartManifest.Parse(ReadText($"{Root}/impact-smoke/animation.json"), "smoke");
		Require(smoke.Blend == VfxBlend.Translucent && smoke.AnchorPoints.Length == 1, "The smoke manifest was parsed incorrectly.");

		foreach (var field in new[] { "anchor", "trigger", "modulate_alpha", "blend", "layer", "durations_ms", "pivot" })
			RequireRejected(() => VfxPartManifest.Parse(Without(ReadText($"{Root}/charge/animation.json"), field), "charge"), field);
		RequireRejected(() => VfxPartManifest.Parse(Replace(ReadText($"{Root}/charge/animation.json"), "blend", "glow"), "charge"), "blend glow");
		RequireRejected(() => VfxPartManifest.Parse(Replace(ReadText($"{Root}/flight/animation.json"), "layer", "sky"), "flight"), "layer sky");
		RequireRejected(() => VfxPartManifest.Parse("{ not json", "broken"), "invalid JSON");
		RequireRejected(() => FireballParams.Parse(Without(ReadText($"{Root}/fireball.vfx.json"), "flight"), "params"), "flight params");
		var tooBright = JsonNode.Parse(ReadText($"{Root}/fireball.vfx.json"));
		tooBright["head_halo"]["stops"][0]["alpha"] = 0.5;
		RequireRejected(() => FireballParams.Parse(tooBright.ToJsonString(), "params"), "additive alpha above 0.30");
		var looseCap = JsonNode.Parse(ReadText($"{Root}/fireball.vfx.json"));
		looseCap["additive_rule"]["max_alpha"] = 0.5;
		RequireRejected(() => FireballParams.Parse(looseCap.ToJsonString(), "params"), "max_alpha above the code cap");
		Require(Near(FireballParams.AdditiveCap, 0.30), "The additive cap must be 0.30.");
		foreach (var scale in new[] { 1.5, -0.1 })
		{
			var bad = JsonNode.Parse(ReadText($"{Root}/fireball.vfx.json"));
			bad["reduced_motion"]["flight"]["head_halo_alpha_scale"] = scale;
			RequireRejected(() => FireballParams.Parse(bad.ToJsonString(), "params"), $"head_halo_alpha_scale {scale}");
			bad = JsonNode.Parse(ReadText($"{Root}/fireball.vfx.json"));
			bad["charge_halo"]["stages"][0]["alpha_scale"] = scale;
			RequireRejected(() => FireballParams.Parse(bad.ToJsonString(), "params"), $"alpha_scale {scale}");
		}
	}

	private static void CheckFlightProgress()
	{
		Require(Near(FireballFlight.LinearProgress(1.38, 1.08, 0.3), 1) && Near(FireballFlight.LinearProgress(1.23, 1.08, 0.3), 0.5) &&
			Near(FireballFlight.LinearProgress(1.0, 1.08, 0.3), 0) && Near(FireballFlight.LinearProgress(2, 1.08, 0.3), 1),
			"The linear flight progress must be (SimTime - release) / flight, clamped.");
		Require(Near(FireballFlight.SlowIn(0, 300, 60, 0.4), 0) && Near(FireballFlight.SlowIn(1, 300, 60, 0.4), 1),
			"The slow-in must reach both ends.");
		double previous = 0;
		for (int i = 1; i <= 300; i++)
		{
			double value = FireballFlight.SlowIn(i / 300.0, 300, 60, 0.4);
			Require(value >= previous, "The slow-in must be monotonic.");
			previous = value;
		}
		// v = 1 / (300 - 60 * 0.6 / 2) = 1 / 282; p(60) = v * 60 * 1.4 / 2 = 42 / 282.
		Require(Near(FireballFlight.SlowIn(0.2, 300, 60, 0.4), 42.0 / 282, 1e-9) && FireballFlight.SlowIn(0.1, 300, 60, 0.4) < 0.1,
			"The slow-in must follow the manifest formula.");
		Require(Near(FireballFlight.SlowIn(0.5, 300, 0, 0.4), 0.5), "A zero ease-in must stay linear.");
	}

	private static void CheckEvents()
	{
		var game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
		try
		{
			var vfx = FireballVfx.Load(unit => unit.Position * 10);
			foreach (var species in game.Allies.Species.Where(FireballVfx.Casts))
				vfx.Validate(species);
			CheckCompletePath(game, vfx, voidTarget: false);
			CheckCompletePath(game, vfx, voidTarget: true);
			CheckCancel(game, vfx);
			CheckCombatEndDissipation(game, vfx);
		}
		finally
		{
			game.Free();
		}
	}

	private static ExpeditionRun Start(ExpeditionController game, out CreatureState mage)
	{
		var run = new ExpeditionRun(CombatManaScenario.ReferenceRules(game.Rules), game.Allies, game.Enemies, 1711);
		mage = run.Army.Single(unit => FireballVfx.Casts(unit.Definition));
		mage.Mana = mage.Definition.Ability.MaxMana;
		run.BeginCombat();
		return run;
	}

	private static void CheckCompletePath(ExpeditionController game, FireballVfx vfx, bool voidTarget)
	{
		vfx.Reset();
		var run = Start(game, out var mage);
		double clock = 0;
		bool charged = false, released = false, voided = false;
		int maxFlights = 0;
		double attackStart = -1, releaseAt = -1, impactAt = -1;
		for (int i = 0; i < 1500 && !(released && vfx.ActiveFlights == 0 && vfx.ActiveImpacts + vfx.ActiveDissipations > 0); i++)
		{
			if (run.AdvanceCombat(Step))
				break;
			clock += Step;
			if (voidTarget && !voided && run.Projectiles.Count > 0)
			{
				run.Projectiles[0].Target.Position = mage.Position + new Vector2(5, 0); // out of the 3-cell range
				voided = true;
			}
			if (attackStart < 0 && mage.Attack is { IsSpecial: true })
				attackStart = run.CombatSimTime;
			foreach (var e in run.ProjectileEvents)
			{
				if (e.Kind == ProjectileEventKind.Released)
					releaseAt = e.SimTime;
				else if (e.Kind == ProjectileEventKind.Impacted)
					impactAt = e.SimTime;
			}
			vfx.Observe(run, clock);
			charged |= vfx.ActiveCharges > 0;
			released |= vfx.ActiveFlights > 0;
			maxFlights = Math.Max(maxFlights, vfx.ActiveFlights);
			Require(!released || vfx.ActiveCharges == 0 || mage.Attack == null, "The charge must stop once the projectile is released.");
		}
		Require(charged && released && maxFlights == 1, "The charge and exactly one flight must be observed.");
		if (voidTarget)
			Require(vfx.ActiveImpacts == 0 && vfx.ActiveDissipations == 1, "A voided hit must dissipate without an impact.");
		else
		{
			Require(vfx.ActiveImpacts == 1 && vfx.ActiveDissipations == 0, "A real hit must create exactly one impact.");
			// Precisao de 1 tick (1/60 s): a soltura ocorre no 29o tick do ataque (483,3 ms em vez de 480) e o impacto
			// 18 ticks depois (783,3 ms em vez de 780). O VFX segue os eventos, entao nao ha defasagem a corrigir.
			Require(attackStart >= 0 && Near(releaseAt - attackStart, 29 * Step) && Near(impactAt - attackStart, 47 * Step) &&
				Near((releaseAt - attackStart) * 1000, 483.33, 0.01) && Near((impactAt - attackStart) * 1000, 783.33, 0.01),
				"The release must land at 483.3 ms and the impact at 783.3 ms (1-tick precision).");
		}
		for (int i = 0; i < 40; i++)
		{
			clock += Step;
			vfx.Observe(run, clock);
		}
		Require(vfx.ActiveImpacts == 0 && vfx.ActiveDissipations == 0 && vfx.ActiveReleases == 0, "The effects must expire.");
		vfx.Reset();
	}

	private static void CheckCancel(ExpeditionController game, FireballVfx vfx)
	{
		vfx.Reset();
		var run = Start(game, out var mage);
		double clock = 0;
		for (int i = 0; i < 1500 && !(mage.Attack is { IsSpecial: true, Elapsed: > 0.2 }); i++)
		{
			run.AdvanceCombat(Step);
			clock += Step;
			vfx.Observe(run, clock);
		}
		Require(vfx.ActiveCharges == 1, "The charge must be active before the release.");
		mage.Health = 0;
		run.AdvanceCombat(Step);
		vfx.Observe(run, clock + Step);
		Require(vfx.ActiveCharges == 0 && vfx.ActiveCancels == 1 && vfx.ActiveFlights == 0,
			"A caster defeated before the release must cancel the charge and spawn no flight.");
		vfx.Reset();
	}

	/// <summary>O combate termina na hora, mas o projetil pendente deve dissipar na tela e sobreviver a liquidacao.</summary>
	private static void CheckCombatEndDissipation(ExpeditionController game, FireballVfx vfx)
	{
		vfx.Reset();
		var run = Start(game, out _);
		double clock = 0;
		for (int i = 0; i < 1500 && run.Projectiles.Count == 0; i++)
		{
			run.AdvanceCombat(Step);
			clock += Step;
			vfx.Observe(run, clock);
		}
		Require(run.Projectiles.Count == 1 && vfx.ActiveFlights == 1, "A projectile must be in flight.");
		int id = run.Projectiles[0].Id;
		foreach (var foe in run.Foes)
			foe.Health = 0;
		Require(run.AdvanceCombat(Step), "The combat must end as soon as one side is defeated.");
		Require(run.Projectiles.Count == 0 && run.ProjectileEvents.Any(e => e.Kind == ProjectileEventKind.Dissipated && e.Id == id),
			"The pending projectile must emit Dissipated before the cleanup.");
		vfx.Observe(run, clock + Step);
		Require(vfx.ActiveFlights == 0 && vfx.ActiveDissipations == 1, "The VFX must show the dissipation.");
		run.Settle();
		vfx.Observe(run, clock + 2 * Step);
		Require(vfx.ActiveDissipations == 1 && vfx.ActiveFlights == 0, "The dissipation must survive the settlement reset.");
		vfx.Reset();
	}

	private static string Without(string json, string field)
	{
		var node = JsonNode.Parse(json).AsObject();
		node.Remove(field);
		return node.ToJsonString();
	}

	private static string Replace(string json, string field, string value)
	{
		var node = JsonNode.Parse(json).AsObject();
		node[field] = value;
		return node.ToJsonString();
	}

	private static void RequireRejected(Action action, string what)
	{
		try
		{
			action();
		}
		catch (InvalidOperationException)
		{
			return;
		}
		throw new InvalidOperationException($"Invalid manifest was accepted: {what}.");
	}

	private static bool Near(double a, double b, double tolerance = 1e-6) => Math.Abs(a - b) <= tolerance;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}
}
