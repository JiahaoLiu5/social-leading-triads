using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// One hand of the local user: wrist and finger joints while the hand is tracked, a curl from trigger and grip while a
    /// controller is held.
    /// </summary>
    public sealed class HandPoseSource : MonoBehaviour
    {
        [SerializeField] private XRHandTrackingEvents events;
        [SerializeField] private bool leftSide;
        [Tooltip("The space that joint poses are measured in: the camera offset of the XR rig.")]
        [SerializeField] private Transform trackingSpace;

        private InputDevice controller;
        private Pose wrist = Pose.identity;
        private Pose indexTip = Pose.identity;

        public FingerState State { get; private set; }

        /// <summary>Joint rotations relative to their parent joint, in the order of FingerCodec. Valid while tracked.</summary>
        public Quaternion[] Rotations { get; } = new Quaternion[FingerCodec.JointCount];

        /// <summary>0 = open hand, 1 = fist. Valid while a controller is held.</summary>
        public float Curl { get; private set; }

        /// <summary>The tracked wrist in world space.</summary>
        public Pose Wrist => ToWorld(wrist);

        /// <summary>The tracked tip of the index finger in world space.</summary>
        public Pose IndexTip => ToWorld(indexTip);

        /// <summary>Replaces tracking in tests.</summary>
        public FingerState? Simulated { get; set; }

        public float SimulatedCurl { get => Curl; set => Curl = value; }

        private void Awake()
        {
            for (int i = 0; i < Rotations.Length; i++) Rotations[i] = Quaternion.identity;
        }

        private void OnEnable() => events.jointsUpdated.AddListener(OnJoints);

        private void OnDisable() => events.jointsUpdated.RemoveListener(OnJoints);

        private void Update() => State = Simulated ?? (events.handIsTracked ? FingerState.Tracked : ReadController());

        private FingerState ReadController()
        {
            if (!HeldController.Find(leftSide, ref controller) || !controller.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) || !tracked)
                return FingerState.Untracked;
            controller.TryGetFeatureValue(CommonUsages.trigger, out float trigger);
            controller.TryGetFeatureValue(CommonUsages.grip, out float grip);
            Curl = Mathf.Max(trigger, grip);
            return FingerState.Controller;
        }

        private void OnJoints(XRHandJointsUpdatedEventArgs args)
        {
            if (!args.hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out Pose newWrist)) return;
            wrist = newWrist;
            Quaternion parent = wrist.rotation;
            for (int i = 0; i < FingerCodec.JointCount; i++)
            {
                if (FingerCodec.IsRoot(i)) parent = wrist.rotation;
                if (!args.hand.GetJoint(FingerCodec.Joints[i].joint).TryGetPose(out Pose joint)) continue;
                Rotations[i] = Quaternion.Inverse(parent) * joint.rotation;
                parent = joint.rotation;
            }
            if (args.hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out Pose tip)) indexTip = tip;
        }

        private Pose ToWorld(in Pose pose) =>
            new Pose(trackingSpace.TransformPoint(pose.position), trackingSpace.rotation * pose.rotation);
    }
}
