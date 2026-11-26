using System.Collections;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>The big bin by the door. E while carrying the full small bin empties it; E while holding trash puts it in.</summary>
    public class DisposalBin : InteractableBase, ITrashReceiver
    {
        [SerializeField] Transform dumpPoint;

        bool dumping;
        Collider bodyCollider;

        public bool CanAcceptTrash => !dumping;

        /// <summary>Just above the top of the bin's body collider.</summary>
        public Vector3 MouthPosition
        {
            get
            {
                if (bodyCollider == null) bodyCollider = GetComponent<Collider>();
                if (bodyCollider == null) return transform.position + Vector3.up * 0.9f;
                var b = bodyCollider.bounds;
                return new Vector3(b.center.x, b.max.y + 0.06f, b.center.z);
            }
        }

        TrashBin HeldBin
        {
            get
            {
                var inv = InventoryManager.Instance;
                return inv != null ? inv.Held as TrashBin : null;
            }
        }

        TrashItem HeldTrash
        {
            get
            {
                var inv = InventoryManager.Instance;
                return inv != null ? inv.Held as TrashItem : null;
            }
        }

        public override string GetPrompt()
        {
            if (dumping) return null;
            if (HeldBin != null) return "Empty the trash bin";
            if (HeldTrash != null) return "Throw it in the big bin";
            return "Big trash bin";
        }

        public override bool CanInteract() => !dumping && (HeldBin != null || HeldTrash != null);

        protected override void OnInteract()
        {
            var bin = HeldBin;
            if (bin != null)
            {
                StartCoroutine(DumpRoutine(bin));
                return;
            }
            if (HeldTrash != null) InventoryManager.Instance.PutHeldTrashInto(this);
        }

        IEnumerator DumpRoutine(TrashBin bin)
        {
            dumping = true;
            InventoryManager.Instance.ReleaseWithoutDrop();
            Transform t = bin.transform;
            t.SetParent(null, true);
            Vector3 p0 = t.position;
            Quaternion r0 = t.rotation;
            Vector3 p1 = dumpPoint != null ? dumpPoint.position : transform.position + Vector3.up * 1.2f;
            Quaternion r1 = (dumpPoint != null ? dumpPoint.rotation : transform.rotation) * Quaternion.Euler(135f, 0f, 0f);

            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f)
            {
                float s = Mathf.SmoothStep(0f, 1f, k);
                t.position = Vector3.Lerp(p0, p1, s);
                t.rotation = Quaternion.Slerp(r0, r1, s);
                yield return null;
            }
            AudioManager.PlayAt(SfxId.BinDump, transform.position);
            // Shake it out
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.4f)
            {
                t.position = p1 + Random.insideUnitSphere * 0.02f;
                yield return null;
            }
            bin.Empty();
            NotificationManager.Show("TRASH TAKEN OUT", "Your mother would be proud. Probably.", NotificationType.Success);
            yield return new WaitForSeconds(0.15f);
            bin.ReturnHome(0.6f);
            dumping = false;
        }

        public void ReceiveTrash(TrashItem trash)
        {
            trash.Dispose();
            AudioManager.PlayAt(SfxId.TrashInBin, transform.position);
            ScoreManager.Instance?.Record(s => s.trashThrown++);
            NotificationManager.Show("NOTHING BUT NET", "Straight into the big bin.", NotificationType.Success, 2.5f);
        }
    }
}
