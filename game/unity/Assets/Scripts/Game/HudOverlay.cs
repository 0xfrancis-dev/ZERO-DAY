using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>Shows the name of the area you walk into and badge toasts. Simple IMGUI, no textures.</summary>
    public sealed class HudOverlay : MonoBehaviour
    {
        [Serializable]
        public class Zone { public string title; public Vector3 center; public Vector3 size; }

        public Zone[] zones = new Zone[0];
        public Transform player;

        private static readonly Queue<string[]> Pending = new Queue<string[]>();
        private string _area = "", _shownArea = "";
        private float _areaUntil;
        private string[] _toast;
        private float _toastUntil;

        public static void Toast(string title, string text) { Pending.Enqueue(new[] { title, text }); }

        private void Update()
        {
            if (player == null)
            {
                var fpc = FindObjectOfType<FirstPersonController>();
                if (fpc != null) player = fpc.transform;
            }
            if (player != null)
            {
                string here = "";
                foreach (var z in zones)
                {
                    Vector3 d = player.position - z.center;
                    if (Mathf.Abs(d.x) <= z.size.x * 0.5f && Mathf.Abs(d.z) <= z.size.z * 0.5f) { here = z.title; break; }
                }
                if (here != "" && here != _area) { _shownArea = here; _areaUntil = Time.unscaledTime + 3f; }
                if (here != "") _area = here;
            }
            if (_toast == null && Pending.Count > 0) { _toast = Pending.Dequeue(); _toastUntil = Time.unscaledTime + 4.5f; }
            if (_toast != null && Time.unscaledTime > _toastUntil) _toast = null;
        }

        private void OnGUI()
        {
            GUI.skin.label.richText = true;
            if (Time.unscaledTime < _areaUntil)
            {
                float a = Mathf.Clamp01(_areaUntil - Time.unscaledTime);
                GUI.color = new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(Screen.width * 0.5f - 300f, 40f, 600f, 50f), "<size=30><b>" + _shownArea + "</b></size>");
                GUI.color = Color.white;
            }
            if (_toast != null)
            {
                GUI.Box(new Rect(Screen.width - 380f, 20f, 360f, 70f), "");
                GUI.Label(new Rect(Screen.width - 368f, 26f, 340f, 60f), "<b>" + _toast[0] + "</b>\n" + _toast[1]);
            }
        }
    }
}
