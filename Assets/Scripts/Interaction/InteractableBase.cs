using UnityEngine;

namespace CertifiedHater
{
    public interface IInteractable
    {
        /// <summary>Prompt shown under the reticle, or null to ignore this object entirely.</summary>
        string GetPrompt();
        bool CanInteract();
        float InteractionRange { get; }
        void Interact();
        void SetHighlighted(bool highlighted);
    }

    /// <summary>
    /// Base class for everything the reticle can target. Handles range, prompt, optional sound
    /// and a pulsing highlight tint (per-material property blocks, so shared materials are untouched).
    /// </summary>
    public abstract class InteractableBase : MonoBehaviour, IInteractable
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly Color HighlightTint = new Color(1.45f, 1.3f, 0.85f, 1f);

        [SerializeField] protected string promptText = "Interact";
        [SerializeField] float interactionRange = 2.4f;
        [SerializeField] SfxId interactSound = SfxId.None;
        [SerializeField] Renderer[] highlightRenderers;

        bool highlighted;
        MaterialPropertyBlock block;

        public float InteractionRange => interactionRange;

        protected virtual void Awake()
        {
            if (highlightRenderers == null || highlightRenderers.Length == 0)
                highlightRenderers = GetComponentsInChildren<Renderer>();
        }

        public virtual string GetPrompt() => promptText;
        public virtual bool CanInteract() => true;

        public void Interact()
        {
            if (!CanInteract()) return;
            if (interactSound != SfxId.None) AudioManager.PlayAt(interactSound, transform.position);
            OnInteract();
        }

        protected abstract void OnInteract();

        public void SetHighlighted(bool on)
        {
            if (highlighted == on) return;
            highlighted = on;
            if (!on) ClearHighlight();
        }

        protected virtual void LateUpdate()
        {
            if (!highlighted) return;
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
            ApplyTint(Color.Lerp(Color.white, HighlightTint, pulse));
        }

        void ApplyTint(Color tint)
        {
            if (highlightRenderers == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            foreach (var r in highlightRenderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty(BaseColorId)) continue;
                    Color c = m.GetColor(BaseColorId);
                    block.Clear();
                    block.SetColor(BaseColorId, new Color(c.r * tint.r, c.g * tint.g, c.b * tint.b, c.a));
                    r.SetPropertyBlock(block, i);
                }
            }
        }

        void ClearHighlight()
        {
            if (highlightRenderers == null) return;
            foreach (var r in highlightRenderers)
            {
                if (r == null) continue;
                for (int i = 0; i < r.sharedMaterials.Length; i++) r.SetPropertyBlock(null, i);
            }
        }

        protected virtual void OnDisable()
        {
            highlighted = false;
            ClearHighlight();
        }

        protected void RefreshHighlightRenderers()
        {
            ClearHighlight();
            highlightRenderers = GetComponentsInChildren<Renderer>();
        }
    }
}
