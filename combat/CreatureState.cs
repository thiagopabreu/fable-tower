using Godot;

public partial class CreatureState : RefCounted
{
	public CreatureDefinition Definition { get; internal set; }
	public bool IsEnemy { get; internal set; }
	/// <summary>Ataque: base do ataque básico e das habilidades físicas.</summary>
	public double Damage { get; internal set; }
	/// <summary>Poder: base das habilidades de Magia.</summary>
	public double Power { get; internal set; }
	/// <summary>Mana de combate atual. Só é usada por criaturas com <c>MaxMana</c> maior que zero.</summary>
	public int Mana { get; internal set; }
	public double AttackInterval { get; internal set; }
	public int MaxHealth { get; internal set; }
	public double Health { get; internal set; }
	public int Hits { get; internal set; }
	public double Cooldown { get; internal set; }
	public double Flash { get; internal set; }
	public Vector2 Home { get; internal set; }
	public Vector2 Position { get; internal set; }
	public Vector2 StepOrigin { get; internal set; }
	public Vector2 Destination { get; internal set; }
	public bool IsMoving { get; internal set; }

	internal int BasicHitsSinceSpecial { get; set; }
	internal TimedAttack Attack { get; set; }
	/// <summary>Disparo de Caçador do combate atual. Nulo fora da sinergia ou do combate.</summary>
	internal HunterShotState Hunter { get; set; }
	internal int DamageVersion { get; set; }
	/// <summary>Escudos e lentidões temporários. Limpos ao reiniciar a simulação; não são estado persistente.</summary>
	internal CombatEffects Effects { get; } = new();
	/// <summary>Quantidade total de escudo ativa (leitura para a interface).</summary>
	public double ShieldAmount => Effects.ShieldAmount;
	/// <summary>Fator de velocidade de movimento e ataque (1 sem lentidão; menor que 1 com lentidão).</summary>
	public double SlowFactor => Effects.SlowFactor;
	internal double AttackMultiplier { get; set; } = 1;
	internal double PowerMultiplier { get; set; } = 1;
	internal double EffectiveAttack => Damage * AttackMultiplier;
	internal double EffectivePower => Power * PowerMultiplier;
	internal bool UsesMana => Definition.Ability?.MaxMana > 0;

	/// <summary>Define se o próximo ataque cronometrado é a habilidade: mana cheia ou contagem de básicos atingida.</summary>
	internal bool IsSpecialReady(AbilityDefinition ability) =>
		UsesMana ? Mana >= ability.MaxMana : BasicHitsSinceSpecial >= ability.BasicHitsRequired;

	public bool IsAlive => Health > 0;
	public Vector2 ExpectedCell => IsMoving ? Destination : Position;
}
