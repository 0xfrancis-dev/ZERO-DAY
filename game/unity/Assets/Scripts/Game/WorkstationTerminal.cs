using System.Collections;
using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>A desk the player can sit at. Glides the camera to the seat, opens the terminal, and returns on Esc.</summary>
    public class WorkstationTerminal : Interactable
    {
        public Transform seatPoint;
        public TerminalUI terminalUI;
        public float transitionTime = 0.6f;

        private FirstPersonController _player;
        private Transform _cam;
        private Vector3 _savedLocalPos;
        private Quaternion _savedLocalRot;
        private bool _busy;

        public override string Prompt { get { return "Sit at workstation   [E]"; } }

        public override bool CanInteract
        {
            get { return !_busy && GameSession.Instance != null && GameSession.Instance.Terminal != null; }
        }

        public override void Interact(FirstPersonController player) { StartCoroutine(Sit(player)); }

        private IEnumerator Sit(FirstPersonController player)
        {
            _busy = true;
            _player = player;
            player.SetInputLocked(true);
            _cam = player.cameraRoot;
            _savedLocalPos = _cam.localPosition;
            _savedLocalRot = _cam.localRotation;
            yield return Glide(_cam.position, _cam.rotation, seatPoint.position, seatPoint.rotation);
            terminalUI.Closed += OnClosed;
            terminalUI.Open(GameSession.Instance.Terminal);
            _busy = false;
        }

        private void OnClosed()
        {
            terminalUI.Closed -= OnClosed;
            StartCoroutine(Stand());
        }

        private IEnumerator Stand()
        {
            _busy = true;
            Transform parent = _cam.parent;
            Vector3 worldPos = parent.TransformPoint(_savedLocalPos);
            Quaternion worldRot = parent.rotation * _savedLocalRot;
            yield return Glide(_cam.position, _cam.rotation, worldPos, worldRot);
            _cam.localPosition = _savedLocalPos;
            _cam.localRotation = _savedLocalRot;
            _player.SetInputLocked(false);
            _busy = false;
        }

        private IEnumerator Glide(Vector3 p0, Quaternion r0, Vector3 p1, Quaternion r1)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, transitionTime);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                _cam.SetPositionAndRotation(Vector3.Lerp(p0, p1, e), Quaternion.Slerp(r0, r1, e));
                yield return null;
            }
            _cam.SetPositionAndRotation(p1, r1);
        }
    }
}
