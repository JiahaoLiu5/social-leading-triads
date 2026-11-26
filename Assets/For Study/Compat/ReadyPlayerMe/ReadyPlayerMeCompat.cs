// The study scenes were made with the Ready Player Me Unity SDK (MIT, see LICENSE.md in this folder).
// The service has been discontinued, and no study scene loads avatars from it: the AvatarLoader component is
// disabled everywhere. This file only provides the types that the original scripts and prefabs refer to.
using System;
using UnityEngine;

namespace ReadyPlayerMe.Core
{
    public enum BodyType { None, FullBody, HalfBody, FullBodyXR }

    public enum OutfitGender { None, Masculine, Feminine, Neutral }

    [Serializable]
    public struct AvatarMetadata
    {
        public BodyType BodyType;
        public OutfitGender OutfitGender;
        public DateTime UpdatedAt;
        public string SkinTone;
    }

    public class CompletionEventArgs : EventArgs
    {
        public string Url;
        public GameObject Avatar;
        public AvatarMetadata Metadata;
    }

    public class AvatarObjectLoader
    {
        public event EventHandler<CompletionEventArgs> OnCompleted;

        public void LoadAvatar(string url) =>
            Debug.LogWarning("Ready Player Me has been discontinued. Avatars cannot be loaded from a URL.");

        internal void Complete(CompletionEventArgs args) => OnCompleted?.Invoke(this, args);
    }

    public static class ApplicationData
    {
        public static void Log() { }
    }

    public static class AvatarMeshHelper
    {
        public static void TransferMesh(GameObject source, GameObject target) { }
    }
}