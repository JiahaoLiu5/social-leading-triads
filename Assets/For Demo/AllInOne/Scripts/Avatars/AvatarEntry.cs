using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// One avatar that is loaded on demand. Nothing else may reference avatar prefabs, otherwise all 42 avatars
    /// (about 430 MB) are loaded with the scene.
    /// </summary>
    public sealed class AvatarEntry : ScriptableObject
    {
        public string id;
        public bool masculine;
        public GameObject prefab;
    }
}
