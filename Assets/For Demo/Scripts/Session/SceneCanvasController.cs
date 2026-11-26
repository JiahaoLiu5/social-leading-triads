using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows and hides world-space panels according to the current session step.
/// The step is read from the position of the networked monitor avatar, so panels follow the monitor on every client.
/// </summary>
public class SceneCanvasController : MonoBehaviour
{
    /// <summary>The panels that belong to one position of the monitor avatar.</summary>
    [System.Serializable]
    public class CanvasCheckpoint
    {
        [Header("Position Config")]
        [Tooltip("Avatar position that activates this checkpoint.")]
        public Vector3 targetPosition;

        [Header("Canvas Config")]
        [Tooltip("Panels to show at this position.")]
        public List<GameObject> canvasesToShow = new List<GameObject>();

        [Tooltip("Hide all other managed panels before showing these.")]
        public bool hideOthers = true;
    }

    [Header("Target Settings")]
    [Tooltip("Runtime name of the networked monitor avatar. Must match exactly, including (Clone).")]
    public string targetPlayerName = "Demo Extension VR Player Transparent Controller(Clone)";

    [Tooltip("A position counts as reached within this distance, in metres.")]
    public float distanceThreshold = 0.05f;

    [Tooltip("Seconds between two lookups while the avatar is missing.")]
    [Min(0f)]
    public float lookupIntervalSeconds = 0.5f;

    [Header("Checkpoints (in any order)")]
    public List<CanvasCheckpoint> checkpoints = new List<CanvasCheckpoint>();

    private readonly HashSet<GameObject> allManagedCanvases = new HashSet<GameObject>();
    private Transform playerTransform;
    private float nextLookupTime;

    // Index of the active checkpoint, or -1 between checkpoints.
    private int currentActiveStepIndex = -1;

    private void Start()
    {
        foreach (CanvasCheckpoint step in checkpoints)
            foreach (GameObject canvas in step.canvasesToShow)
                if (canvas != null) allManagedCanvases.Add(canvas);

        HideAllCanvases();
    }

    private void Update()
    {
        if (playerTransform == null && !FindPlayer()) return;

        int step = FindActiveCheckpoint(playerTransform.position);
        if (step == currentActiveStepIndex) return;

        currentActiveStepIndex = step;
        if (step < 0)
        {
            HideAllCanvases();
            return;
        }

        Debug.Log($"[SceneCanvasController] Checkpoint {step} at {checkpoints[step].targetPosition}.");
        Show(checkpoints[step]);
    }

    private bool FindPlayer()
    {
        if (Time.unscaledTime < nextLookupTime) return false;
        nextLookupTime = Time.unscaledTime + lookupIntervalSeconds;

        GameObject player = GameObject.Find(targetPlayerName);
        if (player == null) return false;

        playerTransform = player.transform;
        Debug.Log($"[SceneCanvasController] Following '{player.name}'.");
        return true;
    }

    private int FindActiveCheckpoint(Vector3 position)
    {
        for (int i = 0; i < checkpoints.Count; i++)
            if (Vector3.Distance(position, checkpoints[i].targetPosition) <= distanceThreshold) return i;
        return -1;
    }

    private void Show(CanvasCheckpoint checkpoint)
    {
        if (checkpoint.hideOthers) HideAllCanvases();
        foreach (GameObject canvas in checkpoint.canvasesToShow)
            if (canvas != null) canvas.SetActive(true);
    }

    private void HideAllCanvases()
    {
        foreach (GameObject canvas in allManagedCanvases)
            if (canvas != null) canvas.SetActive(false);
    }
}
