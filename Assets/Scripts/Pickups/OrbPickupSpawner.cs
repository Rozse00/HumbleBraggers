using UnityEngine;
using System.Collections.Generic; 

public class OrbPickupSpawner : MonoBehaviour
{
    #region Variables
    [Header("References")]
    [SerializeField] private RechargePickup pickupPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private Transform player;

    [Header("Spawning")]
    [SerializeField] private float spawnInterval = 10f;
    [SerializeField] private float intervalVariance = 3f;
    [SerializeField] private int maxActive = 2;
    [SerializeField] private float minDistanceFromPlayer = 4f;

    private GameObject[] occupants;   // the pickup currently at each spawn point (null = free)
    private readonly List<int> candidates = new List<int>();
    private float timer;
    #endregion

    #region Monobehavior Methods
    private void Awake()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            spawnPoints = new Transform[transform.childCount];
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                spawnPoints[i] = transform.GetChild(i);
            }
        }

        occupants = new GameObject[spawnPoints.Length];

        if (pickupPrefab == null) Debug.LogWarning("[OrbPickupSpawner] No pickup prefab assigned.", this);
        if (spawnPoints.Length == 0) Debug.LogWarning("[OrbPickupSpawner] No spawn points found.", this);
    }

    private void Start()
    {
        timer = NextInterval();
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = NextInterval();
        TrySpawn();
    }
    #endregion

    #region Spawning
    private void TrySpawn()
    {
        if (pickupPrefab == null || spawnPoints.Length == 0) return;
        if (ActiveCount() >= maxActive) return;

        // Free spawn points that aren't right next to the player
        candidates.Clear();
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null || occupants[i] != null) continue;

            if (player != null &&
                FlatDistance(player.position, spawnPoints[i].position) < minDistanceFromPlayer)
            {
                continue;
            }

            candidates.Add(i);
        }

        if (candidates.Count == 0) return;

        int pick = candidates[Random.Range(0, candidates.Count)];
        Transform point = spawnPoints[pick];

        RechargePickup spawned = Instantiate(pickupPrefab, point.position, point.rotation);
        occupants[pick] = spawned.gameObject;
    }

    // A collected pickup destroys itself, which makes its slot read as null again
    private int ActiveCount()
    {
        int count = 0;
        for (int i = 0; i < occupants.Length; i++)
        {
            if (occupants[i] != null) count++;
        }
        return count;
    }

    private float NextInterval()
    {
        return Mathf.Max(1f, spawnInterval + Random.Range(-intervalVariance, intervalVariance));
    }

    private static float FlatDistance(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x, dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }
    #endregion
}
