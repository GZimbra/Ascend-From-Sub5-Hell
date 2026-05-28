using System.Collections;
using System.Collections.Generic;
using Sub5Hell.Dungeon;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sub5Hell.Enemy
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] private GameObject[] enemyPrefabs;
        [SerializeField] private Transform player;
        [SerializeField] private Tilemap floorTilemap;
        [SerializeField] private int maxActiveEnemies = 4;
        [SerializeField] private float spawnInterval = 6f;
        [SerializeField] private float initialDelay = 1f;
        [SerializeField] private float playerBlockRadius = 8f;
        [SerializeField] private float spawnRadius = 1.5f;

        private readonly List<EnemyHealth> activeEnemies = new();
        private Coroutine spawnRoutine;

        private void OnEnable()
        {
            spawnRoutine = StartCoroutine(SpawnLoop());
        }

        private void OnDisable()
        {
            if (spawnRoutine != null)
            {
                StopCoroutine(spawnRoutine);
            }
        }

        public void Configure(GameObject[] prefabs, Transform target, Tilemap allowedFloorTilemap, int maxActive, float interval)
        {
            enemyPrefabs = prefabs;
            player = target;
            floorTilemap = allowedFloorTilemap;
            maxActiveEnemies = Mathf.Max(1, maxActive);
            spawnInterval = Mathf.Max(0.5f, interval);
        }

        private IEnumerator SpawnLoop()
        {
            yield return new WaitForSeconds(initialDelay);
            WaitForSeconds wait = new(spawnInterval);
            while (true)
            {
                PruneDeadEnemies();
                TrySpawn();
                yield return wait;
            }
        }

        private void TrySpawn()
        {
            if (enemyPrefabs == null || enemyPrefabs.Length == 0 || activeEnemies.Count >= maxActiveEnemies)
            {
                return;
            }

            AcquirePlayerIfNeeded();
            if (player != null)
            {
                float distance = Vector2.Distance(transform.position, player.position);
                if (distance < playerBlockRadius || IsVisibleToCamera(transform.position))
                {
                    return;
                }
            }

            GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
            if (prefab == null || !TryGetSpawnPosition(out Vector2 spawnPosition))
            {
                return;
            }

            GameObject enemyObject = Instantiate(prefab, spawnPosition, Quaternion.identity);
            enemyObject.name = $"{prefab.name}_Spawned";
            EnemyBase enemy = enemyObject.GetComponent<EnemyBase>();
            enemy?.SetPlayer(player);

            EntityLabyrinthLimiter limiter = enemyObject.GetComponent<EntityLabyrinthLimiter>();
            limiter?.Configure(floorTilemap);

            EnemyHealth health = enemyObject.GetComponent<EnemyHealth>();
            if (health != null)
            {
                activeEnemies.Add(health);
                health.Died += OnEnemyDied;
            }
        }

        private bool TryGetSpawnPosition(out Vector2 spawnPosition)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector2 candidate = (Vector2)transform.position + Random.insideUnitCircle * spawnRadius;
                if (floorTilemap != null)
                {
                    Vector3Int cell = floorTilemap.WorldToCell(candidate);
                    if (!floorTilemap.HasTile(cell))
                    {
                        continue;
                    }

                    candidate = floorTilemap.GetCellCenterWorld(cell);
                }

                if (Physics2D.OverlapCircle(candidate, 0.48f, LayerMask.GetMask("Wall")) == null)
                {
                    spawnPosition = candidate;
                    return true;
                }
            }

            spawnPosition = transform.position;
            return false;
        }

        private void OnEnemyDied(EnemyHealth enemy)
        {
            if (enemy != null)
            {
                enemy.Died -= OnEnemyDied;
                activeEnemies.Remove(enemy);
            }
        }

        private void PruneDeadEnemies()
        {
            for (int i = activeEnemies.Count - 1; i >= 0; i--)
            {
                if (activeEnemies[i] == null || activeEnemies[i].IsDead)
                {
                    activeEnemies.RemoveAt(i);
                }
            }
        }

        private void AcquirePlayerIfNeeded()
        {
            if (player != null)
            {
                return;
            }

            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            player = playerObject != null ? playerObject.transform : null;
        }

        private static bool IsVisibleToCamera(Vector3 position)
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return false;
            }

            Vector3 viewport = camera.WorldToViewportPoint(position);
            return viewport.z > 0f && viewport.x > -0.08f && viewport.x < 1.08f && viewport.y > -0.08f && viewport.y < 1.08f;
        }
    }
}
