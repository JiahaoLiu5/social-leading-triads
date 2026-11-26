using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Poses the finger bones of an avatar after animation and rigging. A hand is either tracked (19 joint rotations),
    /// closed by a curl between 0 and 1 (controllers, simulated partners), or at rest.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class FingerRig : MonoBehaviour
    {
        /// <summary>Bones of one hand with their rest pose and the pose they move to.</summary>
        private sealed class Hand
        {
            public readonly Transform[] bones = new Transform[FingerCodec.JointCount];
            public readonly Quaternion[] rest = new Quaternion[FingerCodec.JointCount];
            public readonly Quaternion[] goal = new Quaternion[FingerCodec.JointCount];
            public readonly Quaternion[] shown = new Quaternion[FingerCodec.JointCount];
            public FingerState state;
            public float curl;
        }

        [SerializeField] private Transform leftHandBone;
        [SerializeField] private Transform rightHandBone;
        [Tooltip("Rate of the smoothing between two updates.")]
        [SerializeField] private float trackedRate = 18f;
        [Tooltip("Rate at which a hand returns to rest or closes.")]
        [SerializeField] private float restRate = 10f;

        private Hand left;
        private Hand right;

        public FingerState LeftState => left.state;

        public FingerState RightState => right.state;

        private void Awake()
        {
            left = Collect(leftHandBone, "LeftHand");
            right = Collect(rightHandBone, "RightHand");
        }

        public void SetTracked(bool leftSide, Quaternion[] rotations)
        {
            Hand hand = leftSide ? left : right;
            if (hand == null) return;
            hand.state = FingerState.Tracked;
            System.Array.Copy(rotations, hand.goal, FingerCodec.JointCount);
        }

        /// <summary>Closes the fingers from the rest pose. 0 is open, 1 a fist.</summary>
        public void SetCurl(bool leftSide, float curl)
        {
            Hand hand = leftSide ? left : right;
            if (hand == null) return;
            hand.state = FingerState.Controller;
            hand.curl = Mathf.Clamp01(curl);
            for (int i = 0; i < FingerCodec.JointCount; i++) hand.goal[i] = hand.rest[i] * Bend(i, hand.curl);
        }

        public void SetRest(bool leftSide)
        {
            Hand hand = leftSide ? left : right;
            if (hand == null || hand.state == FingerState.Untracked) return;
            hand.state = FingerState.Untracked;
            System.Array.Copy(hand.rest, hand.goal, FingerCodec.JointCount);
        }

        /// <summary>The rotations of a closed hand, for sending a controller hand.</summary>
        public void ReadGoal(bool leftSide, Quaternion[] result)
        {
            Hand hand = leftSide ? left : right;
            if (hand != null) System.Array.Copy(hand.goal, result, FingerCodec.JointCount);
        }

        private void LateUpdate()
        {
            Step(left);
            Step(right);
        }

        private void Step(Hand hand)
        {
            if (hand == null) return;
            float k = 1f - Mathf.Exp(-Time.deltaTime * (hand.state == FingerState.Tracked ? trackedRate : restRate));
            for (int i = 0; i < FingerCodec.JointCount; i++)
            {
                if (hand.bones[i] == null) continue;
                hand.shown[i] = Quaternion.Slerp(hand.shown[i], hand.goal[i], k);
                hand.bones[i].localRotation = hand.shown[i];
            }
        }

        private static Hand Collect(Transform handBone, string prefix)
        {
            if (handBone == null) return null;
            var hand = new Hand();
            Transform[] all = handBone.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < FingerCodec.JointCount; i++)
            {
                string bone = prefix + FingerCodec.Joints[i].bone;
                foreach (Transform t in all) if (t.name == bone) hand.bones[i] = t;
                hand.rest[i] = hand.bones[i] != null ? hand.bones[i].localRotation : Quaternion.identity;
                hand.goal[i] = hand.shown[i] = hand.rest[i];
            }
            return hand;
        }

        /// <summary>Extra flexion of a joint of a closing hand. Metacarpal bones hardly move.</summary>
        private static Quaternion Bend(int index, float curl)
        {
            if (index < 3) return Quaternion.Euler(index == 0 ? 0f : 28f * curl, 0f, 0f);
            return FingerCodec.IsRoot(index) ? Quaternion.identity : Quaternion.Euler(62f * curl, 0f, 0f);
        }
    }
}
