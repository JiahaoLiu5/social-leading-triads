using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Copies the finger pose of a tagged source hand in the scene to the bones with the same names under this hand.
/// The hand root itself is left alone. The source is searched for until it is found, and again if it disappears.
/// </summary>
public class HandBoneUpdater : MonoBehaviour
{
    [Tooltip("Tag of the source hand root in the scene.")]
    public string sourceRootTag;

    [Tooltip("Seconds between two searches while the source hand is missing.")]
    [Min(0f)]
    public float searchIntervalSeconds = 1f;

    private struct BonePair
    {
        public Transform source;
        public Transform target;
    }

    private readonly List<BonePair> bonePairs = new List<BonePair>();
    private Transform sourceRoot;
    private float nextSearchTime;
    private bool missingReported;

    private void LateUpdate()
    {
        if (sourceRoot == null && !TryBind()) return;

        foreach (BonePair pair in bonePairs)
        {
            if (pair.source == null || pair.target == null) continue;
            pair.target.localPosition = pair.source.localPosition;
            pair.target.localRotation = pair.source.localRotation;
        }
    }

    private bool TryBind()
    {
        if (string.IsNullOrEmpty(sourceRootTag) || Time.unscaledTime < nextSearchTime) return false;
        nextSearchTime = Time.unscaledTime + searchIntervalSeconds;

        GameObject sourceObject = GameObject.FindWithTag(sourceRootTag);
        if (sourceObject == null)
        {
            if (!missingReported) Debug.LogWarning($"[HandBoneUpdater] No source hand with tag '{sourceRootTag}' yet.", this);
            missingReported = true;
            return false;
        }

        sourceRoot = sourceObject.transform;
        missingReported = false;
        CollectBonePairs();
        Debug.Log($"[HandBoneUpdater] '{sourceRootTag}' drives {bonePairs.Count} bones.");
        return true;
    }

    private void CollectBonePairs()
    {
        var targets = new Dictionary<string, Transform>();
        foreach (Transform bone in GetComponentsInChildren<Transform>()) targets[bone.name] = bone;

        bonePairs.Clear();
        foreach (Transform bone in sourceRoot.GetComponentsInChildren<Transform>())
        {
            if (bone.name == name) continue;
            if (targets.TryGetValue(bone.name, out Transform target)) bonePairs.Add(new BonePair { source = bone, target = target });
        }
    }
}
