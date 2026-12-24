using System;

namespace ArmyRemake.Core
{
    /// <summary>Quãng đường tối đa một nhân vật được đi trong một lượt.</summary>
    public sealed class MovementEnergy
    {
        public float Max { get; }
        public float Remaining { get; private set; }

        public MovementEnergy(float maxDistance)
        {
            if (maxDistance <= 0f) throw new ArgumentOutOfRangeException(nameof(maxDistance));
            Max = maxDistance;
            Remaining = maxDistance;
        }

        public float Limit(float deltaX) => Math.Clamp(deltaX, -Remaining, Remaining);
        public void Spend(float distance) => Remaining = Math.Max(0f, Remaining - Math.Abs(distance));
        public void Refill() => Remaining = Max;
    }
}
