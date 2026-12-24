using UnityEngine;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>An automatic door: the panel slides up while the player is near and back down when they leave.</summary>
    public sealed class SlidingDoor : MonoBehaviour
    {
        public Transform panel;
        public Vector3 openOffset = new Vector3(0f, 2.7f, 0f);
        public float triggerDistance = 3.2f;
        public float speed = 3.5f;

        private Vector3 _closed;
        private float _t;
        private bool _wasOpen;
        private FirstPersonController _player;

        private void Start()
        {
            if (panel != null) _closed = panel.localPosition;
            _player = FindObjectOfType<FirstPersonController>();
        }

        private void Update()
        {
            if (panel == null || _player == null) return;
            Vector3 d = _player.transform.position - transform.position;
            d.y = 0f;
            bool open = d.sqrMagnitude < triggerDistance * triggerDistance;
            if (open != _wasOpen) { _wasOpen = open; AudioManager.Play(Sfx.Door, 0.6f); }
            _t = Mathf.Clamp01(_t + (open ? 1f : -1f) * speed * Time.deltaTime);
            panel.localPosition = Vector3.Lerp(_closed, _closed + openOffset, Mathf.SmoothStep(0f, 1f, _t));
        }
    }
}
