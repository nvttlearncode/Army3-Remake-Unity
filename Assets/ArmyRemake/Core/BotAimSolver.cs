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

    /// <summary>Giới hạn ngắm dùng chung cho người chơi và bot.</summary>
    public static class AimLimits
    {
        public const float MinAngle = -10f;
        public const float MaxAngle = 82f;
        public const float MinPower = 0.12f;
    }

    public static class BotAimSolver
    {
        private const float SelfHitPenalty = 100f;

        public static AimSolution FindBest(
            WeaponDefinition weapon,
            Float2 origin,
            Float2 target,
            Float2 wind,
            int facing,
            float fixedStep = 1f / 60f,
            BattleMap map = null) =>
            FindBest(weapon, _ => origin, target, wind, facing, fixedStep, map);

        /// <summary>
        /// muzzleAt trả về vị trí đầu nòng theo góc bắn, vì nòng súng xoay quanh vai.
        /// Có map thì đường đạn dừng khi chạm đất, nên bot chọn cách bắn vòng qua vật cản.
        /// </summary>
        public static AimSolution FindBest(
            WeaponDefinition weapon,
            Func<float, Float2> muzzleAt,
            Float2 target,
            Float2 wind,
            int facing,
            float fixedStep = 1f / 60f,
            BattleMap map = null)
        {
            if (muzzleAt == null) throw new ArgumentNullException(nameof(muzzleAt));
            if (fixedStep <= 0f) throw new ArgumentOutOfRangeException(nameof(fixedStep));
            int direction = facing >= 0 ? 1 : -1;
            float bestAngle = 45f, bestPower = 0.5f, bestMiss = float.MaxValue;

            // Vị trí theo thời gian là nghiệm đúng ở mọi bước, nên lượt dò thô dùng bước dài hơn.
            float step = fixedStep * 3f;

            void Try(float angle, float power)
            {
                angle = Math.Clamp(angle, AimLimits.MinAngle, AimLimits.MaxAngle);
                power = Math.Clamp(power, AimLimits.MinPower, 1f);
                float worldAngle = direction > 0 ? angle : 180f - angle;
                float miss = Miss(weapon, muzzleAt(worldAngle), target, worldAngle, power, wind, step, map);
                if (miss >= bestMiss) return;
                bestAngle = angle;
                bestPower = power;
                bestMiss = miss;
            }

            for (float angle = AimLimits.MinAngle; angle <= AimLimits.MaxAngle; angle += 2f)
            for (int powerStep = 13; powerStep <= 100; powerStep += 3)
                Try(angle, powerStep / 100f);

            step = fixedStep;
            bestMiss = float.MaxValue;
            Try(bestAngle, bestPower);
            float angleStep = 1f, powerStepFine = 0.015f;
            for (int pass = 0; pass < 4; pass++)
            {
                float angle = bestAngle, power = bestPower;
                for (int a = -1; a <= 1; a++)
                for (int p = -1; p <= 1; p++)
                    Try(angle + a * angleStep, power + p * powerStepFine);
                angleStep *= 0.5f;
                powerStepFine *= 0.5f;
            }
            return new AimSolution(direction > 0 ? bestAngle : 180f - bestAngle, bestPower, bestMiss);
        }

        /// <summary>
        /// Chọn súng cho bot, bắt đầu từ preferredIndex. Giữ súng đó nếu bắn tới được
        /// trong nửa bán kính nổ, nếu không thì thử các súng còn lại và lấy cách bắn tốt nhất.
        /// </summary>
        public static int ChooseWeapon(
            WeaponDefinition[] weapons,
            int preferredIndex,
            Func<float, Float2> muzzleAt,
            Float2 target,
            Float2 wind,
            int facing,
            float fixedStep,
            BattleMap map,
            out AimSolution solution)
        {
            int best = preferredIndex % weapons.Length;
            solution = default;
            float bestRatio = float.MaxValue;
            for (int i = 0; i < weapons.Length; i++)
            {
                int index = (preferredIndex + i) % weapons.Length;
                AimSolution candidate = FindBest(weapons[index], muzzleAt, target, wind, facing, fixedStep, map);
                float ratio = candidate.MissDistance / weapons[index].ExplosionRadius;
                if (ratio >= bestRatio) continue;
                best = index;
                bestRatio = ratio;
                solution = candidate;
                if (ratio <= 0.5f) break;
            }
            return best;
        }

        private static float Miss(
            WeaponDefinition weapon,
            Float2 origin,
            Float2 target,
            float worldAngle,
            float power,
            Float2 wind,
            float fixedStep,
            BattleMap map)
        {
            var motion = new ProjectileMotion(weapon, origin, worldAngle, power, wind);
            float miss = float.MaxValue;
            while (motion.ElapsedSeconds < ShotSimulator.MaxFlightSeconds)
            {
                motion.Step(fixedStep);
                Float2 end = motion.Position;
                Float2 terrainHit = end;
                bool blocked = map != null && map.TrySegmentHit(motion.PreviousPosition, motion.Position, out terrainHit);
                if (blocked) end = terrainHit;
                miss = MathF.Min(miss, DistanceToSegment(target, motion.PreviousPosition, end));
                if (blocked)
                    return Float2.Distance(end, origin) < weapon.ExplosionRadius ? miss + SelfHitPenalty : miss;
                if (map != null && map.IsOutOfBounds(motion.Position)
                    || motion.Position.Y < target.Y - 4f && motion.Velocity.Y < 0f
                    || MathF.Abs(motion.Position.X - origin.X) > 40f)
                    break;
            }
            return miss;
        }

        private static float DistanceToSegment(Float2 point, Float2 start, Float2 end)
        {
            Float2 segment = end - start;
            float t = segment.SqrLength <= 0.000001f
                ? 0f
                : Math.Clamp(Float2.Dot(point - start, segment) / segment.SqrLength, 0f, 1f);
            return Float2.Distance(point, start + segment * t);
        }
    }
}
