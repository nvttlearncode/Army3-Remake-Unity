using ArmyRemake.Core;
using UnityEngine;

namespace ArmyRemake.Runtime
{
    public sealed class DestructibleTerrainView : MonoBehaviour
    {
        public const int MaskWidth = 256;
        public const int MaskHeight = 128;
        public const float PixelsPerUnit = 12f;

        private TerrainMask _mask;
        private Texture2D _texture;
        private SpriteRenderer _renderer;
        private Color32[] _pixels;

        public TerrainMask Mask => _mask;

        public static DestructibleTerrainView CreatePrototype(Transform parent = null)
        {
            var root = new GameObject("DestructibleTerrain");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<DestructibleTerrainView>();
            view.Initialize();
            return view;
        }

        public bool TryWorldSegmentHit(Vector2 start, Vector2 end, out Vector2 hit)
        {
            if (_mask.TrySegmentHit(WorldToMask(start), WorldToMask(end), out Float2 maskHit))
            {
                hit = MaskToWorld(maskHit);
                return true;
            }
            hit = default;
            return false;
        }

        public int CarveWorldCircle(Vector2 center, float radiusWorld)
        {
            Float2 maskCenter = WorldToMask(center);
            int removed = _mask.CarveCircle(maskCenter.X, maskCenter.Y, radiusWorld * PixelsPerUnit);
            if (removed > 0) RefreshTexture();
            return removed;
        }

        public float SurfaceWorldY(float worldX)
        {
            Float2 maskPoint = WorldToMask(new Vector2(worldX, 0f));
            int surface = _mask.FindSurfaceY(Mathf.FloorToInt(maskPoint.X));
            return surface < 0 ? -20f : MaskToWorld(new Float2(maskPoint.X, surface)).y;
        }

        private void Initialize()
        {
            _mask = new TerrainMask(MaskWidth, MaskHeight);
            // Main island plus a central bunker and two smaller obstacles.
            _mask.FillRectangle(0, 0, MaskWidth, 38);
            _mask.FillRectangle(139, 38, 34, 22);
            _mask.FillRectangle(25, 38, 18, 10);
            _mask.FillRectangle(211, 38, 20, 14);

            _texture = new Texture2D(MaskWidth, MaskHeight, TextureFormat.RGBA32, false)
            {
                name = "PrototypeDestructibleTerrain",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _pixels = new Color32[MaskWidth * MaskHeight];
            _renderer = gameObject.AddComponent<SpriteRenderer>();
            _renderer.sprite = Sprite.Create(
                _texture,
                new Rect(0, 0, MaskWidth, MaskHeight),
                Vector2.zero,
                PixelsPerUnit);
            _renderer.sortingOrder = -8;
            transform.position = new Vector3(-MaskWidth / PixelsPerUnit / 2f, -6.4f, 0f);
            RefreshTexture();
        }

        private void RefreshTexture()
        {
            bool[] cells = _mask.CopyCells();
            var dirt = new Color32(164, 126, 51, 255);
            var edge = new Color32(238, 193, 70, 255);
            var empty = new Color32(0, 0, 0, 0);
            for (int y = 0; y < MaskHeight; y++)
            for (int x = 0; x < MaskWidth; x++)
            {
                int index = y * MaskWidth + x;
                if (!cells[index])
                {
                    _pixels[index] = empty;
                    continue;
                }
                bool topEdge = y == MaskHeight - 1 || !cells[(y + 1) * MaskWidth + x];
                _pixels[index] = topEdge ? edge : dirt;
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(updateMipmaps: false, makeNoLongerReadable: false);
        }

        private Float2 WorldToMask(Vector2 world)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            return new Float2(local.x * PixelsPerUnit, local.y * PixelsPerUnit);
        }

        private Vector2 MaskToWorld(Float2 mask)
        {
            return transform.TransformPoint(new Vector3(mask.X / PixelsPerUnit, mask.Y / PixelsPerUnit, 0f));
        }
    }
}
