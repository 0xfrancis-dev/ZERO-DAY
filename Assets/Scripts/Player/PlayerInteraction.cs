using System;
using UnityEngine;
using UnityEngine.Events;

namespace ZeroDay
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact();
    }

    /// <summary>Reusable interactable: set a prompt and hook any action to onInteract. No per-object scripts needed.</summary>
    public class Interactable : MonoBehaviour, IInteractable
    {
        public string prompt = "INTERACT";
        public UnityEvent onInteract = new UnityEvent();

        public string Prompt { get { return prompt; } }
        public bool CanInteract { get { return isActiveAndEnabled; } }
        public void Interact() { onInteract.Invoke(); }
    }

    /// <summary>Raycasts from the camera, tracks the focused IInteractable and fires it on E.</summary>
    public class PlayerInteraction : MonoBehaviour
    {
        public float range = 3f;
        public KeyCode interactKey = KeyCode.E;

        /// <summary>Raised with the prompt text, or null when nothing is focused.</summary>
        public event Action<string> PromptChanged;

        Camera cam;
        PlayerController player;
        IInteractable current;
        string shownPrompt;

        public void Setup(Camera camera, PlayerController playerController)
        {
            cam = camera;
            player = playerController;
        }

        void Update()
        {
            if (cam == null || player == null) return;

            IInteractable found = null;
            if (player.InputEnabled)
            {
                RaycastHit hit;
                if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, range, ~0, QueryTriggerInteraction.Ignore))
                {
                    IInteractable candidate = hit.collider.GetComponentInParent<IInteractable>();
                    if (candidate != null && candidate.CanInteract) found = candidate;
                }
            }

            current = found;
            string prompt = found != null ? found.Prompt : null;
            if (prompt != shownPrompt)
            {
                shownPrompt = prompt;
                if (PromptChanged != null) PromptChanged(prompt);
            }

            if (current != null && Input.GetKeyDown(interactKey)) current.Interact();
        }
    }
}
