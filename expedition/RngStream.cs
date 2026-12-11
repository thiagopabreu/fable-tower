/// <summary>
/// Fluxos de sorteio independentes da expedição. Os valores numéricos entram na derivação das seeds:
/// nunca renumere nem reutilize um valor, apenas acrescente novos.
/// </summary>
public enum RngStream
{
	Opening = 1,
	Encounter = 2,
	Deck = 3,
	Node = 4, // Identidade reservada ao sorteio de nó único anterior ao mapa.
	Chest = 5,
	Loot = 6,
	Merchant = 7,
	Cooldown = 8,
	Map = 9,
}
