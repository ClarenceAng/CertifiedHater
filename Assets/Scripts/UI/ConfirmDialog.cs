using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>Reusable yes/no modal (exit confirmation, restart, sleep, etc.).</summary>
    public class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text messageText;
        [SerializeField] Button yesButton;
        [SerializeField] Button noButton;
        [SerializeField] TMP_Text yesLabel;
        [SerializeField] TMP_Text noLabel;

        Action onYes;
        Action onNo;

        public bool IsOpen => root.activeSelf;

        void Awake()
        {
            yesButton.onClick.AddListener(() => Close(true));
            noButton.onClick.AddListener(() => Close(false));
            root.SetActive(false);
        }

        public void Show(string message, string yes, string no, Action yesAction, Action noAction = null)
        {
            messageText.text = message;
            yesLabel.text = yes;
            noLabel.text = no;
            onYes = yesAction;
            onNo = noAction;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Cancel() => Close(false);

        void Close(bool accepted)
        {
            if (!IsOpen) return;
            root.SetActive(false);
            var a = accepted ? onYes : onNo;
            onYes = null;
            onNo = null;
            AudioManager.PlayUI(accepted ? SfxId.UIClick : SfxId.UIBack);
            a?.Invoke();
        }
    }
}
