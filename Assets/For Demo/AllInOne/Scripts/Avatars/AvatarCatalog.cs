using System;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>The avatars users can choose from. The index in the list is the avatar id on the network.</summary>
    public sealed class AvatarCatalog : ScriptableObject
    {
        public const int ExpectedCount = 42;

        [Serializable]
        public sealed class Item
        {
            public string id;
            public string resourcePath;
            public bool masculine;
            public Texture2D thumbnail;
        }

        public Item[] items = Array.Empty<Item>();

        public int Count => items.Length;

        public bool Contains(int index) => index >= 0 && index < items.Length;

        public int IndexOf(string id) => Array.FindIndex(items, i => i.id == id);

        /// <summary>The neutral name shown to users.</summary>
        public static string Label(int index) => "Avatar " + (index + 1);
    }
}
