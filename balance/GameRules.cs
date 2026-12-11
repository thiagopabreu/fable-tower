using Godot;

[GlobalClass]
public partial class GameRules : Resource
{
	[ExportGroup("Economy")]
	[Export] public int StartingMana { get; set; }
	[Export] public int MaximumMana { get; set; }
	[Export] public int ManaPerFloor { get; set; }
	[Export] public int BonusMana { get; set; }
	/// <summary>Teto de moedas carregadas (hipótese; decisão 069).</summary>
	[Export] public int MaximumCoins { get; set; } = 10;

	[ExportGroup("Summoning")]
	/// <summary>Espécies entre as quais a seed sorteia a criatura inicial, que fica fora do deck (decisões 072 e 079).</summary>
	[Export] public string[] OpeningPoolIds { get; set; } = [];
	/// <summary>Formação inicial fixa para cenários de QA. Quando não vazia, substitui o sorteio da seed.</summary>
	[Export] public string[] OpeningOverrideIds { get; set; } = [];
	/// <summary>Ids de cartas do deck inicial: espécies aliadas e Runas, com repetições (decisão 064).</summary>
	[Export] public string[] StartingDeck { get; set; } = [];
	/// <summary>Tamanho da mão, reposta até esse valor (decisão 064; 7 é hipótese).</summary>
	[Export] public int HandLimit { get; set; }

	[ExportGroup("Combat")]
	[Export] public int FinalFloor { get; set; }
	[Export] public double MovementSpeed { get; set; }
	[Export] public double FrontDamageReduction { get; set; }

	[ExportGroup("Board")]
	[Export] public Vector2I BoardSize { get; set; } = new(4, 4);
	[Export] public int AlliedRows { get; set; } = 2;
	[Export] public Vector2[] EnemySpawnCells { get; set; } = [];

	[ExportGroup("Synergies")]
	/// <summary>Catálogo de sinergias de composição, aplicado na ordem da lista.</summary>
	[Export] public Godot.Collections.Array<SynergyDefinition> Synergies { get; set; } = new();

	[ExportGroup("Runes")]
	/// <summary>Catálogo das Runas que podem aparecer no deck.</summary>
	[Export] public Godot.Collections.Array<RuneDefinition> Runes { get; set; } = new();

	[ExportGroup("Reward nodes")]
	/// <summary>Pesos do sorteio do nó de recompensa dos andares 1 a 9 (decisão 062; 40/30/30 é hipótese). Sem restrição de repetição.</summary>
	[Export] public int ChestWeight { get; set; } = 40;
	[Export] public int MerchantWeight { get; set; } = 30;
	[Export] public int BonusManaWeight { get; set; } = 30;
	/// <summary>Espécies aliadas que podem ser descobertas em baús (decisão 062).</summary>
	[Export] public string[] DiscoverableIds { get; set; } = [];
	/// <summary>Moedas do baú, sorteadas entre o mínimo e o máximo (hipótese 2 a 3).</summary>
	[Export] public int ChestMinCoins { get; set; } = 2;
	[Export] public int ChestMaxCoins { get; set; } = 3;
	/// <summary>Mana entregue pelo baú quando não há espécie elegível (hipótese).</summary>
	[Export] public int ChestFallbackMana { get; set; } = 2;
	/// <summary>Ids dos itens dos slots fixos do Mercador, na ordem de exibição (decisões 058 e 080).</summary>
	[Export] public string[] MerchantItemIds { get; set; } = [];
	/// <summary>Chance de cada inimigo morto soltar 1 moeda ao fim da vitória (hipótese 40%; decisão 069).</summary>
	[Export] public double LootChance { get; set; } = 0.4;
	/// <summary>Total de unidades de consumíveis carregadas (hipótese 4).</summary>
	[Export] public int MaximumConsumables { get; set; } = 4;

	[ExportGroup("Items")]
	/// <summary>Catálogo de artefatos e consumíveis do Mercador.</summary>
	[Export] public Godot.Collections.Array<ItemDefinition> Items { get; set; } = new();
}
