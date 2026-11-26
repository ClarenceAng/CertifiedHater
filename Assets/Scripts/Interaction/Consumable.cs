using System.Collections;
using UnityEngine;

namespace CertifiedHater
{
    public enum ConsumableKind { Drink, Food }

    /// <summary>Cola, burger, pizza... Press E to eat/drink it. Leaves trash behind.</summary>
    public class Consumable : InteractableBase
    {
        [SerializeField] ConsumableKind kind = ConsumableKind.Food;
        [SerializeField] string displayName = "burger";
        [SerializeField] int bites = 3;
        [SerializeField] GameObject leftoverPrefab;
        [Header("Optional typing boost (cola)")]
        [SerializeField] float typingBoostMultiplier = 1f;
        [SerializeField] float typingBoostSeconds = 0f;

        Vector3 spawnPosition;
        Quaternion spawnRotation;
        bool consuming;

        public bool IsDrink => kind == ConsumableKind.Drink;
        public int Bites => Mathf.Max(1, bites);
        public Vector3 OriginalScale { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            OriginalScale = transform.localScale;
        }

        void Start()
        {
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            StartCoroutine(PopIn());
        }

        IEnumerator PopIn()
        {
            Vector3 target = transform.localScale;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f)
            {
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.25f;
                transform.localScale = target * Mathf.Min(1f, t * 1.4f) * s;
                yield return null;
            }
            transform.localScale = target;
        }

        public override string GetPrompt()
        {
            if (consuming) return null;
            var inv = InventoryManager.Instance;
            if (inv != null && inv.HandsFull) return "Hands full";
            return (IsDrink ? "Drink " : "Eat ") + displayName;
        }

        public override bool CanInteract()
        {
            var inv = InventoryManager.Instance;
            return !consuming && inv != null && inv.CanConsume;
        }

        protected override void OnInteract()
        {
            InventoryManager.Instance.Consume(this);
        }

        public void BeginConsume()
        {
            consuming = true;
            StopAllCoroutines();
            transform.localScale = OriginalScale;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            var rb = GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
        }

        public void FinishConsume()
        {
            var score = ScoreManager.Instance;
            if (score != null)
            {
                if (IsDrink) score.Record(s => s.colaConsumed++);
                else score.Record(s => s.foodConsumed++);
            }
            if (typingBoostSeconds > 0f && ReviewManager.Instance != null)
            {
                ReviewManager.Instance.ApplyTypingBoost(typingBoostMultiplier, typingBoostSeconds);
                NotificationManager.Show("CAFFEINE RUSH", "Your fingers are moving faster. Enjoy it while it lasts.", NotificationType.Success);
            }
            DistractionToken.CompleteOn(gameObject);
            if (leftoverPrefab != null && ConsumableSpawner.Instance != null)
                ConsumableSpawner.Instance.SpawnAt(leftoverPrefab, spawnPosition, spawnRotation);
            // Slobbier every day: meals leave extra mess lying around.
            int mess = GameManager.Instance != null && GameManager.Instance.Day != null ? GameManager.Instance.Day.mealMess : 0;
            if (mess > 0 && DistractionManager.Instance != null) mess = DistractionManager.Instance.NextMealMessPieces(mess);
            if (mess > 0 && ConsumableSpawner.Instance != null) ConsumableSpawner.Instance.SpawnMess(mess);
            Destroy(gameObject);
        }
    }
}
