using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Trigger volume at the mouth of a bin. Forwards trash that falls in to its owner.</summary>
    [RequireComponent(typeof(Collider))]
    public class BinCatchZone : MonoBehaviour
    {
        [SerializeField] MonoBehaviour owner; // TrashBin or DisposalBin

        public void SetOwner(MonoBehaviour o) => owner = o;

        void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            var trash = other.GetComponentInParent<TrashItem>();
            if (trash == null || trash.IsHeld || trash.Disposed) return;
            if (owner is ITrashReceiver receiver) receiver.ReceiveTrash(trash);
        }
    }

    /// <summary>Something held trash can be put into with E (the small bin, the big bin).</summary>
    public interface ITrashReceiver
    {
        /// <summary>World position just above the opening.</summary>
        Vector3 MouthPosition { get; }
        bool CanAcceptTrash { get; }
        void ReceiveTrash(TrashItem trash);
    }
}
