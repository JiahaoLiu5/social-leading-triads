using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Plays the audio clip of the current session step. It sits on the networked monitor avatar, so one instance
/// runs on every client, and the step is encoded as the position of that avatar.
///
/// The monitor client starts a step through <see cref="HandlePositionReached"/>. Every other client detects the step
/// from the replicated position. Both routes end in the same method and each step starts only once per visit.
/// A client that joins late starts with the step it finds.
/// </summary>
public class ExtensionMovementHandler : MonoBehaviour
{
    [Header("Target Positions & Audio Clips")]
    [Tooltip("Avatar position of each step, in order.")]
    public Vector3[] targetPositions = new Vector3[22];

    [Tooltip("Audio clip of each step, in the same order. Empty entries stay silent.")]
    public AudioClip[] movementAudioClips = new AudioClip[22];

    [Header("Lookup")]
    [Tooltip("Name of the scene object whose AudioSource plays the clips.")]
    public string audioSourceName = "Audio Source";

    [Tooltip("A step counts as reached within this distance of its position, in metres.")]
    [Min(0f)]
    public float positionTolerance = 0.05f;

    [Tooltip("Seconds between two lookups while the AudioSource is missing.")]
    [Min(0f)]
    public float lookupIntervalSeconds = 0.5f;

    private AudioSource audioSource;
    private float nextLookupTime;
    private bool missingSourceReported;

    private Coroutine playback;
    private int observedStep = -1;
    private int startedStep = -1;
    private int pendingStep = -1;

    private void Start()
    {
        FindAudioSource();
    }

    private void OnDisable()
    {
        // Disabling the object stops its coroutines.
        playback = null;
    }

    private void Update()
    {
        if (audioSource == null && Time.unscaledTime >= nextLookupTime) FindAudioSource();

        int step = FindReachedStep();
        if (step >= 0 && step != observedStep)
        {
            observedStep = step;
            pendingStep = step != startedStep ? step : -1;
        }

        // Let the previous clip finish, then play the most recent step.
        if (pendingStep >= 0 && playback == null && (audioSource != null || GetClip(pendingStep) == null))
            StartStep(pendingStep, null);
    }

    /// <summary>
    /// Starts the clip of a step. <paramref name="onFinished"/> runs when the clip ends,
    /// or immediately when there is nothing to play.
    /// </summary>
    public void HandlePositionReached(int cycleIndex, Action onFinished = null)
    {
        if (audioSource == null) FindAudioSource();
        StartStep(cycleIndex, onFinished);
    }

    private void StartStep(int step, Action onFinished)
    {
        startedStep = step;
        pendingStep = -1;

        AudioClip clip = GetClip(step);
        if (clip == null || audioSource == null)
        {
            if (clip != null) Debug.LogWarning($"[ExtensionMovementHandler] No AudioSource, step {step + 1} is silent.");
            onFinished?.Invoke();
            return;
        }

        if (playback != null) StopCoroutine(playback);
        audioSource.clip = clip;
        audioSource.Play();
        playback = StartCoroutine(WaitForAudioToFinish(clip.length, onFinished));
    }

    private IEnumerator WaitForAudioToFinish(float duration, Action onFinished)
    {
        yield return new WaitForSeconds(duration);
        playback = null;
        onFinished?.Invoke();
    }

    private int FindReachedStep()
    {
        Vector3 position = transform.position;
        float limit = positionTolerance * positionTolerance;
        for (int i = 0; i < targetPositions.Length; i++)
            if ((position - targetPositions[i]).sqrMagnitude <= limit) return i;
        return -1;
    }

    private AudioClip GetClip(int step)
    {
        return step >= 0 && step < movementAudioClips.Length ? movementAudioClips[step] : null;
    }

    private void FindAudioSource()
    {
        nextLookupTime = Time.unscaledTime + lookupIntervalSeconds;

        GameObject audioObject = GameObject.Find(audioSourceName);
        audioSource = audioObject != null ? audioObject.GetComponent<AudioSource>() : null;

        if (audioSource == null && !missingSourceReported)
        {
            missingSourceReported = true;
            Debug.LogWarning($"[ExtensionMovementHandler] No AudioSource on an object named '{audioSourceName}'. Still looking.");
        }
    }
}
