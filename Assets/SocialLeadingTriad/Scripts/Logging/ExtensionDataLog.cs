using System.Globalization;
using System.Text;
using UnityEngine;

/// <summary>
/// Records the head and hand poses of the three avatars, plus the modulated head and hand positions of the follower.
/// One CSV row is written per fixed update while all three avatars are present. Intended for the monitor client.
/// </summary>
public class ExtensionDataLog : MonoBehaviour
{
    private const string CsvHeader =
        "Frame, Time," +
        "LeaderHeadX, LeaderHeadY, LeaderHeadZ, LeaderHeadPitch, LeaderHeadYaw, LeaderHeadRoll," +
        "LeaderLHandX, LeaderLHandY, LeaderLHandZ, LeaderLHandPitch, LeaderLHandYaw, LeaderLHandRoll," +
        "LeaderRHandX, LeaderRHandY, LeaderRHandZ, LeaderRHandPitch, LeaderRHandYaw, LeaderRHandRoll," +
        "ObserverHeadX, ObserverHeadY, ObserverHeadZ, ObserverHeadPitch, ObserverHeadYaw, ObserverHeadRoll," +
        "ObserverLHandX, ObserverLHandY, ObserverLHandZ, ObserverLHandPitch, ObserverLHandYaw, ObserverLHandRoll," +
        "ObserverRHandX, ObserverRHandY, ObserverRHandZ, ObserverRHandPitch, ObserverRHandYaw, ObserverRHandRoll," +
        "FollowerHeadX, FollowerHeadY, FollowerHeadZ, FollowerHeadPitch, FollowerHeadYaw, FollowerHeadRoll," +
        "FollowerLHandX, FollowerLHandY, FollowerLHandZ, FollowerLHandPitch, FollowerLHandYaw, FollowerLHandRoll," +
        "FollowerRHandX, FollowerRHandY, FollowerRHandZ, FollowerRHandPitch, FollowerRHandYaw, FollowerRHandRoll," +
        "ModulatedHeadX, ModulatedHeadY, ModulatedHeadZ," +
        "ModulatedLHandX, ModulatedLHandY, ModulatedLHandZ," +
        "ModulatedRHandX, ModulatedRHandY, ModulatedRHandZ";

    public Transform leader;
    public Transform follower;
    public Transform observer;

    [SerializeField] private Transform leaderHead;
    [SerializeField] private Transform leaderLHand;
    [SerializeField] private Transform leaderRHand;

    [SerializeField] private Transform followerHead;
    [SerializeField] private Transform followerLHand;
    [SerializeField] private Transform followerRHand;

    [SerializeField] private Transform observerHead;
    [SerializeField] private Transform observerLHand;
    [SerializeField] private Transform observerRHand;

    [SerializeField] private Transform modulatedHead;
    [SerializeField] private Transform modulatedLHand;
    [SerializeField] private Transform modulatedRHand;

    [Header("Avatar lookup")]
    public string leaderTag = "LeaderTag";
    public string followerTag = "FollowerTag";
    public string observerTag = "ObserverTag";

    [Tooltip("Names of the tracked children under each avatar root.")]
    public string headName = "Head";
    public string leftHandName = "Left Hand";
    public string rightHandName = "Right Hand";

    [Tooltip("Names of the modulated children under the follower root.")]
    public string modulatedHeadName = "Head Modulated";
    public string modulatedLeftHandName = "Left Hand Modulated";
    public string modulatedRightHandName = "Right Hand Modulated";

    [Tooltip("Seconds between two lookups while an avatar is missing.")]
    [Min(0f)]
    public float lookupIntervalSeconds = 0.5f;

    [Header("Output")]
    [Tooltip("Folder under Application.persistentDataPath.")]
    public string folderName = "System_Movement_Tracking_Data";
    public string filePrefix = "SystemTrackingData";

    [Tooltip("Seconds between two flushes to disk. A crash loses at most the rows since the last flush.")]
    [Min(0f)]
    public float flushIntervalSeconds = 1f;

    private readonly StringBuilder row = new StringBuilder(1024);
    private CsvLogWriter log;
    private float nextLookupTime;
    private bool recording;
    private bool waitingReported;

    private void Start()
    {
        log = new CsvLogWriter(folderName, filePrefix, CsvHeader, flushIntervalSeconds);
    }

    private void FixedUpdate()
    {
        if (!AllFound() && !TryFindAvatars()) return;

        row.Clear();
        row.Append(Time.frameCount).Append(", ").Append(Time.time.ToString("F2", CultureInfo.InvariantCulture));

        AppendPose(leaderHead);
        AppendPose(leaderLHand);
        AppendPose(leaderRHand);

        AppendPose(observerHead);
        AppendPose(observerLHand);
        AppendPose(observerRHand);

        AppendPose(followerHead);
        AppendPose(followerLHand);
        AppendPose(followerRHand);

        AppendVector(modulatedHead.position);
        AppendVector(modulatedLHand.position);
        AppendVector(modulatedRHand.position);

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
        return leader != null && leaderHead != null && leaderLHand != null && leaderRHand != null
            && follower != null && followerHead != null && followerLHand != null && followerRHand != null
            && observer != null && observerHead != null && observerLHand != null && observerRHand != null
            && modulatedHead != null && modulatedLHand != null && modulatedRHand != null;
    }

    private bool TryFindAvatars()
    {
        if (Time.unscaledTime < nextLookupTime) return false;
        nextLookupTime = Time.unscaledTime + lookupIntervalSeconds;

        if (leader == null) leader = FindRoot(leaderTag);
        if (follower == null) follower = FindRoot(followerTag);
        if (observer == null) observer = FindRoot(observerTag);

        if (leader != null)
        {
            leaderHead = leader.Find(headName);
            leaderLHand = leader.Find(leftHandName);
            leaderRHand = leader.Find(rightHandName);
        }

        if (follower != null)
        {
            followerHead = follower.Find(headName);
            followerLHand = follower.Find(leftHandName);
            followerRHand = follower.Find(rightHandName);
            modulatedHead = follower.Find(modulatedHeadName);
            modulatedLHand = follower.Find(modulatedLeftHandName);
            modulatedRHand = follower.Find(modulatedRightHandName);
        }

        if (observer != null)
        {
            observerHead = observer.Find(headName);
            observerLHand = observer.Find(leftHandName);
            observerRHand = observer.Find(rightHandName);
        }

        bool found = AllFound();
        if (found && !recording) Debug.Log("[ExtensionDataLog] All avatars found, recording.");
        if (!found && (recording || !waitingReported)) Debug.LogWarning("[ExtensionDataLog] Waiting for the avatars, not recording.");
        recording = found;
        waitingReported = !found;
        return found;
    }

    private static Transform FindRoot(string avatarTag)
    {
        GameObject root = GameObject.FindWithTag(avatarTag);
        return root != null ? root.transform : null;
    }

    private void AppendPose(Transform target)
    {
        AppendVector(target.position);
        AppendVector(target.eulerAngles);
    }

    private void AppendVector(Vector3 value)
    {
        row.Append(',').Append(value.x.ToString(CultureInfo.InvariantCulture));
        row.Append(", ").Append(value.y.ToString(CultureInfo.InvariantCulture));
        row.Append(", ").Append(value.z.ToString(CultureInfo.InvariantCulture));
    }
}
