using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Base class for a distraction event. Subclass this (as a ScriptableObject) to add new event types.
    /// Begin() sets the event up in the world; completion is reported through a DistractionToken.
    /// </summary>
    public abstract class DistractionEventDefinition : ScriptableObject
    {
        public string eventName = "Distraction";
        [Tooltip("Short label shown in the HUD task list.")]
        public string taskLabel = "Do the thing";
        public string notificationTitle = "DISTRACTION";
        [Tooltip("Alert text. Keep it vague: no piece counts or exact deadlines.")]
        [TextArea] public string notificationBody = "";
        [Tooltip("Real seconds the player has to complete it before it counts as ignored.")]
        public float deadlineSeconds = 45f;
        [Tooltip("Relative chance of being picked by the random scheduler.")]
        public float weight = 1f;

        [Header("Mom")]
        [Tooltip("Missing the deadline makes Mom storm in and yell at you.")]
        public bool momYellsOnFail;
        [Tooltip("What Mom yells (one is picked at random).")]
        [TextArea] public string[] momLines = new string[0];
        [Tooltip("Extra score lost on top of the normal 'ignored' penalty.")]
        public int momScorePenalty = -15;
        [Tooltip("In-game minutes lost to the lecture.")]
        public int momLectureMinutes = 20;

        public virtual bool CanStart(DistractionContext context) => true;

        /// <summary>Relative chance of being picked today.</summary>
        public virtual float WeightFor(DistractionContext context) => weight;

        /// <summary>Set the event up. Return false if it could not start.</summary>
        public abstract bool Begin(DistractionContext context, ActiveDistraction active);

        public virtual void OnFailed(DistractionContext context, ActiveDistraction active) { }
    }

    /// <summary>World references handed to distraction definitions.</summary>
    public class DistractionContext
    {
        public DistractionManager manager;
        public ConsumableSpawner spawner;
        public TrashBin trashBin;
        /// <summary>Today's slobbiness (pieces per trash alert, how often trash alerts come).</summary>
        public int trashPerEvent = 1;
        public float trashEventWeight = 1f;
        /// <summary>Chance a desk item lands on the floor instead (later days make you stand up and walk).</summary>
        public float floorSpawnChance;
    }

    /// <summary>A distraction currently waiting to be handled.</summary>
    public class ActiveDistraction
    {
        public DistractionEventDefinition definition;
        public float duration;
        public float timeRemaining;
        public GameObject target;
        /// <summary>Every object that belongs to this task (several pieces of trash on later days).</summary>
        public readonly System.Collections.Generic.List<GameObject> targets = new System.Collections.Generic.List<GameObject>();
        /// <summary>Pieces still to deal with before the task is done.</summary>
        public int remaining = 1;
        public int total = 1;
        public bool finished;
        public float Normalized => duration > 0f ? Mathf.Clamp01(timeRemaining / duration) : 0f;
    }
}
