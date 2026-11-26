using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>An interactable that can sit in the player's hands (trash, the small bin).</summary>
    public abstract class HoldableItem : InteractableBase
    {
        [SerializeField] protected Vector3 holdOffset = Vector3.zero;
        [SerializeField] protected Vector3 holdEuler = Vector3.zero;

        protected Rigidbody body;
        Collider[] colliders;
        RigidbodyInterpolation savedInterpolation;
        Vector3 handScale;
        bool popping;
        Vector3 pickupPosition;
        Quaternion pickupRotation;
        readonly List<(Transform t, int layer)> savedLayers = new List<(Transform, int)>();
        public bool IsHeld { get; protected set; }

        /// <summary>Layer drawn on top of the world by the hand camera (see InventoryManager).</summary>
        public static int HeldLayer => LayerMask.NameToLayer("HeldItem");

        protected override void Awake()
        {
            base.Awake();
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
        }

        public virtual void OnPickedUp(Transform holdPoint)
        {
            pickupPosition = transform.position;
            pickupRotation = transform.rotation;
            IsHeld = true;
            AudioManager.Play(SfxId.TrashPickup);
            if (body != null)
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.isKinematic = true;
                // An interpolated body keeps writing its own pose and lags behind the camera
                // ("floats" around the screen), so interpolation is off while it's in your hand.
                savedInterpolation = body.interpolation;
                body.interpolation = RigidbodyInterpolation.None;
            }
            SetCollidersEnabled(false);
            SetHeldLayer(true);
            StopAllCoroutines();
            transform.SetParent(holdPoint, false);
            transform.localPosition = holdOffset;
            transform.localRotation = Quaternion.Euler(holdEuler);
            StartCoroutine(PickUpPop());
        }

        /// <summary>A quick scale pop in the hand so the pickup reads, without the item drifting anywhere.</summary>
        IEnumerator PickUpPop()
        {
            handScale = transform.localScale;
            popping = true;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.12f)
            {
                transform.localScale = handScale * (1f + 0.12f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            transform.localScale = handScale;
            popping = false;
        }

        /// <summary>Move the item (and its children) onto the hand-camera layer, or back to their own layers.</summary>
        protected void SetHeldLayer(bool held)
        {
            if (held)
            {
                int layer = HeldLayer;
                if (layer < 0) return;
                if (savedLayers.Count == 0)
                    foreach (var t in GetComponentsInChildren<Transform>(true))
                        savedLayers.Add((t, t.gameObject.layer));
                foreach (var (t, _) in savedLayers)
                    if (t != null) t.gameObject.layer = layer;
            }
            else
            {
                foreach (var (t, layer) in savedLayers)
                    if (t != null) t.gameObject.layer = layer;
                savedLayers.Clear();
            }
        }

        /// <summary>The item leaves the hand (tossed, put back): normal layer and interpolation again.</summary>
        protected void LeaveHand()
        {
            if (popping) { transform.localScale = handScale; popping = false; }
            SetHeldLayer(false);
            if (body != null) body.interpolation = savedInterpolation;
        }

        /// <summary>Q: the item goes back where it was picked up (the bin overrides this to go to its spot).</summary>
        public virtual void PutBack()
        {
            Release();
            transform.SetPositionAndRotation(pickupPosition, pickupRotation);
            if (body != null)
            {
                body.position = pickupPosition;
                body.rotation = pickupRotation;
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
            }
        }

        /// <summary>Let go of the item (it becomes a normal physics object again).</summary>
        public virtual void OnDropped()
        {
            Release();
        }

        protected void Release()
        {
            StopAllCoroutines();
            LeaveHand();
            IsHeld = false;
            transform.SetParent(null, true);
            SetCollidersEnabled(true);
            if (body != null)
            {
                body.isKinematic = false;
                body.WakeUp();
            }
        }

        protected void SetCollidersEnabled(bool on)
        {
            if (colliders == null) return;
            foreach (var c in colliders)
                if (c != null) c.enabled = on;
        }
    }
}
