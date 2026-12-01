using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>In-room HUD: clock, objective, score, reticle, interaction prompt, task list and control hints.</summary>
    public class HUD : MonoBehaviour
    {
        [Header("Status")]
        [SerializeField] TMP_Text clockText;
        [SerializeField] TMP_Text dayText;
        [SerializeField] TMP_Text reviewsText;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] RectTransform reviewProgressFill;
        [SerializeField] TMP_Text buffText;
        [SerializeField] TMP_Text scorePopText;

        [Header("Room overlay (hidden while on the PC)")]
        [SerializeField] CanvasGroup roomGroup;
        [SerializeField] Image reticle;
        [SerializeField] TMP_Text promptText;
        [SerializeField] TMP_Text hintText;

        [Header("Tasks")]
        [SerializeField] RectTransform taskContainer;
        [SerializeField] TaskEntryUI taskPrefab;

        [SerializeField] CanvasGroup wholeGroup;
        [Tooltip("Clock/score panel; hidden while on the PC (the PC has its own clock).")]
        [SerializeField] CanvasGroup statusGroup;

        readonly List<TaskEntryUI> taskItems = new List<TaskEntryUI>();
        float popTimer;
        bool tasksOnPcLayout;
        Vector2 taskAnchor, taskPivot, taskPos;

        void Start()
        {
            if (ScoreManager.Instance != null) ScoreManager.Instance.OnScoreChanged += HandleScore;
            if (scorePopText != null) scorePopText.text = "";
            taskAnchor = taskContainer.anchorMin;
            taskPivot = taskContainer.pivot;
            taskPos = taskContainer.anchoredPosition;
        }

        /// <summary>On the PC the task list moves to the bottom-right corner so it doesn't cover the apps.</summary>
        void LayoutTasks(bool onPc)
        {
            if (onPc == tasksOnPcLayout) return;
            tasksOnPcLayout = onPc;
            var layout = taskContainer.GetComponent<VerticalLayoutGroup>();
            if (onPc)
            {
                taskContainer.anchorMin = taskContainer.anchorMax = new Vector2(1f, 0f);
                taskContainer.pivot = new Vector2(1f, 0f);
                taskContainer.anchoredPosition = new Vector2(-48f, 130f);
                if (layout != null) layout.childAlignment = TextAnchor.LowerRight;
            }
            else
            {
                taskContainer.anchorMin = taskContainer.anchorMax = taskAnchor;
                taskContainer.pivot = taskPivot;
                taskContainer.anchoredPosition = taskPos;
                if (layout != null) layout.childAlignment = TextAnchor.UpperLeft;
            }
        }

        void OnDestroy()
        {
            if (ScoreManager.Instance != null) ScoreManager.Instance.OnScoreChanged -= HandleScore;
        }

        void HandleScore(int delta, string reason)
        {
            if (scorePopText == null) return;
            scorePopText.text = (delta > 0 ? "<color=#5CE08A>" : "<color=#FF5C5C>") + ScoreManager.FormatDelta(delta) + "</color> <size=70%>" + reason + "</size>";
            popTimer = 2.5f;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (wholeGroup != null)
                wholeGroup.alpha = gm != null && (gm.Phase == GamePhase.Playing || gm.Phase == GamePhase.Paused) ? 1f : 0f;

            var tm = TimeManager.Instance;
            if (tm != null) clockText.text = tm.ClockString;
            if (gm != null)
                dayText.text = gm.IsBonusDay
                    ? $"<color=#FF3B3B>DAY {gm.DayIndex + 1}/{gm.Campaign.MainDays}</color>  <color=#9AA0AE>{gm.Day.dayName}</color>"
                    : $"DAY {gm.DayIndex + 1}/{gm.Campaign.MainDays}  <color=#9AA0AE>{gm.Day.dayName}</color>";

            var rm = ReviewManager.Instance;
            if (rm != null)
            {
                reviewsText.text = rm.AllComplete
                    ? $"<color=#5CE08A>Reviews {rm.CompletedCount}/{rm.RequiredCount} - quota done!</color>"
                    : $"Reviews {rm.CompletedCount}/{rm.RequiredCount}";
                if (reviewProgressFill != null)
                    reviewProgressFill.anchorMax = new Vector2(rm.RequiredCount > 0 ? (float)rm.CompletedCount / rm.RequiredCount : 0f, 1f);
                buffText.text = rm.TypingMultiplier > 1f ? $"CAFFEINATED x{rm.TypingMultiplier:0.#}  {rm.BoostTimeLeft:0}s" : "";
            }

            var sm = ScoreManager.Instance;
            if (sm != null) scoreText.text = $"Score <color=#FFD54A>{sm.Score}</color>   Rep <color=#FF5C8A>{sm.Reputation}</color>";

            if (popTimer > 0f)
            {
                popTimer -= Time.unscaledDeltaTime;
                if (popTimer <= 0f && scorePopText != null) scorePopText.text = "";
            }

            UpdateRoomOverlay();
            UpdateTasks();
        }

        void UpdateRoomOverlay()
        {
            var player = PlayerController.Instance;
            bool onPc = player != null && (player.IsOnComputer || player.State == PlayerState.Transition);
            roomGroup.alpha = Mathf.MoveTowards(roomGroup.alpha, onPc ? 0f : 1f, Time.unscaledDeltaTime * 6f);
            bool pcOpen = ComputerManager.Instance != null && ComputerManager.Instance.IsOpen;
            if (statusGroup != null) statusGroup.alpha = Mathf.MoveTowards(statusGroup.alpha, onPc || pcOpen ? 0f : 1f, Time.unscaledDeltaTime * 6f);
            LayoutTasks(pcOpen);

            var im = InteractionManager.Instance;
            string prompt = im != null ? im.CurrentPrompt : "";
            promptText.text = prompt;
            float targetSize = im != null && im.HasTarget ? 14f : 6f;
            var rt = reticle.rectTransform;
            float size = Mathf.Lerp(rt.sizeDelta.x, targetSize, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            rt.sizeDelta = new Vector2(size, size);
            reticle.color = im != null && im.HasTarget ? new Color(1f, 0.84f, 0.29f, 0.95f) : new Color(1f, 1f, 1f, 0.75f);

            if (player == null) return;
            var inv = InventoryManager.Instance;
            string hint;
            if (player.IsOnComputer) hint = "";
            else if (inv != null && inv.Held is TrashBin) hint = "<b>E</b> on the BIG BIN: empty it   |   <b>Q</b> Put it back";
            else if (inv != null && inv.HandsFull) hint = "<b>E</b> on a bin: throw it in   |   <b>Q</b> Put it back";
            else if (player.IsSeated) hint = "<b>E</b> on monitor: use PC   |   <b>Space</b> Stand up   |   <b>Esc</b> Pause";
            else hint = "<b>WASD</b> Move   |   <b>Shift</b> Sprint   |   <b>E</b> Interact   |   <b>Esc</b> Pause";
            hintText.text = hint;
        }

        void UpdateTasks()
        {
            var dm = DistractionManager.Instance;
            int count = dm != null ? dm.Active.Count : 0;
            while (taskItems.Count < count) taskItems.Add(Instantiate(taskPrefab, taskContainer));
            for (int i = 0; i < taskItems.Count; i++)
            {
                bool used = i < count;
                if (taskItems[i].gameObject.activeSelf != used) taskItems[i].gameObject.SetActive(used);
                if (used) taskItems[i].Bind(dm.Active[i]);
            }
        }
    }
}
