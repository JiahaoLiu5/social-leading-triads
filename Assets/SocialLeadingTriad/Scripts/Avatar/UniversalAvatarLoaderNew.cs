using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dresses the animated rig in the meshes of another avatar prefab. It picks the matching humanoid rig,
/// copies bone positions and scales by name, and rebinds the source meshes to the target skeleton.
/// The source prefab is only read, never instantiated.
/// </summary>
public class UniversalAvatarLoaderNew : MonoBehaviour
{
    /// <summary>How the humanoid rig of the target Animator is chosen.</summary>
    public enum RigSelection { ByPrefabName, Masculine, Feminine }

    [Header("1. Source")]
    [Tooltip("Avatar prefab whose meshes and bone proportions are used.")]
    public GameObject sourcePrefab;

    [Header("2. Target")]
    [Tooltip("Rigged avatar in the scene that receives the meshes.")]
    [SerializeField] private GameObject targetAvatar;

    [Header("3. Skeleton")]
    [Tooltip("Choose the rig from the keywords below, or set it explicitly.")]
    [SerializeField] private RigSelection rigSelection = RigSelection.ByPrefabName;

    [Tooltip("Use the masculine rig when the prefab name contains none of the keywords.")]
    [SerializeField] private bool forceMale = false;

    [Tooltip("Avatar asset of Masculine_XR.fbx.")]
    [SerializeField] private Avatar maleAvatarRig;

    [Tooltip("Avatar asset of Feminine_XR.fbx.")]
    [SerializeField] private Avatar femaleAvatarRig;

    [Tooltip("Lower-case keywords in the prefab name. Checked first, because 'female' contains 'male'.")]
    [SerializeField] private string[] femaleKeywords = { "feminine", "female" };

    [Tooltip("Lower-case keywords in the prefab name. Checked second.")]
    [SerializeField] private string[] maleKeywords = { "masculine", "male" };

    [Header("Settings")]
    [SerializeField] private bool loadOnStart = true;

    [Tooltip("Keep skinned meshes updating while they are off screen. Turn off only if the mesh bounds fit the pose.")]
    [SerializeField] private bool updateWhenOffscreen = true;

    private void Start()
    {
        if (loadOnStart) LoadAndRetarget();
    }

    /// <summary>Applies the source prefab to the target avatar. Can be called again after the source changed.</summary>
    [ContextMenu("Load and Align")]
    public void LoadAndRetarget()
    {
        if (sourcePrefab == null || targetAvatar == null)
        {
            Debug.LogError("[UniversalAvatarLoader] Assign a source prefab and a target avatar.", this);
            return;
        }

        SwapAnimatorRig(sourcePrefab.name);
        AlignSkeleton(sourcePrefab.transform, targetAvatar.transform);
        RetargetMeshes(sourcePrefab.transform, targetAvatar.transform);
        Debug.Log($"[UniversalAvatarLoader] Loaded '{sourcePrefab.name}'.");
    }

    private void SwapAnimatorRig(string prefabName)
    {
        Animator animator = targetAvatar.GetComponent<Animator>();
        if (animator == null) return;

        Avatar rig = UseMaleRig(prefabName) ? maleAvatarRig : femaleAvatarRig;
        if (rig != null) animator.avatar = rig;
        else Debug.LogError("[UniversalAvatarLoader] The selected avatar rig is not assigned.", this);
    }

    private bool UseMaleRig(string prefabName)
    {
        if (rigSelection != RigSelection.ByPrefabName) return rigSelection == RigSelection.Masculine;

        string lowerName = prefabName.ToLowerInvariant();
        if (ContainsAny(lowerName, femaleKeywords)) return false;
        if (ContainsAny(lowerName, maleKeywords)) return true;

        Debug.LogWarning($"[UniversalAvatarLoader] No rig keyword in '{prefabName}', using the default rig.", this);
        return forceMale;
    }

    private static bool ContainsAny(string text, string[] keywords)
    {
        foreach (string keyword in keywords)
            if (!string.IsNullOrEmpty(keyword) && text.Contains(keyword)) return true;
        return false;
    }

    private static void AlignSkeleton(Transform sourceRoot, Transform targetRoot)
    {
        var targetBones = new Dictionary<string, Transform>();
        foreach (Transform bone in targetRoot.GetComponentsInChildren<Transform>()) targetBones[bone.name] = bone;

        foreach (Transform sourceBone in sourceRoot.GetComponentsInChildren<Transform>(true))
        {
            if (sourceBone == sourceRoot || !IsActiveBelow(sourceBone, sourceRoot)) continue;

            Transform targetBone = FindBone(targetBones, sourceBone.name);
            if (targetBone == null) continue;

            targetBone.localPosition = sourceBone.localPosition;
            targetBone.localScale = sourceBone.localScale;
        }
    }

    private void RetargetMeshes(Transform sourceRoot, Transform targetRoot)
    {
        var targetBones = new Dictionary<string, Transform>();
        foreach (Transform bone in targetRoot.GetComponentsInChildren<Transform>(true))
            if (!targetBones.ContainsKey(bone.name)) targetBones.Add(bone.name, bone);

        foreach (SkinnedMeshRenderer source in sourceRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!IsActiveBelow(source.transform, sourceRoot)) continue;

            SkinnedMeshRenderer target = GetOrCreateRenderer(targetRoot, source.name);
            target.sharedMesh = source.sharedMesh;
            target.sharedMaterials = source.sharedMaterials;
            target.updateWhenOffscreen = updateWhenOffscreen;

            Transform[] sourceBones = source.bones;
            var bones = new Transform[sourceBones.Length];
            for (int i = 0; i < sourceBones.Length; i++)
            {
                Transform bone = sourceBones[i] != null ? FindBone(targetBones, sourceBones[i].name) : null;
                bones[i] = bone != null ? bone : targetRoot;
            }
            target.bones = bones;

            if (source.rootBone != null && targetBones.TryGetValue(source.rootBone.name, out Transform rootBone))
                target.rootBone = rootBone;
        }
    }

    private static SkinnedMeshRenderer GetOrCreateRenderer(Transform targetRoot, string meshName)
    {
        Transform child = targetRoot.Find(meshName);
        if (child == null)
        {
            child = new GameObject(meshName).transform;
            child.SetParent(targetRoot);
        }
        child.localPosition = Vector3.zero;
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;

        SkinnedMeshRenderer renderer = child.GetComponent<SkinnedMeshRenderer>();
        return renderer != null ? renderer : child.gameObject.AddComponent<SkinnedMeshRenderer>();
    }

    private static Transform FindBone(Dictionary<string, Transform> bones, string boneName)
    {
        if (bones.TryGetValue(boneName, out Transform bone)) return bone;
        string alias = GetBoneAlias(boneName);
        return alias != null && bones.TryGetValue(alias, out bone) ? bone : null;
    }

    private static string GetBoneAlias(string boneName)
    {
        switch (boneName)
        {
            case "LeftEye": return "EyeLeft";
            case "RightEye": return "EyeRight";
            case "EyeLeft": return "LeftEye";
            case "EyeRight": return "RightEye";
            default: return null;
        }
    }

    /// <summary>
    /// True when the node and all its parents below the root are active.
    /// Prefab assets never report activeInHierarchy, so the chain is checked here.
    /// </summary>
    private static bool IsActiveBelow(Transform node, Transform root)
    {
        for (Transform t = node; t != null && t != root; t = t.parent)
            if (!t.gameObject.activeSelf) return false;
        return true;
    }
}
