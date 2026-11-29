using System;
using System.Collections.Generic;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Event scheduler: fires a random distraction at the day's interval (30-60 s on day 1, a few seconds on day 6),
    /// tracks deadlines, and awards/penalises score on completion/failure. How many tasks can stack up,
    /// whether duplicates are allowed and whether Mom storms in over any ignored task all come from the DayConfig.
    /// </summary>
    public class DistractionManager : MonoBehaviour
    {
        public static DistractionManager Instance { get; private set; }

        [SerializeField] DistractionEventDefinition[] randomEvents = new DistractionEventDefinition[0];
        [SerializeField] DistractionEventDefinition emptyBinEvent;
        [SerializeField] ConsumableSpawner spawner;
        [SerializeField] TrashBin trashBin;
        [Tooltip("Fallback only: the day's maxConcurrentTasks is used once a day has begun.")]
        [SerializeField] int maxConcurrent = 2;
        [Tooltip("Seconds before the first distraction (shorter if the day's interval is shorter).")]
        [SerializeField] float firstEventDelay = 15f;
        [Tooltip("Fallback only: the day's lateDayIntervalMultiplier is used once a day has begun.")]
        [SerializeField] float lateDayIntervalMultiplier = 0.75f;

        readonly List<ActiveDistraction> active = new List<ActiveDistraction>();
        DistractionContext context;
        Vector2 interval = new Vector2(30f, 60f);
        float timer;
        bool running;
        bool allowDuplicates;
        float deadlineMultiplier = 1f;
        float trashMultiplier = 1f, alertTrashCarry, mealMessCarry;
        bool momOnAnyIgnored;
        string[] dayMomLines = new string[0];

        public IReadOnlyList<ActiveDistraction> Active => active;
        public event Action OnChanged;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (trashBin != null) trashBin.OnFull -= HandleBinFull;
            if (Instance == this) Instance = null;
        }

        public void BeginDay(DayConfig day, int binCapacity)
        {
            interval = day.distractionInterval;
            timer = Mathf.Min(firstEventDelay, Mathf.Max(2f, day.distractionInterval.x));
            maxConcurrent = Mathf.Max(1, day.maxConcurrentTasks);
            lateDayIntervalMultiplier = Mathf.Clamp(day.lateDayIntervalMultiplier, 0.1f, 1f);
            allowDuplicates = day.allowDuplicateTasks;
            deadlineMultiplier = day.deadlineMultiplier > 0f ? day.deadlineMultiplier : 1f;
            momOnAnyIgnored = day.momYellsOnAnyIgnored;
            dayMomLines = day.momLines ?? new string[0];
            trashMultiplier = day.TrashMultiplier;
            alertTrashCarry = mealMessCarry = 0f;
            context = new DistractionContext
            {
                manager = this, spawner = spawner, trashBin = trashBin,
                trashPerEvent = Mathf.Max(1, day.trashPerEvent),
                trashEventWeight = day.trashEventWeight > 0f ? day.trashEventWeight : 1f,
                floorSpawnChance = Mathf.Clamp01(day.floorSpawnChance),
            };
            if (trashBin != null)
            {
                trashBin.SetCapacity(binCapacity);
                trashBin.OnFull -= HandleBinFull;
                trashBin.OnFull += HandleBinFull;
            }
            running = true;
        }

        public void Stop() => running = false;

        /// <summary>
        /// Scales a trash count by a multiplier, carrying the fraction to the next call so that over a day
        /// exactly that share of trash spawns (2 pieces x 0.75 alternates 1, 2, 1, 2...).
        /// </summary>
        public static int ScaleTrash(int count, float multiplier, ref float carry)
        {
            float f = count * multiplier + carry;
            int n = Mathf.FloorToInt(f + 0.0001f);
            carry = f - n;
            return n;
        }

        /// <summary>Pieces for the next trash alert (at least 1), after today's trash multiplier.</summary>
        public int NextAlertTrashPieces(int count)
        {
            int n = ScaleTrash(count, trashMultiplier, ref alertTrashCarry);
            if (n < 1) { alertTrashCarry -= 1 - n; n = 1; }
            return n;
        }

        /// <summary>Extra mess pieces for the next meal, after today's trash multiplier.</summary>
        public int NextMealMessPieces(int count) => ScaleTrash(count, trashMultiplier, ref mealMessCarry);

        void HandleBinFull()
        {
            if (emptyBinEvent != null) Trigger(emptyBinEvent, true);
        }

        void Update()
        {
            if (!running || GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                TriggerRandom();
                float t = TimeManager.Instance != null ? TimeManager.Instance.Normalized : 0f;
                float mult = Mathf.Lerp(1f, lateDayIntervalMultiplier, t);
                timer = UnityEngine.Random.Range(interval.x, interval.y) * mult;
            }

            for (int i = active.Count - 1; i >= 0; i--)
            {
                var a = active[i];
                a.timeRemaining -= Time.deltaTime;
                if (a.timeRemaining <= 0f) Fail(a);
            }
        }

        public void TriggerRandom()
        {
            if (active.Count >= maxConcurrent) return;
            float total = 0f;
            var candidates = new List<DistractionEventDefinition>();
            foreach (var e in randomEvents)
            {
                if (e == null || (!allowDuplicates && IsActive(e)) || !e.CanStart(context)) continue;
                candidates.Add(e);
                total += Mathf.Max(0.01f, e.WeightFor(context));
            }
            if (candidates.Count == 0) return;
            float roll = UnityEngine.Random.Range(0f, total);
            foreach (var c in candidates)
            {
                roll -= Mathf.Max(0.01f, c.WeightFor(context));
                if (roll <= 0f) { Trigger(c, false); return; }
            }
            Trigger(candidates[candidates.Count - 1], false);
        }

        bool IsActive(DistractionEventDefinition def)
        {
            foreach (var a in active)
                if (a.definition == def) return true;
            return false;
        }

        public ActiveDistraction Trigger(DistractionEventDefinition def, bool force)
        {
            if (def == null || context == null) return null;
            if (!force && active.Count >= maxConcurrent) return null;
            // The full-bin chore is one physical bin, so it never stacks; other tasks can on days that allow it.
            if (IsActive(def) && (force || !allowDuplicates)) return null;
            var a = new ActiveDistraction { definition = def, duration = def.deadlineSeconds, timeRemaining = def.deadlineSeconds };
            if (!def.Begin(context, a)) return null;
            a.duration *= deadlineMultiplier;
            a.timeRemaining = a.duration;
            active.Add(a);
            NotificationManager.Show(def.notificationTitle, def.notificationBody, NotificationType.Distraction, 6f);
            OnChanged?.Invoke();
            return a;
        }

        public void Complete(ActiveDistraction a)
        {
            if (a == null || a.finished) return;
            a.remaining--;
            if (a.remaining > 0)
            {
                // One piece of a multi-piece task done: keep going.
                AudioManager.Play(SfxId.Pop, 0.6f);
                OnChanged?.Invoke();
                return;
            }
            a.finished = true;
            active.Remove(a);
            var score = ScoreManager.Instance;
            if (score != null)
            {
                score.Record(s => s.distractionsCompleted++);
                score.AddScore(score.Scoring.distractionCompleted, a.definition.eventName);
            }
            AudioManager.Play(SfxId.Success, 0.7f);
            NotificationManager.Show("TASK DONE", a.definition.taskLabel, NotificationType.Success, 2.5f);
            OnChanged?.Invoke();
        }

        void Fail(ActiveDistraction a)
        {
            if (a.finished) return;
            a.finished = true;
            active.Remove(a);
            DistractionToken.Detach(a.target, a);
            foreach (var t in a.targets) DistractionToken.Detach(t, a);
            a.definition.OnFailed(context, a);
            var score = ScoreManager.Instance;
            if (score != null)
            {
                score.Record(s => s.distractionsIgnored++);
                score.AddScore(score.Scoring.distractionIgnored, "Ignored " + a.definition.eventName);
            }
            if (a.definition.momYellsOnFail || momOnAnyIgnored) MomYells(a.definition);
            else
            {
                AudioManager.Play(SfxId.Fail, 0.8f);
                NotificationManager.Show("IGNORED", $"{a.definition.taskLabel}. Productivity is suffering.", NotificationType.Warning, 3.5f);
            }
            OnChanged?.Invoke();
        }

        /// <summary>Mom storms in: a yell, a shaken camera, extra score lost and a lecture that eats in-game time.</summary>
        void MomYells(DistractionEventDefinition def)
        {
            var score = ScoreManager.Instance;
            if (score != null)
            {
                score.Record(s => s.momYells++);
                if (def.momScorePenalty != 0) score.AddScore(def.momScorePenalty, "Mom yelled at you");
            }
            if (def.momLectureMinutes > 0) TimeManager.Instance?.AdvanceMinutes(def.momLectureMinutes);
            AudioManager.Play(SfxId.MomYell);
            PlayerController.Instance?.Shake(0.9f, 0.05f);
            // Today's lines cover the tasks Mom normally doesn't care about (day 6: she cares about everything).
            var lines = !def.momYellsOnFail && dayMomLines.Length > 0 ? dayMomLines : def.momLines;
            string line = lines != null && lines.Length > 0 ? lines[UnityEngine.Random.Range(0, lines.Length)] : "CLEAN YOUR ROOM!";
            NotificationManager.Show("MOM", $"\"{line}\"\n<size=80%>The lecture ate into your day.</size>", NotificationType.Argument, 6f);
        }
    }
}
