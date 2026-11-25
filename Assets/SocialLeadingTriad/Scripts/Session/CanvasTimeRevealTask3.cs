using System;
using UnityEngine;

/// <summary>
/// Picks one variant from the clock each time the panel is shown: the first in the first half of the minute,
/// the second otherwise. Every client reads its own clock, so clients show matching variants only when
/// their clocks agree and the panel opens within the same half minute.
/// </summary>
public class CanvasTimeRevealTask3 : MonoBehaviour
{
    private const int VariantCount = 2;

    [Header("Settings")]
    [Tooltip("The two variants. Index 0 is used for seconds 0 to 29, index 1 for seconds 30 to 59.")]
    public GameObject[] hiddenObjects;

    private void OnEnable()
    {
        if (hiddenObjects == null || hiddenObjects.Length != VariantCount)
        {
            Debug.LogError($"[CanvasTimeRevealTask3] Assign exactly {VariantCount} variants in the Inspector.", this);
            return;
        }

        foreach (GameObject variant in hiddenObjects)
            if (variant != null) variant.SetActive(false);

        int second = DateTime.Now.Second;
        int index = second < 30 ? 0 : 1;
        GameObject selected = hiddenObjects[index];
        if (selected == null)
        {
            Debug.LogError($"[CanvasTimeRevealTask3] Variant {index} is not assigned.", this);
            return;
        }

        selected.SetActive(true);
        Debug.Log($"[CanvasTimeRevealTask3] Second {second}, variant {index}, {selected.name}");
    }
}
