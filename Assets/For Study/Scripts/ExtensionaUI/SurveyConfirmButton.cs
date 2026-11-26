using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.IO;
using System;
using System.Text;
using System.Linq;

public class SurveyConfirmButton : MonoBehaviour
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
        // Ensure they are ordered correctly in the Hierarchy (Slider 1 to Slider 14)
        Slider[] allSliders = transform.parent.GetComponentsInChildren<Slider>();
        List<Slider> sortedSliders = allSliders.ToList(); 
        
        // 2. Validation: Check for unanswered questions (hidden handles)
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

        // --- Data Calculation & Formatting ---
        StringBuilder sb = new StringBuilder();
        StringBuilder headerBuilder = new StringBuilder();
        StringBuilder valueBuilder = new StringBuilder();

        // Used 'double' for higher precision calculations (9 decimal places)
        double sumSubmissiveness = 0d;
        double sumDominance = 0d;
        int countSub = 0;
        int countDom = 0;

        // Loop through all sliders to build the raw data columns and calculate sums
        for (int i = 0; i < sliders.Count; i++)
        {
            // Append CSV Header and Value for this slider
            headerBuilder.Append(sliders[i].name + ",");
            valueBuilder.Append(sliders[i].value + ",");

            // Logic for Calculations:
            // Indices 0 to 6 correspond to the first 7 sliders (Submissiveness)
            if (i < 7) 
            {
                sumSubmissiveness += sliders[i].value;
                countSub++;
            }
            // Indices 7 to 13 correspond to the last 7 sliders (Dominance)
            else if (i < 14)
            {
                sumDominance += sliders[i].value;
                countDom++;
            }
        }

        // --- Calculate Averages and Final Variable ---
        // Avoid division by zero
        double avgSubmissiveness = countSub > 0 ? sumSubmissiveness / countSub : 0;
        double avgDominance = countDom > 0 ? sumDominance / countDom : 0;

        // Formula: Personality = (Dominance + (6 - Submissiveness)) / 2
        double personality = (avgDominance + (6.0 - avgSubmissiveness)) / 2.0;

        // Append the calculated variables to the CSV strings
        headerBuilder.Append("Submissiveness,Dominance,Personality");
        
        // Using "F9" to format to 9 decimal places
        valueBuilder.Append($"{avgSubmissiveness:F9},{avgDominance:F9},{personality:F9}");

        // Combine Header row and Value row
        sb.AppendLine(headerBuilder.ToString());
        sb.AppendLine(valueBuilder.ToString());

        // --- Write to File ---
        string filePath = Path.Combine(Application.persistentDataPath, fileName);
        
        try
        {
            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
            Debug.Log($"[SurveyConfirm] Survey saved to: {filePath}");
            Debug.Log($"[SurveyConfirm] Calculated (F9) - Pers: {personality:F9}");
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




