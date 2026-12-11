using Godot;

/// <summary>
/// Apresentação provisória do arqueiro: mira e flecha do disparo de Caçador, flecha do ataque comum e indicadores de prontidão.
/// Usa só primitivas de desenho e lê o estado da simulação sem alterá-lo.
/// </summary>
internal static class HunterShotOverlay
{
    private const double ArrowLinger = 0.06;
    /// <summary>Altura do tronco como fracao do sprite (0,3 de 80 px = os 24 px de antes); igual ao ponto de contato do VFX moderno.</summary>
    private const float ChestFraction = 0.3f;
    private static readonly Color Aim = new("ffd36a");
    private static readonly Color Shaft = new("f3e6c4");
    private static readonly Vector2[] ArrowHead = new Vector2[3];
    private static readonly Vector2[] Diamond = new Vector2[4];

    private static Vector2 Chest(Arena arena, CreatureState unit) =>
        ShotGeometry.BodyPoint(arena.Screen(unit.Position), unit.Definition, ChestFraction);

    /// <summary>
    /// Desenha após os projéteis de fogo e antes das barras de vida, que ficam em outra camada. A flecha primitiva é o fallback
    /// de quando o VFX moderno não está ativo (orçamento excedido ou perfil ausente); a mira (marca de garra) é do <see cref="HunterAim"/>.
    /// </summary>
    public static void Draw(Arena arena, ExpeditionRun run, ShotVfx shots = null, HunterAim aim = null)
    {
        var projectiles = run.Projectiles;
        for (int i = 0; i < projectiles.Count; i++)
            if (projectiles[i].Origin == ProjectileOrigin.HunterShot && shots?.HasModernHunter(projectiles[i].Id) != true)
                DrawArrowFallback(arena, projectiles[i]);
        if (arena.Phase != ExpeditionPhase.Combat)
            return;
        for (int i = 0; i < run.Army.Count; i++)
        {
            var unit = run.Army[i];
            DrawBasicArrow(arena, unit, shots);
            if (unit.IsAlive)
                DrawReadyIndicators(arena, unit);
        }
        if (aim != null)
        {
            for (int i = 0; i < run.Army.Count; i++)
                aim.DrawBody(arena, run.Army[i], arena.Clock, arena.ReducedMotion);
            for (int i = 0; i < run.Foes.Count; i++)
                aim.DrawBody(arena, run.Foes[i], arena.Clock, arena.ReducedMotion);
        }
        // A flecha de fallback do Disparo Preciso vale também para inimigos.
        for (int i = 0; i < run.Foes.Count; i++)
            DrawBasicArrow(arena, run.Foes[i], shots);
    }

    private static void DrawArrowFallback(Arena arena, PendingProjectile shot)
    {
        float progress = shot.Flight <= 0 ? 1 : Mathf.Clamp(1 - (float)(shot.TimeLeft / shot.Flight), 0, 1);
        DrawArrow(arena, Chest(arena, shot.Caster), Chest(arena, shot.Target), arena.ReducedMotion ? 1 : progress);
    }

    private static void DrawArrow(Arena arena, Vector2 from, Vector2 to, float progress)
    {
        var direction = to - from;
        if (direction.LengthSquared() < 1)
            return;
        direction = direction.Normalized();
        var head = from.Lerp(to, progress);
        var tail = head - direction * Math.Min(16, head.DistanceTo(from));
        arena.DrawLine(tail, head, Shaft, 2, true);
        var side = direction.Orthogonal() * 3;
        ArrowHead[0] = head + direction * 3;
        ArrowHead[1] = head - direction * 3 + side;
        ArrowHead[2] = head - direction * 3 - side;
        arena.DrawColoredPolygon(ArrowHead, Shaft);
    }

    /// <summary>A flecha do ataque comum e do Disparo Preciso é só visual e voa até o instante do contato.</summary>
    private static void DrawBasicArrow(Arena arena, CreatureState unit, ShotVfx shots)
    {
        if (unit.Definition.Visuals is not { DrawsArrow: true } || unit.Attack is not { Kind: not AttackKind.HunterShot } attack ||
            attack.Elapsed > attack.Contact + ArrowLinger)
            return;
        // O Disparo Preciso moderno substitui a flecha primitiva; o ataque comum e o fallback continuam com ela.
        if (attack.Kind == AttackKind.Ability && shots?.HasModernPrecise(unit) == true)
            return;
        var from = Chest(arena, unit);
        var to = Chest(arena, attack.Target);
        DrawArrow(arena, from, to, Mathf.Clamp((float)(attack.Elapsed / attack.Contact), 0, 1));
    }

    /// <summary>Anel do disparo de Caçador pendente e losango do Disparo Preciso pronto, acima da barra de vida.</summary>
    private static void DrawReadyIndicators(Arena arena, CreatureState unit)
    {
        var anchor = arena.Screen(unit.Position) + new Vector2(0, -Mathf.Round(unit.Definition.SpriteSize * 0.9f + 10) - 16);
        if (unit.Hunter is { Pending: true })
        {
            arena.DrawArc(anchor + new Vector2(-9, 0), 6, 0, Mathf.Tau, 20, Aim, 2, true);
            arena.DrawCircle(anchor + new Vector2(-9, 0), 2, Aim);
        }
        if (unit.Definition.Ability is { ShowsReadyIndicator: true, MaxMana: 0 } ability && unit.IsSpecialReady(ability))
        {
            var center = anchor + new Vector2(9, 0);
            Diamond[0] = center + Vector2.Up * 6;
            Diamond[1] = center + Vector2.Right * 5;
            Diamond[2] = center + Vector2.Down * 6;
            Diamond[3] = center + Vector2.Left * 5;
            arena.DrawColoredPolygon(Diamond, Aim);
        }
    }
}
