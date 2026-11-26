using System.Collections.Generic;
using UnityEngine;

public class HandBoneUpdater : MonoBehaviour
{
    [Tooltip("Tag of the local hand root in the scene")]
    public string sourceRootTag;

    private Dictionary<string, Transform> _srcBones = new Dictionary<string, Transform>();
    private Dictionary<string, Transform> _dstBones = new Dictionary<string, Transform>();
    private bool _initialized = false;

    void Start()
    {
        Initialize();
    }

    void Initialize()
    {
        GameObject srcRootObj = GameObject.FindWithTag(sourceRootTag);
        if (srcRootObj == null)
        {
            Debug.LogWarning("[HandBoneUpdater] Source hand with Tag=" + sourceRootTag + " not found.");
            return;
        }

        Transform srcRoot = srcRootObj.transform;
        Transform dstRoot = transform;

        // Collect source bones (including root)
        foreach (Transform bone in srcRoot.GetComponentsInChildren<Transform>())
        {
            _srcBones[bone.name] = bone;
        }

        // Collect destination bones (including root)
        foreach (Transform bone in dstRoot.GetComponentsInChildren<Transform>())
        {
            _dstBones[bone.name] = bone;
        }

        _initialized = true;
        Debug.Log("[HandBoneUpdater] Initialization complete. Bones mapped: " + _dstBones.Count);
    }

    void LateUpdate()
    {
        if (!_initialized) return;

        foreach (var kvp in _srcBones)
        {
            string boneName = kvp.Key;

            // Skip the root hand transform
            // i.e. do NOT modify LeftHand or RightHand themselves
            if (boneName == transform.name)
                continue;

            if (_dstBones.TryGetValue(boneName, out Transform dstBone))
            {
                Transform srcBone = kvp.Value;

                dstBone.localPosition = srcBone.localPosition;
                dstBone.localRotation = srcBone.localRotation;
            }
        }
    }
}


