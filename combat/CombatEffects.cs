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

	/// <summary>Produto dos fatores das lentidões ativas. Exatamente 1 quando não há lentidão, para não alterar os cálculos.</summary>
	public double SlowFactor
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
