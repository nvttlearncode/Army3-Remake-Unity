using System;

namespace ArmyRemake.Core
{
    [Serializable]
    public readonly struct Float2 : IEquatable<Float2>
    {
        public readonly float X;
        public readonly float Y;

        public Float2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float Length => MathF.Sqrt(X * X + Y * Y);
        public float SqrLength => X * X + Y * Y;

        public Float2 Normalized
        {
            get
            {
                float length = Length;
                return length <= 0.00001f ? new Float2(0f, 0f) : this / length;
            }
        }

        public static float Distance(Float2 a, Float2 b) => (a - b).Length;
        public static float Dot(Float2 a, Float2 b) => a.X * b.X + a.Y * b.Y;
        public static Float2 Lerp(Float2 a, Float2 b, float t) => a + (b - a) * t;

        public static Float2 operator +(Float2 a, Float2 b) => new(a.X + b.X, a.Y + b.Y);
        public static Float2 operator -(Float2 a, Float2 b) => new(a.X - b.X, a.Y - b.Y);
        public static Float2 operator *(Float2 value, float scalar) => new(value.X * scalar, value.Y * scalar);
        public static Float2 operator /(Float2 value, float scalar) => new(value.X / scalar, value.Y / scalar);

        public bool Equals(Float2 other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is Float2 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X:0.###}, {Y:0.###})";
    }
}

