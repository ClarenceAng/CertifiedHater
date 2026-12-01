using System.Collections.Generic;
using UnityEngine;

namespace CertifiedHater
{
    public enum NotificationType { Info, Distraction, Argument, Success, Warning, Forum }

    /// <summary>Stack of toast notifications in the top-right corner (visible in the room and on the PC).</summary>
    public class NotificationManager : MonoBehaviour
    {
        public static NotificationManager Instance { get; private set; }

        [SerializeField] RectTransform container;
        [SerializeField] ToastUI toastPrefab;
        [SerializeField] int maxVisible = 4;

        readonly List<ToastUI> live = new List<ToastUI>();

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Show(string title, string body, NotificationType type, float duration = 4.5f)
        {
            if (Instance != null) Instance.ShowInternal(TextTokens.Fill(title), TextTokens.Fill(body), type, duration);
        }

        void ShowInternal(string title, string body, NotificationType type, float duration)
        {
            live.RemoveAll(t => t == null);
            while (live.Count >= maxVisible)
            {
                live[0].Dismiss();
                live.RemoveAt(0);
            }
            var toast = Instantiate(toastPrefab, container);
            toast.transform.SetAsFirstSibling();
            toast.Setup(title, body, ColorFor(type), duration);
            live.Add(toast);

            switch (type)
            {
                case NotificationType.Distraction:
                case NotificationType.Forum:
                case NotificationType.Info:
                    AudioManager.Play(SfxId.Notification, type == NotificationType.Forum ? 0.5f : 0.8f);
                    break;
                case NotificationType.Warning:
                    AudioManager.Play(SfxId.Error, 0.6f);
                    break;
            }
        }

        public static Color ColorFor(NotificationType type)
        {
            switch (type)
            {
                case NotificationType.Distraction: return new Color(1f, 0.6f, 0.2f);
                case NotificationType.Argument: return new Color(1f, 0.25f, 0.3f);
                case NotificationType.Success: return new Color(0.36f, 0.88f, 0.54f);
                case NotificationType.Warning: return new Color(1f, 0.83f, 0.29f);
                case NotificationType.Forum: return new Color(0.45f, 0.7f, 1f);
                default: return new Color(0.75f, 0.6f, 1f);
            }
        }
    }
}
