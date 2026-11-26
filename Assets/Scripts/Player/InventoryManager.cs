using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace CertifiedHater
{
    /// <summary>
    /// The player's hands. One item at a time, and it stays in your hand once picked up.
    /// Same keys for everything you carry: E on a bin puts it in (trash into either bin, the full bin into
    /// the big bin), Q puts it back where it came from.
    /// The held item is locked to the screen: it sits on the HeldItem layer and is drawn by an overlay
    /// "hand camera" on top of the world, so it never lags, drifts or clips into walls and the desk.
    /// Also plays the eat/drink animation for consumables.
    /// </summary>
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        [SerializeField] Transform holdPoint;
        [SerializeField] Transform mouthPoint;

        Camera worldCamera;
        Camera handCamera;

        public HoldableItem Held { get; private set; }
        public bool HandsFull => Held != null;
        public bool IsBusy { get; private set; }
        public Transform HoldPoint => holdPoint;

        void Awake()
        {
            Instance = this;
            SetUpHandCamera();
        }

        /// <summary>Overlay camera that only draws the HeldItem layer, stacked on the player camera.</summary>
        void SetUpHandCamera()
        {
            int layer = HoldableItem.HeldLayer;
            if (holdPoint == null || layer < 0) return;
            worldCamera = holdPoint.GetComponentInParent<Camera>();
            if (worldCamera == null) return;
            var worldData = worldCamera.GetUniversalAdditionalCameraData();
            if (worldData == null) return;

            worldCamera.cullingMask &= ~(1 << layer);
            var go = new GameObject("HandCamera");
            go.transform.SetParent(worldCamera.transform, false);
            handCamera = go.AddComponent<Camera>();
            handCamera.clearFlags = CameraClearFlags.Depth;
            handCamera.cullingMask = 1 << layer;
            handCamera.nearClipPlane = 0.01f;
            handCamera.farClipPlane = 3f;
            handCamera.fieldOfView = worldCamera.fieldOfView;
            var handData = handCamera.GetUniversalAdditionalCameraData();
            handData.renderType = CameraRenderType.Overlay;
            handData.renderShadows = false;
            handData.renderPostProcessing = worldData.renderPostProcessing;
            worldData.cameraStack.Add(handCamera);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (Held == null || IsBusy) return;
            var player = PlayerController.Instance;
            if (player != null && (player.IsOnComputer || player.State == PlayerState.Transition)) return;

            var kb = Keyboard.current;
            if (kb == null || !kb.qKey.wasPressedThisFrame) return;
            PutBackHeld();
        }

        void LateUpdate()
        {
            if (handCamera != null && worldCamera != null && handCamera.fieldOfView != worldCamera.fieldOfView)
                handCamera.fieldOfView = worldCamera.fieldOfView;
        }

        public bool TryPickUp(HoldableItem item)
        {
            if (item == null || HandsFull || IsBusy) return false;
            Held = item;
            item.OnPickedUp(holdPoint);
            return true;
        }

        // ---------------------------------------------------------------- binning (E) and putting back (Q)

        /// <summary>E on a bin while holding trash: it goes straight in. Returns true if it went in.</summary>
        public bool PutHeldTrashInto(ITrashReceiver receiver)
        {
            if (!(Held is TrashItem trash) || IsBusy || receiver == null || !receiver.CanAcceptTrash) return false;
            Held = null;
            trash.PutInto(receiver);
            AudioManager.Play(SfxId.Throw, 0.7f);
            return true;
        }

        /// <summary>Q: whatever you hold goes back where it came from (trash where you picked it up, the bin beside the desk).</summary>
        public void PutBackHeld()
        {
            var item = Held;
            if (item == null || IsBusy) return;
            Held = null;
            item.PutBack();
            if (item is TrashItem) AudioManager.PlayAt(SfxId.ItemImpact, item.transform.position, 0.4f);
        }

        /// <summary>Forget the held item without triggering drop behaviour (used when the bin is emptied).</summary>
        public void ReleaseWithoutDrop()
        {
            Held = null;
        }

        // ---------------------------------------------------------------- eating

        public bool CanConsume => !HandsFull && !IsBusy;

        public void Consume(Consumable consumable)
        {
            if (!CanConsume || consumable == null) return;
            StartCoroutine(ConsumeRoutine(consumable));
        }

        IEnumerator ConsumeRoutine(Consumable c)
        {
            IsBusy = true;
            c.BeginConsume();
            Transform t = c.transform;
            t.SetParent(mouthPoint, true);
            Vector3 startPos = t.localPosition;
            Quaternion startRot = t.localRotation;
            Quaternion targetRot = Quaternion.Euler(c.IsDrink ? -70f : -20f, 0f, 0f);

            // Bring to mouth
            for (float k = 0f; k < 1f; k += Time.deltaTime / 0.35f)
            {
                float s = Mathf.SmoothStep(0f, 1f, k);
                t.localPosition = Vector3.Lerp(startPos, Vector3.zero, s);
                t.localRotation = Quaternion.Slerp(startRot, targetRot, s);
                yield return null;
            }

            // Bites / sips
            for (int i = 0; i < c.Bites; i++)
            {
                AudioManager.Play(c.IsDrink ? SfxId.Drink : SfxId.Eat);
                for (float k = 0f; k < 1f; k += Time.deltaTime / 0.45f)
                {
                    float wobble = Mathf.Sin(k * Mathf.PI);
                    t.localPosition = new Vector3(0f, -0.02f * wobble, -0.04f * wobble);
                    if (!c.IsDrink)
                        t.localScale = c.OriginalScale * Mathf.Lerp(1f, 0.55f, (i + k) / c.Bites);
                    yield return null;
                }
            }

            c.FinishConsume();
            IsBusy = false;
        }
    }
}
