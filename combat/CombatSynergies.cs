internal sealed class CombatSynergies
{
	internal const int Threshold = 2;
	internal const string Human = "Human";
	internal const string Warrior = "Warrior";
	internal const string Mage = "Mage";
	internal const int HumanMaxHealthBonus = 30;
	internal const double WarriorAttackMultiplier = 1.15;
	internal const double MagePowerMultiplier = 1.25;
	private readonly List<CreatureState> humans = [];
	private readonly List<CreatureState> warriors = [];
	private readonly List<CreatureState> mages = [];

	public bool Started { get; private set; }
	public bool HumanActive => humans.Count != 0;
	public bool WarriorActive => warriors.Count != 0;
	public bool MageActive => mages.Count != 0;

	/// <summary>Fixa os efeitos para os integrantes vivos da formação até o resultado do combate.</summary>
	public void Begin(IReadOnlyList<CreatureState> army, IReadOnlyDictionary<string, int> races,
		IReadOnlyDictionary<string, int> classes)
	{
		if (Started)
			return;
		Started = true;

		bool humanActive = races.GetValueOrDefault(Human) >= Threshold;
		bool warriorActive = classes.GetValueOrDefault(Warrior) >= Threshold;
		bool mageActive = classes.GetValueOrDefault(Mage) >= Threshold;
		foreach (var unit in army)
		{
			if (!unit.IsAlive || unit.IsEnemy)
				continue;
			if (humanActive && unit.Definition.Race == Human)
			{
				unit.MaxHealth += HumanMaxHealthBonus;
				humans.Add(unit);
			}
			if (warriorActive && unit.Definition.ClassName == Warrior)
			{
				unit.AttackMultiplier = WarriorAttackMultiplier;
				warriors.Add(unit);
			}
			if (mageActive && unit.Definition.ClassName == Mage)
			{
				unit.PowerMultiplier = MagePowerMultiplier;
				mages.Add(unit);
			}
		}
	}

	public void Clear()
	{
		foreach (var unit in humans)
		{
			unit.MaxHealth -= HumanMaxHealthBonus;
			unit.Health = Math.Min(unit.Health, unit.MaxHealth);
		}
		foreach (var unit in warriors)
			unit.AttackMultiplier = 1;
		foreach (var unit in mages)
			unit.PowerMultiplier = 1;
		humans.Clear();
		warriors.Clear();
		mages.Clear();
		Started = false;
	}
}
