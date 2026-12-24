using System;

namespace ArmyRemake.Core
{
    public enum WeaponFamily
    {
        Rifle,
        AntiTank,
        Laser
    }

    [Serializable]
    public sealed class WeaponDefinition
    {
        public string Id = "rifle_01";
        public string DisplayName = "Súng trường I";
        public WeaponFamily Family = WeaponFamily.Rifle;
        public int BaseDamage = 180;
        public float ExplosionRadius = 1.6f;
        public float MinLaunchSpeed = 8f;
        public float MaxLaunchSpeed = 22f;
        public float Gravity = 9.81f;
        public float WindFactor = 1f;
        public float TerrainDamage = 1f;
        public int ProjectileCount = 1;
        public float SpreadDegrees = 0f;
        public bool PenetratesCharacters;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Id)) throw new InvalidOperationException("Weapon ID is required.");
            if (BaseDamage < 0) throw new InvalidOperationException($"{Id}: damage cannot be negative.");
            if (ExplosionRadius <= 0f) throw new InvalidOperationException($"{Id}: explosion radius must be positive.");
            if (MaxLaunchSpeed < MinLaunchSpeed || MinLaunchSpeed <= 0f)
                throw new InvalidOperationException($"{Id}: invalid launch-speed range.");
            if (Gravity < 0f) throw new InvalidOperationException($"{Id}: gravity cannot be negative.");
            if (ProjectileCount < 1) throw new InvalidOperationException($"{Id}: projectile count must be positive.");
        }

        public static WeaponDefinition TrainingRifle() => new()
        {
            Id = "training_rifle",
            DisplayName = "Súng trường luyện tập",
            BaseDamage = 185,
            ExplosionRadius = 1.55f,
            MinLaunchSpeed = 9f,
            MaxLaunchSpeed = 24f,
            Gravity = 9.81f,
            WindFactor = 1f,
            TerrainDamage = 0.8f
        };

        /// <summary>Đạn nặng, bay vòng cao, nổ rộng và phá nhiều đất.</summary>
        public static WeaponDefinition AntiTank() => new()
        {
            Id = "at_01",
            DisplayName = "AT I",
            Family = WeaponFamily.AntiTank,
            BaseDamage = 230,
            ExplosionRadius = 2.05f,
            MinLaunchSpeed = 8f,
            MaxLaunchSpeed = 22f,
            Gravity = 10.2f,
            WindFactor = 1.08f,
            TerrainDamage = 1.25f
        };

        /// <summary>Ba súng của chế độ luyện tập.</summary>
        public static WeaponDefinition[] TrainingSet() => new[] { TrainingRifle(), AntiTank(), Laser() };

        public static WeaponDefinition Laser() => new()
        {
            Id = "laser",
            DisplayName = "Laser",
            Family = WeaponFamily.Laser,
            BaseDamage = 225,
            ExplosionRadius = 1.1f,
            MinLaunchSpeed = 22f,
            MaxLaunchSpeed = 35f,
            Gravity = 0.35f,
            WindFactor = 0f,
            TerrainDamage = 0.35f
        };
    }
}

