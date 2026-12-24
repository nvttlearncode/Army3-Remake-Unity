using UnityEngine;

namespace ArmyRemake.Runtime
{
    internal static class RuntimeShapes
    {
        private static Sprite _whiteSprite;

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite != null) return _whiteSprite;
                var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    name = "PrototypeWhitePixel",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply();
                _whiteSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f),
                    1f);
                _whiteSprite.name = "PrototypeWhiteSprite";
                return _whiteSprite;
            }
        }

        public static GameObject Rectangle(
            string name,
            Vector2 position,
            Vector2 size,
            Color color,
            int order = 0,
            Transform parent = null)
        {
            var result = new GameObject(name);
            result.transform.SetParent(parent, false);
            result.transform.position = position;
            result.transform.localScale = size;
            var renderer = result.AddComponent<SpriteRenderer>();
            renderer.sprite = WhiteSprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return result;
        }
    }
}

