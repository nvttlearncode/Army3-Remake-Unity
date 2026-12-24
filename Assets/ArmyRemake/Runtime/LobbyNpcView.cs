using UnityEngine;

namespace ArmyRemake.Runtime
{
    public enum LobbyNpcRole
    {
        Quartermaster,
        Intelligence,
        Captain,
        Adjutant
    }

    public sealed class LobbyNpcView : MonoBehaviour
    {
        private Transform _body;
        private Transform _head;
        private float _phase;

        public LobbyNpcRole Role { get; private set; }
        public string DisplayName { get; private set; }

        public void Build(LobbyNpcRole role, string displayName, Color uniform, Color accent)
        {
            Role = role;
            DisplayName = displayName;
            _phase = (int)role * 0.9f;
            _body = Part("Body", new Vector2(0f, 0.65f), new Vector2(0.72f, 0.88f), uniform, 2).transform;
            _head = Part("Head", new Vector2(0f, 1.46f), new Vector2(0.78f, 0.76f), new Color(0.95f, 0.70f, 0.47f), 4).transform;
            Part("Cap", new Vector2(0f, 1.82f), new Vector2(0.9f, 0.25f), accent, 5);
            Part("CapBadge", new Vector2(0f, 1.86f), new Vector2(0.14f, 0.14f), new Color(1f, 0.79f, 0.14f), 6);
            Part("LegLeft", new Vector2(-0.18f, 0.11f), new Vector2(0.24f, 0.68f), Dark(uniform), 1);
            Part("LegRight", new Vector2(0.18f, 0.11f), new Vector2(0.24f, 0.68f), uniform, 1);
            AddRoleDetail(role, accent);
        }

        private void Update()
        {
            float breath = Mathf.Sin(Time.time * 2.6f + _phase) * 0.025f;
            if (_body != null) _body.localPosition = new Vector3(0f, 0.65f + breath, 0f);
            if (_head != null) _head.localPosition = new Vector3(0f, 1.46f + breath * 1.5f, 0f);
        }

        private void AddRoleDetail(LobbyNpcRole role, Color accent)
        {
            switch (role)
            {
                case LobbyNpcRole.Quartermaster:
                    Part("Ledger", new Vector2(0.46f, 0.72f), new Vector2(0.32f, 0.46f), new Color(0.38f, 0.22f, 0.10f), 6);
                    break;
                case LobbyNpcRole.Intelligence:
                    Part("Radio", new Vector2(-0.48f, 0.82f), new Vector2(0.28f, 0.46f), new Color(0.12f, 0.17f, 0.16f), 1);
                    break;
                case LobbyNpcRole.Captain:
                    Part("Glasses", new Vector2(0f, 1.48f), new Vector2(0.70f, 0.15f), new Color(0.08f, 0.08f, 0.08f), 7);
                    break;
                case LobbyNpcRole.Adjutant:
                    Part("Rank", new Vector2(0.24f, 0.88f), new Vector2(0.18f, 0.22f), accent, 6);
                    break;
            }
        }

        private GameObject Part(string name, Vector2 position, Vector2 scale, Color color, int order)
        {
            GameObject part = RuntimeShapes.Rectangle(name, position, scale, color, order, transform);
            part.transform.localPosition = position;
            return part;
        }

        private static Color Dark(Color source) => Color.Lerp(source, Color.black, 0.25f);
    }
}
