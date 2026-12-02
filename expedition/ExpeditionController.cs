using Godot;

public partial class ExpeditionController : Control
{
	[Export] public Arena Board { get; set; }
	[Export] public ExpeditionHud Hud { get; set; }
	[ExportGroup("Balance")]
	[Export] public GameRules Rules { get; set; }
	[Export] public CreatureRoster Allies { get; set; }
	[Export] public EnemyRoster Enemies { get; set; }
	public ExpeditionRun Run { get; private set; }
	public ExpeditionPhase Phase { get; private set; } = ExpeditionPhase.Preparation;
	public CreatureState Inspected { get; private set; }
	private const double LiftDuration = 2.2;
	private double liftTime;
	private bool manaReward;
	private int losses;
	private string note = "Arraste os aliados para montar sua formação.";

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		BeginRun();
		Refresh();
	}

	/// <summary>Cria a expedição com os Resources do Inspetor e posiciona o primeiro aliado no marcador da arena.</summary>
	private void BeginRun()
	{
		Run = new ExpeditionRun(Rules, Allies, Enemies);
		Board.Run = Run;
		var home = Board.CellAt(Board.StartingCell.Position).Clamp(new Vector2(0, 2), new Vector2(3, 3));
		Run.Army[0].Home = Run.Army[0].Position = home;
	}

	/// <summary>Apresenta a fase e os dados da partida na arena e na HUD sem recalcular o layout editado.</summary>
	public void Refresh()
	{
		Board.Phase = Phase;
		Hud.Present(Run, Board, Phase, Inspected, note, losses);
	}

	/// <summary>Abre a ficha da criatura selecionada. Um valor nulo fecha a ficha.</summary>
	public void Inspect(CreatureState unit)
	{
		Inspected = unit;
		Refresh();
	}

	private void CloseInspection()
	{
		if (Inspected != null) Inspect(null);
	}

	/// <summary>Encaminha o destino do arraste à formação e informa ao jogador quando a peça muda de casa.</summary>
	private void PlaceUnit(CreatureState unit, Vector2 cell)
	{
		if (Phase != ExpeditionPhase.Preparation) return;
		if (Run.TryPlaceAlly(unit, cell)) note = "Formação atualizada.";
		Refresh();
	}

	/// <summary>Encerra a preparação e habilita a simulação de combate.</summary>
	public void StartBattle()
	{
		if (Phase != ExpeditionPhase.Preparation) return;
		Inspected = null;
		Phase = ExpeditionPhase.Combat;
		note = "Combate automático. Clique em uma criatura para ver sua ficha.";
		Refresh();
	}

	public void Buy(int index)
	{
		if (Phase != ExpeditionPhase.Preparation) return;
		Inspected = null;
		note = Run.Buy(index);
		Refresh();
	}

	/// <summary>Renova a mão durante a preparação e retorna à primeira página após o sorteio.</summary>
	private void Reroll()
	{
		if (Phase != ExpeditionPhase.Preparation || !Run.Reroll()) return;
		Hud.ResetPage();
		Inspected = null;
		note = "Novas cartas foram sorteadas do seu baralho.";
		Refresh();
	}

	/// <summary>Avança o combate ou o elevador conforme a fase. Resolve as baixas ao terminar a luta.</summary>
	public override void _Process(double delta)
	{
		if (Phase == ExpeditionPhase.Ascent)
		{
			UpdateAscent(delta);
			return;
		}
		if (Phase != ExpeditionPhase.Combat) return;
		Run.Tick(Math.Min(delta, 0.1));
		Hud.UpdateCombat(Inspected);
		bool survivors = Run.Army.Any(unit => unit.IsAlive);
		if (survivors && Run.Foes.Any(unit => unit.IsAlive)) return;
		losses = Run.Settle();
		Board.Interaction.ClearDrag();
		Inspected = null;
		Phase = !survivors ? ExpeditionPhase.Defeat :
			Run.Floor == Run.Rules.FinalFloor ? ExpeditionPhase.Victory : ExpeditionPhase.Reward;
		note = losses > 0 ? "Cada baixa remove uma cópia da espécie do baralho." : "Todas as suas criaturas sobreviveram.";
		Refresh();
	}

	/// <summary>Guarda a escolha e inicia a subida. A mudança de fase impede que outro clique duplique a recompensa.</summary>
	public void ChooseReward(bool extraMana)
	{
		if (Phase != ExpeditionPhase.Reward) return;
		Board.Interaction.ClearDrag();
		Inspected = null;
		manaReward = extraMana;
		liftTime = 0;
		Phase = ExpeditionPhase.Ascent;
		note = "Subindo para o próximo andar…";
		Refresh();
	}

	/// <summary>Sincroniza o piso e a barra de progresso e aplica a recompensa apenas na chegada.</summary>
	private void UpdateAscent(double delta)
	{
		liftTime += delta;
		float progress = (float)Math.Clamp(liftTime / LiftDuration, 0, 1);
		Hud.Panel.SetProgress(progress);
		float t = Mathf.Clamp((progress - 0.16f) / 0.84f, 0, 1);
		Board.Ascent = t * t * t * (t * (6 * t - 15) + 10);
		Board.ArrivalShade = Mathf.SmoothStep(0.86f, 1, progress);
		if (progress < 1) return;
		note = Run.Advance(manaReward);
		Board.Ascent = 0;
		Board.UpdateFloor();
		Phase = ExpeditionPhase.Preparation;
		Refresh();
	}

	/// <summary>Inicia uma nova expedição na mesma cena e limpa a seleção e a mensagem da tentativa anterior.</summary>
	public void Restart()
	{
		BeginRun();
		Board.Interaction.ClearDrag();
		Inspected = null;
		Phase = ExpeditionPhase.Preparation;
		losses = 0;
		note = "Uma nova expedição começa.";
		Hud.ResetPage();
		Refresh();
	}
}
