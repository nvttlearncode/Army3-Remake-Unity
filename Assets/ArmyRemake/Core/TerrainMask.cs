using System;

namespace ArmyRemake.Core
{
    /// <summary>
    /// Deterministic destructible terrain shared by desktop and mobile. The
    /// core stores solidity only; Unity owns the texture and presentation.
    /// </summary>
    public sealed class TerrainMask
    {
        private readonly bool[] _solid;

        public int Width { get; }
        public int Height { get; }
        public int Revision { get; private set; }

        public TerrainMask(int width, int height)
        {
            if (width < 2 || height < 2) throw new ArgumentOutOfRangeException();
            Width = width;
            Height = height;
            _solid = new bool[width * height];
        }

        public bool IsSolid(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return false;
            return _solid[y * Width + x];
        }

        public void FillRectangle(int x, int y, int width, int height)
        {
            if (width <= 0 || height <= 0) return;
            int left = Math.Clamp(x, 0, Width);
            int right = Math.Clamp(x + width, 0, Width);
            int bottom = Math.Clamp(y, 0, Height);
            int top = Math.Clamp(y + height, 0, Height);
            for (int py = bottom; py < top; py++)
            for (int px = left; px < right; px++)
                _solid[py * Width + px] = true;
            Revision++;
        }

        public int CarveCircle(float centerX, float centerY, float radius)
        {
            if (radius <= 0f) return 0;
            int left = Math.Max(0, (int)MathF.Floor(centerX - radius));
            int right = Math.Min(Width - 1, (int)MathF.Ceiling(centerX + radius));
            int bottom = Math.Max(0, (int)MathF.Floor(centerY - radius));
            int top = Math.Min(Height - 1, (int)MathF.Ceiling(centerY + radius));
            float radiusSquared = radius * radius;
            int removed = 0;
            for (int y = bottom; y <= top; y++)
            for (int x = left; x <= right; x++)
            {
                float dx = x + 0.5f - centerX;
                float dy = y + 0.5f - centerY;
                int index = y * Width + x;
                if (dx * dx + dy * dy <= radiusSquared && _solid[index])
                {
                    _solid[index] = false;
                    removed++;
                }
            }
            if (removed > 0) Revision++;
            return removed;
        }

        public bool TrySegmentHit(Float2 start, Float2 end, out Float2 hit)
        {
            float distance = Float2.Distance(start, end);
            int steps = Math.Max(1, (int)MathF.Ceiling(distance * 2f));
            for (int step = 0; step <= steps; step++)
            {
                Float2 point = Float2.Lerp(start, end, step / (float)steps);
                if (IsSolid((int)MathF.Floor(point.X), (int)MathF.Floor(point.Y)))
                {
                    hit = point;
                    return true;
                }
            }
            hit = default;
            return false;
        }

        public int FindSurfaceY(int x, int startY = int.MaxValue)
        {
            if (x < 0 || x >= Width) return -1;
            int top = Math.Min(Height - 1, startY);
            for (int y = top; y >= 0; y--)
                if (IsSolid(x, y)) return y + 1;
            return -1;
        }

        public bool[] CopyCells() => (bool[])_solid.Clone();
    }
}
