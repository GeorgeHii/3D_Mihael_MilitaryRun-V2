using UnityEngine;

public class EnemySpawnerTrigger : MonoBehaviour
{
    [Header("Spawn")]
    public GameObject enemyPrefab;
    public Transform[] spawnPoints;
    public bool oneShot = true;
    public int enemiesPerPoint = 1;

    [Header("Targets To Assign")]
    public Transform player;
    public Transform truck;

    bool done;

    void OnTriggerEnter(Collider other)
    {
        if (done && oneShot) return;

        // Is it the player?
        bool isPlayer = other.CompareTag("Player");

        // Is it the truck (the truck object itself or any of its children)?
        bool isTruckHit = truck != null && (other.transform == truck || other.transform.IsChildOf(truck));

        if (!isPlayer && !isTruckHit) return;

        SpawnAll();
        done = true;
    }

    void SpawnAll()
    {
        foreach (var sp in spawnPoints)
        {
            for (int i = 0; i < enemiesPerPoint; i++)
            {
                var e = Instantiate(enemyPrefab, sp.position, sp.rotation);
                var ai = e.GetComponent<EnemyAI>();
                if (ai != null) { ai.player = player; ai.truck = truck; }
            }
        }
    }
}
