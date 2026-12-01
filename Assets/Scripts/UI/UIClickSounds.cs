using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>Adds a click sound to every Button under this object (including ones created later via prefabs).</summary>
    public class UIClickSounds : MonoBehaviour
    {
        void Start()
        {
            foreach (var b in GetComponentsInChildren<Button>(true)) Hook(b);
        }

        public static void Hook(Button b)
        {
            if (b == null || b.GetComponent<ClickSoundHooked>() != null) return;
            b.gameObject.AddComponent<ClickSoundHooked>();
            b.onClick.AddListener(() => AudioManager.PlayUI(SfxId.UIClick, 0.7f));
        }
    }
}
