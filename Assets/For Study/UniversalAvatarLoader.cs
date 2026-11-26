using UnityEngine;
using System.IO;
using System.Collections.Generic;
using GLTFast; 
using System.Threading.Tasks;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class UniversalAvatarLoader : MonoBehaviour
{
    [Header("1. Drag in local GLB File")]
    [SerializeField] private Object glbFile;
    
    [Header("2. Target Avatar in Scene")]
    [SerializeField] private GameObject targetAvatar;

    [Header("3. Gender & Skeleton Config (Auto-switch)")]
    [Tooltip("If auto-detection fails, force as male?")]
    [SerializeField] private bool forceMale = false;
    [Tooltip("Drag the Avatar asset from your Masculine_XR.fbx here")]
    [SerializeField] private Avatar maleAvatarRig;
    [Tooltip("Drag the Avatar asset from your Feminine_XR.fbx here")]
    [SerializeField] private Avatar femaleAvatarRig;

    [Header("Settings")]
    [SerializeField] private bool loadOnStart = true;

    private void Start()
    {
        if (loadOnStart) LoadAndRetarget();
    }

    [ContextMenu("Load and Align")]
    public async void LoadAndRetarget()
    {
        string path = GetAbsolutePath();
        if (string.IsNullOrEmpty(path)) return;

        // --- NEW STEP: Decide which skeleton to use before loading ---
        DetermineAndSwapAvatar(path);

        // 1. Load GLB
        byte[] data = File.ReadAllBytes(path);
        var gltfImport = new GltfImport();
        
        // Key: Ensure it loads as Humanoid
        bool success = await gltfImport.LoadGltfBinary(data); 

        if (!success)
        {
            Debug.LogError("GLB Parsing Failed");
            return;
        }

        // 2. Instantiate temporary model
        GameObject tempAvatar = new GameObject("Temp_Source_Avatar");
        await gltfImport.InstantiateMainSceneAsync(tempAvatar.transform);
        
        if (targetAvatar != null)
        {
            // Note: Since we swapped the Target Avatar in the first step,
            // the targetAnimator now has the correct gender skeleton definition.
            
            // --- Core Fix A: Sync Bone Positions ---
            Debug.Log("[1/3] Physically aligning bones...");
            AlignSkeletonToSource(tempAvatar, targetAvatar);

            // 3. Transfer Mesh
            Debug.Log("[3/3] Transferring meshes...");
            RetargetMesh(tempAvatar, targetAvatar);
        }

        // 4. Cleanup
        Destroy(tempAvatar); 
        Debug.Log("Loading completed successfully!");
    }

    /// <summary>
    /// Detect gender based on filename and switch the Target's Animator Avatar
    /// </summary>
    private void DetermineAndSwapAvatar(string filePath)
    {
        if (targetAvatar == null) return;

        Animator targetAnim = targetAvatar.GetComponent<Animator>();
        if (targetAnim == null) return;

        bool isMale = forceMale;

        // Simple filename detection logic (Ready Player Me files usually contain identifiers)
        string fileName = Path.GetFileName(filePath).ToLower();
        if (fileName.Contains("masculine") || fileName.Contains("male"))
        {
            isMale = true;
            Debug.Log($"Male keyword detected, switching skeleton to Male: {fileName}");
        }
        else if (fileName.Contains("feminine") || fileName.Contains("female"))
        {
            isMale = false;
            Debug.Log($"Female keyword detected, switching skeleton to Female: {fileName}");
        }
        else
        {
            Debug.LogWarning($"Filename '{fileName}' could not determine gender. Using Force Male setting: {forceMale}");
        }

        // Execute switch
        if (isMale && maleAvatarRig != null)
        {
            targetAnim.avatar = maleAvatarRig;
        }
        else if (!isMale && femaleAvatarRig != null)
        {
            targetAnim.avatar = femaleAvatarRig;
        }
        else
        {
            Debug.LogError("Error: Gender detected, but corresponding Avatar Rig asset is missing in the Inspector!");
        }
    }

    private void AlignSkeletonToSource(GameObject sourceRoot, GameObject targetRoot)
    {
        var sourceBones = sourceRoot.GetComponentsInChildren<Transform>();
        var targetBones = targetRoot.GetComponentsInChildren<Transform>();
        
        Dictionary<string, Transform> targetMap = new Dictionary<string, Transform>();
        foreach (var t in targetBones) targetMap[t.name] = t;

        foreach (var sourceBone in sourceBones)
        {
            if (sourceBone == sourceRoot.transform) continue;

            Transform targetBone = null;
            string boneName = sourceBone.name;

            if (targetMap.ContainsKey(boneName))
            {
                targetBone = targetMap[boneName];
            }
            else
            {
                string alias = GetBoneAlias(boneName);
                if (!string.IsNullOrEmpty(alias) && targetMap.ContainsKey(alias))
                {
                    targetBone = targetMap[alias];
                }
            }

            if (targetBone != null)
            {
                targetBone.localPosition = sourceBone.localPosition;
                targetBone.localScale = sourceBone.localScale;
            }
        }
    }

    private string GetBoneAlias(string name)
    {
        if (name == "LeftEye") return "EyeLeft";
        if (name == "RightEye") return "EyeRight";
        if (name == "EyeLeft") return "LeftEye";
        if (name == "EyeRight") return "RightEye";
        return null;
    }

    private void RetargetMesh(GameObject sourceRoot, GameObject targetRoot)
    {
        Dictionary<string, Transform> targetBoneMap = new Dictionary<string, Transform>();
        foreach (var bone in targetRoot.GetComponentsInChildren<Transform>(true)) 
            if (!targetBoneMap.ContainsKey(bone.name)) targetBoneMap.Add(bone.name, bone);

        var sourceRenderers = sourceRoot.GetComponentsInChildren<SkinnedMeshRenderer>();
        foreach (var sourceRenderer in sourceRenderers)
        {
            Transform existingChild = targetRoot.transform.Find(sourceRenderer.gameObject.name);
            GameObject newSubMesh = existingChild != null ? existingChild.gameObject : new GameObject(sourceRenderer.gameObject.name);
            if (existingChild == null) newSubMesh.transform.SetParent(targetRoot.transform);

            newSubMesh.transform.localPosition = Vector3.zero; 
            newSubMesh.transform.localRotation = Quaternion.identity;
            newSubMesh.transform.localScale = Vector3.one;

            var targetRenderer = newSubMesh.GetComponent<SkinnedMeshRenderer>();
            if (targetRenderer == null) targetRenderer = newSubMesh.AddComponent<SkinnedMeshRenderer>();

            targetRenderer.sharedMesh = sourceRenderer.sharedMesh;
            targetRenderer.materials = sourceRenderer.materials;
            // Important Optimization: Prevent bounding box errors causing flickering in VR
            targetRenderer.updateWhenOffscreen = true; 

            Transform[] newBones = new Transform[sourceRenderer.bones.Length];
            for (int i = 0; i < sourceRenderer.bones.Length; i++)
            {
                Transform oldBone = sourceRenderer.bones[i];
                Transform foundBone = null;
                
                if (oldBone != null)
                {
                    if (targetBoneMap.ContainsKey(oldBone.name)) foundBone = targetBoneMap[oldBone.name];
                    else 
                    {
                        string alias = GetBoneAlias(oldBone.name);
                        if (alias != null && targetBoneMap.ContainsKey(alias)) foundBone = targetBoneMap[alias];
                    }
                }
                newBones[i] = foundBone != null ? foundBone : targetRoot.transform;
            }
            targetRenderer.bones = newBones;
            
            if (sourceRenderer.rootBone != null)
            {
                if (targetBoneMap.ContainsKey(sourceRenderer.rootBone.name)) 
                    targetRenderer.rootBone = targetBoneMap[sourceRenderer.rootBone.name];
            }
        }
    }

    private string GetAbsolutePath()
    {
        #if UNITY_EDITOR
        if (glbFile != null)
        {
            string assetPath = AssetDatabase.GetAssetPath(glbFile);
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        }
        #endif
        return null; 
    }
}
