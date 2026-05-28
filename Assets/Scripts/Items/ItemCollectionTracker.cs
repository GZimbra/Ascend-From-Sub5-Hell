using System;
using System.Collections.Generic;
using Sub5Hell.Core;
using UnityEngine;

namespace Sub5Hell.Items
{
    /// <summary>
    /// Runtime item identifiers for the three mandatory progression pickups.
    /// </summary>
    public enum ItemType
    {
        PedacoDeGelo,
        Gwasha,
        AguaDeCoco
    }

    /// <summary>
    /// Attach to an empty GameObject named "ItemCollectionTracker" in GameScene.
    /// Tracks the three key items and unlocks final progression.
    /// </summary>
    public sealed class ItemCollectionTracker : MonoBehaviour
    {
        public static ItemCollectionTracker Instance { get; private set; }

        public event Action<ItemType> ItemCollected;
        public event Action AllItemsCollected;

        [SerializeField] private string completionSfx = "item_collect";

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
        /// Registers an item. When all three unique items are collected, final progression is unlocked.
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
                CompleteCollection();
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
        }

        private void CompleteCollection()
        {
            AudioManager.Instance?.Play(completionSfx);
            AllItemsCollected?.Invoke();
        }
    }
}
