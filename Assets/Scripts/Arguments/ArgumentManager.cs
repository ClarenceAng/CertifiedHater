using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CertifiedHater
{
    public enum ForumMessageKind { Opponent, Player, Crowd, System }
    public enum ArgumentResult { Ongoing, Won, Disengaged, Banned }

    public class ForumMessage
    {
        public string author;
        public string text;
        public Color color;
        public ForumMessageKind kind;
    }

    public class ActiveArgument
    {
        public ArgumentScenario scenario;
        public string gameTitle;
        public int level = 1;
        public int meter;
        public float banRisk;
        public bool crowdJoined;
        public bool warned;
        public bool opponentTyping;
        public float replyTimer;
        public int roundsLost;
        public ArgumentResult result = ArgumentResult.Ongoing;
        public readonly List<ForumMessage> messages = new List<ForumMessage>();
        public readonly List<ArgumentResponse> options = new List<ArgumentResponse>();
        public bool IsOver => result != ArgumentResult.Ongoing;
    }

    /// <summary>
    /// Generates forum notifications while the player is writing a review. Each notification has a
    /// per-day chance (20% on day 1, rising every day) to become an argument, which escalates through 5 levels.
    /// An argument blocks review typing until the player WINS it: there is no surrender option,
    /// a lost round (or leaving them on read) makes the opponent bump the thread for a rematch,
    /// and only a win (or a moderator ban) closes it. Replies are unlabelled; each opponent is
    /// secretly weak to one reply style and shrugs off another.
    /// </summary>
    public class ArgumentManager : MonoBehaviour
    {
        public static ArgumentManager Instance { get; private set; }

        public const string PlayerName = "xX_CertifiedHater_Xx";
        public static readonly Color PlayerColor = new Color(1f, 0.32f, 0.55f);
        static readonly Color SystemColor = new Color(1f, 0.8f, 0.25f);
        static readonly string[] LevelNames = { "", "Challenged", "Insulted", "Crowd joined", "Report warning", "BAN RISK" };

        [SerializeField] ArgumentConfig config;

        readonly List<ForumMessage> feed = new List<ForumMessage>();
        Vector2 interval = new Vector2(18f, 30f);
        float notifyTimer;
        float banTimer;
        float argumentChance = -1f;
        float winMultiplier = 1f;
        float pressureMultiplier = 1f;
        float replyTimeoutMultiplier = 1f;

        public ArgumentConfig Config => config;

        /// <summary>Today's chance that a forum notification is an argument (rises every day).</summary>
        public float ArgumentChance => argumentChance >= 0f ? argumentChance : (config != null ? config.argumentChance : 0f);
        /// <summary>Today's meter needed to win (later days drag arguments out).</summary>
        public int WinThreshold => config != null ? Mathf.RoundToInt(config.winThreshold * winMultiplier) : 100;
        /// <summary>Today's seconds before an unanswered opponent claims the round.</summary>
        public float ReplyTimeout => config != null ? config.replyTimeoutSeconds * replyTimeoutMultiplier : 45f;
        int Pressure(float scale = 1f) => Mathf.RoundToInt(UnityEngine.Random.Range(config.opponentPressure.x, config.opponentPressure.y + 1) * pressureMultiplier * scale);
        public ActiveArgument Current { get; private set; }
        public bool InArgument => Current != null && !Current.IsOver;
        public IReadOnlyList<ForumMessage> Feed => feed;
        public bool IsBanned => banTimer > 0f;
        public float BanTimeLeft => banTimer;
        public int UnreadCount { get; private set; }

        public event Action OnThreadChanged;
        public event Action OnFeedChanged;

        /// <summary>
        /// How busy the forum is because of your reputation: 1 at the starting reputation, 2 at +100, and so on.
        /// Reputation carries over between days, so popular haters get far more notifications (and arguments).
        /// </summary>
        public float ForumActivity => ActivityFor(ScoreManager.Instance != null ? ScoreManager.Instance.Reputation : GameSession.Reputation);

        public float ActivityFor(int reputation)
        {
            if (config == null) return 1f;
            float k = 1f + (reputation - config.reputationBaseline) / (float)Mathf.Max(1, config.reputationPerDoubling);
            return Mathf.Clamp(k, config.minForumActivity, config.maxForumActivity);
        }

        public static string LevelName(int level) => LevelNames[Mathf.Clamp(level, 0, LevelNames.Length - 1)];

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void BeginDay(DayConfig day)
        {
            interval = day.forumNotificationInterval;
            argumentChance = day.argumentChance > 0f ? day.argumentChance : -1f;
            winMultiplier = day.argumentWinMultiplier > 0f ? day.argumentWinMultiplier : 1f;
            pressureMultiplier = day.opponentPressureMultiplier > 0f ? day.opponentPressureMultiplier : 1f;
            replyTimeoutMultiplier = day.replyTimeoutMultiplier > 0f ? day.replyTimeoutMultiplier : 1f;
            notifyTimer = UnityEngine.Random.Range(interval.x, interval.y);
            if (config != null) Censor.SetWords(config.profanity);
            feed.Clear();
            Current = null;
            banTimer = 0f;
            UnreadCount = 0;
        }

        void Update()
        {
            if (config == null || GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            if (banTimer > 0f)
            {
                banTimer -= Time.deltaTime;
                if (banTimer <= 0f)
                {
                    banTimer = 0f;
                    NotificationManager.Show("BAN LIFTED", "You may post on the forum again. Try to behave. (You won't.)", NotificationType.Info);
                    OnThreadChanged?.Invoke();
                }
            }

            if (InArgument)
            {
                if (!Current.opponentTyping)
                {
                    Current.replyTimer -= Time.deltaTime;
                    if (Current.replyTimer <= 0f)
                    {
                        AddSystem("You left them on read. They're telling the whole forum you ran away.");
                        LoseRound();
                    }
                }
                return;
            }

            var reviews = ReviewManager.Instance;
            if (IsBanned || reviews == null || !reviews.IsWritingReview) return;

            float t = TimeManager.Instance != null ? TimeManager.Instance.Normalized : 0f;
            notifyTimer -= Time.deltaTime * Mathf.Lerp(1f, 1.4f, t) * ForumActivity; // busier late at night, and the more famous you are
            if (notifyTimer <= 0f)
            {
                notifyTimer = UnityEngine.Random.Range(interval.x, interval.y);
                GenerateNotification();
            }
        }

        /// <summary>A forum notification. Rolls the argument chance exactly once per notification.</summary>
        public void GenerateNotification()
        {
            if (config == null) return;
            if (UnityEngine.Random.value < ArgumentChance && config.scenarios.Length > 0) StartArgument();
            else AddHarmlessNotification();
        }

        void AddHarmlessNotification()
        {
            if (config.harmlessNotifications.Length == 0) return;
            string user = RandomUser();
            string game = CurrentGameTitle();
            string text = TextTokens.Fill(PickFresh(config.harmlessNotifications), game, null, user);
            feed.Add(new ForumMessage { author = user, text = Censor.Apply(text), color = UserColor(user), kind = ForumMessageKind.Crowd });
            if (feed.Count > 25) feed.RemoveAt(0);
            ScoreManager.Instance?.ChangeReputation(1);
            NotificationManager.Show("MySmallAnimeList", Censor.Apply(text), NotificationType.Forum, 3.5f);
            OnFeedChanged?.Invoke();
        }

        /// <summary>A stranger replies to the review. Pass a scenario to pick the opponent, or null for a random one.</summary>
        public void StartArgument(ArgumentScenario scenario = null)
        {
            if (config == null || config.scenarios.Length == 0 || InArgument || IsBanned) return;
            var sc = scenario != null ? scenario : config.scenarios[UnityEngine.Random.Range(0, config.scenarios.Length)];
            Current = new ActiveArgument { scenario = sc, gameTitle = CurrentGameTitle(), replyTimer = ReplyTimeout };
            AddOpponent(sc.openingLine);
            RollOptions();
            ScoreManager.Instance?.Record(s => s.argumentsStarted++);
            UnreadCount++;
            AudioManager.Play(SfxId.ArgumentNotification);
            NotificationManager.Show("SOMEONE IS WRONG ON THE INTERNET",
                $"{sc.opponentName} replied to your review of {Current.gameTitle}. Open the Forum to respond!", NotificationType.Argument, 6f);
            OnThreadChanged?.Invoke();
        }

        void RollOptions()
        {
            var c = Current;
            c.options.Clear();
            int wanted = Mathf.Max(1, config.optionsPerRound);
            // Replies you were offered in the last few rounds sit out, so the choices keep changing.
            int memory = Mathf.Clamp(config.responses.Length - wanted * 2, 0, 20);
            var pool = new List<ArgumentResponse>();
            foreach (var r in config.responses)
                if (!recentReplies.Contains(r)) pool.Add(r);
            if (pool.Count < wanted) pool = new List<ArgumentResponse>(config.responses);
            for (int i = 0; i < wanted && pool.Count > 0; i++)
            {
                int k = UnityEngine.Random.Range(0, pool.Count);
                c.options.Add(pool[k]);
                recentReplies.Add(pool[k]);
                pool.RemoveAt(k);
            }
            while (recentReplies.Count > memory) recentReplies.RemoveAt(0);
        }

        /// <summary>Hidden matchup: how hard a reply style hits this opponent.</summary>
        public float Effectiveness(ArgumentScenario sc, ResponseStyle style)
        {
            if (sc == null || config == null) return 1f;
            if (style == sc.weakTo) return config.weakMultiplier;
            if (style == sc.resists) return config.resistMultiplier;
            return 1f;
        }

        public void Respond(int optionIndex)
        {
            if (!InArgument || Current.opponentTyping || IsBanned) return;
            if (optionIndex < 0 || optionIndex >= Current.options.Count) return;
            var c = Current;
            var r = c.options[optionIndex];
            c.options.Clear();

            AddPlayer(r.text);
            AudioManager.Play(SfxId.ForumSend);
            TimeManager.Instance?.AdvanceMinutes(r.timeCostMinutes);
            ScoreManager.Instance?.ChangeReputation(r.reputationDelta);

            float effect = Effectiveness(c.scenario, r.style);
            c.meter += Mathf.RoundToInt(r.power * effect) + UnityEngine.Random.Range(-config.randomSwing, config.randomSwing + 1);
            // Heated replies escalate; calm ones (escalation 0) cool the thread down a level.
            c.level = Mathf.Clamp(r.escalation > 0 ? c.level + r.escalation : c.level - 1, 1, config.maxEscalation);

            // Bystanders react to replies that clearly landed or backfired (the only feedback you get).
            if (UnityEngine.Random.value < config.crowdReactionChance)
            {
                var reactions = effect > 1f ? config.reactionsLanded : effect < 0f ? config.reactionsBackfired : null;
                if (reactions != null && reactions.Length > 0)
                {
                    string user = RandomUser();
                    AddMessage(user, PickFresh(reactions), UserColor(user), ForumMessageKind.Crowd);
                }
            }

            if (c.level >= config.crowdJoinLevel && !c.crowdJoined)
            {
                c.crowdJoined = true;
                bool forPlayer = c.meter >= 0;
                var lines = forPlayer ? config.crowdLinesForPlayer : config.crowdLinesForOpponent;
                for (int i = 0; i < 2 && lines.Length > 0; i++)
                {
                    string user = RandomUser();
                    AddMessage(user, PickFresh(lines), UserColor(user), ForumMessageKind.Crowd);
                }
                c.meter += forPlayer ? 12 : -12;
            }

            if (c.level >= config.warningLevel && !c.warned)
            {
                c.warned = true;
                var score = ScoreManager.Instance;
                int penalty = score != null ? score.Scoring.forumWarning : 0;
                AddSystem($"MODERATOR WARNING: This thread has been reported. Keep it civil or face a ban. ({ScoreManager.FormatDelta(penalty)} points, {WarningRepPenalty} reputation)");
                if (score != null)
                {
                    score.Record(s => s.warnings++);
                    score.AddScore(penalty, "Forum warning");
                    score.ChangeReputation(WarningRepPenalty);
                }
                AudioManager.Play(SfxId.Warning);
                NotificationManager.Show($"FORUM WARNING  {ScoreManager.FormatDelta(penalty)}", $"A moderator warned you. Watch it. ({ScoreManager.FormatDelta(penalty)} points, {WarningRepPenalty} reputation)", NotificationType.Warning);
            }

            // At max escalation only heated replies (ones that escalate further) can get you banned.
            if (c.level >= config.banLevel && r.escalation > 0)
            {
                c.banRisk += r.banRisk;
                if (UnityEngine.Random.value < config.baseBanChance + c.banRisk)
                {
                    Ban();
                    return;
                }
            }

            if (c.meter >= WinThreshold) { Win(); return; }
            if (c.meter <= config.loseThreshold) { LoseRound(); return; }
            StartCoroutine(OpponentReply());
        }

        IEnumerator OpponentReply()
        {
            var c = Current;
            c.opponentTyping = true;
            OnThreadChanged?.Invoke();
            yield return new WaitForSeconds(UnityEngine.Random.Range(1.2f, 2.4f));
            if (c != Current || c.IsOver) yield break;

            // They always hit back.
            c.meter -= Pressure();

            string line;
            var sc = c.scenario;
            if (c.meter >= 60 && sc.copeLines.Length > 0) line = PickFresh(sc.copeLines);
            else if (c.meter <= -40 && sc.smugLines.Length > 0) line = PickFresh(sc.smugLines);
            else if (c.level >= 2 && sc.insultLines.Length > 0 && UnityEngine.Random.value < 0.5f) line = PickFresh(sc.insultLines);
            else if (sc.pushLines.Length > 0) line = PickFresh(sc.pushLines);
            else line = sc.openingLine;
            AddOpponent(line);
            AudioManager.Play(SfxId.ForumReceive);
            OnThreadChanged?.Invoke();

            if (sc.followUpLines.Length > 0 && UnityEngine.Random.value < config.doublePostChance)
            {
                yield return new WaitForSeconds(UnityEngine.Random.Range(0.8f, 1.5f));
                if (c != Current || c.IsOver) yield break;
                c.meter -= Pressure(0.5f);
                AddOpponent(PickFresh(sc.followUpLines));
                AudioManager.Play(SfxId.ForumReceive);
            }

            c.opponentTyping = false;
            if (c.meter <= config.loseThreshold) { LoseRound(); yield break; }
            c.replyTimer = ReplyTimeout;
            RollOptions();
            if (!ForumIsOpen()) UnreadCount++;
            OnThreadChanged?.Invoke();
        }

        void Win()
        {
            var c = Current;
            AddOpponent(c.scenario.rageQuitLine);
            AddSystem($"{c.scenario.opponentName} has left the thread. ARGUMENT WON.");
            var score = ScoreManager.Instance;
            if (score != null)
            {
                score.Record(s => s.argumentsWon++);
                score.AddScore(score.Scoring.argumentWon, "Argument won");
                score.ChangeReputation(8);
            }
            AudioManager.Play(SfxId.ArgumentWin);
            NotificationManager.Show("ARGUMENT WON", $"{c.scenario.opponentName} rage-quit.", NotificationType.Success);
            End(ArgumentResult.Won);
        }

        /// <summary>
        /// The opponent wins this round. The loss counts, but they won't let it go: they bump the thread
        /// and the argument restarts from an even crowd. Typing stays blocked until you win.
        /// </summary>
        void LoseRound()
        {
            var c = Current;
            c.opponentTyping = false;
            AddOpponent(c.scenario.victoryLine);
            AddSystem("The crowd sided with them. ROUND LOST.");
            var score = ScoreManager.Instance;
            if (score != null)
            {
                score.Record(s => s.argumentsLost++);
                score.AddScore(score.Scoring.argumentLost, "Argument round lost");
                score.ChangeReputation(-8);
            }
            AudioManager.Play(SfxId.ArgumentLose);
            NotificationManager.Show("ROUND LOST", $"You got ratioed. {c.scenario.opponentName} bumped the thread. You still can't focus until you win.", NotificationType.Warning, 5f);

            c.roundsLost++;
            c.meter = 0;
            c.crowdJoined = false;
            if (c.scenario.rematchLines.Length > 0) AddOpponent(PickFresh(c.scenario.rematchLines));
            AddSystem($"{c.scenario.opponentName} bumped the thread. ROUND {c.roundsLost + 1}.");
            c.replyTimer = ReplyTimeout;
            RollOptions();
            if (!ForumIsOpen()) UnreadCount++;
            OnThreadChanged?.Invoke();
        }

        public const int WarningRepPenalty = -5;
        public const int BanRepPenalty = -10;

        /// <summary>Score lost to the last ban (shown on the forum's ban screen).</summary>
        public int LastBanPenalty { get; private set; }

        void Ban()
        {
            var score = ScoreManager.Instance;
            int penalty = score != null ? score.Scoring.temporaryBan : 0;
            LastBanPenalty = penalty;
            AddSystem($"Thread locked by the moderators. You have been TEMPORARILY BANNED from the forum for {config.banDurationSeconds:0} seconds. {ScoreManager.FormatDelta(penalty)} points, {BanRepPenalty} reputation.");
            banTimer = config.banDurationSeconds;
            if (score != null)
            {
                score.Record(s => s.bans++);
                score.AddScore(penalty, "Temporary ban");
                score.ChangeReputation(BanRepPenalty);
            }
            AudioManager.Play(SfxId.Ban);
            NotificationManager.Show($"TEMPORARILY BANNED  {ScoreManager.FormatDelta(penalty)}", $"The mods locked the thread and banned you: {ScoreManager.FormatDelta(penalty)} points, {BanRepPenalty} reputation. At least you can write reviews again.", NotificationType.Argument, 6f);
            End(ArgumentResult.Banned);
        }

        /// <summary>
        /// Closes the thread with no winner. The player can't do this (an argument must be won);
        /// the day ending at midnight or bedtime closes any open thread.
        /// </summary>
        public void Disengage()
        {
            if (!InArgument) return;
            AddSystem("The day is over. The thread dies unresolved.");
            ScoreManager.Instance?.Record(s => s.argumentsDisengaged++);
            End(ArgumentResult.Disengaged);
        }

        void End(ArgumentResult result)
        {
            if (Current == null) return;
            Current.result = result;
            Current.opponentTyping = false;
            Current.options.Clear();
            UnreadCount = 0;
            OnThreadChanged?.Invoke();
        }

        public void MarkRead()
        {
            if (UnreadCount == 0) return;
            UnreadCount = 0;
            OnThreadChanged?.Invoke();
        }

        static bool ForumIsOpen()
        {
            var cm = ComputerManager.Instance;
            return cm != null && cm.IsOpen && cm.CurrentApp == ComputerApp.Forum;
        }

        // ---------------- helpers ----------------

        void AddOpponent(string text)
        {
            var c = Current;
            AddMessage(c.scenario.opponentName, text, c.scenario.avatarColor, ForumMessageKind.Opponent);
        }

        void AddPlayer(string text) => AddMessage(PlayerName, text, PlayerColor, ForumMessageKind.Player);

        void AddSystem(string text) => AddMessage("SYSTEM", text, SystemColor, ForumMessageKind.System);

        void AddMessage(string author, string text, Color color, ForumMessageKind kind)
        {
            if (Current == null) return;
            Current.messages.Add(new ForumMessage { author = author, text = Censor.Apply(TextTokens.Fill(text, Current.gameTitle)), color = color, kind = kind });
        }

        string CurrentGameTitle()
        {
            var r = ReviewManager.Instance != null ? ReviewManager.Instance.Active : null;
            return r != null ? r.game.title : "that game";
        }

        string RandomUser() => config.randomUsernames.Length > 0 ? Pick(config.randomUsernames) : "anon";

        public static Color UserColor(string user)
        {
            int h = user != null ? user.GetHashCode() : 0;
            float hue = Mathf.Abs(h % 360) / 360f;
            return Color.HSVToRGB(hue, 0.55f, 0.95f);
        }

        static T Pick<T>(IList<T> list) => list[UnityEngine.Random.Range(0, list.Count)];

        readonly List<ArgumentResponse> recentReplies = new List<ArgumentResponse>();
        readonly Dictionary<object, List<int>> recentPicks = new Dictionary<object, List<int>>();

        /// <summary>Random line that skips the ones this list gave out most recently (up to half the list), so lines don't repeat back to back.</summary>
        string PickFresh(string[] list)
        {
            if (list == null || list.Length == 0) return "";
            if (list.Length == 1) return list[0];
            if (!recentPicks.TryGetValue(list, out var recent)) recentPicks[list] = recent = new List<int>();
            int memory = Mathf.Min(list.Length / 2, 8);
            var candidates = new List<int>();
            for (int i = 0; i < list.Length; i++)
                if (!recent.Contains(i)) candidates.Add(i);
            int k = candidates.Count > 0 ? candidates[UnityEngine.Random.Range(0, candidates.Count)] : UnityEngine.Random.Range(0, list.Length);
            recent.Add(k);
            while (recent.Count > memory) recent.RemoveAt(0);
            return list[k];
        }
    }
}
