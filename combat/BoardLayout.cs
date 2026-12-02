using Godot;

public sealed class BoardLayout
{
	private readonly Rect2 bounds;
	public Vector2I Size { get; }
	public int FrontRow { get; }
	public IReadOnlyList<Vector2> AlliedCells { get; }
	public IReadOnlyList<Vector2> EnemySpawnCells { get; }
	public int AlliedCapacity => AlliedCells.Count;
	public Vector2 Center => ((Vector2)Size - Vector2.One) / 2;

	/// <summary>Valida e fixa a grade da partida, com a ordem das casas aliadas usada para as invocações.</summary>
	public BoardLayout(GameRules rules)
	{
		Size = rules.BoardSize;
		if (Size.X < 1 || rules.AlliedRows < 1 || rules.AlliedRows >= Size.Y)
			throw new ArgumentException("Board size must leave at least one allied row and one enemy row.");
		bounds = new Rect2(Vector2.Zero, Size);
		FrontRow = Size.Y - rules.AlliedRows;
		var cells = new List<Vector2>();
		for (int y = FrontRow; y < Size.Y; y++)
			for (int x = 0; x < Size.X; x++)
				cells.Add(new Vector2(x, y));
		AlliedCells = cells.AsReadOnly();

		var spawns = rules.EnemySpawnCells;
		if (spawns.Length == 0 || spawns.Distinct().Count() != spawns.Length ||
			spawns.Any(cell => !Contains(cell) || cell.Y >= FrontRow))
			throw new ArgumentException("Enemy spawn cells must be unique and inside the enemy rows.");
		EnemySpawnCells = Array.AsReadOnly(spawns.ToArray());
	}

	public bool Contains(Vector2 cell) => cell == cell.Round() && bounds.HasPoint(cell);

	public bool IsAlliedCell(Vector2 cell) => cell.Y >= FrontRow && Contains(cell);

	/// <summary>Ajusta o marcador inicial para a casa aliada mais próxima dentro da grade.</summary>
	public Vector2 ClampToFormation(Vector2 cell) => cell.Round().Clamp(
		new Vector2(0, FrontRow), (Vector2)Size - Vector2.One);
}
