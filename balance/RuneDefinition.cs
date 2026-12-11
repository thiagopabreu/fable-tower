using Godot;

public enum RuneEffect
{
	/// <summary>Dano direto de <see cref="RuneDefinition.Amount"/>, sem redução de linha de frente (decisão 083).</summary>
	DirectDamage,
	/// <summary>Escudo de <see cref="RuneDefinition.Amount"/> que expira após <see cref="RuneDefinition.Duration"/> segundos.</summary>
	Shield,
	/// <summary>Lentidão com fator <see cref="RuneDefinition.Amount"/> em (0, 1] por <see cref="RuneDefinition.Duration"/> segundos.</summary>
	Slow
}

public enum RuneTarget
{
	Enemy,
	Ally
}

/// <summary>
/// Carta de Runa (decisões 053 a 056, 068): magia universal e etérea. Todos os valores são hipóteses editáveis no Resource.
/// O id das Runas e o das espécies compartilham o espaço de nomes das cartas do deck, por isso nunca se repetem.
/// </summary>
[GlobalClass]
public partial class RuneDefinition : Resource
{
	[Export] public string Id { get; set; } = string.Empty;
	[Export] public string DisplayName { get; set; } = string.Empty;
	[Export] public int ManaCost { get; set; }
	[Export] public RuneEffect Effect { get; set; }
	[Export] public RuneTarget Target { get; set; }
	/// <summary>Dano, quantidade de escudo ou fator de velocidade, conforme <see cref="Effect"/>.</summary>
	[Export] public double Amount { get; set; }
	/// <summary>Segundos de duração do escudo ou da lentidão. Ignorado pelo dano direto.</summary>
	[Export] public double Duration { get; set; }
}
