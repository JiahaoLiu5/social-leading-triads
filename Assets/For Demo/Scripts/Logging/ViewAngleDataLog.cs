using System;
using System.Text;
using UnityEngine;

/// <summary>
/// Records, for every ordered pair of the three avatars, the horizontal angle between where one avatar looks and the
/// direction of the other, plus the current session step. One CSV row is written per fixed update while all three
/// avatars are present. Intended for the monitor client.
/// </summary>
public class ViewAngleDataLog : MonoBehaviour
{
    private const string CsvHeader = "Frame, Time, FviewL, FviewO, LviewF, LviewO, OviewF, OviewL, Stage";

    public Transform leader;
    public Transform follower;
    public Transform observer;

    [SerializeField] private Transform leaderHead;
    [SerializeField] private Transform followerHead;
    [SerializeField] private Transform observerHead;

    [Header("Avatar lookup")]
    public string leaderTag = "LeaderTag";
    public string followerTag = "FollowerTag";
    public string observerTag = "ObserverTag";

    [Tooltip("Name of the head under each avatar root.")]
    public string headName = "Head";

    [Tooltip("Runtime name of the networked monitor avatar. Its x coordinate is written to the Stage column, or 0 while it is missing.")]
    public string stageControllerName = "Demo Extension VR Player Transparent Controller(Clone)";

    [Tooltip("Seconds between two lookups while an object is missing.")]
    [Min(0f)]
    public float lookupIntervalSeconds = 0.5f;

    [Header("Output")]
    [Tooltip("Folder under Application.persistentDataPath.")]
    public string folderName = "System_Movement_Tracking_Data";
    public string filePrefix = "ViewAngleData";

    [Tooltip("Seconds between two flushes to disk. A crash loses at most the rows since the last flush.")]
    [Min(0f)]
    public float flushIntervalSeconds = 1f;

    private readonly StringBuilder row = new StringBuilder(128);
    private CsvLogWriter log;
    private Transform stageController;
    private float nextLookupTime;
    private float nextStageLookupTime;
    private bool recording;
    private bool waitingReported;

    private void Start()
    {
        log = new CsvLogWriter(folderName, filePrefix, CsvHeader, flushIntervalSeconds);
    }

    private void FixedUpdate()
    {
        if (!AllFound() && !TryFindAvatars()) return;

        float fViewL = CalculateViewAngle(followerHead, leaderHead, observerHead);
        float fViewO = CalculateViewAngle(followerHead, observerHead, leaderHead);

        float lViewF = CalculateViewAngle(leaderHead, followerHead, observerHead);
        float lViewO = CalculateViewAngle(leaderHead, observerHead, followerHead);

        float oViewF = CalculateViewAngle(observerHead, followerHead, leaderHead);
        float oViewL = CalculateViewAngle(observerHead, leaderHead, followerHead);

        row.Clear();
        row.Append(FormattableString.Invariant(
            $"{Time.frameCount}, {Time.time:F2}, {fViewL:F2}, {fViewO:F2}, {lViewF:F2}, {lViewO:F2}, {oViewF:F2}, {oViewL:F2}, {CurrentStage():F4}"));
        log.WriteRow(row);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) log?.Flush();
    }

    private void OnDisable()
    {
        log?.Flush();
    }

    private void OnDestroy()
    {
        log?.Dispose();
    }

    private bool AllFound()
    {
        return leader != null && leaderHead != null
            && follower != null && followerHead != null
            && observer != null && observerHead != null;
    }

    private bool TryFindAvatars()
    {
        if (Time.unscaledTime < nextLookupTime) return false;
        nextLookupTime = Time.unscaledTime + lookupIntervalSeconds;

        if (leader == null) leader = FindRoot(leaderTag);
        if (follower == null) follower = FindRoot(followerTag);
        if (observer == null) observer = FindRoot(observerTag);

        if (leader != null) leaderHead = leader.Find(headName);
        if (follower != null) followerHead = follower.Find(headName);
        if (observer != null) observerHead = observer.Find(headName);

        bool found = AllFound();
        if (found && !recording) Debug.Log("[ViewAngleDataLog] All avatars found, recording.");
        if (!found && (recording || !waitingReported)) Debug.LogWarning("[ViewAngleDataLog] Waiting for the avatars, not recording.");
        recording = found;
        waitingReported = !found;
        return found;
    }

    private static Transform FindRoot(string avatarTag)
    {
        GameObject root = GameObject.FindWithTag(avatarTag);
        return root != null ? root.transform : null;
    }

    private float CurrentStage()
    {
        if (stageController == null && Time.unscaledTime >= nextStageLookupTime)
        {
            nextStageLookupTime = Time.unscaledTime + lookupIntervalSeconds;
            GameObject stageObject = GameObject.Find(stageControllerName);
            if (stageObject != null) stageController = stageObject.transform;
        }
        return stageController != null ? stageController.position.x : 0f;
    }

    /// <summary>
    /// Angle on the horizontal plane between the viewer's forward direction and the direction to the target, in degrees.
    /// Positive when the view deviates toward the reference avatar (inside), negative when it deviates away (outside).
    /// </summary>
    private static float CalculateViewAngle(Transform viewer, Transform target, Transform reference)
    {
        Vector3 directionToTarget = Horizontal(target.position - viewer.position);
        Vector3 directionToReference = Horizontal(reference.position - viewer.position);
        Vector3 viewDirection = Horizontal(viewer.forward);

        float angle = Vector3.Angle(directionToTarget, viewDirection);

        // The sign of the 2D cross product tells on which side of the target line a direction lies.
        float referenceSide = directionToTarget.x * directionToReference.z - directionToTarget.z * directionToReference.x;
        float viewSide = directionToTarget.x * viewDirection.z - directionToTarget.z * viewDirection.x;
        return referenceSide * viewSide >= 0f ? angle : -angle;
    }

    private static Vector3 Horizontal(Vector3 vector)
    {
        return new Vector3(vector.x, 0f, vector.z).normalized;
    }
}
