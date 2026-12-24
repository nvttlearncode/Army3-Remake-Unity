using System;

namespace ArmyRemake.Core
{
    public readonly struct AimSolution
    {
        public readonly float AngleDegrees;
        public readonly float Power;
        public readonly float MissDistance;

        public AimSolution(float angleDegrees, float power, float missDistance)
        {
            AngleDegrees = angleDegrees;
            Power = power;
            MissDistance = missDistance;
        }
    }

    public static class BotAimSolver
    {
        public static AimSolution FindBest(
            WeaponDefinition weapon,
            Float2 origin,
            Float2 target,
            Float2 wind,
            int facing,
            float fixedStep = 1f / 60f)
        {
            AimSolution best = new(45f, 0.5f, float.MaxValue);
            int direction = facing >= 0 ? 1 : -1;
            for (int angle = 18; angle <= 78; angle += 2)
            for (int powerStep = 20; powerStep <= 100; powerStep += 2)
            {
                float worldAngle = direction > 0 ? angle : 180f - angle;
                float power = powerStep / 100f;
                var motion = new ProjectileMotion(weapon, origin, worldAngle, power, wind);
                float miss = float.MaxValue;
                while (motion.ElapsedSeconds < 8f)
                {
                    motion.Step(fixedStep);
                    float distance = Float2.Distance(motion.Position, target);
                    if (distance < miss) miss = distance;
                    if (motion.Position.Y < target.Y - 4f || MathF.Abs(motion.Position.X - origin.X) > 40f)
                        break;
                }
                if (miss < best.MissDistance) best = new AimSolution(worldAngle, power, miss);
            }
            return best;
        }
    }
}
