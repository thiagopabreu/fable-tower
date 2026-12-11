/// <summary>
/// Tetos de acúmulo dos efeitos das Runas, num único lugar. Todos os valores são HIPÓTESES a simular (decisões 085 e 086).
/// </summary>
internal static class CombatCaps
{
	/// <summary>Fator efetivo mínimo da lentidão (produto das instâncias). Sem limite de instâncias (decisão 085).</summary>
	public const double MinSlowFactor = 0.5;
	/// <summary>Máximo de instâncias de escudo simultâneas por alvo (decisão 086).</summary>
	public const int MaxShieldInstances = 2;
	/// <summary>Máximo de escudo total por alvo (decisão 086).</summary>
	public const double MaxShieldTotal = 30;
	/// <summary>Folga de ponto flutuante para o teto de escudo valer de forma inclusiva.</summary>
	public const double CapTolerance = 1e-9;
}

/// <summary>Resultado da consulta de escudo. Qualquer valor diferente de <see cref="Allowed"/> bloqueia a conjuração sem gastar mana nem carta.</summary>
public enum ShieldCheck
{
	Allowed,
	/// <summary>Alvo nulo ou morto, ou quantidade não positiva ou não finita.</summary>
	Invalid,
	/// <summary>Já há o máximo de instâncias de escudo no alvo. A interface exibe "no teto".</summary>
	AtInstanceCap,
	/// <summary>O total de escudo ultrapassaria o máximo. A interface exibe "no teto".</summary>
	AtTotalCap
}

/// <summary>
/// Efeitos temporários de combate de uma criatura (escudo e lentidão das Runas). Modelo determinístico: cada aplicação é uma
/// instância independente (decisão 074, efeitos acumulam e não renovam), que expira sozinha após a duração em segundos simulados.
/// </summary>
internal sealed class CombatEffects
{
	private const double TickTolerance = 1e-9;
	private readonly List<Instance> shields = [];
	private readonly List<Instance> slows = [];

	/// <summary>Soma da quantidade restante de todos os escudos ativos.</summary>
	public double ShieldAmount
	{
		get
		{
			double total = 0;
			foreach (var shield in shields)
				total += shield.Value;
			return total;
		}
	}

	/// <summary>Quantidade de instâncias de escudo ativas.</summary>
	public int ShieldInstances => shields.Count;

	/// <summary>
	/// Produto dos fatores das lentidões ativas, limitado a <see cref="CombatCaps.MinSlowFactor"/> (decisão 085).
	/// Exatamente 1 quando não há lentidão, para não alterar os cálculos.
	/// </summary>
	public double SlowFactor => Math.Max(CombatCaps.MinSlowFactor, RawSlowFactor);

	/// <summary>Verdadeiro quando o produto das lentidões já alcança o piso: novas lentidões não reduzem mais a velocidade.</summary>
	public bool SlowAtCap => RawSlowFactor <= CombatCaps.MinSlowFactor;

	/// <summary>Verdadeiro quando não cabe mais escudo no alvo (instâncias ou total no teto). Leitura para a barra do alvo.</summary>
	public bool ShieldAtCap =>
		shields.Count >= CombatCaps.MaxShieldInstances || ShieldAmount >= CombatCaps.MaxShieldTotal - CombatCaps.CapTolerance;

	private double RawSlowFactor
	{
		get
		{
			double factor = 1;
			foreach (var slow in slows)
				factor *= slow.Value;
			return factor;
		}
	}

	public bool IsEmpty => shields.Count == 0 && slows.Count == 0;

	/// <summary>Consulta pura (sem alterar estado) dos tetos de escudo para a quantidade informada.</summary>
	public ShieldCheck CheckShield(double amount)
	{
		if (!double.IsFinite(amount) || amount <= 0)
			return ShieldCheck.Invalid;
		if (shields.Count >= CombatCaps.MaxShieldInstances)
			return ShieldCheck.AtInstanceCap;
		return ShieldAmount + amount > CombatCaps.MaxShieldTotal + CombatCaps.CapTolerance ? ShieldCheck.AtTotalCap : ShieldCheck.Allowed;
	}

	public void AddShield(double amount, double duration) => shields.Add(new Instance { Value = amount, TimeLeft = duration });

	public void AddSlow(double factor, double duration) => slows.Add(new Instance { Value = factor, TimeLeft = duration });

	/// <summary>Consome os escudos na ordem de aplicação e devolve o dano que sobrou para a vida.</summary>
	public double Absorb(double damage)
	{
		for (int i = 0; i < shields.Count && damage > 0; i++)
		{
			var shield = shields[i];
			double absorbed = Math.Min(shield.Value, damage);
			shield.Value -= absorbed;
			damage -= absorbed;
			if (shield.Value <= 0)
				shields.RemoveAt(i--);
		}
		return damage;
	}

	/// <summary>Decrementa o tempo de cada instância e remove as expiradas.</summary>
	public void Advance(double dt)
	{
		Expire(shields, dt);
		Expire(slows, dt);
	}

	public void Clear()
	{
		shields.Clear();
		slows.Clear();
	}

	private static void Expire(List<Instance> instances, double dt)
	{
		for (int i = instances.Count - 1; i >= 0; i--)
		{
			instances[i].TimeLeft -= dt;
			if (instances[i].TimeLeft <= TickTolerance)
				instances.RemoveAt(i);
		}
	}

	private sealed class Instance
	{
		/// <summary>Quantidade restante (escudo) ou fator de velocidade (lentidão).</summary>
		public double Value;
		public double TimeLeft;
	}
}
