using UnityEngine;

namespace ArmyRemake.Runtime
{
    public sealed class PrototypeAvatarView : MonoBehaviour
    {
        private Transform _body;
        private Transform _head;
        private Transform _weaponPivot;
        private Transform _leftLeg;
        private Transform _rightLeg;
        private bool _isMoving;
        private bool _isAiming;
        private float _aimDegrees;
        private float _recoil;
        private int _facing = 1;

        public int Facing => _facing;
        public Vector2 BodyCenter => transform.position + Vector3.up;

        /// <summary>Đầu nòng ứng với góc bắn, không phụ thuộc khung hình hay hoạt ảnh giật.</summary>
        public Vector2 MuzzleAt(float worldDegrees)
        {
            float radians = worldDegrees * Mathf.Deg2Rad;
            Vector3 root = transform.position;
            return new Vector2(
                root.x + 0.2f * _facing + 1.25f * Mathf.Cos(radians),
                root.y + 1f + 1.25f * Mathf.Sin(radians));
        }

        public void Build(Color uniform, Color accent, int facing)
        {
            _facing = facing >= 0 ? 1 : -1;
            transform.localScale = new Vector3(_facing, 1f, 1f);
            _body = Part("Body", new Vector2(0f, 0.72f), new Vector2(0.72f, 0.92f), uniform, 2).transform;
            _head = Part("Head", new Vector2(0f, 1.55f), new Vector2(0.82f, 0.82f), Skin(), 4).transform;
            Part("Hair", new Vector2(0f, 1.82f), new Vector2(0.88f, 0.28f), accent, 5);
            _leftLeg = Part("LegBack", new Vector2(-0.19f, 0.12f), new Vector2(0.25f, 0.72f), Dark(uniform), 0).transform;
            _rightLeg = Part("LegFront", new Vector2(0.19f, 0.12f), new Vector2(0.25f, 0.72f), uniform, 1).transform;
            Part("Backpack", new Vector2(-0.46f, 0.82f), new Vector2(0.34f, 0.68f), accent, -1);
            _weaponPivot = new GameObject("WeaponPivot").transform;
            _weaponPivot.SetParent(transform, false);
            _weaponPivot.localPosition = new Vector3(0.2f, 1.0f, 0f);
            Part("Weapon", new Vector2(0.72f, 0f), new Vector2(1.42f, 0.24f), new Color(0.16f, 0.18f, 0.2f), 6, _weaponPivot);
            Part("Muzzle", new Vector2(1.43f, 0f), new Vector2(0.12f, 0.12f), new Color(1f, 0.76f, 0.1f), 7, _weaponPivot);
        }

        public void SetMotion(bool moving) => _isMoving = moving;

        public void SetFacing(int facing)
        {
            int next = facing >= 0 ? 1 : -1;
            if (next == _facing) return;
            _facing = next;
            transform.localScale = new Vector3(_facing, 1f, 1f);
        }

        public void SetAim(float degrees, bool aiming)
        {
            _aimDegrees = degrees;
            _isAiming = aiming;
        }

        public void Fire() => _recoil = 1f;

        private void Update()
        {
            float time = Time.time;
            float breath = Mathf.Sin(time * 3.4f) * 0.025f;
            if (_body != null) _body.localPosition = new Vector3(0f, 0.72f + breath, 0f);
            if (_head != null) _head.localPosition = new Vector3(0f, 1.55f + breath * 1.5f, 0f);

            float stride = _isMoving ? Mathf.Sin(time * 11f) * 18f : 0f;
            if (_leftLeg != null) _leftLeg.localRotation = Quaternion.Euler(0f, 0f, stride);
            if (_rightLeg != null) _rightLeg.localRotation = Quaternion.Euler(0f, 0f, -stride);

            _recoil = Mathf.MoveTowards(_recoil, 0f, Time.deltaTime * 5f);
            if (_weaponPivot != null)
            {
                // The whole avatar is mirrored for left-facing bots, so its
                // local weapon angle remains the right-facing equivalent.
                float localAngle = _facing > 0 ? _aimDegrees : 180f - _aimDegrees;
                if (!_isAiming) localAngle = Mathf.Lerp(localAngle, 4f, 0.55f);
                _weaponPivot.localRotation = Quaternion.Euler(0f, 0f, localAngle + _recoil * 7f);
                _weaponPivot.localPosition = new Vector3(0.2f - _recoil * 0.13f, 1.0f + breath, 0f);
            }
        }

        private static GameObject Part(
            string name,
            Vector2 localPosition,
            Vector2 localScale,
            Color color,
            int sortingOrder,
            Transform parent = null)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localScale = localScale;
            var renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = RuntimeShapes.WhiteSprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return gameObject;
        }

        private static Color Skin() => new(0.96f, 0.71f, 0.48f);
        private static Color Dark(Color source) => Color.Lerp(source, Color.black, 0.28f);
    }
}
