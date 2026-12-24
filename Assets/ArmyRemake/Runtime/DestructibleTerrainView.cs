using ArmyRemake.Core;
using UnityEngine;

namespace ArmyRemake.Runtime
{
    public sealed class DestructibleTerrainView : MonoBehaviour
    {
        private BattleMap _map;
        private Texture2D _texture;
        private SpriteRenderer _renderer;
        private Color32[] _pixels;

        public BattleMap Map => _map;

        public static DestructibleTerrainView Create(MapDefinition definition, Transform parent = null)
        {
            var root = new GameObject("DestructibleTerrain");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<DestructibleTerrainView>();
            view.Initialize(definition);
            return view;
        }

        public void Carve(Float2 center, float radius)
        {
            if (_map.CarveCircle(center, radius) > 0) RefreshTexture();
        }

        private void Initialize(MapDefinition definition)
        {
            _map = new BattleMap(definition);
            int width = definition.Width;
            int height = definition.Height;
            _texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "PrototypeDestructibleTerrain",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _pixels = new Color32[width * height];
            _renderer = gameObject.AddComponent<SpriteRenderer>();
            _renderer.sprite = Sprite.Create(
                _texture,
                new Rect(0, 0, width, height),
                Vector2.zero,
                definition.PixelsPerUnit);
            _renderer.sortingOrder = -8;
            transform.position = new Vector3(definition.Origin.X, definition.Origin.Y, 0f);
            RefreshTexture();
        }

        private void RefreshTexture()
        {
            bool[] cells = _map.Mask.CopyCells();
            int width = _map.Mask.Width;
            int height = _map.Mask.Height;
            var dirt = new Color32(164, 126, 51, 255);
            var edge = new Color32(238, 193, 70, 255);
            var empty = new Color32(0, 0, 0, 0);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (!cells[index])
                {
                    _pixels[index] = empty;
                    continue;
                }
                bool topEdge = y == height - 1 || !cells[(y + 1) * width + x];
                _pixels[index] = topEdge ? edge : dirt;
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        }
    }
}
