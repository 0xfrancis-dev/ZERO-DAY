using UnityEngine;
using UnityEngine.InputSystem;

namespace ZeroDay.Game
{
    /// <summary>
    /// First-person movement: walk, run (hold Shift), crouch (C or Ctrl), mouse look, and "look + E" interaction.
    /// Accessibility: adjustable sensitivity, invert-Y, head bob OFF by default, no camera shake.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Transform cameraRoot;
        public InteractionPrompt prompt;

        [Header("Movement")]
        public float walkSpeed = 2.6f;
        public float runSpeed = 4.8f;
        public float crouchSpeed = 1.4f;
        public float acceleration = 12f;
        public float gravity = -20f;

        [Header("Body")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.15f;
        public float eyeOffset = 0.15f;

        [Header("Interaction")]
        public float interactRange = 2.6f;

        public bool InputLocked { get; private set; }

        private CharacterController _cc;
        private float _yaw, _pitch, _verticalVelocity, _currentHeight, _bobTimer, _bobOffset;
        private bool _crouching;
        private Vector3 _velocity;
        private Interactable _focused;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _currentHeight = standHeight;
            _yaw = transform.eulerAngles.y;
            ApplyHeight();
        }

        public void SetInputLocked(bool locked)
        {
            InputLocked = locked;
            if (locked)
            {
                _velocity = Vector3.zero;
                _focused = null;
                if (prompt != null) prompt.Hide();
            }
        }

        private void Update()
        {
            if (InputLocked) return;
            Look();
            Move();
            UpdateInteraction();
        }

        private void Look()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 d = mouse.delta.ReadValue();
            float s = SettingsStore.MouseSensitivity * 0.08f;
            _yaw += d.x * s;
            _pitch += (SettingsStore.InvertY ? d.y : -d.y) * s;
            _pitch = Mathf.Clamp(_pitch, -85f, 85f);
            transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            cameraRoot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void Move()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector2 input = Vector2.zero;
            if (kb.wKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed) input.x -= 1f;
            if (input.sqrMagnitude > 1f) input.Normalize();

            bool wantCrouch = kb.cKey.isPressed || kb.leftCtrlKey.isPressed;
            if (wantCrouch) _crouching = true;
            else if (_crouching && CanStandUp()) _crouching = false;

            float speed = _crouching ? crouchSpeed : (kb.leftShiftKey.isPressed ? runSpeed : walkSpeed);
            Vector3 target = (transform.right * input.x + transform.forward * input.y) * speed;
            _velocity = Vector3.Lerp(_velocity, target, 1f - Mathf.Exp(-acceleration * Time.deltaTime));

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity += gravity * Time.deltaTime;
            _cc.Move((_velocity + Vector3.up * _verticalVelocity) * Time.deltaTime);

            float targetHeight = _crouching ? crouchHeight : standHeight;
            _currentHeight = Mathf.Lerp(_currentHeight, targetHeight, 1f - Mathf.Exp(-10f * Time.deltaTime));

            float horizontalSpeed = new Vector2(_velocity.x, _velocity.z).magnitude;
            if (SettingsStore.HeadBob && _cc.isGrounded && horizontalSpeed > 0.5f)
            {
                _bobTimer += Time.deltaTime * horizontalSpeed * 2.2f;
                _bobOffset = Mathf.Sin(_bobTimer) * 0.02f;
            }
            else _bobOffset = Mathf.Lerp(_bobOffset, 0f, 1f - Mathf.Exp(-8f * Time.deltaTime));
            ApplyHeight();
        }

        private bool CanStandUp()
        {
            float room = standHeight - _currentHeight + 0.05f;
            return !Physics.Raycast(transform.position + Vector3.up * _currentHeight, Vector3.up, room, ~0, QueryTriggerInteraction.Ignore);
        }

        private void ApplyHeight()
        {
            _cc.height = _currentHeight;
            _cc.center = new Vector3(0f, _currentHeight * 0.5f, 0f);
            cameraRoot.localPosition = new Vector3(0f, _currentHeight - eyeOffset + _bobOffset, 0f);
        }

        private void UpdateInteraction()
        {
            Interactable hit = null;
            RaycastHit info;
            if (Physics.Raycast(cameraRoot.position, cameraRoot.forward, out info, interactRange, ~0, QueryTriggerInteraction.Ignore))
                hit = info.collider.GetComponentInParent<Interactable>();
            _focused = hit;

            if (_focused != null && _focused.CanInteract)
            {
                if (prompt != null) prompt.Show(_focused.Prompt);
                var kb = Keyboard.current;
                if (kb != null && kb.eKey.wasPressedThisFrame) _focused.Interact(this);
            }
            else if (prompt != null) prompt.Hide();
        }
    }
}
