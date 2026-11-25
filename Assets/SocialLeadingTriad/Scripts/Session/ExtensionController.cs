using UnityEngine;

/// <summary>
/// Keyboard control for the monitor client. One key press advances the shared session by one step,
/// unless the audio clip of the current step is still playing.
/// </summary>
public class ExtensionController : MonoBehaviour
{
    public ExtensionEmptyMoveTrigger movementTriggers;

    [Header("Input")]
    [Tooltip("Key that advances the session by one step.")]
    public KeyCode nextStepKey = KeyCode.Space;

    [Header("Lookup")]
    [Tooltip("Name of the scene object that holds the ExtensionEmptyMoveTrigger. Used while Movement Triggers is empty.")]
    public string controllerObjectName = "XR Origin (XR Rig) Controller";

    [Tooltip("Seconds between two lookups while the object is missing.")]
    [Min(0f)]
    public float lookupIntervalSeconds = 0.5f;

    private float nextLookupTime;

    private void Start()
    {
        if (movementTriggers == null) FindMovementTriggers();
    }

    private void Update()
    {
        if (movementTriggers == null && Time.unscaledTime >= nextLookupTime) FindMovementTriggers();
        if (movementTriggers == null) return;

        if (Input.GetKeyDown(nextStepKey) && !movementTriggers.IsWaitingForAudio())
            movementTriggers.MoveToNextPosition();
    }

    private void FindMovementTriggers()
    {
        nextLookupTime = Time.unscaledTime + lookupIntervalSeconds;

        GameObject controllerObject = GameObject.Find(controllerObjectName);
        if (controllerObject == null) return;

        movementTriggers = controllerObject.GetComponentInChildren<ExtensionEmptyMoveTrigger>();
        if (movementTriggers != null) Debug.Log("[ExtensionController] Found the step trigger.");
    }
}
