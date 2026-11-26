using UnityEngine;
using System; // Used to get system time

public class CanvasTimeReveal : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Drag the 6 hidden child objects here. The order corresponds to remainders 0-5.")]
    public GameObject[] hiddenObjects; // Array to drag 6 objects into via the Inspector

    // Define the suffix string array corresponding to remainders
    // 0->PSI, 1->PIS, 2->SPI, 3->SIP, 4->IPS, 5->ISP
    private readonly string[] suffixes = new string[] { "PSI", "PIS", "SPI", "SIP", "IPS", "ISP" };

    // This function executes automatically when the object is activated (revealed)
    private void OnEnable()
    {
        // 1. Safety check: Ensure exactly 6 objects are assigned
        if (hiddenObjects == null || hiddenObjects.Length != 6)
        {
            Debug.LogError("Error: Please ensure exactly 6 child objects are assigned in the Inspector!");
            return;
        }

        // 2. Ensure all child objects are hidden initially (to prevent accidental display)
        foreach (var obj in hiddenObjects)
        {
            if(obj != null) obj.SetActive(false);
        }

        // 3. Get the standard time (minute) at the moment of activation
        int currentMinute = DateTime.Now.Minute;

        // 4. Calculate remainder (Minute / 6)
        int remainder = currentMinute % 6;

        // 5. Get the corresponding child object and suffix based on remainder
        GameObject selectedObj = hiddenObjects[remainder];
        string currentSuffix = suffixes[remainder];

        // 6. Reveal the selected child object
        if (selectedObj != null)
        {
            selectedObj.SetActive(true);
            
            // 7. Log the results
            // Format: "Minute: [val] + Remainder: [val] + [ObjectName] + [Suffix]"
            string logMessage = $"Minute: {currentMinute} + Remainder: {remainder} + {selectedObj.name} + {currentSuffix}";
            Debug.Log(logMessage);
        }
        else
        {
            Debug.LogError($"Error: Remainder is {remainder}, but no object found at index {remainder}!");
        }
    }
}




