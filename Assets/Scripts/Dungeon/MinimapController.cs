using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Sub5Hell.Dungeon
{
    /// <summary>
    /// Attach to a UI RectTransform named "Minimap". Draws explored rooms, player dot and pulsing boss room.
    /// </summary>
    public sealed class MinimapController : MonoBehaviour
    {
        [SerializeField] private DungeonGenerator generator;
        [SerializeField] private RectTransform roomContainer;
        [SerializeField] private Image roomImagePrefab;
        [SerializeField] private Image playerDot;
        [SerializeField] private Transform player;
        [SerializeField] private Vector2 minimapSize = new(180f, 140f);
        [SerializeField] private Color exploredColor = new(0.12f, 0.12f, 0.12f, 0.85f);
        [SerializeField] private Color bossColor = new(1f, 0.05f, 0.05f, 0.8f);

        private readonly Dictionary<RoomData, Image> roomImages = new();
        private RectInt bounds;

        private void Start()
        {
            generator ??= FindAnyObjectByType<DungeonGenerator>();
            if (player == null)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                player = playerObject != null ? playerObject.transform : null;
            }

            Build();
        }

        private void Update()
        {
            if (roomImages.Count == 0 && generator != null && generator.Rooms.Count > 0)
            {
                Build();
            }

            RefreshRooms();
            RefreshPlayer();
        }

        /// <summary>
        /// Rebuilds minimap images from the current dungeon rooms.
        /// </summary>
        public void Build()
        {
            if (generator == null || roomContainer == null || roomImagePrefab == null || generator.Rooms.Count == 0)
            {
                return;
            }

            foreach (Transform child in roomContainer)
            {
                Destroy(child.gameObject);
            }

            roomImages.Clear();
            int minX = generator.Rooms.Min(r => r.Bounds.xMin);
            int minY = generator.Rooms.Min(r => r.Bounds.yMin);
            int maxX = generator.Rooms.Max(r => r.Bounds.xMax);
            int maxY = generator.Rooms.Max(r => r.Bounds.yMax);
            bounds = new RectInt(minX, minY, maxX - minX, maxY - minY);

            foreach (RoomData room in generator.Rooms)
            {
                Image image = Instantiate(roomImagePrefab, roomContainer);
                RectTransform rect = image.rectTransform;
                rect.anchoredPosition = Map(room.Center);
                rect.sizeDelta = new Vector2(room.Bounds.width / (float)bounds.width * minimapSize.x, room.Bounds.height / (float)bounds.height * minimapSize.y);
                image.color = Color.clear;
                roomImages[room] = image;
            }
        }

        private void RefreshRooms()
        {
            foreach (KeyValuePair<RoomData, Image> pair in roomImages)
            {
                RoomData room = pair.Key;
                Image image = pair.Value;
                if (!room.Explored && room.Kind != RoomData.RoomKind.Boss)
                {
                    image.color = Color.clear;
                    continue;
                }

                Color target = room.Kind == RoomData.RoomKind.Boss ? bossColor : exploredColor;
                if (room.Kind == RoomData.RoomKind.Boss)
                {
                    target.a *= 0.55f + Mathf.PingPong(Time.time * 1.6f, 0.45f);
                }

                image.color = target;
            }
        }

        private void RefreshPlayer()
        {
            if (player == null || playerDot == null)
            {
                return;
            }

            playerDot.rectTransform.anchoredPosition = Map(Vector2Int.RoundToInt(player.position));
        }

        private Vector2 Map(Vector2Int tile)
        {
            float x = (tile.x - bounds.xMin) / Mathf.Max(1f, bounds.width) * minimapSize.x - minimapSize.x * 0.5f;
            float y = (tile.y - bounds.yMin) / Mathf.Max(1f, bounds.height) * minimapSize.y - minimapSize.y * 0.5f;
            return new Vector2(x, y);
        }
    }
}
