using System;
using System.Collections.Generic;

namespace ArmyRemake.Core
{
    public readonly struct TerrainBlock
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Width;
        public readonly int Height;

        public TerrainBlock(int x, int y, int width, int height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    public sealed class MapDefinition
    {
        public string Id;
        public string DisplayName;
        public int Width;
        public int Height;
        public float PixelsPerUnit;
        public Float2 Origin;
        public float PlayerSpawnX;
        public float BotSpawnX;
        public IReadOnlyList<TerrainBlock> Blocks;

        /// <summary>Sân tập: gờ đất, hầm trung tâm, bậc thang và một dầm treo.</summary>
        public static MapDefinition TrainingYard() => new()
        {
            Id = "training_yard",
            DisplayName = "Sân huấn luyện",
            Width = 256,
            Height = 128,
            PixelsPerUnit = 12f,
            Origin = new Float2(-256f / 12f / 2f, -6.4f),
            PlayerSpawnX = -7.2f,
            BotSpawnX = 7.2f,
            Blocks = new[]
            {
                new TerrainBlock(0, 0, 256, 38),
                new TerrainBlock(8, 38, 14, 12),
                new TerrainBlock(66, 38, 24, 3),
                new TerrainBlock(74, 41, 16, 3),
                new TerrainBlock(116, 38, 24, 22),
                new TerrainBlock(140, 38, 10, 11),
                new TerrainBlock(118, 92, 22, 5),
                new TerrainBlock(176, 38, 16, 8),
                new TerrainBlock(234, 38, 14, 14)
            }
        };
    }

    /// <summary>Địa hình của một trận, dùng tọa độ thế giới.</summary>
    public sealed class BattleMap
    {
        public const float NoGround = -20f;
        private const float MaxClimb = 0.8f;
        private const float WalkStep = 0.05f;

        public MapDefinition Definition { get; }
        public TerrainMask Mask { get; }

        public BattleMap(MapDefinition definition)
        {
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Mask = new TerrainMask(definition.Width, definition.Height);
            foreach (TerrainBlock block in definition.Blocks)
                Mask.FillRectangle(block.X, block.Y, block.Width, block.Height);
        }

        public Float2 WorldToMask(Float2 world) => (world - Definition.Origin) * Definition.PixelsPerUnit;
        public Float2 MaskToWorld(Float2 mask) => mask / Definition.PixelsPerUnit + Definition.Origin;

        /// <summary>Mặt đất cao nhất nằm từ belowY trở xuống, hoặc NoGround nếu là vực.</summary>
        public float SurfaceY(float worldX, float belowY = 100f)
        {
            Float2 mask = WorldToMask(new Float2(worldX, belowY));
            int surface = Mask.FindSurfaceY((int)MathF.Floor(mask.X), (int)MathF.Ceiling(mask.Y));
            return surface < 0 ? NoGround : MaskToWorld(new Float2(mask.X, surface)).Y;
        }

        public bool TrySegmentHit(Float2 start, Float2 end, out Float2 hit)
        {
            bool result = Mask.TrySegmentHit(WorldToMask(start), WorldToMask(end), out Float2 maskHit);
            hit = result ? MaskToWorld(maskHit) : default;
            return result;
        }

        /// <summary>Đạn bay quá mép ngang hoặc rơi xuống dưới bản đồ. Phía trên không giới hạn.</summary>
        public bool IsOutOfBounds(Float2 position)
        {
            float width = Definition.Width / Definition.PixelsPerUnit;
            return position.X < Definition.Origin.X - 2.5f
                || position.X > Definition.Origin.X + width + 2.5f
                || position.Y < Definition.Origin.Y - 1f;
        }

        public int CarveCircle(Float2 center, float radius)
        {
            Float2 mask = WorldToMask(center);
            return Mask.CarveCircle(mask.X, mask.Y, radius * Definition.PixelsPerUnit);
        }

        /// <summary>Đi ngang theo mặt đất, trèo được bậc thấp, dừng trước tường, vực và mép bản đồ.</summary>
        public Float2 Walk(Float2 position, float deltaX, MovementEnergy energy)
        {
            float remaining = energy.Limit(deltaX);
            float half = Definition.Width / Definition.PixelsPerUnit / 2f - 0.5f;
            float center = Definition.Origin.X + Definition.Width / Definition.PixelsPerUnit / 2f;
            while (MathF.Abs(remaining) > 0.00001f)
            {
                float step = Math.Clamp(remaining, -WalkStep, WalkStep);
                float x = position.X + step;
                if (MathF.Abs(x - center) > half) break;
                float y = SurfaceY(x, position.Y + MaxClimb + 2f / Definition.PixelsPerUnit);
                if (y <= NoGround || y - position.Y > MaxClimb) break;
                position = new Float2(x, y);
                energy.Spend(step);
                remaining -= step;
            }
            return position;
        }
    }
}
