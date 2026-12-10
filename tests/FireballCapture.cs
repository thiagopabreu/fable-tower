using System;
using System.Linq;
using Godot;

/// <summary>
/// Ferramenta manual (precisa de renderizador, nao roda em headless): joga um combate real com o Mago de Fogo e
/// salva PNGs da Arena na carga, no voo e no impacto. Uso: godot --path . res://tests/FireballCapture.tscn -- DIR [reduced]
/// </summary>
public partial class FireballCapture : Node
{
	public override async void _Ready()
	{
		var args = OS.GetCmdlineUserArgs();
		string dir = args.Length > 0 ? args[0] : ".";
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
}
