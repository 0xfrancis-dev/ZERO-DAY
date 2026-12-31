// Hand-written minimal stand-ins for the parts of the Unity API that the ZERO//DAY scripts use.
// Purpose: catch typos/type errors in OUR code. This is not Unity itself.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object { public string name; public static T Instantiate<T>(T original, Transform parent) where T : Object { return original; } public static T FindObjectOfType<T>() where T : Object { return default(T); } public static void DestroyImmediate(Object o) { } public static void Destroy(Object o) { } public static void DontDestroyOnLoad(Object o) { } }
    public class Component : Object
    {
        public GameObject gameObject; public Transform transform;
        public T GetComponent<T>() { return default(T); }
        public T GetComponentInParent<T>() { return default(T); }
        public string tag;
    }
    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { public Coroutine StartCoroutine(IEnumerator e) { return null; } }
    public class Coroutine { }
    public sealed class GameObject : Object
    {
        public Transform transform; public string tag;
        public GameObject() { } public GameObject(string name) { } public GameObject(string name, params Type[] comps) { }
        public T AddComponent<T>() where T : Component { return default(T); }
        public T GetComponent<T>() { return default(T); }
        public void SetActive(bool b) { }
        public static GameObject CreatePrimitive(PrimitiveType t) { return null; }
    }
    public enum PrimitiveType { Cube, Capsule, Sphere }
    public class Transform : Component
    {
        public Vector3 position, localPosition, localScale, eulerAngles; public Quaternion rotation, localRotation; public Transform parent;
        public Vector3 right, forward, up;
        public void SetParent(Transform p, bool worldPositionStays) { } public Transform Find(string n) { return null; }
        public Vector3 TransformPoint(Vector3 v) { return v; }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { }
        public int childCount; public Transform GetChild(int i) { return null; } public bool IsChildOf(Transform t) { return false; }
    }
    public class RectTransform : Transform
    {
        public Vector2 anchorMin, anchorMax, offsetMin, offsetMax, sizeDelta, anchoredPosition, pivot; public Rect rect;
    }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero, one; public float sqrMagnitude, magnitude; public void Normalize() { }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return a; } }
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero, up; public float magnitude, sqrMagnitude;
        public static Vector3 operator -(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return a; } public static Vector3 operator *(Vector3 a, float f) { return a; }
        public static Vector3 operator *(float f, Vector3 a) { return a; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a; } public static float Distance(Vector3 a, Vector3 b) { return 0; } }
    public struct Quaternion { public Vector3 eulerAngles; public static Quaternion Euler(float x, float y, float z) { return default(Quaternion); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return a; } public static Quaternion identity; public static Quaternion LookRotation(Vector3 v) { return default(Quaternion); }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return a; } }
    public struct Matrix4x4 { public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) { return default(Matrix4x4); } }
    public struct Rect { public float x, y, width, height, xMin; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static Color white, black; public static Color Lerp(Color a, Color b, float t) { return a; } public static Color operator *(Color c, float f) { return c; } }
    public struct Ray { }
    public struct RaycastHit { public Collider collider; }
    public class Collider : Component { }
    public class CapsuleCollider : Collider { public float height, radius; public Vector3 center; }
    public class CharacterController : Collider { public float height, radius, stepOffset, slopeLimit; public Vector3 center; public bool isGrounded;
        public void Move(Vector3 v) { } }
    public enum QueryTriggerInteraction { Ignore }
    public static class Physics
    {
        public static bool Raycast(Vector3 o, Vector3 d, float dist, int mask, QueryTriggerInteraction q) { return false; }
        public static bool Raycast(Vector3 o, Vector3 d, out RaycastHit hit, float dist, int mask, QueryTriggerInteraction q) { hit = default(RaycastHit); return false; }
    }
    public static class Mathf
    {
        public static float Clamp(float v, float a, float b) { return v; } public static int Clamp(int v, int a, int b) { return v; }
        public static float Clamp01(float v) { return v; } public static float Max(float a, float b) { return a; } public static int Max(int a, int b) { return a; }
        public static float Lerp(float a, float b, float t) { return a; } public static float Exp(float f) { return f; } public static float Sin(float f) { return f; } public static float Abs(float f) { return f; } public static float LerpAngle(float a, float b, float t) { return a; }
        public static float SmoothStep(float a, float b, float t) { return a; } public static float Min(float a, float b) { return a; } public static float Cos(float f) { return f; } public static float Sqrt(float f) { return f; } public static float Floor(float f) { return f; } public static float Pow(float f, float p) { return f; } public static int CeilToInt(float f) { return 0; } public static int RoundToInt(float f) { return 0; }
    }
    public static class Time { public static float deltaTime, unscaledDeltaTime, unscaledTime, time; public static int frameCount; }
    public static class Random { public static float value; }
    public static class Debug { public static void Log(object o) { } public static void LogWarning(object o) { } public static void LogError(object o) { } }
    public static class Application { public static string persistentDataPath; public static string version; public static void Quit() { } }
    public static class SystemInfo { public static string deviceUniqueIdentifier = "stub"; }
    public static class Screen { public static int width, height; }
    public enum CursorLockMode { None, Locked }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
    public static class PlayerPrefs { public static float GetFloat(string k, float d) { return d; } public static void SetFloat(string k, float v) { }
        public static string GetString(string k, string d) { return d; } public static void SetString(string k, string v) { } public static void DeleteKey(string k) { }
        public static int GetInt(string k, int d) { return d; } public static void SetInt(string k, int v) { } public static void Save() { } }
    public static class GUIUtility { public static string systemCopyBuffer; }
    public class GUIStyle { public bool richText; }
    public class GUISkin { public GUIStyle label; }
    public static class GUI { public static void Label(Rect r, string s) { } public static void Box(Rect r, string s) { } public static bool enabled; public static GUISkin skin; public static Color color; public static Matrix4x4 matrix; public static void DrawTexture(Rect r, Texture t) { } }
    public enum TextureWrapMode { Repeat, Clamp, Mirror } public enum FilterMode { Point, Bilinear, Trilinear } public enum TextureFormat { RGBA32 }
    public class Texture : Object { public TextureWrapMode wrapMode; public FilterMode filterMode; }
    public class Texture2D : Texture { public static Texture2D whiteTexture; public Texture2D(int width, int height, TextureFormat format, bool mipChain) { } public void SetPixel(int x, int y, Color c) { } public void Apply() { } }
    public class GUILayoutOption { }
    public static class GUILayout
    {
        public static void Label(string s, params GUILayoutOption[] o) { } public static bool Button(string s, params GUILayoutOption[] o) { return false; }
        public static Vector2 BeginScrollView(Vector2 p, params GUILayoutOption[] o) { return p; } public static void EndScrollView() { }
        public static void Space(float f) { } public static void BeginArea(Rect r) { } public static void EndArea() { }
        public static void BeginHorizontal() { } public static void EndHorizontal() { }
        public static GUILayoutOption Height(float f) { return null; } public static GUILayoutOption Width(float f) { return null; }
        public static string PasswordField(string s, char mask, int maxLength, params GUILayoutOption[] o) { return s; }
        public static string TextField(string s, int maxLength, params GUILayoutOption[] o) { return s; }
        public static int Toolbar(int sel, string[] t, params GUILayoutOption[] o) { return sel; }
        public static float HorizontalSlider(float v, float a, float b, params GUILayoutOption[] o) { return v; }
        public static bool Toggle(bool v, string s, params GUILayoutOption[] o) { return v; }
    }
    public class Font : Object { public static Font CreateDynamicFontFromOSFont(string[] names, int size) { return null; } }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum HorizontalWrapMode { Wrap, Overflow } public enum VerticalWrapMode { Truncate, Overflow }
    public class Camera : Behaviour { public float fieldOfView, nearClipPlane, farClipPlane; public CameraClearFlags clearFlags; public Color backgroundColor; }
    public enum CameraClearFlags { SolidColor }
    public class AudioListener : Behaviour { }
    public class AudioClip : Object { public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) { return null; } public bool SetData(float[] data, int offsetSamples) { return true; } }
    public class AudioSource : Behaviour { public bool playOnAwake, loop; public float volume; public AudioClip clip; public void Play() { } public void Stop() { } public void PlayOneShot(AudioClip c, float v) { } }
    public class BoxCollider : Collider { public Vector3 center, size; }
    public enum LightType { Point, Directional } public enum LightShadows { None }
    public class Light : Behaviour { public LightType type; public float range, intensity; public Color color; public LightShadows shadows; }
    public class Renderer : Component { public Material sharedMaterial; public Material material; }
    public class Shader : Object { public static Shader Find(string n) { return null; } }
    public enum MaterialGlobalIlluminationFlags { None }
    public class Material : Object
    {
        public Color color; public Texture mainTexture; public MaterialGlobalIlluminationFlags globalIlluminationFlags; public void SetTexture(string n, Texture t) { }
        public Material(Shader s) { }
        public bool HasProperty(string n) { return false; } public void SetFloat(string n, float f) { } public void SetColor(string n, Color c) { }
        public void EnableKeyword(string k) { }
    }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
}
namespace UnityEngine.Rendering
{
    public enum AmbientMode { Flat }
    public class RenderPipelineAsset : Object { }
    public static class GraphicsSettings { public static RenderPipelineAsset currentRenderPipeline; }
}
namespace UnityEngine
{
    public enum FogMode { Linear = 1, Exponential = 2, ExponentialSquared = 3 }
    public static class RenderSettings { public static Rendering.AmbientMode ambientMode; public static Color ambientLight; public static bool fog; public static FogMode fogMode; public static Color fogColor; public static float fogDensity; }
}
namespace UnityEngine.UI
{
    public class Graphic : Behaviour { public Color color; public bool raycastTarget; public RectTransform rectTransform; }
    public class Image : Graphic { }
    public class RawImage : Graphic { public Texture texture; public Rect uvRect; }
    public class Text : Graphic { public string text; public Font font; public int fontSize; public bool supportRichText; public TextAnchor alignment; public FontStyle fontStyle; public float preferredWidth;
        public HorizontalWrapMode horizontalOverflow; public VerticalWrapMode verticalOverflow; }
    public class RectMask2D : Behaviour { }
    public class GraphicRaycaster : Behaviour { }
    public class CanvasScaler : Behaviour { public enum ScaleMode { ScaleWithScreenSize } public ScaleMode uiScaleMode; public Vector2 referenceResolution; public float matchWidthOrHeight; }
}
namespace UnityEngine
{
    public enum RenderMode { ScreenSpaceOverlay }
    public class Canvas : Behaviour { public RenderMode renderMode; public int sortingOrder; }
}
namespace UnityEngine.Networking
{
    public class DownloadHandler { public string text; }
    public class DownloadHandlerBuffer : DownloadHandler { }
    public class UploadHandler { }
    public class UploadHandlerRaw : UploadHandler { public UploadHandlerRaw(byte[] data) { } }
    public class UnityWebRequestAsyncOperation { }
    public class UnityWebRequest : IDisposable
    {
        public enum Result { InProgress, Success, ConnectionError, ProtocolError, DataProcessingError }
        public UploadHandler uploadHandler; public DownloadHandler downloadHandler; public long responseCode; public int timeout; public Result result;
        public UnityWebRequest(string url, string method) { }
        public void SetRequestHeader(string name, string value) { }
        public UnityWebRequestAsyncOperation SendWebRequest() { return null; }
        public void Dispose() { }
    }
}
namespace UnityEngine.InputSystem.Controls
{
    public class KeyControl { public bool wasPressedThisFrame, isPressed; }
    public class ButtonControl { public bool wasPressedThisFrame, wasReleasedThisFrame, isPressed; }
    public class AnyKeyControl { public bool wasPressedThisFrame; }
}
namespace UnityEngine.InputSystem
{
    using UnityEngine.InputSystem.Controls;
    public class Vec2Control { public Vector2 ReadValue() { return default(Vector2); } }
    public class Mouse { public static Mouse current; public Vec2Control delta, scroll, position; public ButtonControl leftButton; }
    public class Keyboard
    {
        public static Keyboard current; public event Action<char> onTextInput; public AnyKeyControl anyKey;
        public KeyControl wKey, aKey, sKey, dKey, eKey, cKey, lKey, vKey, leftShiftKey, leftCtrlKey, rightCtrlKey, escapeKey, enterKey, numpadEnterKey,
            backspaceKey, deleteKey, spaceKey, digit1Key, digit2Key, digit3Key, digit4Key, digit5Key, digit6Key, digit7Key, digit8Key, digit9Key, leftArrowKey, rightArrowKey, upArrowKey, downArrowKey, tabKey, homeKey, endKey, pageUpKey, pageDownKey;
    }
}
namespace UnityEditor
{
    public class MenuItem : Attribute { public MenuItem(string s) { } }
    public class InitializeOnLoadAttribute : Attribute { }
    public static class EditorUtility { public static bool DisplayDialog(string t, string m, string ok, string cancel) { return true; } public static void SetDirty(UnityEngine.Object o) { } }
    public static class AssetDatabase
    {
        public static bool IsValidFolder(string p) { return true; } public static string CreateFolder(string parent, string n) { return ""; }
        public static T LoadAssetAtPath<T>(string p) where T : UnityEngine.Object { return null; } public static void CreateAsset(UnityEngine.Object o, string p) { } public static void SaveAssets() { }
    }
    public enum BuildTarget { StandaloneWindows64 } public enum BuildOptions { None }
    public struct BuildPlayerOptions { public string[] scenes; public string locationPathName; public BuildTarget target; public BuildOptions options; }
    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o) { return null; } }
    public static class EditorApplication { public static void Exit(int code) { } }
    public class EditorBuildSettingsScene { public EditorBuildSettingsScene(string p, bool e) { } }
    public static class EditorBuildSettings { public static EditorBuildSettingsScene[] scenes; }
}
namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene } public enum NewSceneMode { Single }
    public struct Scene { }
    public static class EditorSceneManager { public static Scene NewScene(NewSceneSetup s, NewSceneMode m) { return default(Scene); } public static bool SaveScene(Scene s, string p) { return true; } }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown, Succeeded, Failed }
    public class BuildSummary { public BuildResult result; public int totalErrors; public ulong totalSize; }
    public class BuildReport { public BuildSummary summary; }
}

namespace UnityEngine
{
    public class CanvasGroup : Behaviour { public float alpha; public bool interactable, blocksRaycasts; }
    public static class RectTransformUtility
    {
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint, Camera cam) { return false; }
        public static bool ScreenPointToLocalPointInRectangle(RectTransform rect, Vector2 screenPoint, Camera cam, out Vector2 localPoint) { localPoint = default(Vector2); return false; }
    }
    public static class Resources { public static T Load<T>(string path) where T : Object { return default(T); } }
}

namespace UnityEngine
{
    public class Mesh : Object { public Vector3[] vertices; public Vector2[] uv; public int[] triangles; public void RecalculateNormals() { } public void RecalculateBounds() { } }
    public class MeshFilter : Component { public Mesh sharedMesh; public Mesh mesh; }
    public class MeshRenderer : Renderer { }
    public static class StaticBatchingUtility { public static void Combine(GameObject staticBatchRoot) { } }
}
