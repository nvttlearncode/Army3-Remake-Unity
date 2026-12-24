using System;
using System.Collections.Generic;

namespace ArmyRemake.Core
{
    public static class ProjectileSimulator
    {
        public static IReadOnlyList<Float2> Trace(
            WeaponDefinition weapon,
            Float2 origin,
            float angleDegrees,
            float normalizedPower,
            Float2 wind,
            float durationSeconds = 8f,
            float fixedStep = 1f / 60f)
        {
            if (durationSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(durationSeconds));
            if (fixedStep <= 0f) throw new ArgumentOutOfRangeException(nameof(fixedStep));

            var motion = new ProjectileMotion(weapon, origin, angleDegrees, normalizedPower, wind);
            var points = new List<Float2>((int)(durationSeconds / fixedStep) + 1) { origin };
            while (motion.ElapsedSeconds < durationSeconds)
            {
                motion.Step(fixedStep);
                points.Add(motion.Position);
            }
            return points;
        }
    }
}

