using System;

namespace ArmyRemake.Core
{
    public static class Collision2D
    {
        public static bool SegmentCircle(
            Float2 start,
            Float2 end,
            Float2 center,
            float radius,
            out Float2 hit,
            out float fraction)
        {
            if (radius <= 0f) throw new ArgumentOutOfRangeException(nameof(radius));
            Float2 segment = end - start;
            float lengthSquared = segment.SqrLength;
            if (lengthSquared <= 0.000001f)
            {
                fraction = 0f;
                hit = start;
                return Float2.Distance(start, center) <= radius;
            }

            float projected = Float2.Dot(center - start, segment) / lengthSquared;
            fraction = Math.Clamp(projected, 0f, 1f);
            hit = start + segment * fraction;
            return Float2.Distance(hit, center) <= radius;
        }
    }
}

