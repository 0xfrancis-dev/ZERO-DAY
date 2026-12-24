using UnityEngine;
using ZeroDay.Engine.Presentation;

namespace ZeroDay.Game
{
    /// <summary>GHOST's terminal: a screen that flickers and glitches when you are near. GHOST only ever appears through a screen.</summary>
    public sealed class GhostScreen : MonoBehaviour
    {
        public Color baseEmission = new Color(0.9f, 0.1f, 0.25f);
        public float activeDistance = 14f;

        private Material _material;
        private FirstPersonController _player;
        private float _nextGlitch;

        private void Start()
        {
            var r = GetComponent<Renderer>();
            if (r != null) _material = r.material;      // an instance, so the shared asset is never modified
            _player = FindObjectOfType<FirstPersonController>();
        }

        private void Update()
        {
            if (_material == null || _player == null) return;
            Vector3 d = _player.transform.position - transform.position;
            if (d.sqrMagnitude > activeDistance * activeDistance) return;
            float f = 0.55f + 0.35f * Mathf.Sin(Time.time * 7f) * Mathf.Sin(Time.time * 2.3f);
            if (!SettingsStore.ReduceMotion && Time.time > _nextGlitch)
            {
                _nextGlitch = Time.time + 3f + Random.value * 6f;
                f = 0f;
                if (d.sqrMagnitude < 64f) AudioManager.Play(Sfx.GhostGlitch, 0.5f);
            }
            _material.SetColor("_EmissionColor", baseEmission * f);
        }
    }
}
