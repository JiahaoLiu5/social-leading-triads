using UnityEngine;
using System; // Used to get system time

public class CanvasTimeRevealTask3 : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Drag the 2 hidden child objects here. Index 0 is for 0-29s, Index 1 is for 30-59s.")]
    public GameObject[] hiddenObjects; // Array to drag exactly 2 objects into via the Inspector

    // This function executes automatically when the object is activated (revealed)
    private void OnEnable()
    {
        // 1. Safety check: Ensure exactly 2 objects are assigned
        if (hiddenObjects == null || hiddenObjects.Length != 2)
        {
            Debug.LogError("Error: Please ensure exactly 2 child objects are assigned in the Inspector!");
            return;
        }

        // 2. Ensure all child objects are hidden initially (to prevent accidental display)
        foreach (var obj in hiddenObjects)
        {
            if (obj != null) obj.SetActive(false);
        }

        // 3. Get the exact second (0-59) at the moment of activation
        int currentSecond = DateTime.Now.Second;

        // 4. Determine which object to show based on the second
        // If currentSecond is less than 30, use index 0. Otherwise, use index 1.
        int targetIndex = (currentSecond < 30) ? 0 : 1;
        GameObject selectedObj = hiddenObjects[targetIndex];

        // 5. Reveal the selected child object
        if (selectedObj != null)
        {
            selectedObj.SetActive(true);
            
            // 6. Log the results
            // Format: "Second: [val] + Object Name: [name]"
            string logMessage = $"Second: {currentSecond} + Object Name: {selectedObj.name}";
            Debug.Log(logMessage);
        }
        else
        {
            Debug.LogError($"Error: No object found at index {targetIndex}!");
        }
    }
}
