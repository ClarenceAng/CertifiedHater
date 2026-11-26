using UnityEngine;
using UnityEngine.InputSystem;

namespace CertifiedHater
{
    /// <summary>Raycasts from the screen centre, highlights the targeted interactable and fires it on E.</summary>
    public class InteractionManager : MonoBehaviour
    {
        public static InteractionManager Instance { get; private set; }

        [SerializeField] Camera rayCamera;
        [SerializeField] float maxDistance = 3f;
        [SerializeField] LayerMask interactionMask = ~0;

        InteractableBase current;

        public InteractableBase Current => current;
        /// <summary>Formatted prompt for the HUD ("[E] Pick up trash"), or empty.</summary>
        public string CurrentPrompt { get; private set; } = "";
        public bool HasTarget => current != null;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            var player = PlayerController.Instance;
            var inv = InventoryManager.Instance;
            bool allowed = (GameManager.Instance == null || GameManager.Instance.IsPlaying)
                           && player != null
                           && (player.IsFreeRoam || player.IsSeated)
                           && (inv == null || !inv.IsBusy);
            if (!allowed)
            {
                SetCurrent(null);
                CurrentPrompt = "";
                return;
            }

            InteractableBase candidate = null;
            var camT = rayCamera.transform;
            if (Physics.Raycast(camT.position, camT.forward, out RaycastHit hit, maxDistance, interactionMask, QueryTriggerInteraction.Ignore))
            {
                var it = hit.collider.GetComponentInParent<InteractableBase>();
                if (it != null && it.isActiveAndEnabled && hit.distance <= it.InteractionRange && !string.IsNullOrEmpty(it.GetPrompt()))
                    candidate = it;
            }

            SetCurrent(candidate);
            if (current == null)
            {
                CurrentPrompt = "";
                return;
            }

            bool can = current.CanInteract();
            CurrentPrompt = can ? "<color=#FFD54A>[E]</color> " + current.GetPrompt() : "<color=#9AA0AE>" + current.GetPrompt() + "</color>";

            var kb = Keyboard.current;
            if (can && kb != null && kb.eKey.wasPressedThisFrame)
            {
                var target = current;
                SetCurrent(null);
                target.Interact();
            }
        }

        void SetCurrent(InteractableBase next)
        {
            if (current == next) return;
            if (current != null) current.SetHighlighted(false);
            current = next;
            if (current != null) current.SetHighlighted(current.CanInteract());
        }
    }
}
