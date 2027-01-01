using UnityEngine;
using ZeroDay.Engine.Narrative;

namespace ZeroDay.Game
{
    /// <summary>A colleague you can talk to. What they say depends on the live investigation and story state.</summary>
    public class NpcInteractable : Interactable
    {
        public string npcId = "maya";
        public DialogueUI dialogueUI;
        /// <summary>False for fixtures such as GHOST's wall screen, which must not turn towards the player.</summary>
        public bool faceOnInteract = true;

        private FirstPersonController _player;

        public override string Prompt { get { return "Talk to " + Characters.Get(npcId).Name + "   [E]"; } }

        public override bool CanInteract
        {
            get
            {
                return dialogueUI != null && !dialogueUI.IsOpen
                    && GameSession.Instance != null && GameSession.Instance.Terminal != null;
            }
        }

        public override void Interact(FirstPersonController player)
        {
            var sim = GameSession.Instance.Terminal.Session.State;
            var graph = DialogueLibrary.Create(npcId, sim);
            if (graph == null) return;

            _player = player;
            player.SetInputLocked(true);
            if (faceOnInteract) FaceTowards(player.transform.position);

            var runner = new DialogueRunner(graph, new DialogueContext { Sim = sim, NpcId = npcId });
            dialogueUI.Closed += OnClosed;
            dialogueUI.Open(runner);
        }

        private void OnClosed()
        {
            dialogueUI.Closed -= OnClosed;
            _player.SetInputLocked(false);
            GameSession.Instance.Save();   // hints used and trust changes are part of the save
        }

        private void FaceTowards(Vector3 target)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
