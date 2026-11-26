using UnityEngine;

/// <summary>
/// Blinks the avatar's eyes at a fixed interval through two blendshapes. The head mesh is searched for until one with
/// the blink blendshape appears, because the avatar meshes are assigned at runtime.
/// </summary>
[DisallowMultipleComponent, AddComponentMenu("Social Leading/Eye Animation Handler")]
public class EyeAnimationHandlerNew : MonoBehaviour
{
    private const float SearchIntervalSeconds = 0.5f;

    [Header("Blink Settings")]
    [Range(0.01f, 1f), Tooltip("Seconds to close the eyes, and the same time to open them.")]
    public float blinkSpeed = 0.1f;

    [Range(0.5f, 10f), Tooltip("Seconds between two blinks.")]
    public float blinkInterval = 3f;

    [Header("Weight Settings")]
    [Tooltip("Blendshape weight of fully closed eyes. The glTF avatars in this project use weights from 0 to 1.")]
    public float maxBlinkWeight = 1f;

    [Header("Eye Movement (Optional)")]
    [Tooltip("Reserved. Eye rotation is not implemented.")]
    public bool enableEyeRotation = false;

    [Header("Debug")]
    [Tooltip("Keep the eyes closed.")]
    public bool debugForceClose = false;

    [Header("References")]
    [Tooltip("Found automatically while it is empty or has no blink blendshape.")]
    [SerializeField]
    private SkinnedMeshRenderer headMesh;

    [Tooltip("Meshes whose name contains this text are preferred during the search.")]
    public string preferredMeshName = "Head";
    public string blinkLeftName = "eyeBlinkLeft";
    public string blinkRightName = "eyeBlinkRight";

    private enum BlinkState { Idle, Closing, Opening }

    private BlinkState blinkState = BlinkState.Idle;
    private float blinkTimer;
    private float blinkLerpTime;
    private Mesh boundMesh;
    private int eyeBlinkLeftIndex = -1;
    private int eyeBlinkRightIndex = -1;
    private float nextSearchTime;

    private void LateUpdate()
    {
        bool bound = headMesh != null && boundMesh != null && headMesh.sharedMesh == boundMesh;
        if (!bound && !TryBind()) return;

        HandleBlinking();
    }

    private bool TryBind()
    {
        if (Time.unscaledTime < nextSearchTime) return false;
        nextSearchTime = Time.unscaledTime + SearchIntervalSeconds;

        SkinnedMeshRenderer found = HasBlinkShape(headMesh) ? headMesh : FindBlinkMesh();
        if (found == null) return false;

        headMesh = found;
        boundMesh = headMesh.sharedMesh;
        eyeBlinkLeftIndex = boundMesh.GetBlendShapeIndex(blinkLeftName);
        eyeBlinkRightIndex = boundMesh.GetBlendShapeIndex(blinkRightName);
        blinkState = BlinkState.Idle;
        blinkTimer = blinkInterval;
        Debug.Log($"[EyeAnimationHandler] Driving '{headMesh.name}', closed weight {maxBlinkWeight}.");
        return true;
    }

    private SkinnedMeshRenderer FindBlinkMesh()
    {
        SkinnedMeshRenderer fallback = null;
        foreach (SkinnedMeshRenderer candidate in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!HasBlinkShape(candidate)) continue;
            if (candidate.name.Contains(preferredMeshName)) return candidate;
            if (fallback == null) fallback = candidate;
        }
        return fallback;
    }

    private bool HasBlinkShape(SkinnedMeshRenderer candidate)
    {
        return candidate != null && candidate.sharedMesh != null && candidate.sharedMesh.GetBlendShapeIndex(blinkLeftName) != -1;
    }

    private void HandleBlinking()
    {
        if (debugForceClose)
        {
            ApplyBlinkWeight(maxBlinkWeight);
            return;
        }

        if (blinkState == BlinkState.Idle)
        {
            blinkTimer -= Time.deltaTime;
            if (blinkTimer > 0f) return;
            blinkState = BlinkState.Closing;
            blinkLerpTime = 0f;
            return;
        }

        blinkLerpTime += Time.deltaTime;
        float t = blinkLerpTime / blinkSpeed;

        if (blinkState == BlinkState.Closing)
        {
            ApplyBlinkWeight(Mathf.Lerp(0f, maxBlinkWeight, t));
            if (t < 1f) return;
            blinkState = BlinkState.Opening;
            blinkLerpTime = 0f;
        }
        else
        {
            ApplyBlinkWeight(Mathf.Lerp(maxBlinkWeight, 0f, t));
            if (t < 1f) return;
            blinkState = BlinkState.Idle;
            blinkTimer = blinkInterval;
        }
    }

    private void ApplyBlinkWeight(float weight)
    {
        headMesh.SetBlendShapeWeight(eyeBlinkLeftIndex, weight);
        if (eyeBlinkRightIndex != -1) headMesh.SetBlendShapeWeight(eyeBlinkRightIndex, weight);
    }
}
