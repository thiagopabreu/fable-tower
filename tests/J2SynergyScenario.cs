using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

public partial class J2SynergyScenario : Control
{
	private const int Threshold = 2;
	private const int HumanHealthBonus = 30;
	/// <summary>Vida extra de uma unidade do cenário, para verificar a vida proporcional com máximos diferentes.</summary>
	private const int ExtraHealth = 12;
	private const double WarriorDamageMultiplier = 1.15;

	public override void _Ready()
	{
		var report = GetNode<RichTextLabel>("Report");
		bool headless = DisplayServer.GetName() == "headless";
		var lines = new List<string> { "J2 synergy test scenario" };
		int exitCode = 0;
		try
		{
			CheckCasualtyPath(lines, loseWarrior: true);
			CheckCasualtyPath(lines, loseWarrior: false);
			lines.Add("PASS: J2 distinct species, recipients, damage, proportional HP and post-victory transition.");
		}
		catch (Exception error)
		{
			exitCode = 1;
			lines.Add($"FAIL: {error.Message}");
			GD.PushError(error.ToString());
		}

		report.Text = string.Join("\n", lines);
		GD.Print(report.Text);
		if (headless)
			GetTree().Quit(exitCode);
	}

	private static void CheckCasualtyPath(List<string> lines, bool loseWarrior)
	{
		var speciesA = MakeSpecies("A", "Human", "Warrior");
		var a1 = MakeUnit(speciesA, new Vector2(0, 2), extraHealth: ExtraHealth);
		var a2 = MakeUnit(speciesA, new Vector2(0, 3));
		a2.Health = 25;
		var b = MakeUnit(MakeSpecies("B", "Other", "Warrior"), new Vector2(3, 2));
		var c = MakeUnit(MakeSpecies("C", "Human", "Other"), new Vector2(3, 3));
		lines.Add($"\nSeparate combat path: {(loseWarrior ? "B" : "C")} falls");

		var scenario = new Scenario();
		scenario.Recruit(a1);
		scenario.Recruit(a2);
		CheckSignals(scenario, lines, "Preparation (A + A)", warriors: 1, humans: 1,
			warriorStatus: "inactive", humanStatus: "inactive");
		Require(Near(scenario.BasicDamage(a1), 20) && Near(scenario.BasicDamage(a2), 20),
			"Duplicate Warriors alone must keep their base attack.");
		CheckHealth(a1, 56, 112);
		CheckHealth(a2, 25, 100);

		scenario.Recruit(b);
		scenario.Recruit(c);
		Require(a1.Position.DistanceTo(b.Position) > 1.5f && a2.Position.DistanceTo(b.Position) > 1.5f &&
			a1.Position.DistanceTo(c.Position) > 1.5f && a2.Position.DistanceTo(c.Position) > 1.5f,
			"Place the distinct species outside the J1 proximity radius.");
		CheckSignals(scenario, lines, "Preparation (A + A + B + C)", warriors: 2, humans: 2,
			warriorStatus: "active", humanStatus: "active");
		foreach (var warrior in new[] { a1, a2, b })
		{
			Require(Near(scenario.BasicDamage(warrior), 23), "Every Warrior must deal 20 × 1.15 basic damage.");
			Require(Near(scenario.SkillDamage(warrior, 10, 75), 28.75),
				"Every Warrior skill must use (10 + 75% of base attack 20) × 1.15.");
		}
		Require(Near(scenario.BasicDamage(c), 20) && Near(scenario.SkillDamage(c, 10, 75), 25),
			"The non-Warrior must keep its base basic and skill damage.");
		CheckHealth(a1, 71, 142);
		CheckHealth(a2, 32.5, 130);
		CheckHealth(b, 50, 100);
		CheckHealth(c, 65, 130);

		scenario.BeginCombat();
		CheckSignals(scenario, lines, "Combat before casualty", warriors: 2, humans: 2,
			warriorStatus: "active", humanStatus: "active");
		scenario.RecordCasualty(loseWarrior ? b : c);
		int warriors = loseWarrior ? 1 : 2;
		int humans = loseWarrior ? 2 : 1;
		string warriorBeforeAscent = loseWarrior ? "active until next floor" : "active";
		string humanBeforeAscent = loseWarrior ? "active" : "active until next floor";
		CheckSignals(scenario, lines, "Combat after casualty", warriors, humans,
			warriorBeforeAscent, humanBeforeAscent);
		Require(Near(scenario.BasicDamage(a1), 23), "Warrior damage must persist during combat.");
		CheckHealth(a1, 71, 142);
		CheckHealth(a2, 32.5, 130);

		scenario.RecordVictory();
		CheckSignals(scenario, lines, "Victory before ascent", warriors, humans,
			warriorBeforeAscent, humanBeforeAscent);
		Require(scenario.Floor == 1 && Near(scenario.BasicDamage(a1), 23), "Victory alone must keep the combat effects.");
		CheckHealth(a1, 71, 142);
		CheckHealth(a2, 32.5, 130);
		scenario.AdvanceAfterVictory();
		Require(scenario.Floor == 2, "Ascent must move the scenario to the next floor.");
		CheckSignals(scenario, lines, $"Preparation on floor {scenario.Floor}", warriors, humans,
			loseWarrior ? "inactive" : "active", loseWarrior ? "active" : "inactive");
		Require(!((loseWarrior ? b : c).IsAlive), "Ascent must keep the deceased profile dead.");
		Require(Near(scenario.BasicDamage(a1), loseWarrior ? 20 : 23),
			"Ascent must retire Warrior damage only when Warrior lacks a distinct species.");
		CheckHealth(a1, loseWarrior ? 71 : 56, loseWarrior ? 142 : 112);
		CheckHealth(a2, loseWarrior ? 32.5 : 25, loseWarrior ? 130 : 100);
	}

	private static CreatureDefinition MakeSpecies(string id, string race, string className) => new()
	{
		SpeciesId = id, Race = race, ClassName = className, BaseHealth = 100, BaseDamage = 20
	};

	private static CreatureState MakeUnit(CreatureDefinition species, Vector2 position, int extraHealth = 0)
	{
		var unit = new CreatureState
		{
			Definition = species, Position = position, Damage = species.BaseDamage
		};
		unit.MaxHealth = species.BaseHealth + extraHealth;
		unit.Health = unit.MaxHealth / 2.0;
		return unit;
	}

	private static void CheckSignals(Scenario scenario, List<string> lines, string step, int warriors,
		int humans, string warriorStatus, string humanStatus)
	{
		string warriorSignal = scenario.WarriorSignal();
		string humanSignal = scenario.HumanSignal();
		Require(warriorSignal == $"Warrior | {warriors}/2 living species | {warriorStatus} | ×1.15 action damage | Recipients: Warriors",
			$"{step}: unexpected Warrior signal: {warriorSignal}");
		Require(humanSignal == $"Human | {humans}/2 living species | {humanStatus} | +30 maximum HP | Recipients: Humans",
			$"{step}: unexpected Human signal: {humanSignal}");
		lines.Add($"{step}\n  {warriorSignal}\n  {humanSignal}");
	}

	private static void CheckHealth(CreatureState unit, double current, int maximum) =>
		Require(Near(unit.Health, current) && unit.MaxHealth == maximum,
			$"{unit.Definition.SpeciesId}: expected {current}/{maximum} HP, got {unit.Health}/{unit.MaxHealth}.");

	private static bool Near(double value, double expected) => Math.Abs(value - expected) < 0.000001;

	private static void Require(bool condition, string message)
	{
		if (!condition)
			throw new InvalidOperationException(message);
	}

	private sealed class Scenario
	{
		private enum Phase { Preparation, Combat, Victory }

		private readonly List<CreatureState> allies = [];
		/// <summary>Vida máxima de cada aliado ao entrar, antes do bônus da sinergia.</summary>
		private readonly Dictionary<CreatureState, int> baseMaximum = [];
		private Phase phase;
		private bool warriorActive;
		private bool humanActive;
		public int Floor { get; private set; } = 1;

		private static bool IsWarrior(CreatureState unit) => unit.Definition.ClassName == "Warrior";
		private static bool IsHuman(CreatureState unit) => unit.Definition.Race == "Human";

		public void Recruit(CreatureState unit)
		{
			Require(phase == Phase.Preparation, "Recruitment requires preparation.");
			allies.Add(unit);
			baseMaximum[unit] = unit.MaxHealth;
			UpdateEffects();
		}

		public void BeginCombat()
		{
			Require(phase == Phase.Preparation, "Combat requires preparation.");
			phase = Phase.Combat;
		}

		public void RecordCasualty(CreatureState unit)
		{
			Require(phase == Phase.Combat && allies.Contains(unit) && unit.IsAlive, "Expected a living ally in combat.");
			unit.Health = 0;
			// Signals read the live counts, while active effects stay fixed for this fight.
		}

		public void RecordVictory()
		{
			Require(phase == Phase.Combat, "Victory requires combat.");
			phase = Phase.Victory;
		}

		public void AdvanceAfterVictory()
		{
			Require(phase == Phase.Victory, "Ascent requires victory.");
			Floor++;
			phase = Phase.Preparation;
			UpdateEffects();
		}

		public double BasicDamage(CreatureState unit) => ActionDamage(unit, unit.Damage);

		public double SkillDamage(CreatureState unit, double fixedDamage, double attackPercent) =>
			ActionDamage(unit, fixedDamage + attackPercent / 100 * unit.Damage);

		public string WarriorSignal() => Signal("Warrior", CountLivingSpecies(IsWarrior), warriorActive,
			FormattableString.Invariant($"×{WarriorDamageMultiplier} action damage"), "Warriors");

		public string HumanSignal() => Signal("Human", CountLivingSpecies(IsHuman), humanActive,
			$"+{HumanHealthBonus} maximum HP", "Humans");

		private double ActionDamage(CreatureState unit, double baseDamage) =>
			warriorActive && IsWarrior(unit) ? baseDamage * WarriorDamageMultiplier : baseDamage;

		private int CountLivingSpecies(Func<CreatureState, bool> qualifies) =>
			allies.Where(unit => unit.IsAlive && qualifies(unit)).Select(unit => unit.Definition.SpeciesId)
				.Distinct(StringComparer.Ordinal).Count();

		private void UpdateEffects()
		{
			warriorActive = CountLivingSpecies(IsWarrior) >= Threshold;
			humanActive = CountLivingSpecies(IsHuman) >= Threshold;
			foreach (var unit in allies.Where(unit => unit.IsAlive && IsHuman(unit)))
			{
				int newMaximum = baseMaximum[unit] + (humanActive ? HumanHealthBonus : 0);
				if (newMaximum == unit.MaxHealth)
					continue;

				double healthRatio = unit.Health / unit.MaxHealth;
				unit.MaxHealth = newMaximum;
				unit.Health = healthRatio * newMaximum;
			}
		}

		private static string Signal(string name, int count, bool active, string effect, string recipients)
		{
			string status = !active ? "inactive" : count < Threshold ? "active until next floor" : "active";
			return $"{name} | {count}/{Threshold} living species | {status} | {effect} | Recipients: {recipients}";
		}
	}
}
