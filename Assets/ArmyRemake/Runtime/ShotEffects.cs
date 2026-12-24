using ArmyRemake.Core;
using UnityEngine;

namespace ArmyRemake.Runtime
{
    /// <summary>Mảnh hiệu ứng tự giãn, mờ dần rồi tự hủy.</summary>
    public sealed class FadingShape : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Color _color;
        private Vector3 _startScale;
        private float _growth;
        private float _lifetime;
        private float _age;

        public static void Spawn(Transform parent, Vector2 position, Vector2 size, float degrees, Color color, float growth, float lifetime)
        {
            GameObject shape = RuntimeShapes.Rectangle("ShotVfx", position, size, color, 19, parent);
            shape.transform.localRotation = Quaternion.Euler(0f, 0f, degrees);
            var fading = shape.AddComponent<FadingShape>();
            fading._renderer = shape.GetComponent<SpriteRenderer>();
            fading._color = color;
            fading._startScale = shape.transform.localScale;
            fading._growth = growth;
            fading._lifetime = lifetime;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            float progress = Mathf.Clamp01(_age / _lifetime);
            float scale = Mathf.Lerp(1f, _growth, progress);
            transform.localScale = new Vector3(_startScale.x * scale, _startScale.y * scale, 1f);
            _renderer.color = new Color(_color.r, _color.g, _color.b, _color.a * (1f - progress));
            if (progress >= 1f) Destroy(gameObject);
        }
    }

    /// <summary>Hình đạn, vệt bay và vụ nổ riêng cho từng họ súng.</summary>
    public static class ShotEffects
    {
        private static readonly Color RifleColor = new(1f, 0.78f, 0.2f);
        private static readonly Color RocketColor = new(0.32f, 0.36f, 0.24f);
        private static readonly Color SmokeColor = new(0.85f, 0.85f, 0.82f, 0.7f);
        private static readonly Color LaserColor = new(1f, 0.18f, 0.3f);

        public static Transform CreateProjectile(WeaponFamily family, Vector2 position, Transform parent)
        {
            Vector2 size = family switch
            {
                WeaponFamily.AntiTank => new Vector2(0.52f, 0.24f),
                WeaponFamily.Laser => new Vector2(0.7f, 0.1f),
                _ => new Vector2(0.2f, 0.12f)
            };
            Color color = family switch
            {
                WeaponFamily.AntiTank => RocketColor,
                WeaponFamily.Laser => LaserColor,
                _ => RifleColor
            };
            return RuntimeShapes.Rectangle("Projectile", position, size, color, 20, parent).transform;
        }

        public static void Trail(WeaponFamily family, ProjectileMotion motion, int step, Transform parent)
        {
            var from = new Vector2(motion.PreviousPosition.X, motion.PreviousPosition.Y);
            var to = new Vector2(motion.Position.X, motion.Position.Y);
            float degrees = Degrees(motion);
            switch (family)
            {
                case WeaponFamily.Laser:
                    var middle = new Vector2((from.x + to.x) * 0.5f, (from.y + to.y) * 0.5f);
                    FadingShape.Spawn(parent, middle, new Vector2(Vector2.Distance(from, to) + 0.05f, 0.09f), degrees, LaserColor, 1f, 0.45f);
                    break;
                case WeaponFamily.AntiTank:
                    if (step % 3 == 0) FadingShape.Spawn(parent, from, new Vector2(0.2f, 0.2f), step * 23f, SmokeColor, 2.6f, 0.7f);
                    break;
                default:
                    if (step % 2 == 0) FadingShape.Spawn(parent, from, new Vector2(0.22f, 0.05f), degrees, RifleColor, 0.4f, 0.18f);
                    break;
            }
        }

        public static void Explode(WeaponDefinition weapon, Vector2 point, Transform parent)
        {
            Color color = weapon.Family switch
            {
                WeaponFamily.AntiTank => new Color(1f, 0.42f, 0.08f),
                WeaponFamily.Laser => LaserColor,
                _ => RifleColor
            };
            float size = weapon.ExplosionRadius * 0.5f;
            FadingShape.Spawn(parent, point, new Vector2(size, size), 0f, color, 2.6f, 0.35f);
            FadingShape.Spawn(parent, point, new Vector2(size, size), 45f, color, 2.6f, 0.35f);
            if (weapon.Family == WeaponFamily.AntiTank)
                FadingShape.Spawn(parent, point, new Vector2(size, size), 20f, SmokeColor, 4f, 0.9f);
        }

        public static float Degrees(ProjectileMotion motion) =>
            Mathf.Atan2(motion.Velocity.Y, motion.Velocity.X) * Mathf.Rad2Deg;
    }
}
