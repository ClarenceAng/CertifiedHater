using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// The small open bin beside the desk. Look at it with trash in hand and press E to put it in.
    /// When it reaches capacity, pick it up (E), carry it to the big bin and press E there to empty it;
    /// Q puts it back beside the desk.
    /// Shows one fill-state model per count (0/5 ... 5/5) and a count sticker.
    /// </summary>
    public class TrashBin : HoldableItem, ITrashReceiver
    {
        [SerializeField] int capacity = 5;
        [SerializeField] Transform mouthPoint;
        [Tooltip("One object per fill level: index 0 = empty ... last = full. Exactly one is active.")]
        [SerializeField] GameObject[] fillStates = new GameObject[0];
        [SerializeField] TMP_Text countLabel;

        Vector3 homePosition;
        Quaternion homeRotation;
        Transform homeParent;
        float lastFullWarning = -10f;

        public int Count { get; private set; }
        public int Capacity => capacity;
        public bool IsFull => Count >= capacity;
        public bool CanAcceptTrash => !IsFull && !IsHeld;
        public Vector3 MouthPosition => mouthPoint != null ? mouthPoint.position : transform.position + Vector3.up * 0.4f;

        public event Action OnFull;
        public event Action OnEmptied;
        public event Action<int> OnCountChanged;

        protected override void Awake()
        {
            base.Awake();
            homePosition = transform.position;
            homeRotation = transform.rotation;
            homeParent = transform.parent;
            UpdateVisuals();
        }

        public void SetCapacity(int value)
        {
            capacity = Mathf.Max(1, value);
            UpdateVisuals();
        }

        public override string GetPrompt()
        {
            if (IsHeld) return null;
            var inv = InventoryManager.Instance;
            if (inv != null && inv.Held is TrashItem) return IsFull ? "Trash bin is FULL" : "Throw it in the trash bin";
            if (IsFull) return inv != null && inv.HandsFull ? "Trash bin is FULL - hands full" : "Pick up FULL trash bin";
            return "Trash bin";
        }

        public override bool CanInteract()
        {
            var inv = InventoryManager.Instance;
            if (IsHeld || inv == null || inv.IsBusy) return false;
            if (inv.Held is TrashItem) return !IsFull;
            return IsFull && !inv.HandsFull;
        }

        protected override void OnInteract()
        {
            var inv = InventoryManager.Instance;
            if (inv.Held is TrashItem)
            {
                inv.PutHeldTrashInto(this);
                return;
            }
            if (inv.TryPickUp(this))
                AudioManager.PlayAt(SfxId.BinMove, transform.position);
        }

        public void WarnFull()
        {
            if (Time.time - lastFullWarning <= 3f) return;
            lastFullWarning = Time.time;
            NotificationManager.Show("BIN IS FULL", "It's overflowing. Take it out.", NotificationType.Warning);
        }

        public void ReceiveTrash(TrashItem trash)
        {
            if (IsHeld) return;
            if (IsFull)
            {
                WarnFull();
                return;
            }
            trash.Dispose();
            Count++;
            AudioManager.PlayAt(SfxId.TrashInBin, transform.position);
            ScoreManager.Instance?.Record(s => s.trashThrown++);
            UpdateVisuals();
            OnCountChanged?.Invoke(Count);
            if (IsFull) OnFull?.Invoke();
        }

        /// <summary>Called by the disposal bin once the contents are dumped.</summary>
        public void Empty()
        {
            Count = 0;
            UpdateVisuals();
            OnCountChanged?.Invoke(Count);
            ScoreManager.Instance?.Record(s => s.binsEmptied++);
            DistractionToken.CompleteOn(gameObject);
            OnEmptied?.Invoke();
        }

        void UpdateVisuals()
        {
            if (fillStates != null && fillStates.Length > 0)
            {
                int level = Mathf.Clamp(Mathf.RoundToInt((float)Count / Mathf.Max(1, capacity) * (fillStates.Length - 1)), 0, fillStates.Length - 1);
                for (int i = 0; i < fillStates.Length; i++)
                    if (fillStates[i] != null) fillStates[i].SetActive(i == level);
            }
            if (countLabel != null)
            {
                countLabel.text = $"{Count}/{capacity}"; // turns red when full
                countLabel.color = IsFull ? new Color(1f, 0.33f, 0.36f) : new Color(1f, 0.84f, 0.29f);
            }
        }

        // The bin never uses physics: letting go (Q) simply puts it back in its spot.
        public override void PutBack()
        {
            ReturnHome(0.35f);
        }

        public override void OnDropped()
        {
            ReturnHome(0.35f);
        }

        public void ReturnHome(float duration)
        {
            StopAllCoroutines();
            StartCoroutine(ReturnRoutine(duration));
        }

        IEnumerator ReturnRoutine(float duration)
        {
            transform.SetParent(homeParent, true);
            LeaveHand();
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(p0, homePosition, s) + Vector3.up * Mathf.Sin(s * Mathf.PI) * 0.15f;
                transform.rotation = Quaternion.Slerp(r0, homeRotation, s);
                yield return null;
            }
            Release();
            transform.SetParent(homeParent, true);
            transform.position = homePosition;
            transform.rotation = homeRotation;
            if (body != null) body.isKinematic = true;
            AudioManager.PlayAt(SfxId.BinMove, transform.position, 0.6f);
        }
    }
}
