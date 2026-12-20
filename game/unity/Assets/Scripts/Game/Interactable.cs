using UnityEngine;

namespace ZeroDay.Game
{
    /// <summary>Anything the player can look at and press E on. Needs a Collider on this object or a child.</summary>
    public abstract class Interactable : MonoBehaviour
    {
        public abstract string Prompt { get; }
        public virtual bool CanInteract { get { return true; } }
        public abstract void Interact(FirstPersonController player);
    }
}
