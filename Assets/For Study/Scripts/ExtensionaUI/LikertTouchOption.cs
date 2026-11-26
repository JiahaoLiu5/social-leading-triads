using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions; // Required for regex parsing of negative and multi-digit numbers
using UnityEngine;
using UnityEngine.UI;

public class LikertTouchOption : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("The score value represented by this option (e.g., -3 to 3, or 1 to 7).")]
    public int scoreValue = 0;

    [Tooltip("If true, the script will try to automatically extract the number from the GameObject's name.")]
    public bool autoParseValueFromName = true;

    [Tooltip("The Tag of the finger/hand collider to check against.")]
    public string requiredTag = "Untagged";

    [Tooltip("If true, only reacts when the other collider is marked as IsTrigger (Common for VR hands).")]
    public bool onlyReactToOtherTriggers = true;

    [Header("Visual")]
    [Tooltip("If true, the slider handle will be hidden until the user makes a selection.")]
    public bool hideHandleOnStart = true;

    [Header("Cooldown")]
    [Tooltip("Time in seconds to ignore further touches to prevent jitter/double input.")]
    public float cooldownSeconds = 0.5f;

    // Internal variables
    private Slider parentSlider;
    private bool isOnCooldown = false;
    private Coroutine cooldownRoutine;

    void Start()
    {
        // 1. Automatically find parent Slider
        parentSlider = GetComponentInParent<Slider>();

        if (parentSlider == null)
        {
            Debug.LogError($"[LikertTouchOption] Error: Could not find Slider component in parents of {gameObject.name}! Please check hierarchy.");
            return;
        }

        // 2. Hide the handle on start if requested
        if (hideHandleOnStart)
        {
            if (parentSlider.handleRect != null)
            {
                // Force hide the handle initially
                parentSlider.handleRect.gameObject.SetActive(false);
            }
        }

        // 3. Smart value parsing using explicit boolean flag instead of checking if score == 0
        if (autoParseValueFromName)
        {
            ParseValueFromName();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isOnCooldown) return;
        if (parentSlider == null) return;
        if (onlyReactToOtherTriggers && !other.isTrigger) return;
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;

        // --- VISUAL UPDATE ---
        // When touched, ensure the handle becomes visible
        if (parentSlider.handleRect != null && !parentSlider.handleRect.gameObject.activeSelf)
        {
            parentSlider.handleRect.gameObject.SetActive(true);
        }

        // --- DATA UPDATE ---
        Debug.Log($"Finger '{other.name}' touched option {scoreValue} of slider '{parentSlider.name}'");
        
        parentSlider.value = scoreValue;

        StartCooldown();
    }

    // Helper: Extract any integer (including negative numbers) from the object name
    private void ParseValueFromName()
    {
        // Regex explanation: "-?" means an optional minus sign, "\d+" means one or more digits
        Match match = Regex.Match(gameObject.name, @"-?\d+");
        
        if (match.Success)
        {
            if (int.TryParse(match.Value, out int parsedValue))
            {
                scoreValue = parsedValue;
            }
        }
        else
        {
            Debug.LogWarning($"[LikertTouchOption] Cannot find a valid number in the name of '{gameObject.name}'. Please set the scoreValue manually or rename the object (e.g., 'Option_-3').");
        }
    }

    private void StartCooldown()
    {
        if (cooldownSeconds <= 0f) return;
        if (cooldownRoutine != null) StopCoroutine(cooldownRoutine);
        cooldownRoutine = StartCoroutine(CooldownRoutine());
    }

    private IEnumerator CooldownRoutine()
    {
        isOnCooldown = true;
        yield return new WaitForSeconds(cooldownSeconds);
        isOnCooldown = false;
        cooldownRoutine = null;
    }
}