using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Base class for the confirm button of a touch panel made of sliders. It checks that every slider was answered,
/// writes one CSV file to <see cref="Application.persistentDataPath"/>, and closes the panel only after the file
/// was written. Subclasses decide which columns the file contains.
/// </summary>
public abstract class SurveyPanelSubmit : MonoBehaviour
{
    private const float CloseDelaySeconds = 0.2f;

    [Header("Settings")]
    [Tooltip("Tag the touching collider must have. Leave empty to accept any collider.")]
    public string requiredTag = "Untagged";

    [Tooltip("Seconds before the button reacts again after a failed save.")]
    public float cooldownSeconds = 1.0f;

    [Tooltip("Only react when the touching collider is a trigger.")]
    public bool onlyReactToOtherTriggers = true;

    private bool isOnCooldown;

    /// <summary>Fills the header names and the matching values. Sliders come in hierarchy order.</summary>
    protected abstract void AddColumns(Slider[] sliders, List<string> header, List<string> values);

    private void OnEnable()
    {
        isOnCooldown = false;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isOnCooldown) return;
        if (onlyReactToOtherTriggers && !other.isTrigger) return;
        if (!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;

        AttemptSubmit();
    }

    private void AttemptSubmit()
    {
        Transform panel = transform.parent;
        if (panel == null)
        {
            Debug.LogError("[SurveyPanelSubmit] The button needs a parent panel.", this);
            return;
        }

        Slider[] sliders = panel.GetComponentsInChildren<Slider>();
        foreach (Slider slider in sliders)
        {
            // A handle stays hidden until its slider has been answered.
            if (slider.handleRect != null && !slider.handleRect.gameObject.activeSelf)
            {
                Debug.LogWarning($"[SurveyPanelSubmit] Not saved, unanswered item: {slider.name}");
                return;
            }
        }

        StartCoroutine(SaveAndClose(panel.gameObject, sliders));
    }

    private IEnumerator SaveAndClose(GameObject panel, Slider[] sliders)
    {
        isOnCooldown = true;

        var header = new List<string>();
        var values = new List<string>();
        AddColumns(sliders, header, values);

        if (!TryWrite(panel.name, header, values))
        {
            // Keep the panel open so the answers can be submitted again.
            yield return new WaitForSeconds(cooldownSeconds);
            isOnCooldown = false;
            yield break;
        }

        yield return new WaitForSeconds(CloseDelaySeconds);
        panel.SetActive(false);
    }

    private static bool TryWrite(string panelName, List<string> header, List<string> values)
    {
        string sceneName = SceneManager.GetActiveScene().name;
        string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        string filePath = Path.Combine(Application.persistentDataPath, $"{sceneName}_{panelName}_{timestamp}.csv");

        var content = new StringBuilder();
        content.AppendLine(string.Join(",", header));
        content.AppendLine(string.Join(",", values));

        try
        {
            File.WriteAllText(filePath, content.ToString(), Encoding.UTF8);
            Debug.Log($"[SurveyPanelSubmit] Saved to {filePath}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SurveyPanelSubmit] Saving failed, the panel stays open: {e.Message}");
            return false;
        }
    }
}
