using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// A piece of trash. Pick it up (E); it stays in your hand until you look at a bin and press E
    /// (it goes straight in), or press Q to put it back where you found it. Same keys as the bin.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TrashItem : HoldableItem
    {
        [SerializeField] string displayName = "trash";

        float lastImpactSound;
        public bool Disposed { get; private set; }

        public override string GetPrompt()
        {
            if (Disposed || IsHeld) return null;
            var inv = InventoryManager.Instance;
            if (inv != null && inv.HandsFull) return "Hands full";
            return "Pick up " + displayName;
        }

        public override bool CanInteract()
        {
            var inv = InventoryManager.Instance;
            return !Disposed && !IsHeld && inv != null && !inv.HandsFull && !inv.IsBusy;
        }

        protected override void OnInteract()
        {
            InventoryManager.Instance.TryPickUp(this);
        }

        /// <summary>E on a bin: the held item goes straight in (no throw animation).</summary>
        public void PutInto(ITrashReceiver receiver)
        {
            StopAllCoroutines();
            transform.SetParent(null, true);
            LeaveHand();
            IsHeld = false;
            transform.position = receiver.MouthPosition;
            receiver.ReceiveTrash(this);
            if (!Disposed) Release(); // the bin could not take it after all: it just drops
        }

        /// <summary>Called by a bin when this item goes into it: it is gone immediately.</summary>
        public void Dispose()
        {
            if (Disposed) return;
            Disposed = true;
            DistractionToken.CompleteOn(gameObject);
            SetCollidersEnabled(false);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (IsHeld || Disposed) return;
            if (collision.relativeVelocity.magnitude < 1.2f || Time.time - lastImpactSound < 0.15f) return;
            lastImpactSound = Time.time;
            AudioManager.PlayAt(SfxId.ItemImpact, transform.position, Mathf.Clamp01(collision.relativeVelocity.magnitude / 5f));
        }

        void Update()
        {
            // Safety net: anything that falls out of the world comes back to the floor.
            if (!IsHeld && !Disposed && transform.position.y < -2f)
            {
                transform.position = new Vector3(0f, 0.5f, 0f);
                if (body != null) body.linearVelocity = Vector3.zero;
            }
        }
    }
}
