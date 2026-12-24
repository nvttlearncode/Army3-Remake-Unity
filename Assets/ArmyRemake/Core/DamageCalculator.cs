using System;

namespace ArmyRemake.Core
{
    public static class DamageCalculator
    {
        public static int Calculate(
            WeaponDefinition weapon,
            float distanceToExplosion,
            int attack,
            int defense,
            bool selfHit = false)
        {
            if (weapon == null) throw new ArgumentNullException(nameof(weapon));
            if (distanceToExplosion >= weapon.ExplosionRadius) return 0;

            float proximity = 1f - Math.Clamp(distanceToExplosion / weapon.ExplosionRadius, 0f, 1f);
            float attackScale = 1f + Math.Max(0, attack) / 1000f;
            float defenseScale = 1000f / (1000f + Math.Max(0, defense));
            float selfScale = selfHit ? 0.75f : 1f;
            return Math.Max(1, (int)MathF.Round(
                weapon.BaseDamage * proximity * attackScale * defenseScale * selfScale));
        }
    }
}

