using UnityEngine;

/// <summary>Maps one tracked transform to one IK target with a fixed offset.</summary>
[System.Serializable]
public class VRMap
{
    public Transform vrTarget;
    public Transform ikTarget;
    public Vector3 trackingPositionOffset;
    public Vector3 trackingRotationOffset;

    /// <summary>True when both transforms are assigned.</summary>
    public bool IsComplete => vrTarget != null && ikTarget != null;

    /// <summary>World position the IK target gets from the tracked transform.</summary>
    public Vector3 MappedPosition => vrTarget.TransformPoint(trackingPositionOffset);

    public void Map()
    {
        if (!IsComplete) return;
        ikTarget.position = MappedPosition;
        ikTarget.rotation = vrTarget.rotation * Quaternion.Euler(trackingRotationOffset);
    }
}

/// <summary>
/// Places the avatar body under the head, turns it toward the head's heading, and moves the head and hand IK targets
/// to the tracked or modulated transforms.
/// </summary>
public class IKTargetFollowVRRig : MonoBehaviour
{
    [Tooltip("Share of the remaining yaw difference the body turns per frame at the reference frame rate.")]
    [Range(0, 1)]
    public float turnSmoothness = 0.1f;

    [Tooltip("Frame rate at which Turn Smoothness is specified. The turning speed stays the same at other frame rates.")]
    [Min(1f)]
    public float referenceFrameRate = 72f;

    public VRMap head;
    public VRMap leftHand;
    public VRMap rightHand;

    [Tooltip("Offset from the head to the avatar origin, in world axes.")]
    public Vector3 headBodyPositionOffset;

    [Tooltip("Degrees added to the head yaw before the body turns toward it.")]
    public float headBodyYawOffset;

    private void LateUpdate()
    {
        if (head.IsComplete)
        {
            transform.position = head.MappedPosition + headBodyPositionOffset;

            Vector3 euler = transform.eulerAngles;
            float yaw = head.vrTarget.eulerAngles.y + headBodyYawOffset;
            float t = 1f - Mathf.Pow(1f - turnSmoothness, Time.deltaTime * referenceFrameRate);
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(euler.x, yaw, euler.z), t);
        }

        head.Map();
        leftHand.Map();
        rightHand.Map();
    }
}
