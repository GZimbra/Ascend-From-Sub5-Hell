using Sub5Hell.Dungeon;
using Sub5Hell.Items;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sub5Hell.Boss
{
    public sealed class BossSpawner : MonoBehaviour
    {
        private const string BossSpawnClipResource = "Audio/james";
        private const float BossSpawnVolume = 0.9f;

        private static AudioClip bossSpawnClip;

        [SerializeField] private GameObject bossPrefab;
        [SerializeField] private Transform player;
        [SerializeField] private Tilemap floorTilemap;
        [SerializeField] private Vector2 spawnPosition;

        private bool spawned;

        private void OnEnable()
        {
            if (ItemCollectionTracker.Instance != null)
            {
                ItemCollectionTracker.Instance.AllItemsCollected += SpawnBoss;
                if (ItemCollectionTracker.Instance.HasAllItems())
                {
                    SpawnBoss();
                }
            }
        }

        private void OnDisable()
        {
            if (ItemCollectionTracker.Instance != null)
            {
                ItemCollectionTracker.Instance.AllItemsCollected -= SpawnBoss;
            }
        }

        public void Configure(GameObject prefab, Transform target, Tilemap allowedFloorTilemap, Vector2 position)
        {
            bossPrefab = prefab;
            player = target;
            floorTilemap = allowedFloorTilemap;
            spawnPosition = position;
        }

        private void SpawnBoss()
        {
            if (spawned || bossPrefab == null)
            {
                return;
            }

            spawned = true;
            Vector2 finalPosition = ResolveSpawnPosition();
            GameObject bossObject = Instantiate(bossPrefab, finalPosition, Quaternion.identity);
            bossObject.name = "Boss_Final";
            PlayBossSpawnSound(finalPosition);

            BossController controller = bossObject.GetComponent<BossController>();
            controller?.SetPlayer(player);

            EntityLabyrinthLimiter limiter = bossObject.GetComponent<EntityLabyrinthLimiter>();
            limiter?.Configure(floorTilemap);
        }

        private Vector2 ResolveSpawnPosition()
        {
            if (floorTilemap == null)
            {
                return spawnPosition;
            }

            Vector3Int cell = floorTilemap.WorldToCell(spawnPosition);
            if (floorTilemap.HasTile(cell))
            {
                return floorTilemap.GetCellCenterWorld(cell);
            }

            return spawnPosition;
        }

        private static void PlayBossSpawnSound(Vector2 position)
        {
            bossSpawnClip ??= Resources.Load<AudioClip>(BossSpawnClipResource);
            if (bossSpawnClip == null)
            {
                return;
            }

            GameObject audioObject = new("BossSpawnOneShot");
            audioObject.transform.position = position;
            AudioSource source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.PlayOneShot(bossSpawnClip, BossSpawnVolume);
            Destroy(audioObject, bossSpawnClip.length + 0.1f);
        }
    }
}
