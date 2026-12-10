using Godot;

internal sealed class CreatureAnimationPlayback(CreatureVisuals visuals, double startTime)
{
	private static readonly StringName Idle = new("idle");
	private static readonly StringName Run = new("run");
	private static readonly StringName BasicAttack = new("basic_attack");
	private static readonly StringName SpecialAttack = new("special_attack");
	private static readonly StringName Hit = new("hit");
	private static readonly StringName Death = new("death");
	private static readonly StringName[] Clips = [Idle, Run, BasicAttack, SpecialAttack, Hit, Death];
	private readonly SpriteFrames frames = visuals.Frames;
	private readonly double hitDuration = ClipDuration(visuals.Frames, Hit);
	private readonly double idleDuration = ClipDuration(visuals.Frames, Idle);
	private readonly double runDuration = ClipDuration(visuals.Frames, Run);
	private readonly double idleSince = startTime;
	private double movingSince = startTime;
	private double hitSince = double.NegativeInfinity;
	private double deathSince = double.PositiveInfinity;
	private int observedDamage;
	private bool moving;
	private bool queuedHit;

	public static void Validate(CreatureDefinition definition)
	{
		var visuals = definition.Visuals;
		var frames = visuals.Frames;
		if (visuals.Portrait == null || frames == null ||
			!visuals.Pivot.IsFinite() || visuals.Pivot.X < 0 || visuals.Pivot.Y < 0 ||
			visuals.Pivot.X >= CreatureDefinition.AtlasCellSize || visuals.Pivot.Y >= CreatureDefinition.AtlasCellSize)
			throw new InvalidOperationException($"Invalid visual profile for '{definition.SpeciesId}'.");

		foreach (var clip in Clips)
		{
			var loopMode = clip == Idle || clip == Run ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None;
			if (!frames.HasAnimation(clip) || frames.GetFrameCount(clip) == 0 ||
				frames.GetAnimationLoopMode(clip) != loopMode ||
				frames.GetAnimationSpeed(clip) <= 0)
				throw new InvalidOperationException($"Invalid animation '{clip}' for '{definition.SpeciesId}'.");
			for (int i = 0; i < frames.GetFrameCount(clip); i++)
				if (frames.GetFrameTexture(clip, i) == null || frames.GetFrameDuration(clip, i) <= 0)
					throw new InvalidOperationException($"Invalid animation frame {i} in '{clip}' for '{definition.SpeciesId}'.");
		}

		if (definition.TimedAttack is { } attack &&
			(!MatchesAttackTiming(frames, BasicAttack, attack.BasicContact, attack.BasicDuration) ||
			!MatchesAttackTiming(frames, SpecialAttack, attack.SpecialContact, attack.SpecialDuration)))
			throw new InvalidOperationException($"Attack timing does not match animations for '{definition.SpeciesId}'.");
	}

	private static bool MatchesAttackTiming(SpriteFrames frames, StringName clip, double contact, double duration)
	{
		const double tolerance = 1e-6;
		double elapsed = 0;
		bool contactOnFrame = false;
		for (int i = 0; i < frames.GetFrameCount(clip); i++)
		{
			contactOnFrame |= Math.Abs(elapsed - contact) < tolerance;
			elapsed += FrameDuration(frames, clip, i);
		}
		return contactOnFrame && Math.Abs(elapsed - duration) < tolerance;
	}

	public void Observe(CreatureState unit, double clock, double afterBattle, bool inCombat)
	{
		if (!unit.IsAlive)
		{
			deathSince = Math.Min(deathSince, clock);
			return;
		}
		bool nowMoving = inCombat && unit.IsMoving;
		if (moving != nowMoving)
		{
			moving = nowMoving;
			movingSince = clock;
		}
		if (observedDamage != unit.DamageVersion)
		{
			observedDamage = unit.DamageVersion;
			queuedHit = true;
		}
		if (queuedHit && !IsPlayingAttack(unit, afterBattle, out _))
		{
			hitSince = clock;
			queuedHit = false;
		}
	}

	public Texture2D TextureFor(CreatureState unit, double clock, double afterBattle)
	{
		if (!unit.IsAlive)
			return FrameAt(Death, clock - deathSince);
		if (IsPlayingAttack(unit, afterBattle, out double elapsed))
			return FrameAt(unit.Attack.IsSpecial ? SpecialAttack : BasicAttack, elapsed);
		if (clock - hitSince < hitDuration)
			return FrameAt(Hit, clock - hitSince);
		return moving ? FrameAt(Run, (clock - movingSince) % runDuration) :
			FrameAt(Idle, (clock - idleSince) % idleDuration);
	}

	private static bool IsPlayingAttack(CreatureState unit, double afterBattle, out double elapsed)
	{
		elapsed = 0;
		if (unit.Attack is not { } attack)
			return false;
		elapsed = attack.Elapsed + afterBattle;
		return elapsed < (attack.IsSpecial ? unit.Definition.TimedAttack.SpecialDuration :
			unit.Definition.TimedAttack.BasicDuration);
	}

	private Texture2D FrameAt(StringName clip, double elapsed)
	{
		int last = frames.GetFrameCount(clip) - 1;
		for (int frame = 0; frame < last; frame++)
		{
			elapsed -= FrameDuration(frames, clip, frame);
			if (elapsed < -1e-7)
				return frames.GetFrameTexture(clip, frame);
		}
		return frames.GetFrameTexture(clip, last);
	}

	private static double ClipDuration(SpriteFrames frames, StringName clip)
	{
		double duration = 0;
		for (int frame = 0; frame < frames.GetFrameCount(clip); frame++)
			duration += FrameDuration(frames, clip, frame);
		return duration;
	}

	private static double FrameDuration(SpriteFrames frames, StringName clip, int frame) =>
		frames.GetFrameDuration(clip, frame) / frames.GetAnimationSpeed(clip);
}
