namespace ArmyRemake.Core
{
    public enum ImpactKind
    {
        None,
        Terrain,
        Player,
        Bot,
        Escaped
    }

    public readonly struct ShotImpact
    {
        public readonly ImpactKind Kind;
        public readonly Float2 Point;

        public ShotImpact(ImpactKind kind, Float2 point)
        {
            Kind = kind;
            Point = point;
        }
    }

    public static class ShotSimulator
    {
        public const float MaxFlightSeconds = 8f;
        public const float BodyRadius = 0.72f;

        /// <summary>Xét bước bay vừa rồi và trả về thứ bị chạm trước tiên.</summary>
        public static ShotImpact Detect(ProjectileMotion motion, BattleMap map, Float2 playerCenter, Float2 botCenter)
        {
            Float2 start = motion.PreviousPosition;
            Float2 end = motion.Position;
            bool hitTerrain = map.TrySegmentHit(start, end, out Float2 terrainHit);
            if (hitTerrain) end = terrainHit;

            bool hitPlayer = Collision2D.SegmentCircle(start, end, playerCenter, BodyRadius, out Float2 playerHit, out float playerFraction);
            bool hitBot = Collision2D.SegmentCircle(start, end, botCenter, BodyRadius, out Float2 botHit, out float botFraction);
            if (hitPlayer && (!hitBot || playerFraction <= botFraction)) return new ShotImpact(ImpactKind.Player, playerHit);
            if (hitBot) return new ShotImpact(ImpactKind.Bot, botHit);
            if (hitTerrain) return new ShotImpact(ImpactKind.Terrain, terrainHit);
            if (map.IsOutOfBounds(end) || motion.ElapsedSeconds > MaxFlightSeconds) return new ShotImpact(ImpactKind.Escaped, end);
            return new ShotImpact(ImpactKind.None, end);
        }
    }
}
