using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>Walks a person back and forth between two points, swinging arms and legs. Stands still when "Reduce motion" is on.</summary>
    public sealed class PedestrianWalker : MonoBehaviour
    {
        public Vector3 a, b;
        public float speed = 1.3f;
        private Transform _armL, _armR, _legL, _legR, _shinL, _shinR;
        private float _t, _phase;
        private bool _toB = true;

        private void Start()
        {
            var v = transform.Find("Visual");
            if (v != null) { _armL = v.Find("ArmL"); _armR = v.Find("ArmR"); _legL = v.Find("LegL"); _legR = v.Find("LegR"); _shinL = _legL != null ? _legL.Find("ShinL") : null; _shinR = _legR != null ? _legR.Find("ShinR") : null; }
            _phase = Random.value * 6.28f;
            transform.position = Vector3.Lerp(a, b, Random.value);
        }

        private void Update()
        {
            if (SettingsStore.ReduceMotion) return;
            Vector3 target = _toB ? b : a;
            Vector3 to = target - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.09f) { _toB = !_toB; return; }
            transform.position = transform.position + to * (speed * Time.deltaTime / Mathf.Sqrt(to.sqrMagnitude));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 6f);
            _t += Time.deltaTime * speed * 4.2f;
            float s = Mathf.Sin(_t + _phase), swing = 32f;
            if (_armL != null) _armL.localRotation = Quaternion.Euler(s * swing, 0f, 0f);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(-s * swing, 0f, 0f);
            if (_legL != null) _legL.localRotation = Quaternion.Euler(-s * swing, 0f, 0f);
            if (_legR != null) _legR.localRotation = Quaternion.Euler(s * swing, 0f, 0f);
            if (_shinL != null) _shinL.localRotation = Quaternion.Euler(Mathf.Max(0f, s) * 30f, 0f, 0f);
            if (_shinR != null) _shinR.localRotation = Quaternion.Euler(Mathf.Max(0f, -s) * 30f, 0f, 0f);
        }
    }
}
