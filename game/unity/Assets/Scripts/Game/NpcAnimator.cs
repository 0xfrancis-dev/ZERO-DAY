using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>
    /// Gentle life for a colleague: breathing, arm sway, a slight body sway, and slowly turning to face you (and the head following you) when you come close.
    /// Works with the CharacterFactory rig (Torso, Head, ArmL, ArmR) and with any custom model that has children of those names. Respects "Reduce motion".
    /// </summary>
    public sealed class NpcAnimator : MonoBehaviour
    {
        public float noticeDistance = 4.5f;
        private Transform _torso, _head, _armL, _armR;
        private Vector3 _torsoBase;
        private float _phase;
        private float _baseYaw;
        private float _swayYaw;
        private FirstPersonController _player;

        private Transform Find(string name)
        {
            var visual = transform.Find("Visual");
            return visual != null ? visual.Find(name) : null;
        }

        private void Start()
        {
            _torso = Find("Torso"); _head = Find("Head"); _armL = Find("ArmL"); _armR = Find("ArmR");
            if (_torso != null) _torsoBase = _torso.localScale;
            _baseYaw = transform.eulerAngles.y;
            _phase = Random.value * 6.28f;
            _player = FindObjectOfType<FirstPersonController>();
        }

        private void Update()
        {
            if (SettingsStore.ReduceMotion) return;
            float t = Time.time + _phase;
            if (_torso != null)
            {
                float breathe = 1f + 0.014f * Mathf.Sin(t * 1.6f);
                _torso.localScale = new Vector3(_torsoBase.x * (1f + 0.006f * Mathf.Sin(t * 1.6f)), _torsoBase.y * breathe, _torsoBase.z);
            }
            if (_armL != null) _armL.localRotation = Quaternion.Euler(3f * Mathf.Sin(t * 0.8f), 0f, 2f);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(3f * Mathf.Sin(t * 0.8f + 1.3f), 0f, -2f);

            float targetYaw = _baseYaw + 2f * Mathf.Sin(t * 0.5f);
            bool near = false;
            if (_player != null)
            {
                Vector3 to = _player.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude < noticeDistance * noticeDistance && to.sqrMagnitude > 0.04f)
                {
                    targetYaw = Quaternion.LookRotation(to).eulerAngles.y;
                    near = true;
                }
            }
            _swayYaw = Mathf.LerpAngle(_swayYaw == 0f ? _baseYaw : _swayYaw, targetYaw, Time.deltaTime * 2.5f);
            transform.rotation = Quaternion.Euler(0f, _swayYaw, 0f);
            if (_head != null) _head.localRotation = Quaternion.Euler(near ? 2f : 0f, 3f * Mathf.Sin(t * 0.6f), 0f);
        }
    }
}
