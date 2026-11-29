using UnityEngine;

namespace CertifiedHater
{
    public enum SpawnArea { Desk, Floor }

    /// <summary>
    /// The only runtime spawner in the game: places trash and food prefabs on free desk/floor spots.
    /// </summary>
    public class ConsumableSpawner : MonoBehaviour
    {
        public static ConsumableSpawner Instance { get; private set; }

        [SerializeField] Transform[] deskPoints = new Transform[0];
        [SerializeField] Transform[] floorPoints = new Transform[0];
        [SerializeField] GameObject[] clutterPrefabs = new GameObject[0];
        [SerializeField] float clearRadius = 0.09f;
        [SerializeField] Transform spawnedRoot;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public GameObject Spawn(GameObject prefab, SpawnArea area)
        {
            var points = area == SpawnArea.Desk ? deskPoints : floorPoints;
            if (prefab == null || points == null || points.Length == 0) return null;
            Transform point = FindFreePoint(points);
            Vector3 pos = point.position + new Vector3(Random.Range(-0.03f, 0.03f), 0.01f, Random.Range(-0.03f, 0.03f));
            var go = SpawnAt(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            AudioManager.PlayAt(SfxId.Pop, pos, 0.6f);
            return go;
        }

        public GameObject SpawnAt(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            return Instantiate(prefab, position, rotation, spawnedRoot);
        }

        /// <summary>Drop a few random pieces of clutter on the desk and floor (meal mess on slobbier days).</summary>
        public void SpawnMess(int count)
        {
            if (clutterPrefabs == null || clutterPrefabs.Length == 0) return;
            for (int i = 0; i < count; i++)
                Spawn(clutterPrefabs[Random.Range(0, clutterPrefabs.Length)], i % 2 == 0 ? SpawnArea.Floor : SpawnArea.Desk);
        }

        public void SpawnInitialClutter(int count)
        {
            if (clutterPrefabs == null || clutterPrefabs.Length == 0) return;
            for (int i = 0; i < count; i++)
            {
                var prefab = clutterPrefabs[Random.Range(0, clutterPrefabs.Length)];
                var area = i % 3 == 0 ? SpawnArea.Desk : SpawnArea.Floor;
                var points = area == SpawnArea.Desk ? deskPoints : floorPoints;
                if (points.Length == 0) continue;
                var p = FindFreePoint(points);
                SpawnAt(prefab, p.position + new Vector3(Random.Range(-0.12f, 0.12f), 0.02f, Random.Range(-0.12f, 0.12f)),
                    Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }
        }

        Transform FindFreePoint(Transform[] points)
        {
            int start = Random.Range(0, points.Length);
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[(start + i) % points.Length];
                if (IsFree(p.position)) return p;
            }
            return points[start];
        }

        bool IsFree(Vector3 position)
        {
            var hits = Physics.OverlapSphere(position + Vector3.up * 0.06f, clearRadius, ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (h.attachedRigidbody != null) return false;
                if (h.GetComponentInParent<Consumable>() != null) return false;
            }
            return true;
        }
    }
}
