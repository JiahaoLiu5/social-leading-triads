using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The two fingertips that press panels. In a room they are the index tips of the displayed avatar, so a user whose
    /// hands carry somebody else's movement touches with the finger they see. In the lobby they are the tracked tips.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class LocalFingertips : MonoBehaviour
    {
        [SerializeField] private LocalRig rig;
        [SerializeField] private Transform left;
        [SerializeField] private Transform right;

        public Transform Left => left;

        public Transform Right => right;

        private void LateUpdate()
        {
            TriadPlayer me = Roster.Local;
            AvatarDresser body = me != null && me.HasBody ? me.dresser : null;
            Place(left, rig.LeftFingers, body, "LeftHandIndex4");
            Place(right, rig.RightFingers, body, "RightHandIndex4");
        }

        private static void Place(Transform tip, HandPoseSource hand, AvatarDresser body, string boneName)
        {
            bool tracked = hand.State == FingerState.Tracked;
            if (tip.gameObject.activeSelf != tracked) tip.gameObject.SetActive(tracked);
            if (!tracked) return;
            Transform bone = body != null ? body.Bone(boneName) : null;
            Pose pose = hand.IndexTip;
            if (bone != null) tip.SetPositionAndRotation(bone.position, bone.rotation);
            else tip.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
