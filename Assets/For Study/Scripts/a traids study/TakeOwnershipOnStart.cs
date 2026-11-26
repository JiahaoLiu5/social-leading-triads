using System.Collections;
using UnityEngine;
using Normal.Realtime;

[DisallowMultipleComponent]
public class TakeOwnershipOnStart : MonoBehaviour
{
    public float waitRealtimeTimeout = 5f;
    public float retryTimeoutAfterConnected = 5f;

    private RealtimeView _view;

    IEnumerator Start()
    {
        _view = GetComponent<RealtimeView>();
        if (_view == null)
        {
            Debug.LogWarning("[TakeOwnershipOnStartRobust] 没有找到 RealtimeView。");
            yield break;
        }

        // 1) wait realtime exist and then connect
        float t = 0f;
        while ((_view.realtime == null || !_view.realtime.connected) && t < waitRealtimeTimeout)
        {
            t += Time.deltaTime;
            yield return null;
        }

        // 2) try requesting ownership
        float retryT = 0f;
        bool requested = false;

        while (retryT < retryTimeoutAfterConnected)
        {
            bool needRetry = false;

            try
            {
                _view.RequestOwnershipOfSelfAndChildren(); // if model has not joined datastore，bug reports
                Debug.Log("[TakeOwnershipOnStartRobust] successfully requested for Ownership。");
                requested = true;
                break;
            }
            catch (System.Exception ex)
            {
                Debug.Log("[TakeOwnershipOnStartRobust] failed，try later：" + ex.Message);
                needRetry = true;
            }

            if (needRetry)
            {
                retryT += Time.deltaTime;
                yield return null;
            }
        }

        if (!requested)
        {
            Debug.LogWarning("[TakeOwnershipOnStartRobust] overtime for requesting Ownership。");
        }
    }
}

