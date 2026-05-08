using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VehicleLinkedEnemySpawner : MonoBehaviour
{
    [Header("Linked Vehicle")]
    public EnemyVehicleHealth linkedVehicle;

    [Header("Spawn")]
    public GameObject enemyPrefab;
    public Transform[] spawnPoints;

    [Header("Spawn Timing")]
    public float spawnInterval = 6f;
    public int enemiesPerWave = 2;
    public int maxAliveEnemies = 6;

    [Header("Targets To Assign")]
    public Transform player;
    public Transform truck;

    [Header("Activation")]
    public bool startWhenPlayerOrTruckEnters = true;
    public bool startOnAwake = false;

    private readonly List<EnemyHealth> aliveEnemies = new List<EnemyHealth>();
    private Coroutine spawnRoutine;
    private bool activated;

    private void Start()
    {
        if (linkedVehicle != null)
            linkedVehicle.onDestroyed.AddListener(StopSpawning);

        if (startOnAwake)
            StartSpawning();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!startWhenPlayerOrTruckEnters) return;
        if (activated) return;

        bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<PlayerHealth>() != null;

        bool isTruck = false;

        if (truck != null)
            isTruck = other.transform == truck || other.transform.IsChildOf(truck);

        if (!isTruck && other.GetComponentInParent<TruckHealth>() != null)
            isTruck = true;

        if (!isPlayer && !isTruck) return;

        activated = true;
        StartSpawning();
    }

    public void StartSpawning()
    {
        if (spawnRoutine != null) return;
        if (linkedVehicle != null && linkedVehicle.IsDestroyed) return;

        spawnRoutine = StartCoroutine(SpawnLoop());
    }

    public void StopSpawning()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        Debug.Log("Vehicle linked spawner stopped.");
    }

    private IEnumerator SpawnLoop()
    {
        while (linkedVehicle != null && !linkedVehicle.IsDestroyed)
        {
            CleanupDeadEnemies();

            if (aliveEnemies.Count < maxAliveEnemies)
                SpawnWave();

            yield return new WaitForSeconds(spawnInterval);
        }

        StopSpawning();
    }

    private void SpawnWave()
    {
        if (enemyPrefab == null) return;
        if (spawnPoints == null || spawnPoints.Length == 0) return;

        int spawned = 0;

        for (int i = 0; i < spawnPoints.Length && spawned < enemiesPerWave; i++)
        {
            Transform spawnPoint = spawnPoints[i];
            if (spawnPoint == null) continue;

            GameObject enemyObject = Instantiate(enemyPrefab, spawnPoint.position, spawnPoint.rotation);

            EnemyAI enemyAI = enemyObject.GetComponent<EnemyAI>();
            if (enemyAI != null)
            {
                enemyAI.player = player;
                enemyAI.truck = truck;
            }

            EnemyHealth enemyHealth = enemyObject.GetComponent<EnemyHealth>();
            if (enemyHealth != null)
            {
                aliveEnemies.Add(enemyHealth);
                enemyHealth.OnDeath += () => aliveEnemies.Remove(enemyHealth);
            }

            spawned++;
        }
    }

    private void CleanupDeadEnemies()
    {
        aliveEnemies.RemoveAll(enemy => enemy == null || enemy.IsDead);
    }
}