using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UnityEngine.Rendering;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Dresses one animated rig in any avatar of the catalog, as often as wanted. It takes the meshes and the bone
    /// proportions of the avatar prefab; the prefab is only read, never instantiated. A new body stays invisible until it
    /// has arrived at its place.
    /// </summary>
    public sealed class AvatarDresser : MonoBehaviour
    {
        private const float SettleDistance = 0.5f;
        private const float SettleSeconds = 0.2f;

        /// <summary>Pose of a bone in the rig prefab, restored before every change.</summary>
        private readonly struct BindPose
        {
            public readonly Vector3 position;
            public readonly Quaternion rotation;
            public readonly Vector3 scale;

            public BindPose(Transform bone)
            {
                position = bone.localPosition;
                rotation = bone.localRotation;
                scale = bone.localScale;
            }
        }

        [SerializeField] private Animator animator;
        [SerializeField] private RigBuilder rigBuilder;
        [SerializeField] private Transform armature;
        [SerializeField] private Avatar masculineRig;
        [SerializeField] private Avatar feminineRig;

        private readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        private readonly Dictionary<string, BindPose> bind = new Dictionary<string, BindPose>();
        private readonly Dictionary<string, SkinnedMeshRenderer> slots = new Dictionary<string, SkinnedMeshRenderer>();
        private int wanted = -1;
        private int held = -1;
        private bool hidden, settled;
        private Vector3 arrival;
        private float arrivalTime;

        /// <summary>Raised after the meshes have changed.</summary>
        public event Action Dressed;

        /// <summary>Id of the avatar the rig wears, or null.</summary>
        public string CurrentId { get; private set; }

        public IReadOnlyDictionary<string, SkinnedMeshRenderer> Slots => slots;

        /// <summary>Hides the whole body.</summary>
        public bool Hidden
        {
            get => hidden;
            set
            {
                hidden = value;
                ShowSlots();
            }
        }

        private void Awake()
        {
            // Bones only: the mesh nodes EyeLeft and EyeRight must not hide bones of the same name.
            foreach (Transform t in armature.GetComponentsInChildren<Transform>(true))
            {
                if (bones.ContainsKey(t.name)) continue;
                bones.Add(t.name, t);
                bind.Add(t.name, new BindPose(t));
            }
        }

        private void OnEnable()
        {
            settled = false;
            arrivalTime = 0f;
            arrival = transform.position;
            ShowSlots();
        }

        private void Update()
        {
            if (settled) return;
            Vector3 position = transform.position;
            if ((position - arrival).sqrMagnitude > SettleDistance * SettleDistance)
            {
                arrival = position;
                arrivalTime = 0f;
            }
            arrivalTime += Time.deltaTime;
            if (arrivalTime < SettleSeconds) return;
            settled = true;
            ShowSlots();
        }

        private void OnDestroy()
        {
            wanted = -1;
            if (held >= 0 && AvatarCache.Instance != null) AvatarCache.Instance.Release(held);
        }

        /// <summary>The bone with this name, or null.</summary>
        public Transform Bone(string boneName) => bones.TryGetValue(boneName, out Transform bone) ? bone : null;

        /// <summary>Loads an avatar of the catalog and puts it on as soon as it is there. -1 = not known yet.</summary>
        public void Wear(int index)
        {
            AvatarCache cache = AvatarCache.Instance;
            if (index < 0 || cache == null) return;
            if (!cache.Catalog.Contains(index))
            {
                Debug.LogWarning($"[AvatarDresser] There is no avatar {index}. Is the other build newer? Showing the first one.", this);
                index = 0;
            }
            if (index == wanted) return;
            wanted = index;
            cache.Acquire(index, entry => OnLoaded(index, entry));
        }

        private void OnLoaded(int index, AvatarEntry entry)
        {
            // The choice has changed while this one was loading, or the body is gone.
            if (this == null || index != wanted || entry == null || entry.prefab == null)
            {
                if (AvatarCache.Instance != null) AvatarCache.Instance.Release(index);
                return;
            }
            Dress(entry);
            if (held >= 0) AvatarCache.Instance.Release(held);
            held = index;
        }

        private void Dress(AvatarEntry entry)
        {
            Transform source = entry.prefab.transform;
            foreach (KeyValuePair<string, Transform> bone in bones)
            {
                BindPose pose = bind[bone.Key];
                bone.Value.localPosition = pose.position;
                bone.Value.localRotation = pose.rotation;
                bone.Value.localScale = pose.scale;
            }

            Avatar rig = entry.masculine ? masculineRig : feminineRig;
            bool rigChanged = animator.avatar != rig;
            if (rigChanged) animator.avatar = rig;

            foreach (Transform node in source.GetComponentsInChildren<Transform>(true))
            {
                if (node == source || !bones.TryGetValue(node.name, out Transform bone)) continue;
                bone.localPosition = node.localPosition;
                bone.localScale = node.localScale;
            }

            foreach (SkinnedMeshRenderer slot in slots.Values)
            {
                // A visible slot would still be skinned with the buffers of the mesh before.
                slot.enabled = false;
                slot.sharedMesh = null;
                slot.sharedMaterials = Array.Empty<Material>();
            }
            foreach (SkinnedMeshRenderer mesh in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (IsActiveBelow(mesh.transform, source)) Fill(mesh);
            ShowSlots();

            if (rigChanged) rigBuilder.Build();
            CurrentId = entry.id;
            Dressed?.Invoke();
        }

        private void Fill(SkinnedMeshRenderer source)
        {
            if (!slots.TryGetValue(source.name, out SkinnedMeshRenderer slot))
            {
                var go = new GameObject(source.name) { layer = gameObject.layer };
                go.transform.SetParent(transform, false);
                slot = go.AddComponent<SkinnedMeshRenderer>();
                slots.Add(source.name, slot);
            }
            slot.sharedMesh = source.sharedMesh;
            slot.sharedMaterials = source.sharedMaterials;

            Transform[] mapped = source.bones;
            for (int i = 0; i < mapped.Length; i++)
            {
                Transform bone = mapped[i] != null ? Bone(mapped[i].name) : null;
                if (bone == null) Debug.LogWarning($"[AvatarDresser] {source.name} uses a bone that the rig does not have.", this);
                mapped[i] = bone != null ? bone : transform;
            }
            slot.bones = mapped;
            slot.rootBone = source.rootBone != null ? Bone(source.rootBone.name) : null;

            for (int i = 0; i < slot.sharedMesh.blendShapeCount; i++) slot.SetBlendShapeWeight(i, 0f);
            // Mirrors show avatars that are outside the user's own view.
            slot.updateWhenOffscreen = true;
            slot.shadowCastingMode = Application.isMobilePlatform ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }

        private void ShowSlots()
        {
            foreach (SkinnedMeshRenderer slot in slots.Values) slot.enabled = settled && !hidden && slot.sharedMesh != null;
        }

        /// <summary>Prefab assets never report activeInHierarchy, so the chain is checked here.</summary>
        private static bool IsActiveBelow(Transform node, Transform root)
        {
            for (Transform t = node; t != null && t != root; t = t.parent)
                if (!t.gameObject.activeSelf) return false;
            return true;
        }
    }
}
