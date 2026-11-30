using System;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Hidden from the player: replies are never labelled. Each opponent is weak to one style and shrugs off another.</summary>
    public enum ResponseStyle { Aggressive, Sarcastic, Intellectual }

    [Serializable]
    public class ArgumentResponse
    {
        [TextArea] public string text = "Touch grass.";
        public ResponseStyle style = ResponseStyle.Sarcastic;
        [Tooltip("How much this swings the argument toward the player (can be negative).")]
        public int power = 25;
        [Tooltip("Escalation levels added (0-2).")]
        public int escalation = 1;
        public int reputationDelta = 1;
        [Tooltip("In-game minutes this reply costs.")]
        public int timeCostMinutes = 8;
        [Tooltip("Added to the ban risk once the argument is at the ban level.")]
        [Range(0f, 1f)] public float banRisk = 0.1f;
    }

    /// <summary>Tuning and content for forum notifications and arguments.</summary>
    [CreateAssetMenu(menuName = "Certified Hater/Argument Config", fileName = "ArgumentConfig")]
    public class ArgumentConfig : ScriptableObject
    {
        [Header("Forum notifications")]
        [Tooltip("Chance that a generated forum notification becomes an argument.")]
        [Range(0f, 1f)] public float argumentChance = 0.2f;
        [Tooltip("{user} and {game} (or {title}) are replaced; {GAME} gives the title in caps.")]
        [TextArea] public string[] harmlessNotifications = new string[0];
        public string[] randomUsernames = new string[0];

        [Header("Reputation draws traffic")]
        [Tooltip("Reputation at which the forum runs at its normal pace (the starting reputation).")]
        public int reputationBaseline = 50;
        [Tooltip("Reputation above the baseline needed for +100% forum notifications.")]
        public int reputationPerDoubling = 100;
        public float minForumActivity = 0.75f;
        public float maxForumActivity = 2.5f;

        [Header("Arguments")]
        public ArgumentScenario[] scenarios = new ArgumentScenario[0];
        public ArgumentResponse[] responses = new ArgumentResponse[0];
        public int optionsPerRound = 4;
        [Tooltip("Meter needed to win. Higher = longer arguments.")]
        public int winThreshold = 150;
        [Tooltip("Meter at which the round is lost (the opponent then bumps the thread for a rematch).")]
        public int loseThreshold = -100;
        public int randomSwing = 10;
        [Tooltip("Power multiplier when the reply hits the opponent's weak spot.")]
        public float weakMultiplier = 1.7f;
        [Tooltip("Power multiplier when the opponent shrugs the reply off (negative = it backfires).")]
        public float resistMultiplier = -0.6f;
        [Tooltip("Meter the opponent claws back with every reply (min, max).")]
        public Vector2Int opponentPressure = new Vector2Int(10, 20);
        [Tooltip("Chance the opponent posts a second message right after the first.")]
        [Range(0f, 1f)] public float doublePostChance = 0.35f;
        [Tooltip("Chance a bystander reacts when a reply lands or backfires.")]
        [Range(0f, 1f)] public float crowdReactionChance = 0.6f;
        public int maxEscalation = 5;
        public int crowdJoinLevel = 3;
        public int warningLevel = 4;
        public int banLevel = 5;
        [Tooltip("Ban chance for each heated reply (escalation > 0) at the ban level, on top of the ban risk those replies have built up. Calm replies are never banned.")]
        [Range(0f, 1f)] public float baseBanChance = 0.1f;
        public float banDurationSeconds = 60f;
        [Tooltip("Seconds of no reply before the opponent claims the win (counts as a lost round).")]
        public float replyTimeoutSeconds = 45f;
        [TextArea] public string[] crowdLinesForPlayer = new string[0];
        [TextArea] public string[] crowdLinesForOpponent = new string[0];

        [Tooltip("Bystander lines after a reply that landed / backfired.")]
        [TextArea] public string[] reactionsLanded = new string[0];
        [TextArea] public string[] reactionsBackfired = new string[0];

        [Header("Censoring")]
        [Tooltip("Actual curse words only (safety net). Mild insults like moron or dumb are allowed and shown as-is.")]
        public string[] profanity = new string[0];
    }
}
