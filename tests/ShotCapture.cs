using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Ferramenta manual (precisa de renderizador, nao roda em headless) que joga o combate real, prepara um disparo isolado do
/// Cacador ou do Disparo Preciso e salva recortes nativos e 4x de cada fase, em escala real de gameplay.
/// Uso: godot --path . --fixed-fps 60 --disable-vsync --resolution 1280x720 res://tests/ShotCapture.tscn -- DIR
/// Gera: recortes por fase (adjacente e distante), ReducedMotion, cena com varios disparos, folhas de contato e cost.txt.
/// O tempo das capturas e relativo a soltura (ms); antes dela, o tempo ate o slot de ataque (negativo).
/// </summary>
public partial class ShotCapture : Node
{
	private const int CropWidth = 280, CropHeight = 175;
	private static readonly int[] HunterTimes = [-400, -220, -100, 0, 40, 120, 200, 290, 330, 370, 450, 640];
	private static readonly int[] AimTimes = [0, 17, 40, 120, 200, 267, 300, 320, 360, 420];
	private static readonly int[] PreciseTimes = [-700, -300, -120, -20, 0, 50, 110, 190, 215, 250, 330, 480];

	public override async void _Ready()
	{
		var args = OS.GetCmdlineUserArgs();
		string dir = args.Length > 0 ? args[0] : "art-dev/vfx/archer-shots/previews";
		int code = 0;
		try
		{
			Directory.CreateDirectory(dir);
			if (args.Length > 1 && args[1] == "compare")
				await Compare(dir);
			else
				await CaptureAll(dir);
		}
		catch (Exception error)
		{
			code = 1;
			GD.PushError(error.ToString());
		}
		GetTree().Quit(code);
	}

	private sealed class FrameStats
	{
		public readonly List<double> FrameMs = [];
		public readonly List<int> DrawCalls = [];
		public override string ToString() => FrameMs.Count == 0 ? "no frames" : string.Create(CultureInfo.InvariantCulture,
			$"frames={FrameMs.Count} avg={FrameMs.Average():F2} ms p95={FrameMs.OrderBy(v => v).ElementAt((int)(FrameMs.Count * 0.95)):F2} ms max={FrameMs.Max():F2} ms | draw calls avg={DrawCalls.Average():F0} max={DrawCalls.Max()}");
	}

	private async Task CaptureAll(string dir)
	{
		var report = new List<string>
		{
			"Frame cost of one shot window (-450 ms before the release to +650 ms after), fixed 60 fps stepping, renderer: " + RenderingServer.GetCurrentRenderingMethod(),
			"adapter: " + RenderingServer.GetVideoAdapterName()
		};
		foreach (var (kind, times) in new[] { ("hunter", HunterTimes), ("precise", PreciseTimes) })
			foreach (var (label, distance) in kind == "hunter" ? new[] { ("near", 1), ("far", 5) } : new[] { ("near", 1), ("far", 3) })
			{
				// SHOT_ONLY=precise-far captura so esse caso (iteracao rapida), sem reduzido, multi nem custo.
				string only = System.Environment.GetEnvironmentVariable("SHOT_ONLY");
				if (only != null && only != $"{kind}-{label}")
					continue;
				var crops = await Pass(kind, distance, reduced: false, fxVisible: true, times, new FrameStats());
				Save(dir, $"{kind}-{label}", crops);
				Sheet(crops.Select(c => c.Crop).ToList(), 4).SavePng($"{dir}/{kind}-{label}-contact-sheet.png");
				// O custo vem de passagens sem recortes (a leitura da imagem inflaria os quadros com FX): so o ultimo quadro e lido.
				var stats = new FrameStats();
				await Pass(kind, distance, reduced: false, fxVisible: true, [times[^1]], stats);
				if (kind == "hunter")
				{
					// A mira (marca de garra) no chao do alvo: recorte fixo no alvo.
					var aimCrops = await Pass(kind, distance, reduced: false, fxVisible: true, AimTimes, new FrameStats(), onTarget: true);
					Save(dir, $"aim-{label}", aimCrops);
					if (label == "near")
					{
						// "V" no corpo (6x6 nativos, lado do atirador) ampliado 12x, do quadro de 17 ms ja recortado no alvo.
						var tick = aimCrops.First(c => c.Ms == 17).Crop.GetRegion(new Rect2I(47, 40, 40, 28));
						tick.Resize(tick.GetWidth() * 12, tick.GetHeight() * 12, Image.Interpolation.Nearest);
						tick.SavePng($"{dir}/aim-tick-x12.png");
					}
					Sheet(aimCrops.Select(c => c.Crop).ToList(), 5).SavePng($"{dir}/aim-{label}-contact-sheet.png");
				}
				var plain = new FrameStats();
				await Pass(kind, distance, reduced: false, fxVisible: false, [times[^1]], plain);
				report.Add($"{kind} {label} (d={distance}) with FX   : {stats}");
				report.Add($"{kind} {label} (d={distance}) FX hidden: {plain}");
			}
		if (System.Environment.GetEnvironmentVariable("SHOT_ONLY") != null)
			return;
		foreach (var (kind, times) in new[] { ("hunter", new[] { -100, 0, 120, 330, 370 }), ("precise", new[] { -120, 0, 110, 215, 250 }) })
		{
			var crops = await Pass(kind, kind == "hunter" ? 5 : 3, reduced: true, fxVisible: true, times, new FrameStats());
			Save(dir, $"{kind}-reduced", crops);
			Sheet(crops.Select(c => c.Crop).ToList(), 5).SavePng($"{dir}/{kind}-reduced-contact-sheet.png");
		}
		var aimReduced = await Pass("hunter", 3, reduced: true, fxVisible: true, [0, 120, 270, 310, 400], new FrameStats(), onTarget: true);
		Save(dir, "aim-reduced", aimReduced);
		Sheet(aimReduced.Select(c => c.Crop).ToList(), 5).SavePng($"{dir}/aim-reduced-contact-sheet.png");
		await MultiTargets(dir);
		await Multi(dir, report, save: false);
		await Multi(dir, report, save: true);
		File.WriteAllText($"{dir}/cost.txt", string.Join('\n', report) + "\n");
		GD.Print(string.Join('\n', report));
	}

	private const int CompareWidth = 400, CompareHeight = 250;

	/// <summary>
	/// Modo <c>compare</c> (<c>-- DIR compare</c>): o mesmo atirador e o mesmo alvo, a 3 celulas (far) e a 1 (near), com o mesmo
	/// recorte fixo de 400x250 nas duas habilidades. Um PNG nativo por quadro (1/60 s), de -400 ms a +500 ms em torno da soltura
	/// (0 = soltura; no Preciso, o inicio do clipe de ataque). A mira (marca de garra) do Cacador aparece. Grava index.json.
	/// </summary>
	private async Task Compare(string dir)
	{
		var index = new List<object>();
		foreach (var (label, distance) in new[] { ("far", 3), ("near", 1) })
			foreach (var kind in new[] { "precise", "hunter" })
			{
				var game = await Start(false, true);
				var run = game.Run;
				var shooter = run.Army.First(u => u.Definition.SpeciesId == "tower_archer");
				Stage(run, shooter, distance);
				var target = run.Foes[0];
				if (kind == "hunter")
				{
					shooter.Hunter = new HunterShotState(run.Rules.Synergies.Single(s => s.Id == "hunter"));
					shooter.Hunter.Advance(100);
					shooter.Cooldown = 0.7;
				}
				else
				{
					shooter.Hunter = null;
					shooter.BasicHitsSinceSpecial = 2;
					shooter.Cooldown = 1.0;
				}
				var board = game.Board;
				var mid = ((board.Screen(shooter.Position) - new Vector2(0, 24)) + (board.Screen(target.Position) - new Vector2(0, 24))) / 2;
				var center = board.GetGlobalTransformWithCanvas() * (mid + new Vector2(0, -8));
				var region = new Rect2I((int)center.X - CompareWidth / 2, (int)center.Y - CompareHeight / 2, CompareWidth, CompareHeight);
				var frames = new List<int>();
				double baseSim = double.NaN, impactMs = double.NaN, lastMs = 0;
				ulong started = Time.GetTicksMsec();
				while (double.IsNaN(baseSim) || lastMs <= 500)
				{
					await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
					await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
					if (Time.GetTicksMsec() - started > 60000)
						throw new InvalidOperationException($"The {kind} comparison never finished.");
					if (double.IsNaN(baseSim))
					{
						if (kind == "hunter" && run.ProjectileEvents.FirstOrDefault(e => e.Kind == ProjectileEventKind.Released && e.Origin == ProjectileOrigin.HunterShot) is { Id: > 0 } rel)
							baseSim = rel.SimTime;
						else if (kind == "precise" && shooter.Attack is { Kind: AttackKind.Ability } attack)
							baseSim = run.CombatSimTime - attack.Elapsed;
					}
					double ms = double.IsNaN(baseSim) ? -Math.Max(0, shooter.Cooldown) * 1000 : (run.CombatSimTime - baseSim) * 1000;
					if (!double.IsNaN(baseSim) && double.IsNaN(impactMs))
					{
						if (kind == "hunter" && run.ProjectileEvents.FirstOrDefault(e => e.Kind == ProjectileEventKind.Impacted && e.Origin == ProjectileOrigin.HunterShot) is { Id: > 0 } hit)
							impactMs = (hit.SimTime - baseSim) * 1000;
						else if (kind == "precise" && shooter.Attack is { Kind: AttackKind.Ability } contact && contact.Elapsed >= contact.Contact)
							impactMs = contact.Contact * 1000;
					}
					lastMs = ms;
					if (ms < -400 || ms > 500)
						continue;
					int rounded = (int)Math.Round(ms);
					var shot = GetViewport().GetTexture().GetImage().GetRegion(region.Intersection(new Rect2I(Vector2I.Zero, (Vector2I)GetViewport().GetTexture().GetSize())));
					shot.SavePng($"{dir}/{kind}-{label}-{rounded:+0000;-0000;+0000}.png");
					frames.Add(rounded);
				}
				index.Add(new Dictionary<string, object>
				{
					["ability"] = kind, ["distance_label"] = label, ["distance_cells"] = distance,
					["crop"] = new[] { CompareWidth, CompareHeight }, ["aim_mark"] = true,
					["milestones_ms"] = new Dictionary<string, object> { ["release"] = 0, ["impact_or_contact"] = Math.Round(impactMs, 1), ["end"] = frames.Count > 0 ? frames[^1] : 0 },
					["frames_ms"] = frames
				});
				RemoveChild(game);
				game.Free();
			}
		File.WriteAllText($"{dir}/index.json", System.Text.Json.JsonSerializer.Serialize(index, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
		GD.Print($"compare: {index.Count} sequences written to {dir}");
	}

	private static void Save(string dir, string name, List<(int Ms, Image Crop)> crops)
	{
		foreach (var (ms, crop) in crops)
		{
			string tag = $"{name}-f{(ms < 0 ? "m" : "p")}{Math.Abs(ms):0000}";
			crop.SavePng($"{dir}/{tag}-native.png");
			var zoom = (Image)crop.Duplicate();
			zoom.Resize(zoom.GetWidth() * 4, zoom.GetHeight() * 4, Image.Interpolation.Nearest);
			zoom.SavePng($"{dir}/{tag}-x4.png");
		}
	}

	private static Image Sheet(List<Image> frames, int columns)
	{
		const int gap = 4;
		int rows = (frames.Count + columns - 1) / columns, w = frames.Max(f => f.GetWidth()), h = frames.Max(f => f.GetHeight());
		var sheet = Image.CreateEmpty(columns * (w + gap) + gap, rows * (h + gap) + gap, false, Image.Format.Rgba8);
		sheet.Fill(new Color(0.08f, 0.08f, 0.1f));
		for (int i = 0; i < frames.Count; i++)
			sheet.BlitRect(frames[i], new Rect2I(Vector2I.Zero, frames[i].GetSize()), new Vector2I(gap + i % columns * (w + gap), gap + i / columns * (h + gap)));
		return sheet;
	}

	private async Task<ExpeditionController> Start(bool reduced, bool fxVisible)
	{
		var game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
		game.ExpeditionSeed = 1711;
		AddChild(game);
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		game.Board.ReducedMotion = reduced;
		game.Board.GetNode<Node2D>("ShotFxLayer").Visible = fxVisible;
		game.StartBattle();
		return game;
	}

	/// <summary>
	/// Foes parados e sem dano (alcance enorme, sem ataque). O atirador e o alvo ficam na mesma coluna, dentro da plataforma,
	/// a <paramref name="distance"/> celulas um do outro (o alvo mais perto da fileira inimiga).
	/// </summary>
	private static void Stage(ExpeditionRun run, CreatureState shooter, int distance)
	{
		int column = (int)MathF.Round(run.Layout.Center.X);
		int targetRow = Math.Max(0, run.Layout.Size.Y - 1 - distance);
		var target = new Vector2(column, targetRow);
		shooter.Position = shooter.StepOrigin = shooter.Destination = shooter.Home = new Vector2(column, targetRow + distance);
		bool first = true;
		foreach (var foe in run.Foes)
		{
			var stationary = (CreatureDefinition)foe.Definition.Duplicate();
			(stationary.AttackRange, stationary.Ability) = (40, null);
			foe.Definition = stationary;
			(foe.Damage, foe.Cooldown, foe.MaxHealth, foe.Health) = (0, 1000, 100000, 100000);
			foe.Position = foe.StepOrigin = foe.Destination = foe.Home = first ? target : new Vector2(60, 60);
			first = false;
		}
		foreach (var ally in run.Army)
			if (ally != shooter)
				ally.Position = ally.StepOrigin = ally.Destination = ally.Home = new Vector2(-60, 60);
	}

	/// <summary>Acrescenta copias do atirador a formacao (so nesta ferramenta manual) para exceder o orcamento de tres instancias.</summary>
	private static List<CreatureState> AddArchers(ExpeditionRun run, CreatureState model, int count)
	{
		var list = (List<CreatureState>)typeof(System.Collections.ObjectModel.ReadOnlyCollection<CreatureState>)
			.GetField("list", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(run.Army);
		var added = new List<CreatureState>();
		for (int i = 0; i < count; i++)
		{
			var cell = model.Position + new Vector2(i % 2 == 0 ? -1 - i / 2 : 1 + i / 2, 0);
			var unit = new CreatureState
			{
				Definition = model.Definition, Home = cell, Position = cell, StepOrigin = cell, Destination = cell, MaxHealth = 100000,
				Health = 100000, Damage = model.Damage, AttackInterval = 1000, Cooldown = 0.3
			};
			list.Add(unit);
			added.Add(unit);
		}
		return added;
	}

	/// <summary>Cena da mira com varios ALVOS diferentes ao mesmo tempo (so nesta ferramenta manual).</summary>
	private async Task MultiTargets(string dir)
	{
		var game = await Start(false, true);
		var run = game.Run;
		var rule = run.Rules.Synergies.Single(s => s.Id == "hunter");
		var model = run.Army.First(u => u.Definition.SpeciesId == "tower_archer");
		Stage(run, model, 3);
		var shooters = new List<CreatureState> { model };
		shooters.AddRange(AddArchers(run, model, 3));
		var foeList = (List<CreatureState>)typeof(System.Collections.ObjectModel.ReadOnlyCollection<CreatureState>)
			.GetField("list", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(run.Foes);
		var template = run.Foes[0];
		while (foeList.Count < 4)
			foeList.Add(new CreatureState { Definition = template.Definition, IsEnemy = true });
		int baseColumn = (int)MathF.Round(run.Layout.Center.X) - 1, row = run.Layout.Size.Y - 1;
		for (int i = 0; i < 4; i++)
		{
			var unit = shooters[i];
			unit.Position = unit.StepOrigin = unit.Destination = unit.Home = new Vector2(baseColumn + i, row);
			unit.Hunter = new HunterShotState(rule);
			unit.Hunter.Advance(100);
			unit.Cooldown = 0.3;
			var foe = foeList[i];
			(foe.Damage, foe.Cooldown, foe.MaxHealth, foe.Health, foe.AttackInterval) = (0, 1000, 100000, 100000, 1000);
			foe.Position = foe.StepOrigin = foe.Destination = foe.Home = new Vector2(baseColumn + i, row - 3);
		}
		double baseSim = double.NaN;
		int saved = 0;
		var wanted = new[] { 17, 120, 267, 330 };
		ulong started = Time.GetTicksMsec();
		while (saved < wanted.Length)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			if (Time.GetTicksMsec() - started > 60000)
				throw new InvalidOperationException("The multi-target shots never released.");
			if (double.IsNaN(baseSim) && run.ProjectileEvents.Any(e => e.Kind == ProjectileEventKind.Released))
				baseSim = run.CombatSimTime;
			if (double.IsNaN(baseSim))
				continue;
			double ms = (run.CombatSimTime - baseSim) * 1000;
			if (ms >= wanted[saved])
			{
				var image = GetViewport().GetTexture().GetImage();
				image.SavePng($"{dir}/multitargets-f{wanted[saved]:0000}-full.png");
				saved++;
			}
		}
		RemoveChild(game);
		game.Free();
	}

	private async Task<List<(int Ms, Image Crop)>> Pass(string kind, int distance, bool reduced, bool fxVisible, int[] times, FrameStats stats, bool onTarget = false)
	{
		var result = new List<(int, Image)>();
		var game = await Start(reduced, fxVisible);
		var run = game.Run;
		var shooter = run.Army.First(u => u.Definition.SpeciesId == "tower_archer");
		Stage(run, shooter, distance);
		var target = run.Foes[0];
		if (kind == "hunter")
		{
			shooter.Hunter = new HunterShotState(run.Rules.Synergies.Single(s => s.Id == "hunter"));
			shooter.Hunter.Advance(100);
			shooter.Cooldown = 0.7;
		}
		else
		{
			shooter.Hunter = null;
			shooter.BasicHitsSinceSpecial = 2;
			shooter.Cooldown = 1.0;
		}
		double baseSim = double.NaN;
		int next = 0;
		ulong last = Time.GetTicksUsec(), started = Time.GetTicksMsec();
		while (next < times.Length)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			if (Time.GetTicksMsec() - started > 60000)
				throw new InvalidOperationException($"The {kind} shot did not reach the requested time.");
			ulong now = Time.GetTicksUsec();
			double frame = (now - last) / 1000.0;
			last = now;
			if (double.IsNaN(baseSim))
			{
				if (kind == "hunter" && run.ProjectileEvents.FirstOrDefault(e => e.Kind == ProjectileEventKind.Released && e.Origin == ProjectileOrigin.HunterShot) is { Id: > 0 } rel)
					baseSim = rel.SimTime;
				else if (kind == "precise" && shooter.Attack is { Kind: AttackKind.Ability } attack)
					baseSim = run.CombatSimTime - attack.Elapsed;
			}
			double ms = double.IsNaN(baseSim) ? -Math.Max(0, shooter.Cooldown) * 1000 : (run.CombatSimTime - baseSim) * 1000;
			if (ms >= -450 && ms <= 650)
			{
				stats.FrameMs.Add(frame);
				stats.DrawCalls.Add((int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
			}
			if (ms >= times[next] && System.Environment.GetEnvironmentVariable("SHOT_DEBUG") == "1")
				GD.Print($"[{kind} d={distance} t={times[next]}] visible: " + string.Join(", ", game.Board.GetNode("ShotFxLayer").FindChildren("*", "CanvasItem", true, false).OfType<CanvasItem>().Where(n => n.Visible && n.GetParent() is not CanvasItem { Visible: false }).Select(n => $"{n.GetParent().Name}/{n.Name}" + (n is CpuParticles2D cp ? $"(em={cp.Emitting},n={cp.Amount})" : ""))));
			if (ms >= times[next])
				result.Add((times[next++], Crop(game, shooter, target, ms, kind, onTarget)));
			if (double.IsNaN(baseSim) && ms > 2000)
				throw new InvalidOperationException($"The {kind} shot never released.");
		}
		RemoveChild(game);
		game.Free();
		return result;
	}

	private Image Crop(ExpeditionController game, CreatureState shooter, CreatureState target, double ms, string kind, bool onTarget = false)
	{
		var board = game.Board;
		var from = board.Screen(shooter.Position) - new Vector2(0, 24);
		var to = board.Screen(target.Position) - new Vector2(0, 24);
		double flight = kind == "hunter" ? 300 : 210;
		// O foco segue a cabeca real: o progresso passa pelo mesmo espacamento p(u) do perfil (Cacador 1,2; Preciso 0,25).
		float a = kind == "hunter" ? 1.2f : 0.25f;
		var focus = onTarget ? to : ms < 0 ? from : ms < flight ? from.Lerp(to, ShotGeometry.Spacing((float)(ms / flight), a)) : to;
		var center = board.GetGlobalTransformWithCanvas() * focus;
		var image = GetViewport().GetTexture().GetImage();
		var region = new Rect2I((int)center.X - CropWidth / 2, (int)center.Y - CropHeight / 2, CropWidth, CropHeight)
			.Intersection(new Rect2I(Vector2I.Zero, image.GetSize()));
		return image.GetRegion(region);
	}

	/// <summary>Todas as pecas viram Cacadoras e se enfrentam: mais de tres disparos simultaneos (a quarta fica so com a flecha simples).</summary>
	/// <summary>Com <paramref name="save"/> falso nao grava PNG: mede o custo da cena sem o artefato do harness.</summary>
	private async Task Multi(string dir, List<string> report, bool save)
	{
		var game = await Start(false, true);
		var run = game.Run;
		var rule = run.Rules.Synergies.Single(s => s.Id == "hunter");
		var model = run.Army.First(u => u.Definition.SpeciesId == "tower_archer");
		Stage(run, model, 4);
		var units = new List<CreatureState> { model };
		units.AddRange(AddArchers(run, model, 3));
		foreach (var unit in units)
		{
			unit.Hunter = new HunterShotState(rule);
			unit.Hunter.Advance(100);
			unit.Cooldown = 0.3;
		}
		int released = 0, saved = 0;
		var starts = new List<double>();
		double baseSim = double.NaN;
		var stats = new FrameStats();
		ulong started = Time.GetTicksMsec(), last = Time.GetTicksUsec();
		while (saved < 3)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			if (Time.GetTicksMsec() - started > 60000)
				throw new InvalidOperationException("The multiple shots never released.");
			ulong now = Time.GetTicksUsec();
			stats.FrameMs.Add((now - last) / 1000.0);
			last = now;
			stats.DrawCalls.Add((int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
			released += run.ProjectileEvents.Count(e => e.Kind == ProjectileEventKind.Released);
			if (double.IsNaN(baseSim) && released > 0)
				baseSim = run.CombatSimTime;
			if (double.IsNaN(baseSim))
				continue;
			double ms = (run.CombatSimTime - baseSim) * 1000;
			if (!save)
			{
				if (ms > 700)
					saved = 3;
				continue;
			}
			foreach (int at in new[] { 100, 240, 330 })
				if (ms >= at && saved == Array.IndexOf(new[] { 100, 240, 330 }, at))
				{
					GetViewport().GetTexture().GetImage().SavePng($"{dir}/multi-f{at:0000}-full.png");
					saved++;
				}
		}
		report.Add($"multi ({(save ? "with PNG saving: harness artifact" : "no image saving: real cost")}): {released} shots released in the capture window, {run.Projectiles.Count} in flight at the end; frame stats: {stats}");
		RemoveChild(game);
		game.Free();
	}
}
