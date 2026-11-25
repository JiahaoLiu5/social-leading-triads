using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One touchable option of a slider. Touching it with a hand collider writes the option value to the parent slider
/// and reveals the slider handle, which marks the slider as answered.
/// </summary>
public class LikertTouchOption : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Value this option writes to the slider.")]
    public int scoreValue = 0;

    [Tooltip("Read the value from the first integer in the GameObject name.")]
    public bool autoParseValueFromName = true;

    [Tooltip("Tag the touching collider must have. Leave empty to accept any collider.")]
    public string requiredTag = "Untagged";

    [Tooltip("Only react when the touching collider is a trigger.")]
    public bool onlyReactToOtherTriggers = true;

    [Header("Visual")]
    [Tooltip("Hide the slider handle until an option has been touched.")]
    public bool hideHandleOnStart = true;

    [Header("Cooldown")]
    [Tooltip("Seconds during which further touches are ignored.")]
    public float cooldownSeconds = 0.5f;

    private Slider parentSlider;
    private Coroutine cooldownRoutine;

    private void Start()
    {
        parentSlider = GetComponentInParent<Slider>();
        if (parentSlider == null)
        {
            Debug.LogError($"[LikertTouchOption] '{name}' has no Slider among its parents.", this);
            return;
        }

        if (hideHandleOnStart && parentSlider.handleRect != null)
            parentSlider.handleRect.gameObject.SetActive(false);

        if (autoParseValueFromName) ParseValueFromName();
    }

    private void OnDisable()
    {
        // Disabling the panel stops the cooldown coroutine, so end the cooldown here.
        cooldownRoutine = null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (cooldownRoutine != null || parentSlider == null) return;
        if (onlyReactToOtherTriggers && !other.isTrigger) return;
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;

        if (parentSlider.handleRect != null) parentSlider.handleRect.gameObject.SetActive(true);
        parentSlider.value = scoreValue;
        Debug.Log($"[LikertTouchOption] '{parentSlider.name}' set to {scoreValue}.");

        if (cooldownSeconds > 0f) cooldownRoutine = StartCoroutine(Cooldown());
    }

    private void ParseValueFromName()
    {
        Match match = Regex.Match(name, @"-?\d+");
        if (match.Success && int.TryParse(match.Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value))
            scoreValue = value;
        else
            Debug.LogWarning($"[LikertTouchOption] No number in the name '{name}'. Set the value manually or rename the object, for example 'Option_-3'.", this);
    }

    private IEnumerator Cooldown()
    {
        yield return new WaitForSeconds(cooldownSeconds);
        cooldownRoutine = null;
    }
}
