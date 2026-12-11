/// <summary>Resultado de uma ação do jogador sobre a expedição. Uma ação rejeitada não altera o estado nem gasta recursos.</summary>
public readonly record struct ActionResult(bool Ok, string Message)
{
	public static ActionResult Success(string message) => new(true, message);
	public static ActionResult Fail(string message) => new(false, message);
}
