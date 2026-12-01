using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Marker so a button only gets one click-sound listener. Prefab buttons can carry it pre-hooked.</summary>
    public class ClickSoundHooked : MonoBehaviour
    {
        [SerializeField] bool selfHook;

        void Awake()
        {
            if (!selfHook) return;
            var b = GetComponent<UnityEngine.UI.Button>();
            if (b != null) b.onClick.AddListener(() => AudioManager.PlayUI(SfxId.UIClick, 0.7f));
        }
    }
}
