using UnityEngine;

namespace ZeroDay
{
    /// <summary>First-person WASD + mouse-look controller built on CharacterController (collides with walls and furniture).</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public float walkSpeed = 3.2f;
        public float sprintSpeed = 5.0f;
        public float gravity = -18f;

        public bool InputEnabled { get; private set; }

        CharacterController controller;
        Transform pivot;
        Vector3 pivotBase;
        float pitch;
        float velocityY;
        float bobTime;

        void Awake() { controller = GetComponent<CharacterController>(); }

        public void Setup(Transform cameraPivot)
        {
            pivot = cameraPivot;
            pivotBase = pivot.localPosition;
        }

        /// <summary>Enables/disables movement and look. Disabled = cursor free for UI.</summary>
        public void SetInputEnabled(bool enabled)
        {
            InputEnabled = enabled;
            Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !enabled;
        }

        public void Teleport(Vector3 position, float yaw)
        {
            controller.enabled = false;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            controller.enabled = true;
        }

        void Update()
        {
            if (controller == null || pivot == null) return;

            // gravity always applies so the player settles on the floor
            if (controller.isGrounded && velocityY < 0f) velocityY = -2f;
            velocityY += gravity * Time.deltaTime;

            Vector3 move = Vector3.zero;
            bool moving = false;

            if (InputEnabled)
            {
                float sens = SettingsManager.Instance != null ? SettingsManager.Instance.Settings.mouseSensitivity : 2f;
                transform.Rotate(0f, Input.GetAxis("Mouse X") * sens, 0f);
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * sens, -80f, 80f);
                pivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                Vector3 dir = (transform.right * h + transform.forward * v);
                if (dir.sqrMagnitude > 1f) dir.Normalize();
                float speed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed;
                move = dir * speed;
                moving = dir.sqrMagnitude > 0.01f;
            }

            move.y = velocityY;
            controller.Move(move * Time.deltaTime);

            // subtle head-bob
            if (moving && controller.isGrounded)
            {
                bobTime += Time.deltaTime * (Input.GetKey(KeyCode.LeftShift) ? 11f : 8f);
                pivot.localPosition = pivotBase + new Vector3(0f, Mathf.Sin(bobTime) * 0.022f, 0f);
            }
            else
            {
                pivot.localPosition = Vector3.Lerp(pivot.localPosition, pivotBase, Time.deltaTime * 8f);
            }
        }
    }
}
