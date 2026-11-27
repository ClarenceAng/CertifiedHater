using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace CertifiedHater
{
    /// <summary>
    /// Turns ANY keyboard press into review progress while the Review Editor is focused.
    /// Escape (leave PC) never counts as typing. While a task is pending the player is too fatigued to type.
    /// </summary>
    public class KeyboardTypingInput : MonoBehaviour
    {
        void Update()
        {
            var kb = Keyboard.current;
            var cm = ComputerManager.Instance;
            var reviews = ReviewManager.Instance;
            if (kb == null || cm == null || reviews == null) return;
            if (!cm.IsOpen || GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            // Keep keyboard focus away from buttons so Space/Enter never "click" UI while typing.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                EventSystem.current.SetSelectedGameObject(null);

            if (cm.CurrentApp != ComputerApp.Editor || !reviews.IsWritingReview) return;

            int presses = 0;
            foreach (KeyControl key in kb.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame) continue;
                if (IsExcluded(key.keyCode)) continue;
                presses++;
            }
            if (presses == 0) return;

            if (reviews.BlockedByArgument)
            {
                // Someone is wrong on the internet: the review can wait until you've won.
                if (Time.unscaledTime - lastFatigueWarning > FatigueWarningCooldown)
                {
                    lastFatigueWarning = Time.unscaledTime;
                    var am = ArgumentManager.Instance;
                    string who = am != null && am.Current != null ? am.Current.scenario.opponentName : "Someone";
                    NotificationManager.Show("YOU CAN'T FOCUS",
                        $"{who} is still talking about your review. You can't write another word until you WIN that argument. Open the Forum.",
                        NotificationType.Argument, 3.5f);
                }
                return;
            }

            if (reviews.TooFatigued)
            {
                // Pending tasks drain the player: keys do nothing until the tasks are done (or ignored).
                if (Time.unscaledTime - lastFatigueWarning > FatigueWarningCooldown)
                {
                    lastFatigueWarning = Time.unscaledTime;
                    NotificationManager.Show("TOO FATIGUED TO TYPE",
                        $"Your hands refuse to hate on an empty stomach. Do your tasks first: {reviews.PendingTasksText}. (Esc leaves the PC)",
                        NotificationType.Warning, 3.5f);
                }
                return;
            }

            for (int i = 0; i < presses; i++) reviews.RegisterKeystroke();
            AudioManager.Play(SfxId.Keypress, 0.8f);
        }

        const float FatigueWarningCooldown = 4f;
        float lastFatigueWarning = -100f;

        static bool IsExcluded(Key key)
        {
            switch (key)
            {
                case Key.Escape:
                case Key.PrintScreen:
                case Key.LeftWindows:
                case Key.RightWindows:
                case Key.ContextMenu:
                    return true;
                default:
                    return false;
            }
        }
    }
}
