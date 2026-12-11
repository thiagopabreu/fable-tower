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
	/// <summary>Sobe só quando sobra dano para a vida (golpe não totalmente absorvido). NÃO use para decidir o acerto na apresentação (decisão 089).</summary>
	internal int DamageVersion { get; set; }
	/// <summary>Sobe em QUALQUER golpe que alcança a criatura, inclusive o totalmente absorvido pelo escudo. É o indicador de acerto da apresentação (decisão 089).</summary>
	public int HitVersion { get; internal set; }
	/// <summary>Sobe quando o escudo absorveu parte ou todo o golpe. Distingue o feedback de absorção (decisão 089).</summary>
	public int AbsorbedVersion { get; internal set; }
	/// <summary>Escudos e lentidões temporários. Limpos ao reiniciar a simulação; não são estado persistente.</summary>
	internal CombatEffects Effects { get; } = new();
	/// <summary>Quantidade total de escudo ativa (leitura para a interface).</summary>
	public double ShieldAmount => Effects.ShieldAmount;
	/// <summary>Instâncias de escudo ativas.</summary>
	public int ShieldInstances => Effects.ShieldInstances;
	/// <summary>Fator de velocidade de movimento e ataque, já limitado pelo piso (1 sem lentidão; nunca abaixo de 0,5).</summary>
	public double SlowFactor => Effects.SlowFactor;
	/// <summary>Indicador "no teto" do escudo para a barra do alvo (decisão 086).</summary>
	public bool ShieldAtCap => Effects.ShieldAtCap;
	/// <summary>Indicador "no teto" da lentidão para a barra do alvo (decisão 085).</summary>
	public bool SlowAtCap => Effects.SlowAtCap;
	/// <summary>Vida máxima somada pelos artefatos no combate atual. Campo separado do das sinergias para cada Clear desfazer só o seu.</summary>
	internal int ArtifactMaxHealth { get; set; }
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
