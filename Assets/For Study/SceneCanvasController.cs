using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SceneCanvasController : MonoBehaviour
{
    [System.Serializable]
    public class CanvasCheckpoint
    {
        [Header("Position Config")]
        [Tooltip("Trigger when Player reaches this coordinate")]
        public Vector3 targetPosition;

        [Header("Canvas Config")]
        [Tooltip("List of Canvases to show when reaching this position. You can drag multiple Canvases here.")]
        public List<GameObject> canvasesToShow = new List<GameObject>();

        [Tooltip("Hide all other managed canvases before showing the new ones? (Usually True to keep the view clean)")]
        public bool hideOthers = true;
    }

    [Header("Target Settings")]
    [Tooltip("Name of the Normcore clone object, must match exactly (e.g., check the Hierarchy at runtime).")]
    public string targetPlayerName = "Extension VR Player Transparent Controller(Clone)";

    [Tooltip("Distance threshold for arrival (0.05 means 5cm error margin).")]
    public float distanceThreshold = 0.05f;

    [Header("Checkpoints (Order independent now)")]
    public List<CanvasCheckpoint> checkpoints = new List<CanvasCheckpoint>();

    // Internal variables
    private GameObject playerObject;
    
    // -1 means player is NOT at any checkpoint. 0, 1, 2... means player is currently at that checkpoint index.
    private int currentActiveStepIndex = -1; 
    
    // Tracks all canvases managed by this script to facilitate "Hide All" functionality
    private HashSet<GameObject> allManagedCanvases = new HashSet<GameObject>();

    private void Start()
    {
        // 1. Automatically collect all configured canvases into a set for management
        foreach (var step in checkpoints)
        {
            foreach (var canvas in step.canvasesToShow)
            {
                if (canvas != null) allManagedCanvases.Add(canvas);
            }
        }

        // 2. Hide all these canvases at the start of the game
        HideAllCanvases();
    }

    private void Update()
    {
        // Phase 1: Find Player (Clone)
        if (playerObject == null)
        {
            playerObject = GameObject.Find(targetPlayerName);
            if (playerObject != null)
            {
                Debug.Log($"[SceneCanvasController] Target Acquired: {playerObject.name}");
            }
            return; 
        }

        // Phase 2: Continuously monitor position and update Canvas states
        MonitorPositionAndTrigger();
    }

    private void MonitorPositionAndTrigger()
    {
        int foundStepIndex = -1;

        // Loop through all checkpoints to see if the player is currently at any of them
        for (int i = 0; i < checkpoints.Count; i++)
        {
            float distance = Vector3.Distance(playerObject.transform.position, checkpoints[i].targetPosition);
            
            if (distance <= distanceThreshold)
            {
                foundStepIndex = i; // Found the checkpoint the player is standing on
                break; // Stop searching once we find a match
            }
        }

        // Check if the state has changed (e.g., arrived at a new point, or left a point)
        if (foundStepIndex != currentActiveStepIndex)
        {
            currentActiveStepIndex = foundStepIndex; // Update the current state

            if (currentActiveStepIndex == -1)
            {
                // Player has left the target positions, or is at a non-target position like (0,0,0) or (6,0,0)
                Debug.Log("[SceneControl] Player is not at any target position. Hiding all canvases.");
                HideAllCanvases();
            }
            else
            {
                // Player has arrived at a specific target position
                CanvasCheckpoint activeStep = checkpoints[currentActiveStepIndex];
                Debug.Log($"[SceneControl] Reached Checkpoint {currentActiveStepIndex} (Pos: {activeStep.targetPosition})");

                // 1. Hide others if requested
                if (activeStep.hideOthers)
                {
                    HideAllCanvases();
                }

                // 2. Show the canvases for this specific checkpoint
                foreach (var canvas in activeStep.canvasesToShow)
                {
                    if (canvas != null)
                    {
                        canvas.SetActive(true);
                        Debug.Log($"   -> Showing: {canvas.name}");
                    }
                }
            }
        }
    }

    private void HideAllCanvases()
    {
        foreach (var canvas in allManagedCanvases)
        {
            if (canvas != null) canvas.SetActive(false);
        }
    }
}
