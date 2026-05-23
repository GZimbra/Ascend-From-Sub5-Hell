using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sub5Hell.Dungeon
{
    /// <summary>
    /// Attach to moving gameplay entities spawned inside GameScene.
    /// Keeps the entity inside generated floor/corridor tiles.
    /// </summary>
    public sealed class EntityLabyrinthLimiter : MonoBehaviour
    {
        [SerializeField] private Tilemap floorTilemap;

        private Rigidbody2D rb;
        private Vector2 lastValidPosition;
        private bool initialized;
        private bool hasValidFloor;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            lastValidPosition = transform.position;
        }

        private void LateUpdate()
        {
            if (floorTilemap == null || !hasValidFloor)
            {
                return;
            }

            if (IsFootprintInsideFloor(transform.position))
            {
                lastValidPosition = transform.position;
                initialized = true;
                return;
            }

            if (!initialized)
            {
                lastValidPosition = FindNearestValidPosition(transform.position);
                initialized = true;
            }

            if (rb != null)
            {
                rb.position = lastValidPosition;
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                transform.position = lastValidPosition;
            }
        }

        /// <summary>
        /// Assigns the floor tilemap used as the allowed movement area.
        /// </summary>
        public void Configure(Tilemap allowedFloorTilemap)
        {
            floorTilemap = allowedFloorTilemap;
            hasValidFloor = floorTilemap != null && floorTilemap.cellBounds.size.x > 0 && floorTilemap.cellBounds.size.y > 0;
            if (!hasValidFloor)
            {
                lastValidPosition = transform.position;
                initialized = false;
                return;
            }

            lastValidPosition = floorTilemap != null && !IsFootprintInsideFloor(transform.position)
                ? FindNearestValidPosition(transform.position)
                : (Vector2)transform.position;
            initialized = true;
        }

        private bool IsFootprintInsideFloor(Vector2 position)
        {
            if (floorTilemap == null)
            {
                return true;
            }

            return floorTilemap.HasTile(floorTilemap.WorldToCell(position));
        }

        private Vector2 FindNearestValidPosition(Vector2 origin)
        {
            if (floorTilemap == null)
            {
                return origin;
            }

            Vector3Int originCell = floorTilemap.WorldToCell(origin);
            for (int radius = 1; radius <= 8; radius++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    for (int y = -radius; y <= radius; y++)
                    {
                        Vector3Int cell = originCell + new Vector3Int(x, y, 0);
                        if (floorTilemap.HasTile(cell))
                        {
                            return floorTilemap.GetCellCenterWorld(cell);
                        }
                    }
                }
            }

            return origin;
        }
    }
}
