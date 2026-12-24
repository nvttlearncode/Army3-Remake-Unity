using System;

namespace ArmyRemake.Core
{
    public sealed class ProjectileMotion
    {
        private readonly WeaponDefinition _weapon;
        private readonly Float2 _wind;

        public Float2 Position { get; private set; }
        public Float2 PreviousPosition { get; private set; }
        public Float2 Velocity { get; private set; }
        public float ElapsedSeconds { get; private set; }

        public ProjectileMotion(
            WeaponDefinition weapon,
            Float2 origin,
            float angleDegrees,
            float normalizedPower,
            Float2 wind)
        {
            _weapon = weapon ?? throw new ArgumentNullException(nameof(weapon));
            _weapon.Validate();
            _wind = wind;
            Position = origin;
            PreviousPosition = origin;

            float power = Math.Clamp(normalizedPower, 0.05f, 1f);
            float speed = weapon.MinLaunchSpeed
                + (weapon.MaxLaunchSpeed - weapon.MinLaunchSpeed) * power;
            float radians = angleDegrees * MathF.PI / 180f;
            Velocity = new Float2(MathF.Cos(radians) * speed, MathF.Sin(radians) * speed);
        }

        public void Step(float deltaSeconds)
        {
            if (deltaSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            PreviousPosition = Position;
            Float2 acceleration = new(
                _wind.X * _weapon.WindFactor,
                _wind.Y * _weapon.WindFactor - _weapon.Gravity);
            Position += Velocity * deltaSeconds + acceleration * (0.5f * deltaSeconds * deltaSeconds);
            Velocity += acceleration * deltaSeconds;
            ElapsedSeconds += deltaSeconds;
        }
    }
}

