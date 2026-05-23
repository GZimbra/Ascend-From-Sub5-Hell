using System;
using System.Collections.Generic;
using Sub5Hell.Boss;
using Sub5Hell.Core;
using UnityEngine;

namespace Sub5Hell.Items
{
    /// <summary>
    /// Runtime item identifiers for the three mandatory boss unlock pickups.
    /// </summary>
    public enum ItemType
    {
        PedacoDeGelo,
        Gwasha,
        AguaDeCoco
    }

    /// <summary>
    /// Attach to an empty GameObject named "ItemCollectionTracker" in GameScene.
    /// Tracks the three key items and unlocks the boss room door.
    /// </summary>
    public sealed class ItemCollectionTracker : MonoBehaviour
    {
        public static ItemCollectionTracker Instance { get; private set; }

        public event Action<ItemType> ItemCollected;
        public event Action AllItemsCollected;

        [SerializeField] private Collider2D bossDoorCollider;
        [SerializeField] private GameObject bossDoorVisual;
        [SerializeField] private JamesSaphire boss;
        [SerializeField] private string unlockSfx = "boss_door_unlock";

        private readonly HashSet<ItemType> collected = new();

        public int Count => collected.Count;
        public int RequiredCount => 3;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        /// <summary>
        /// Registers an item. When all three unique items are collected, the boss door is unlocked.
        /// </summary>
        public bool Register(ItemType itemType)
        {
            if (!collected.Add(itemType))
            {
                return false;
            }

            ItemCollected?.Invoke(itemType);

            if (collected.Count >= RequiredCount)
            {
                UnlockBossRoom();
            }

            return true;
        }

        /// <summary>
        /// Returns true if a given item has been collected.
        /// </summary>
        public bool Has(ItemType itemType)
        {
            return collected.Contains(itemType);
        }

        /// <summary>
        /// Returns true when all required items are collected.
        /// </summary>
        public bool HasAllItems()
        {
            return collected.Count >= RequiredCount;
        }

        /// <summary>
        /// Clears collected state. Useful when reusing the same scene without full reload.
        /// </summary>
        public void ResetCollection()
        {
            collected.Clear();
            if (bossDoorCollider != null)
            {
                bossDoorCollider.enabled = true;
            }

            if (bossDoorVisual != null)
            {
                bossDoorVisual.SetActive(true);
            }

            if (boss != null)
            {
                boss.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Assigns the boss-room door collider created by the dungeon generator.
        /// </summary>
        public void SetBossDoor(Collider2D doorCollider, GameObject doorVisual)
        {
            bossDoorCollider = doorCollider;
            bossDoorVisual = doorVisual;
        }

        public void SetBoss(JamesSaphire bossInstance)
        {
            boss = bossInstance;
            if (boss == null)
            {
                return;
            }

            if (HasAllItems())
            {
                boss.gameObject.SetActive(true);
                boss.Activate();
                return;
            }

            if (!HasAllItems())
            {
                boss.gameObject.SetActive(false);
            }
        }

        private void UnlockBossRoom()
        {
            if (bossDoorCollider != null)
            {
                bossDoorCollider.enabled = false;
            }

            if (bossDoorVisual != null)
            {
                bossDoorVisual.SetActive(false);
            }

            if (boss != null)
            {
                boss.gameObject.SetActive(true);
                boss.Activate();
            }

            AudioManager.Instance?.Play(unlockSfx);
            AllItemsCollected?.Invoke();
        }
    }
}
