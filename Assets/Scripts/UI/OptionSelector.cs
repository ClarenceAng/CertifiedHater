using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>"&lt; value &gt;" selector used for quality, fullscreen and invert-Y settings.</summary>
    public class OptionSelector : MonoBehaviour
    {
        [SerializeField] Button previousButton;
        [SerializeField] Button nextButton;
        [SerializeField] TMP_Text valueText;

        string[] options = new string[0];
        public int Index { get; private set; }
        public event Action<int> OnChanged;

        void Awake()
        {
            previousButton.onClick.AddListener(() => Step(-1));
            nextButton.onClick.AddListener(() => Step(1));
        }

        public void SetOptions(string[] values, int index)
        {
            options = values ?? new string[0];
            Index = options.Length == 0 ? 0 : Mathf.Clamp(index, 0, options.Length - 1);
            Refresh();
        }

        void Step(int dir)
        {
            if (options.Length == 0) return;
            Index = (Index + dir + options.Length) % options.Length;
            Refresh();
            AudioManager.PlayUI(SfxId.UIClick, 0.6f);
            OnChanged?.Invoke(Index);
        }

        void Refresh()
        {
            valueText.text = options.Length > 0 ? options[Index] : "-";
        }
    }
}
