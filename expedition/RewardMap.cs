/// <summary>Mapa fixo de recompensas da expedição (decisão 090).</summary>
public sealed class RewardMap
{
	public const int LaneCount = 3;
	public const int AnchorLane = LaneCount / 2;
	public int FinalFloor { get; }

	private readonly NodeKind[,] kinds;

	internal RewardMap(GameRules rules, long seed)
	{
		ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rules.FinalFloor, nameof(rules.FinalFloor));
		FinalFloor = rules.FinalFloor;
		kinds = new NodeKind[FinalFloor - 1, LaneCount];
		int merchantLimit = rules.ChestWeight + rules.MerchantWeight;
		int totalWeight = merchantLimit + rules.BonusManaWeight;
		var random = RunRandom.ForStream(seed, RngStream.Map);
		for (int row = 0; row < kinds.GetLength(0); row++)
		{
			for (int lane = 0; lane < LaneCount; lane++)
			{
				int roll = random.NextInt(totalWeight);
				kinds[row, lane] = roll < rules.ChestWeight ? NodeKind.Chest
					: roll < merchantLimit ? NodeKind.Merchant : NodeKind.BonusMana;
			}
		}
	}

	/// <summary>Tipo do nó disponível depois de vencer o andar informado.</summary>
	public NodeKind KindAt(int floor, int lane) => kinds[floor - 1, lane];

	/// <summary>Há uma ligação da posição informada até a faixa na camada imediatamente seguinte.</summary>
	public bool HasConnection(int floor, int lane, int nextLane)
	{
		if (floor < 0 || floor >= FinalFloor || lane < 0 || lane >= LaneCount ||
			nextLane < 0 || nextLane >= LaneCount)
			return false;
		if (floor == 0 && lane != AnchorLane)
			return false;
		if (floor == FinalFloor - 1)
			return nextLane == AnchorLane;
		return floor == 0 || Math.Abs(lane - nextLane) <= 1;
	}
}
