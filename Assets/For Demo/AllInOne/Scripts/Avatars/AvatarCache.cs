using System;
using System.Collections.Generic;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Loads avatars when somebody wears them and unloads them when nobody does. One avatar takes 25 to 40 MB, so at most
    /// the avatars on screen plus the one that is being loaded stay in memory.
    /// </summary>
    public sealed class AvatarCache : MonoBehaviour
    {
        private const float MinUnloadInterval = 5f;

        /// <summary>An avatar that is loaded or loading, and how many users it has.</summary>
        private sealed class Slot
        {
            public int users;
            public AvatarEntry entry;
            public ResourceRequest request;
            public readonly List<Action<AvatarEntry>> waiting = new List<Action<AvatarEntry>>();
        }

        [SerializeField] private AvatarCatalog catalog;

        private readonly Dictionary<int, Slot> slots = new Dictionary<int, Slot>();
        private bool unloadPending;
        private float lastUnload = -100f;

        public static AvatarCache Instance { get; private set; }

        public AvatarCatalog Catalog => catalog;

        public int LoadedCount => slots.Count;

        private void Awake()
        {
            Instance = this;
            Application.backgroundLoadingPriority = ThreadPriority.Low;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Loads an avatar. Every call needs one Release, also when the load failed (the entry is null then).</summary>
        public void Acquire(int index, Action<AvatarEntry> ready)
        {
            if (!catalog.Contains(index))
            {
                ready(null);
                return;
            }
            if (!slots.TryGetValue(index, out Slot slot))
            {
                slot = new Slot { request = Resources.LoadAsync<AvatarEntry>(catalog.items[index].resourcePath) };
                slots.Add(index, slot);
                Slot loading = slot;
                slot.request.completed += _ => Finish(index, loading);
            }
            slot.users++;
            if (slot.entry != null) ready(slot.entry);
            else slot.waiting.Add(ready);
        }

        public void Release(int index)
        {
            if (!slots.TryGetValue(index, out Slot slot) || --slot.users > 0) return;
            slots.Remove(index);
            unloadPending = true;
        }

        private void Finish(int index, Slot slot)
        {
            slot.entry = slot.request.asset as AvatarEntry;
            slot.request = null;
            if (slot.entry == null) Debug.LogError($"[AvatarCache] {catalog.items[index].resourcePath} could not be loaded.");
            foreach (Action<AvatarEntry> ready in slot.waiting) ready(slot.entry);
            slot.waiting.Clear();
        }

        private void Update()
        {
            if (!unloadPending || Time.unscaledTime - lastUnload < MinUnloadInterval) return;
            unloadPending = false;
            lastUnload = Time.unscaledTime;
            Resources.UnloadUnusedAssets();
        }
    }
}
