using System.Globalization;
using Godot;

public partial class ExpeditionController : Control
{
	[Export] public Arena Board { get; set; }
	[Export] public ExpeditionHud Hud { get; set; }
	[ExportGroup("Balance")]
	[Export] public GameRules Rules { get; set; }
	[Export] public CreatureRoster Allies { get; set; }
	[Export] public EnemyRoster Enemies { get; set; }
	/// <summary>Seed da run, inteiro não negativo. -1 sorteia uma seed nova a cada run; outros negativos são rejeitados.</summary>
	[ExportGroup("Reproducibility")]
	[Export] public long ExpeditionSeed { get; set; } = -1;
	public ExpeditionRun Run { get; private set; }
	public ExpeditionPhase Phase { get; private set; } = ExpeditionPhase.Preparation;
	public CreatureState Inspected { get; private set; }
	private const double LiftDuration = 2.2;
	private double liftTime;
	private int losses;
	/// <summary>Posição da Runa em mira, ou -1. Enquanto mira, o combate não recebe tempo: a pausa de decisão é só apresentação.</summary>
	private int aimingSlot = -1;
	private int inspectedRuneSlot = -1;
	private string aimingItem;
	private string note = "Drag allies to arrange your formation.";

	public override void _Ready()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		BeginRun();
		Hud.PresentSeedChoice(ExpeditionSeed);
		Refresh();
	}

	/// <summary>Cria a expedição com os Resources do Inspetor e posiciona o primeiro aliado no marcador da arena.</summary>
	private void BeginRun()
	{
		long? seed = ExpeditionSeed == -1 ? null : ExpeditionSeed;
		Run = new ExpeditionRun(Rules, Allies, Enemies, seed, Board.CellAt(Board.StartingCell.Position));
		Board.ValidateAssets(Run);
		Board.Run = Run;
		GD.Print($"Expedition seed: {Run.Seed.ToString(CultureInfo.InvariantCulture)}");
	}

	/// <summary>Apresenta a fase e os dados da partida na arena e na HUD sem recalcular o layout editado.</summary>
	public void Refresh()
	{
		Board.Phase = Phase;
		Hud.Present(Run, Board, Phase, Inspected, note, losses, aimingSlot, inspectedRuneSlot, aimingItem != null);
	}

	/// <summary>Abre a ficha da criatura selecionada. Um valor nulo fecha a ficha.</summary>
	public void Inspect(CreatureState unit)
	{
		if (Board.Interaction.Aiming) return;
		inspectedRuneSlot = -1;
		Inspected = unit;
		Refresh();
	}

	public void InspectRune(int slot)
	{
		if (Board.Interaction.Aiming || slot < 0 || slot >= Run.Hand.Count || !Run.Hand[slot].IsRune) return;
		Inspected = null;
		inspectedRuneSlot = slot;
		Refresh();
	}

	/// <summary>Cancela a mira sem custo e fecha a ficha aberta.</summary>
	private void CloseInspection()
	{
		if (Board.Interaction.Aiming) note = "Target selection cancelled.";
		CancelAim();
		Inspected = null;
		inspectedRuneSlot = -1;
		Refresh();
	}

	private void CancelAim()
	{
		aimingSlot = -1;
		aimingItem = null;
		Board.Interaction.ClearAim();
	}

	/// <summary>Encaminha o destino do arraste à formação e informa ao jogador quando a peça muda de casa.</summary>
	private void PlaceUnit(CreatureState unit, Vector2 cell)
	{
		if (Phase != ExpeditionPhase.Preparation) return;
		if (Run.TryPlaceAlly(unit, cell)) note = "Formation updated.";
		Refresh();
	}

	/// <summary>Encerra a preparação e habilita a simulação de combate.</summary>
	public void StartBattle()
	{
		if (Phase != ExpeditionPhase.Preparation) return;
		CancelAim();
		Inspected = null;
		inspectedRuneSlot = -1;
		Run.BeginCombat();
		Phase = ExpeditionPhase.Combat;
		note = "Combat is automatic. Click a creature to inspect it.";
		Refresh();
	}

	/// <summary>
	/// Joga a carta da mão. Criaturas são invocadas na preparação. Uma Runa com alvos em campo entra em mira (a conjuração só
	/// acontece ao escolher o alvo); sem nenhum alvo válido ela é conjurada e perdida, como manda a decisão 076.
	/// </summary>
	public void PlayCard(int index)
	{
		if (Phase is not (ExpeditionPhase.Preparation or ExpeditionPhase.Combat) || index < 0 || index >= Run.Hand.Count) return;
		var card = Run.Hand[index];
		if (!card.IsRune && Phase != ExpeditionPhase.Preparation) return;
		CancelAim();
		Inspected = null;
		inspectedRuneSlot = -1;
		if (!card.IsRune)
			note = Run.PlayCreature(index).Message;
		else if (Run.Mana < card.ManaCost)
			note = "Not enough mana to cast this Rune.";
		else if (Run.ValidTargets(index) is { Count: > 0 } targets)
		{
			aimingSlot = index;
			Board.Interaction.BeginAim(targets, card.Rune);
			note = $"Choose a target for {card.DisplayName}. Esc cancels.";
		}
		else
			note = Run.CastRune(index, null).Message;
		Refresh();
	}

	public void AimConsumable(string itemId)
	{
		if (Phase is not (ExpeditionPhase.Preparation or ExpeditionPhase.Reward)) return;
		var item = Rules.Items.FirstOrDefault(item => item.Id == itemId && item.Kind == ItemKind.Consumable);
		if (item == null || Run.Inventory.ConsumableCount(itemId) == 0) return;
		CancelAim();
		Inspected = null;
		inspectedRuneSlot = -1;
		var targets = Run.Army.Where(unit => item.HealBlocker(unit, inCombat: false) == null).ToArray();
		if (targets.Length == 0)
			note = "No living ally needs healing.";
		else
		{
			aimingItem = itemId;
			Board.Interaction.BeginAim(targets);
			note = $"Choose an injured ally for {item.DisplayName}. Esc cancels.";
		}
		Refresh();
	}

	/// <summary>Confirma a ação em mira. Um alvo inválido é rejeitado sem custo e a mira continua.</summary>
	public void PickTarget(CreatureState unit)
	{
		if (!Board.Interaction.Aiming) return;
		var result = aimingItem != null ? Run.UseConsumable(aimingItem, unit) : Run.CastRune(aimingSlot, unit);
		note = result.Message;
		if (result.Ok) CancelAim();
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
		if (Phase != ExpeditionPhase.Combat || aimingSlot >= 0) return;
		bool finished = Run.AdvanceCombat(delta);
		Hud.UpdateCombat(Inspected);
		if (!finished) return;
		Board.EndBattle();
		if (Run.CombatStalemate)
		{
			Board.Interaction.ClearDrag();
			Inspected = null;
			losses = 0;
			Phase = ExpeditionPhase.Stalemate;
			note = "Combat reached its 3,600-tick limit. Restart the expedition to try again.";
			Refresh();
			return;
		}
		bool survivors = Run.Army.Any(unit => unit.IsAlive);
		inspectedRuneSlot = -1;
		losses = Run.Settle();
		Board.Interaction.ClearDrag();
		Inspected = null;
		Phase = !survivors ? ExpeditionPhase.Defeat :
			Run.Floor == Run.Map.FinalFloor ? ExpeditionPhase.Victory : ExpeditionPhase.Reward;
		note = losses == 0 ? "All your creatures survived." : "Your deck is unchanged.";
		Refresh();
	}

	public void OpenNode(int floor, int lane)
	{
		if (Phase == ExpeditionPhase.Reward && aimingItem == null)
			PresentRewardAction(Run.OpenNode(floor, lane));
	}

	public void ClaimReward()
	{
		if (Phase != ExpeditionPhase.Reward) return;
		switch (Run.CurrentNode?.Kind)
		{
			case NodeKind.Chest:
				PresentRewardAction(Run.ClaimChest());
				break;
			case NodeKind.BonusMana:
				PresentRewardAction(Run.ClaimBonusMana());
				break;
		}
	}

	public void BuyItem(int slot)
	{
		if (Phase == ExpeditionPhase.Reward) PresentRewardAction(Run.BuyItem(slot));
	}

	public void LeaveMerchant()
	{
		if (Phase == ExpeditionPhase.Reward) PresentRewardAction(Run.Leave());
	}

	private void PresentRewardAction(ActionResult result)
	{
		if (result.Ok) CancelAim();
		note = result.Message;
		Refresh();
	}

	/// <summary>Inicia a subida após resolver o nó do andar.</summary>
	public void Ascend()
	{
		if (Phase != ExpeditionPhase.Reward || Run.CurrentNode?.State != NodeState.Resolved) return;
		Board.Interaction.ClearDrag();
		CancelAim();
		Inspected = null;
		liftTime = 0;
		Phase = ExpeditionPhase.Ascent;
		note = "Ascending to the next floor…";
		Refresh();
	}

	/// <summary>Sincroniza o piso e a barra de progresso e aplica a renda de subida na chegada.</summary>
	private void UpdateAscent(double delta)
	{
		liftTime += delta;
		float progress = (float)Math.Clamp(liftTime / LiftDuration, 0, 1);
		Hud.Panel.SetProgress(progress);
		float t = Mathf.Clamp((progress - 0.16f) / 0.84f, 0, 1);
		Board.Ascent = t * t * t * (t * (6 * t - 15) + 10);
		Board.ArrivalShade = Mathf.SmoothStep(0.86f, 1, progress);
		if (progress < 1) return;
		var advance = Run.Advance();
		note = advance.Message;
		Board.Ascent = 0;
		Board.UpdateFloor();
		Phase = advance.Ok ? ExpeditionPhase.Preparation : ExpeditionPhase.Reward;
		Refresh();
	}

	/// <summary>Aplica a seed digitada e reinicia. Campo vazio retorna ao sorteio automático.</summary>
	public void RestartWithSeed(string text)
	{
		string input = text?.Trim() ?? string.Empty;
		long seed = -1;
		if (input.Length > 0 && !long.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out seed))
		{
			note = "Enter a non-negative integer seed or leave the field empty.";
			Refresh();
			return;
		}
		ExpeditionSeed = seed;
		Hud.PresentSeedChoice(seed);
		Restart();
	}

	/// <summary>Inicia uma nova expedição na mesma cena e limpa a seleção e a mensagem da tentativa anterior.</summary>
	public void Restart()
	{
		BeginRun();
		Board.Ascent = 0;
		Board.ArrivalShade = 0;
		Board.UpdateFloor();
		Board.Interaction.ClearDrag();
		CancelAim();
		Inspected = null;
		inspectedRuneSlot = -1;
		Phase = ExpeditionPhase.Preparation;
		losses = 0;
		note = "A new expedition begins.";
		Refresh();
	}
}
