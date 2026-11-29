using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Spawns an item (trash, cola, burger, pizza). The event completes when that item reports
    /// completion through its DistractionToken (binned for trash, consumed for food/drink).
    /// </summary>
    [CreateAssetMenu(menuName = "Certified Hater/Distractions/Spawn Item Distraction", fileName = "Distraction_SpawnItem")]
    public class SpawnItemDistraction : DistractionEventDefinition
    {
        [Tooltip("One of these is picked at random each time the event fires.")]
        public GameObject[] itemPrefabs = new GameObject[0];
        public SpawnArea spawnArea = SpawnArea.Desk;
        [Tooltip("Trash alerts: spawn the day's 'pieces per trash alert' instead of one, and pick this event more often on slobbier days.")]
        public bool scalesWithSlobbiness;
        [Tooltip("Extra deadline seconds for each piece beyond the first.")]
        public float extraSecondsPerPiece = 4f;

        public override float WeightFor(DistractionContext context) => scalesWithSlobbiness ? weight * Mathf.Max(0.01f, context.trashEventWeight) : weight;

        public override bool CanStart(DistractionContext context) => itemPrefabs != null && itemPrefabs.Length > 0 && context.spawner != null;

        public override bool Begin(DistractionContext context, ActiveDistraction active)
        {
            int count = !scalesWithSlobbiness ? 1
                : context.manager != null ? context.manager.NextAlertTrashPieces(context.trashPerEvent)
                : Mathf.Max(1, context.trashPerEvent);
            for (int i = 0; i < count; i++)
            {
                var prefab = itemPrefabs[Random.Range(0, itemPrefabs.Length)];
                // Only trash can land on the floor; food and drinks always spawn on the desk.
                var area = scalesWithSlobbiness && spawnArea == SpawnArea.Desk && Random.value < context.floorSpawnChance ? SpawnArea.Floor : spawnArea;
                var go = context.spawner.Spawn(prefab, area);
                if (go == null) continue;
                DistractionToken.Attach(go, context.manager, active);
                active.targets.Add(go);
            }
            if (active.targets.Count == 0) return false;
            active.target = active.targets[0];
            active.total = active.remaining = active.targets.Count;
            active.duration += extraSecondsPerPiece * (active.total - 1);
            active.timeRemaining = active.duration;
            return true;
        }
    }
}
