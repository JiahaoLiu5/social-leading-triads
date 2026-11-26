using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Carries the avatar body under the displayed head, turns it toward the head's heading, and places the IK targets of
    /// head and hands. Runs in Update, before the animation rigs, so the body follows in the same frame.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class BodyDriver : MonoBehaviour
    {
        private const float JumpDistance = 0.5f;

        [Header("Displayed pose")]
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;

        [Header("IK targets")]
        public Transform headTarget;
        public Transform leftTarget;
        public Transform rightTarget;
        public IKFootSolver[] feet;

        [Header("Body")]
        [Tooltip("Offset from the head to the rig root, in world axes.")]
        public Vector3 headOffset = new Vector3(0f, -0.54f, 0f);
        [Tooltip("Share of the remaining yaw difference the body turns per frame at the reference frame rate.")]
        [Range(0f, 1f)] public float turnSmoothness = 0.1f;
        [Min(1f)] public float referenceFrameRate = 72f;

        private Vector3 lastPosition;
        private int framesToSnap;

        private void OnEnable()
        {
            lastPosition = transform.position;
            framesToSnap = 2;
        }

        private void Update()
        {
            if (head == null || leftHand == null || rightHand == null) return;

            Vector3 position = head.position + headOffset;
            Quaternion heading = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            if ((position - lastPosition).sqrMagnitude > JumpDistance * JumpDistance)
            {
                // Seat change: turn at once and put the feet below the new place, without a long step.
                transform.rotation = heading;
                framesToSnap = Mathf.Max(framesToSnap, 1);
            }
            lastPosition = position;

            transform.position = position;
            float share = 1f - Mathf.Pow(1f - turnSmoothness, Time.deltaTime * referenceFrameRate);
            transform.rotation = Quaternion.Lerp(transform.rotation, heading, share);

            headTarget.SetPositionAndRotation(head.position, head.rotation);
            leftTarget.SetPositionAndRotation(leftHand.position, leftHand.rotation);
            rightTarget.SetPositionAndRotation(rightHand.position, rightHand.rotation);

            if (framesToSnap <= 0) return;
            framesToSnap--;
            for (int i = 0; i < feet.Length; i++)
                if (feet[i] != null) feet[i].Snap();
        }
    }
}
