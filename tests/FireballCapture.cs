using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;

/// <summary>
/// Ferramenta manual (precisa de renderizador, nao roda em headless): joga um combate real com o Mago de Fogo e
/// salva PNGs da Arena na carga, no voo e no impacto. Uso: godot --path . res://tests/FireballCapture.tscn -- DIR [reduced]
/// Modo cinematografico (camada HD-2D): godot --path . --fixed-fps 60 res://tests/FireballCapture.tscn -- DIR cinematic
/// salva um recorte por fase (nativo e 4x vizinho mais proximo), um quadro ReducedMotion, a folha de contato e medidas de custo.
/// </summary>
public partial class FireballCapture : Node
{
	/// <summary>Instantes (ms desde o inicio do clipe do conjurador) capturados no modo cinematografico.</summary>
	private string probe = "";
	private static readonly int[] PhaseTimes = [200, 330, 450, 480, 520, 650, 780, 830, 900, 1050];
	private const int ReducedTime = 830, CropWidth = 280, CropHeight = 175;

	public override async void _Ready()
	{
		var args = OS.GetCmdlineUserArgs();
		string dir = args.Length > 0 ? args[0] : ".";
		if (args.Contains("cinematic"))
		{
			int code = 0;
			try
			{
				var only = args.FirstOrDefault(a => a.StartsWith("times="));
				await CaptureCinematic(dir, only?[6..].Split(',').Select(int.Parse).ToArray());
			}
			catch (Exception error)
			{
				code = 1;
				GD.PushError(error.ToString());
			}
			GetTree().Quit(code);
			return;
		}
		bool reduced = args.Contains("reduced");
		string tag = reduced ? "reduced" : "normal";
		int exit = 0;
		try
		{
			var game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
			game.ExpeditionSeed = 1711;
			AddChild(game);
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			game.Board.ReducedMotion = reduced;
			var run = game.Run;
			var mage = run.Army.Single(unit => FireballVfx.Casts(unit.Definition));
			game.StartBattle();
			mage.Mana = mage.Definition.Ability.MaxMana;
			bool charged = false, flew = false;
			double impactAt = -1;
			var start = Time.GetTicksMsec();
			while (impactAt < 0 || Time.GetTicksMsec() < impactAt + 100)
			{
				await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
				await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
				if (Time.GetTicksMsec() - start > 90000)
					throw new InvalidOperationException("No Fire Ball impact within 90 s.");
				if (!charged && mage.Attack is { IsSpecial: true, Elapsed: > 0.40 })
					charged = Save(game, mage, dir, $"{tag}-charge");
				if (!flew && run.Projectiles.Count > 0 && run.Projectiles[0].TimeLeft < 0.15)
					flew = Save(game, mage, dir, $"{tag}-flight");
				if (impactAt < 0 && run.ProjectileEvents.Any(e => e.Kind == ProjectileEventKind.Impacted))
					impactAt = Time.GetTicksMsec();
			}
			Save(game, mage, dir, $"{tag}-impact");
			GD.Print($"captured charged={charged} flew={flew}");
		}
		catch (Exception error)
		{
			exit = 1;
			GD.PushError(error.ToString());
		}
		GetTree().Quit(exit);
	}

	private bool Save(ExpeditionController game, CreatureState mage, string dir, string name)
	{
		var image = GetViewport().GetTexture().GetImage();
		image.SavePng($"{dir}/{name}-full.png");
		var target = mage.Attack?.Target ?? game.Run.Foes.OrderBy(f => f.Position.DistanceTo(mage.Position)).First();
		var toScreen = game.Board.GetGlobalTransformWithCanvas();
		var middle = toScreen * ((game.Board.Screen(mage.Position) + game.Board.Screen(target.Position)) / 2 - new Vector2(0, 40));
		var region = new Rect2I((int)middle.X - 200, (int)middle.Y - 130, 400, 260).Intersection(new Rect2I(Vector2I.Zero, image.GetSize()));
		var crop = image.GetRegion(region);
		crop.Resize(crop.GetWidth() * 3, crop.GetHeight() * 3, Image.Interpolation.Nearest);
		crop.SavePng($"{dir}/{name}.png");
		return true;
	}

	/// <param name="only">Quando informado, captura so esses instantes (iteracao rapida); sem quadro reduzido, folha ou custo.</param>
	private async Task CaptureCinematic(string dir, int[] only)
	{
		Directory.CreateDirectory(dir);
		var frames = new List<Image>();
		var withFx = new FrameStats();
		var normal = await Pass(only ?? PhaseTimes, reduced: false, fxVisible: true, withFx);
		foreach (var (ms, crop) in normal)
		{
			crop.SavePng($"{dir}/f{ms:0000}-native.png");
			Zoom(crop).SavePng($"{dir}/f{ms:0000}-x4.png");
			frames.Add(crop);
		}
		if (only != null)
			return;
		var reduced = await Pass([ReducedTime], reduced: true, fxVisible: true, new FrameStats());
		reduced[0].Crop.SavePng($"{dir}/reduced-f{ReducedTime:0000}-native.png");
		Zoom(reduced[0].Crop).SavePng($"{dir}/reduced-f{ReducedTime:0000}-x4.png");
		frames.Add(reduced[0].Crop);
		Sheet(frames, 4).SavePng($"{dir}/contact-sheet.png");

		var withoutFx = new FrameStats();
		await Pass([1050], reduced: false, fxVisible: false, withoutFx);
		// Desvio de matiz causado so pela luz: mesmo instante com e sem as luzes (os brilhos continuam nos dois).
		var hueTimes = new[] { 780, 830, 900 };
		var unlit = await Pass(hueTimes, reduced: false, fxVisible: true, new FrameStats(), cullLights: true);
		var shifts = new List<double>();
		for (int i = 0; i < hueTimes.Length; i++)
			shifts.AddRange(HueShifts(unlit[i].Crop, normal.First(n => n.Ms == hueTimes[i]).Crop));
		string report = string.Join('\n',
			"Frame cost of the fireball window (clip start to ~1100 ms), fixed 60 fps stepping, renderer: " + RenderingServer.GetCurrentRenderingMethod(),
			"adapter: " + RenderingServer.GetVideoAdapterName(),
			"with cinematic FX   : " + withFx,
			"FX layer hidden     : " + withoutFx,
			shifts.Count == 0 ? "creature hue shift from light: no creature pixels sampled" : string.Create(CultureInfo.InvariantCulture,
				$"creature hue shift from light (pixels={shifts.Count}, frames 780/830/900): mean={shifts.Average():F1} deg p95={shifts.OrderBy(v => v).ElementAt((int)(shifts.Count * 0.95)):F1} deg max={shifts.Max():F1} deg"),
			"head/target probe   : " + probe);
		File.WriteAllText($"{dir}/cost.txt", report + "\n");
		GD.Print(report);
	}

	private sealed class FrameStats
	{
		public readonly List<double> FrameMs = [];
		public readonly List<int> DrawCalls = [];
		public override string ToString() => FrameMs.Count == 0 ? "no frames" : string.Create(CultureInfo.InvariantCulture,
			$"frames={FrameMs.Count} avg={FrameMs.Average():F2} ms p95={FrameMs.OrderBy(v => v).ElementAt((int)(FrameMs.Count * 0.95)):F2} ms max={FrameMs.Max():F2} ms | draw calls avg={DrawCalls.Average():F0} max={DrawCalls.Max()}");
	}

	/// <summary>Variacao de matiz (graus) dos pixels roxos da criatura entre a imagem sem luz e a com luz.</summary>
	private static IEnumerable<double> HueShifts(Image unlit, Image lit)
	{
		for (int y = 0; y < unlit.GetHeight(); y++)
			for (int x = 0; x < unlit.GetWidth(); x++)
			{
				var a = unlit.GetPixel(x, y);
				var b = lit.GetPixel(x, y);
				double hue = a.H * 360;
				if (a.S > 0.35f && a.V > 0.25f && a.V < 0.9f && hue is > 245 and < 330 && b.S > 0.02f)
					yield return Math.Abs(((b.H * 360 - hue + 540) % 360) - 180);
			}
	}

	private async Task<List<(int Ms, Image Crop)>> Pass(int[] times, bool reduced, bool fxVisible, FrameStats stats, bool cullLights = false)
	{
		var result = new List<(int, Image)>();
		var game = GD.Load<PackedScene>("res://main.tscn").Instantiate<ExpeditionController>();
		game.ExpeditionSeed = 1711;
		AddChild(game);
		await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		game.Board.ReducedMotion = reduced;
		game.Board.GetNode<Node2D>("FxLayer").Visible = fxVisible;
		var run = game.Run;
		var mage = run.Army.Single(unit => FireballVfx.Casts(unit.Definition));
		game.StartBattle();
		mage.Mana = mage.Definition.Ability.MaxMana;
		double attackStart = -1;
		CreatureState target = null;
		int next = 0;
		ulong last = Time.GetTicksUsec(), started = Time.GetTicksMsec();
		while (next < times.Length)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
			if (Time.GetTicksMsec() - started > 120000)
				throw new InvalidOperationException("The cast did not reach the requested time within 120 s.");
			ulong now = Time.GetTicksUsec();
			double frame = (now - last) / 1000.0;
			last = now;
			if (attackStart < 0 && mage.Attack is { IsSpecial: true } attack)
				(attackStart, target) = (run.CombatSimTime - attack.Elapsed, attack.Target);
			if (attackStart < 0)
				continue;
			double ms = (run.CombatSimTime - attackStart) * 1000;
			if (cullLights)
				foreach (var light in game.Board.GetNode("FxLayer").FindChildren("*", "PointLight2D", true, false).OfType<PointLight2D>())
					light.RangeItemCullMask = 0;
			if (probe.Length == 0 && ms >= 650 && run.Projectiles.Count > 0)
			{
				var board = game.Board;
				var shot = run.Projectiles[0];
				double linear = 1 - shot.TimeLeft / mage.Definition.Ability.ProjectileFlight, eased = FireballFlight.SlowIn(linear, 300, 60, 0.4);
				float side = target.Definition.SpriteSize, scale = side / CreatureDefinition.AtlasCellSize;
				var pivot = target.Definition.Visuals?.Pivot ?? new Vector2(32, 60);
				var feet = board.Screen(target.Position);
				var box = new Rect2(feet - pivot * scale, Vector2.One * side);
				var ground = board.Screen(mage.Position).Lerp(feet, (float)eased);
				probe = string.Create(CultureInfo.InvariantCulture,
					$"at {ms:F0} ms linear={linear:F2} eased={eased:F2}; caster-target ground distance={board.Screen(mage.Position).DistanceTo(feet):F0} local px; target silhouette box={box.Size.X:F0}x{box.Size.Y:F0} px, ground point of the head is {(box.HasPoint(ground - new Vector2(0, 40)) ? "inside" : "outside")} that box at head height ~40 px");
			}
			if (ms <= 1250)
			{
				stats.FrameMs.Add(frame);
				stats.DrawCalls.Add((int)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
			}
			if (ms >= times[next])
				result.Add((times[next++], Crop(game, mage, target, ms)));
		}
		RemoveChild(game);
		game.Free();
		return result;
	}

	/// <summary>Recorte nativo (sem escala) em torno do ponto de interesse: a mao na carga, o meio do voo ou o alvo no impacto.</summary>
	private Image Crop(ExpeditionController game, CreatureState mage, CreatureState target, double ms)
	{
		var board = game.Board;
		var from = board.Screen(mage.Position) - new Vector2(0, 40);
		var to = board.Screen(target.Position) - new Vector2(0, 30);
		var focus = ms < 480 ? from : ms < 783 ? from.Lerp(to, (float)((ms - 480) / 303)) : to;
		var center = board.GetGlobalTransformWithCanvas() * focus;
		var image = GetViewport().GetTexture().GetImage();
		var region = new Rect2I((int)center.X - CropWidth / 2, (int)center.Y - CropHeight / 2, CropWidth, CropHeight)
			.Intersection(new Rect2I(Vector2I.Zero, image.GetSize()));
		return image.GetRegion(region);
	}

	private static Image Zoom(Image source)
	{
		var zoom = (Image)source.Duplicate();
		zoom.Resize(zoom.GetWidth() * 4, zoom.GetHeight() * 4, Image.Interpolation.Nearest);
		return zoom;
	}

	private static Image Sheet(List<Image> frames, int columns)
	{
		const int gap = 4;
		int rows = (frames.Count + columns - 1) / columns;
		int w = frames.Max(f => f.GetWidth()), h = frames.Max(f => f.GetHeight());
		var sheet = Image.CreateEmpty(columns * (w + gap) + gap, rows * (h + gap) + gap, false, Image.Format.Rgba8);
		sheet.Fill(new Color(0.08f, 0.08f, 0.1f));
		for (int i = 0; i < frames.Count; i++)
			sheet.BlitRect(frames[i], new Rect2I(Vector2I.Zero, frames[i].GetSize()),
				new Vector2I(gap + i % columns * (w + gap), gap + i / columns * (h + gap)));
		return sheet;
	}
}
