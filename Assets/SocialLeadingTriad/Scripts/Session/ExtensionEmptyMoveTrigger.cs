using UnityEngine;

/// <summary>
/// Holds the session steps on the monitor client. Each step is a position of the local rig root.
/// The networked avatar copies that root, so every client can read the current step from the avatar position.
/// </summary>
public class ExtensionEmptyMoveTrigger : MonoBehaviour
{
    [Header("Target Positions")]
    [Tooltip("Rig position of each step, in order.")]
    public Vector3[] targetPositions = new Vector3[13];

    [Header("Lookup")]
    [Tooltip("Seconds between two lookups while the movement handler is missing.")]
    [Min(0f)]
    public float lookupIntervalSeconds = 0.5f;

    private ExtensionMovementHandler stateHandler;
    private int currentCycle;
    private bool waitingForAudio;
    private float nextLookupTime;

    private void Start()
    {
        FindMovementStateHandler();
    }

    private void Update()
    {
        if (stateHandler != null) return;

        // The handler lives on the networked avatar. If it went away, its clip can no longer report back.
        waitingForAudio = false;
        if (Time.unscaledTime >= nextLookupTime) FindMovementStateHandler();
    }

    /// <summary>Moves the rig to the next step and starts the audio clip of that step.</summary>
    public void MoveToNextPosition()
    {
        if (currentCycle >= targetPositions.Length)
        {
            Debug.Log("[ExtensionEmptyMoveTrigger] The last step has already been reached.");
            return;
        }

        int step = currentCycle;
        currentCycle++;
        transform.position = targetPositions[step];
        Debug.Log($"[ExtensionEmptyMoveTrigger] Step {step + 1} of {targetPositions.Length}, position {targetPositions[step]}.");

        if (stateHandler == null) FindMovementStateHandler();
        if (stateHandler == null)
        {
            Debug.LogWarning("[ExtensionEmptyMoveTrigger] No movement handler found, the step has no audio on this client.");
            return;
        }

        // Set the flag first: the handler reports back immediately when there is nothing to play.
        waitingForAudio = true;
        stateHandler.HandlePositionReached(step, () => SetWaitingForAudio(false));
    }

    public void SetWaitingForAudio(bool waiting)
    {
        waitingForAudio = waiting;
    }

    public bool IsWaitingForAudio()
    {
        return waitingForAudio;
    }

    private void FindMovementStateHandler()
    {
        nextLookupTime = Time.unscaledTime + lookupIntervalSeconds;
        stateHandler = FindObjectOfType<ExtensionMovementHandler>();
        if (stateHandler != null) Debug.Log("[ExtensionEmptyMoveTrigger] Found the movement handler.");
    }
}
