using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Records movement at the physics rate, as the monitor of the original sessions did: the same two files with the same
    /// columns, only on the device of an operator, off by default, and announced to everybody in the room.
    /// </summary>
    public sealed class MovementLog : MonoBehaviour
    {
        public const string MovementHeader =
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

        public const string ViewHeader = "Frame, Time, FviewL, FviewO, LviewF, LviewO, OviewF, OviewL, Stage";

        private const string DefaultFolder = "System_Movement_Tracking_Data";
        private const float FlushSeconds = 1f;

        [SerializeField] private SharedSession session;

        private readonly StringBuilder row = new StringBuilder(1024);
        private CsvLogWriter movement, view;

        public bool IsRecording { get; private set; }

        /// <summary>Folder below the data folder of the app. Tests use another one.</summary>
        public string Folder { get; set; } = DefaultFolder;

        public string FullFolder => Path.Combine(Application.persistentDataPath, Folder);

        public void Record(bool on)
        {
            if (on == IsRecording) return;
            IsRecording = on;
            session.SetRecording(on);
            if (!on) Close();
        }

        private void OnDestroy() => Close();

        private void Close()
        {
            movement?.Dispose();
            view?.Dispose();
            movement = view = null;
        }

        private void FixedUpdate()
        {
            if (!IsRecording) return;
            TriadPlayer leader = Roster.ByRole(TriadRole.Leader), follower = Roster.ByRole(TriadRole.Follower), observer = Roster.ByRole(TriadRole.Observer);
            if (leader == null || follower == null || observer == null) return;
            if (movement == null) Open(leader.IsPartner || follower.IsPartner || observer.IsPartner);

            row.Clear();
            row.Append(Time.frameCount).Append(", ").Append(Time.time.ToString("F2", CultureInfo.InvariantCulture));
            AppendBody(leader);
            AppendBody(observer);
            AppendBody(follower);
            AppendVector(follower.headModulated.position);
            AppendVector(follower.leftModulated.position);
            AppendVector(follower.rightModulated.position);
            movement.WriteRow(row);

            row.Clear();
            row.Append(Time.frameCount).Append(", ").Append(Time.time.ToString("F2", CultureInfo.InvariantCulture));
            AppendAngle(follower, leader, observer);
            AppendAngle(follower, observer, leader);
            AppendAngle(leader, follower, observer);
            AppendAngle(leader, observer, follower);
            AppendAngle(observer, follower, leader);
            AppendAngle(observer, leader, follower);
            row.Append(", ").Append(((float)session.Step).ToString("F4", CultureInfo.InvariantCulture));
            view.WriteRow(row);
        }

        /// <summary>Files with simulated people are named so, to be told apart from recordings of people.</summary>
        private void Open(bool simulated)
        {
            string prefix = simulated ? "Simulated_" : string.Empty;
            movement = new CsvLogWriter(Folder, prefix + "SystemTrackingData", MovementHeader, FlushSeconds);
            view = new CsvLogWriter(Folder, prefix + "ViewAngleData", ViewHeader, FlushSeconds);
        }

        private void AppendBody(TriadPlayer p)
        {
            AppendPose(p.head);
            AppendPose(p.leftHand);
            AppendPose(p.rightHand);
        }

        private void AppendPose(Transform t)
        {
            AppendVector(t.position);
            AppendVector(t.eulerAngles);
        }

        private void AppendVector(Vector3 v)
        {
            row.Append(',').Append(v.x.ToString(CultureInfo.InvariantCulture));
            row.Append(", ").Append(v.y.ToString(CultureInfo.InvariantCulture));
            row.Append(", ").Append(v.z.ToString(CultureInfo.InvariantCulture));
        }

        private void AppendAngle(TriadPlayer viewer, TriadPlayer target, TriadPlayer reference) =>
            row.Append(", ").Append(ViewAngle(viewer.head, target.head, reference.head).ToString("F2", CultureInfo.InvariantCulture));

        /// <summary>
        /// Horizontal angle between where the viewer looks and the direction of the target, positive toward the third person.
        /// </summary>
        public static float ViewAngle(Transform viewer, Transform target, Transform reference)
        {
            Vector3 toTarget = Flat(target.position - viewer.position), toReference = Flat(reference.position - viewer.position), gaze = Flat(viewer.forward);
            float angle = Vector3.Angle(toTarget, gaze);
            float referenceSide = toTarget.x * toReference.z - toTarget.z * toReference.x;
            float gazeSide = toTarget.x * gaze.z - toTarget.z * gaze.x;
            return referenceSide * gazeSide >= 0f ? angle : -angle;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
