// Compile-only signatures for checking Runtime source before Unity is installed.
// These types are never included in the Unity project or any game build.
using System;
using System.Collections;

namespace UnityEngine
{
    public class Object
    {
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !ReferenceEquals(a, b);
        public override bool Equals(object obj) => base.Equals(obj);
        public override int GetHashCode() => base.GetHashCode();
        public static void Destroy(Object obj) { }
    }

    public class Component : Object
    {
        public GameObject gameObject { get; set; } = new();
        public Transform transform { get; set; } = new();
    }

    public class Behaviour : Component { }
    public class MonoBehaviour : Behaviour
    {
        protected Coroutine StartCoroutine(IEnumerator routine) => new();
    }
    public class Coroutine { }

    public class GameObject : Object
    {
        public string name;
        public string tag;
        public Transform transform { get; } = new();
        public GameObject(string name = "") { this.name = name; transform.gameObject = this; }
        public T GetComponent<T>() where T : Component, new() => new() { gameObject = this, transform = transform };
        public T AddComponent<T>() where T : Component, new() => new() { gameObject = this, transform = transform };
    }

    public class Transform : Component
    {
        public Vector3 position;
        public Vector3 localPosition;
        public Vector3 localScale;
        public Quaternion localRotation;
        public void SetParent(Transform parent, bool worldPositionStays) { }
        public Vector3 TransformPoint(Vector3 point) => point;
        public Vector3 InverseTransformPoint(Vector3 point) => point;
    }

    public class Camera : Behaviour
    {
        public static Camera main => null;
        public bool orthographic;
        public float orthographicSize;
        public Color backgroundColor;
        public Vector3 WorldToScreenPoint(Vector3 position) => position;
    }

    public class Texture2D : Object
    {
        public string name;
        public FilterMode filterMode;
        public TextureWrapMode wrapMode;
        public static Texture2D whiteTexture => null;
        public Texture2D(int width, int height, TextureFormat format, bool mipChain) { }
        public void SetPixel(int x, int y, Color color) { }
        public void SetPixels32(Color32[] colors) { }
        public void Apply(bool updateMipmaps = true, bool makeNoLongerReadable = false) { }
    }

    public class Sprite : Object
    {
        public string name;
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit) => new();
    }

    public class SpriteRenderer : Component
    {
        public Sprite sprite;
        public Color color;
        public int sortingOrder;
    }

    public enum TextureFormat { RGBA32 }
    public enum FilterMode { Point }
    public enum TextureWrapMode { Clamp }
    public enum ScreenOrientation { LandscapeLeft }
    public enum KeyCode { A, D, E, W, S, LeftArrow, RightArrow, UpArrow, DownArrow, Space, Alpha1, Alpha2, Alpha3 }
    public enum TextAnchor { MiddleCenter }
    public enum FontStyle { Bold }

    public readonly struct Color
    {
        public readonly float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new(1f, 1f, 1f);
        public static Color black => new(0f, 0f, 0f);
        public static Color Lerp(Color a, Color b, float t) => a;
    }

    public readonly struct Color32
    {
        public Color32(byte r, byte g, byte b, byte a) { }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => 0f;
        public float sqrMagnitude => 0f;
        public static Vector2 zero => new();
        public static float Distance(Vector2 a, Vector2 b) => 0f;
        public static implicit operator Vector2(Vector3 value) => new(value.x, value.y);
        public static implicit operator Vector3(Vector2 value) => new(value.x, value.y, 0f);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x - b.x, a.y - b.y);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 up => new(0f, 1f, 0f);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    }

    public readonly struct Quaternion
    {
        public static Quaternion Euler(float x, float y, float z) => new();
    }

    public readonly struct Rect
    {
        public readonly float x, y, width, height;
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
    }

    public readonly struct Matrix4x4
    {
        public static Matrix4x4 Scale(Vector3 scale) => new();
    }

    public static class Mathf
    {
        public const float Rad2Deg = 57.29578f;
        public const float Deg2Rad = 0.01745329f;
        public static float Cos(float value) => MathF.Cos(value);
        public static float Sin(float value) => MathF.Sin(value);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float MoveTowards(float current, float target, float maxDelta) => target;
        public static float Clamp(float value, float min, float max) => Math.Clamp(value, min, max);
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);
        public static float Clamp01(float value) => Math.Clamp(value, 0f, 1f);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Abs(float value) => MathF.Abs(value);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static int FloorToInt(float value) => (int)MathF.Floor(value);
        public static bool Approximately(float a, float b) => MathF.Abs(a - b) < 0.00001f;
    }

    public static class Time
    {
        public static float time => 0f;
        public static float deltaTime => 1f / 60f;
        public static float fixedDeltaTime { get; set; } = 1f / 60f;
    }

    public static class Input
    {
        public static Vector3 mousePosition => new();
        public static bool GetKey(KeyCode key) => false;
        public static bool GetKeyDown(KeyCode key) => false;
        public static bool GetKeyUp(KeyCode key) => false;
        public static bool GetMouseButton(int button) => false;
        public static bool GetMouseButtonDown(int button) => false;
        public static bool GetMouseButtonUp(int button) => false;
    }

    public static class Debug { public static void LogWarning(object message) { } }
    public static class QualitySettings { public static int vSyncCount; }
    public static class JsonUtility
    {
        public static string ToJson(object value, bool prettyPrint) => string.Empty;
        public static T FromJson<T>(string json) => default;
    }
    public static class Application { public static int targetFrameRate; public static string persistentDataPath => string.Empty; public static bool isPlaying => false; }
    public static class Screen { public static int width => 1280; public static int height => 720; public static ScreenOrientation orientation; }
    public sealed class WaitForSeconds { public WaitForSeconds(float seconds) { } }

    public class GUIStyleState { public Color textColor; }
    public class GUIStyle
    {
        public TextAnchor alignment;
        public int fontSize;
        public FontStyle fontStyle;
        public GUIStyleState normal { get; } = new();
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
    }
    public class GUISkin { public GUIStyle label { get; } = new(); public GUIStyle button { get; } = new(); }
    public static class GUI
    {
        public static Matrix4x4 matrix;
        public static Color color;
        public static void DrawTexture(Rect rect, Texture2D texture) { }
        public static GUISkin skin { get; } = new();
        public static void Box(Rect rect, string text) { }
        public static void Label(Rect rect, string text, GUIStyle style) { }
        public static bool Button(Rect rect, string text, GUIStyle style) => false;
        public static bool RepeatButton(Rect rect, string text, GUIStyle style) => false;
    }
}
