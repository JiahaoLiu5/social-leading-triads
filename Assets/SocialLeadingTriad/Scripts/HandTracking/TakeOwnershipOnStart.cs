using System;
using System.Collections;
using Normal.Realtime;
using UnityEngine;

/// <summary>
/// Claims ownership of this RealtimeView and its children once the client is connected, so that the local hand
/// skeleton is the one other clients receive. It keeps retrying while connected and claims again after a reconnect.
/// </summary>
[DisallowMultipleComponent]
public class TakeOwnershipOnStart : MonoBehaviour
{
    [Tooltip("Seconds without a connection before a warning is logged. Waiting continues.")]
    public float waitRealtimeTimeout = 5f;

    [Tooltip("Seconds of failed requests before a warning is logged. Retrying continues while connected.")]
    public float retryTimeoutAfterConnected = 5f;

    [Tooltip("Seconds between two requests or connection checks.")]
    [Min(0f)]
    public float retryIntervalSeconds = 0.25f;

    private RealtimeView view;

    private bool IsConnected => view.realtime != null && view.realtime.connected;

    private IEnumerator Start()
    {
        view = GetComponent<RealtimeView>();
        if (view == null)
        {
            Debug.LogWarning("[TakeOwnershipOnStart] No RealtimeView on this object.", this);
            yield break;
        }

        while (true)
        {
            yield return WaitForConnection();
            yield return RequestOwnership();
            while (IsConnected) yield return new WaitForSecondsRealtime(retryIntervalSeconds);
        }
    }

    private IEnumerator WaitForConnection()
    {
        float startTime = Time.unscaledTime;
        bool warned = false;

        while (!IsConnected)
        {
            if (!warned && Time.unscaledTime - startTime >= waitRealtimeTimeout)
            {
                warned = true;
                Debug.LogWarning("[TakeOwnershipOnStart] Not connected yet, still waiting.", this);
            }
            yield return null;
        }
    }

    private IEnumerator RequestOwnership()
    {
        float startTime = Time.unscaledTime;
        bool warned = false;

        while (IsConnected)
        {
            if (TryRequestOwnership(out string error))
            {
                Debug.Log("[TakeOwnershipOnStart] Ownership requested.", this);
                yield break;
            }

            if (!warned && Time.unscaledTime - startTime >= retryTimeoutAfterConnected)
            {
                warned = true;
                Debug.LogWarning($"[TakeOwnershipOnStart] Ownership request keeps failing, still retrying: {error}", this);
            }
            yield return new WaitForSecondsRealtime(retryIntervalSeconds);
        }
    }

    private bool TryRequestOwnership(out string error)
    {
        try
        {
            // Throws while the model has not joined the datastore yet.
            view.RequestOwnershipOfSelfAndChildren();
            error = null;
            return true;
        }
        catch (Exception e)
        {
            error = e.Message;
            return false;
        }
    }
}
