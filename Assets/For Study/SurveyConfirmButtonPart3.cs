using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.IO;
using System;
using System.Text;
using System.Linq;

public class SurveyConfirmButtonPart3 : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("The Tag of the finger/hand collider to check against.")]
    public string requiredTag = "Untagged";

    [Tooltip("Cooldown time in seconds to prevent duplicate triggers.")]
    public float cooldownSeconds = 1.0f;

    [Tooltip("If true, only reacts when the other collider is marked as IsTrigger.")]
    public bool onlyReactToOtherTriggers = true;

    // Internal variables
    private bool isOnCooldown = false;

    private void OnTriggerEnter(Collider other)
    {
        if (isOnCooldown) return;
        if (onlyReactToOtherTriggers && !other.isTrigger) return;
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;

        AttemptSubmit();
    }

    private void AttemptSubmit()
    {
        // 1. Find all Sliders
        // Ensure they are ordered correctly in the Hierarchy (e.g., Slider 1 to Slider 4)
        Slider[] allSliders = transform.parent.GetComponentsInChildren<Slider>();
        List<Slider> sortedSliders = allSliders.ToList(); 
        
        // 2. Validation: Check for unanswered questions (hidden handles)
        // This ensures the user must interact with the slider (making the handle visible) before submitting.
        foreach (Slider s in sortedSliders)
        {
            if (s.handleRect != null && !s.handleRect.gameObject.activeSelf)
            {
                Debug.LogWarning($"[SurveyConfirm] Submission Failed! Unanswered question found: {s.name}");
                return; 
            }
        }

        // 3. Process Data
        StartCoroutine(SaveAndCloseRoutine(sortedSliders));
    }

    private IEnumerator SaveAndCloseRoutine(List<Slider> sliders)
    {
        isOnCooldown = true;

        // --- File Name Generation ---
        string sceneName = SceneManager.GetActiveScene().name;
        string canvasName = transform.parent.name;
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string fileName = $"{sceneName}_{canvasName}_{timestamp}.csv";

        // --- Data Formatting ---
        StringBuilder sb = new StringBuilder();
        
        // Use LINQ to quickly build the CSV Header and Value rows
        // Header: Slider names (e.g., "Slider1,Slider2,Slider3,Slider4")
        string headerLine = string.Join(",", sliders.Select(s => s.name));
        
        // Value: Slider values formatted to F9 precision
        // This reads s.value directly, which corresponds to the Min/Max values set in the Inspector (-3 to 3 or 1 to 7)
        string valueLine = string.Join(",", sliders.Select(s => s.value.ToString("F9")));

        // Combine
        sb.AppendLine(headerLine);
        sb.AppendLine(valueLine);

        // --- Write to File ---
        string filePath = Path.Combine(Application.persistentDataPath, fileName);
        
        try
        {
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            Debug.Log($"[SurveyConfirm] Survey saved to: {filePath}");
            Debug.Log($"[SurveyConfirm] Data recorded: {valueLine}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[SurveyConfirm] File save failed: {e.Message}");
        }

        // 4. Wait slightly
        yield return new WaitForSeconds(0.2f);

        // 5. Hide Canvas
        if (transform.parent != null)
        {
            transform.parent.gameObject.SetActive(false);
        }
    }
}