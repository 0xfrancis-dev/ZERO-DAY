using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>Gentle life for a colleague: breathing, a slight sway, and slowly turning to face you when you come close. Respects "Reduce motion".</summary>
    public sealed class NpcAnimator : MonoBehaviour
    {
        public float noticeDistance = 4.5f;
        private Transform _body;
        private float _phase;
        private float _baseYaw;
        private float _swayYaw;
        private FirstPersonController _player;

        private void Start()
        {
            _body = transform.Find("Body");
            _baseYaw = transform.eulerAngles.y;
            _phase = Random.value * 6.28f;
            _player = FindObjectOfType<FirstPersonController>();
        }

        private void Update()
        {
            if (SettingsStore.ReduceMotion) return;
            float t = Time.time + _phase;
            if (_body != null)
            {
                float breathe = 1f + 0.012f * Mathf.Sin(t * 1.6f);
                _body.localScale = new Vector3(0.55f, 0.5f * breathe, 0.55f);
            }
            float targetYaw = _baseYaw + 2f * Mathf.Sin(t * 0.5f);
            if (_player != null)
            {
                Vector3 to = _player.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude < noticeDistance * noticeDistance && to.sqrMagnitude > 0.04f)
                    targetYaw = Quaternion.LookRotation(to).eulerAngles.y;
            }
            _swayYaw = Mathf.LerpAngle(_swayYaw == 0f ? _baseYaw : _swayYaw, targetYaw, Time.deltaTime * 2.5f);
            transform.rotation = Quaternion.Euler(0f, _swayYaw, 0f);
        }
    }
}
