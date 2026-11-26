using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// A figure in the lobby that wears the chosen avatar and repeats the user's movement mirrored, like a mirror image
    /// without an extra camera.
    /// </summary>
    [DefaultExecutionOrder(-88)]
    public sealed class PreviewFigure : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform leftHand;
        [SerializeField] private Transform rightHand;
        [SerializeField] private AvatarDresser dresser;

        public AvatarDresser Dresser => dresser;

        public void Wear(int avatar) => dresser.Wear(avatar);

        private void Update()
        {
            LocalRig rig = LocalRig.Instance;
            if (rig == null) return;
            Mirror(rig.FeedHead, head);
            Mirror(rig.FeedRight, leftHand);
            Mirror(rig.FeedLeft, rightHand);
        }

        /// <summary>Copies a pose in seat space, reflected at the plane between left and right.</summary>
        private static void Mirror(Transform from, Transform to)
        {
            Vector3 p = from.localPosition;
            Quaternion q = from.localRotation;
            to.localPosition = new Vector3(-p.x, p.y, p.z);
            to.localRotation = new Quaternion(q.x, -q.y, -q.z, q.w);
        }
    }
}
