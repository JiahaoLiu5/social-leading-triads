using System;
using UnityEngine;

/// <summary>
/// Picks one variant from the clock each time the panel is shown: the index is the current minute modulo 6.
/// All other variants are hidden. Every client reads its own clock, so clients show matching variants only when
/// their clocks agree and the panel opens within the same minute.
/// </summary>
public class CanvasTimeReveal : MonoBehaviour
{
    private const int VariantCount = 6;

    [Header("Settings")]
    [Tooltip("The six variants, in the order of minute modulo 6.")]
    public GameObject[] hiddenObjects;

    [Tooltip("Label written to the log for each variant, in the same order. "
        + "The defaults list the role texts that Follower, Leader, and Observer see.")]
    public string[] variantLabels = { "ABC", "ACB", "BAC", "BCA", "CAB", "CBA" };

    private void OnEnable()
    {
        if (hiddenObjects == null || hiddenObjects.Length != VariantCount)
        {
            Debug.LogError($"[CanvasTimeReveal] Assign exactly {VariantCount} variants in the Inspector.", this);
            return;
        }

        foreach (GameObject variant in hiddenObjects)
            if (variant != null) variant.SetActive(false);

        int minute = DateTime.Now.Minute;
        int index = minute % VariantCount;
        GameObject selected = hiddenObjects[index];
        if (selected == null)
        {
            Debug.LogError($"[CanvasTimeReveal] Variant {index} is not assigned.", this);
            return;
        }

        selected.SetActive(true);
        string label = variantLabels != null && index < variantLabels.Length ? variantLabels[index] : "";
        Debug.Log($"[CanvasTimeReveal] Minute {minute}, variant {index}, {selected.name}, {label}");
    }
}
