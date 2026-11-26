using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The body of a user without a headset: the desktop rig of the kit, with head and hands like those of a tracked user,
    /// and an optional third-person view.
    /// </summary>
    [DefaultExecutionOrder(-95)]
    public sealed class DesktopBody : MonoBehaviour
    {
        private const float FieldOfView = 70f;

        private static readonly Vector3 ThirdPersonOffset = new Vector3(0.35f, 0.25f, -1.5f);

        [Tooltip("Apothem of the hexagon the user can walk in.")]
        [SerializeField] private float walkLimit = 3.4f;
        [Tooltip("Rotation from the grip of a controller to the wrist of the avatars.")]
        [SerializeField] private Vector3 leftWristEuler = new Vector3(-6f, -30f, 93f);
        [SerializeField] private Vector3 rightWristEuler = new Vector3(-6f, 30f, -93f);

        private DemoDesktopRig body;
        private Camera view;

        public bool IsRunning => body != null;

        public DemoDesktopRig Rig => body;

        public Transform Eyes => body != null ? body.Head : transform;

        /// <summary>Third person is only a camera. The pose stays the same.</summary>
        public bool ThirdPerson { get; set; }

        /// <summary>False while somebody else places the camera, for example the operator view.</summary>
        public bool HoldsCamera { get; set; } = true;

        /// <summary>Movement of the view by the position channel.</summary>
        public Vector3 ViewShift { get; set; }

        public Pose Head => new Pose(body.Head.position + body.Head.rotation * LocalRig.HeadOffset, body.Head.rotation);

        public Pose Left => new Pose(body.LeftHand.position, body.LeftHand.rotation);

        public Pose Right => new Pose(body.RightHand.position, body.RightHand.rotation);

        /// <summary>Takes over the camera.</summary>
        public void Begin(Camera camera)
        {
            view = camera;
            camera.fieldOfView = FieldOfView;
            body = DemoDesktopRig.Create(SeatMap.Lobby.position, 0f, camera);
            body.EyeHeight = SeatMap.EyeHeight;
            body.LeftWristOffset = Quaternion.Euler(leftWristEuler);
            body.RightWristOffset = Quaternion.Euler(rightWristEuler);
            body.Limit = p => SeatMap.ClampToRoom(p, walkLimit);
            // Short lines: the help stays beside the session bar.
            body.HelpText = "Right mouse: look    WASD: walk    Q E: turn    C: crouch\n"
                + "1 idle    2 wave    3 4 5 raise    6 point    7 talk\n"
                + "Enter: ready    Tab: menu    L: link    F1-F5: topology\n"
                + "V: view    Esc: leave    H: hide this";
        }

        public void PlaceAt(Pose seat)
        {
            body.Pitch = 0f;
            body.Teleport(seat.position, seat.rotation.eulerAngles.y);
        }

        private void LateUpdate()
        {
            if (body == null) return;
            // Messages stand parallel to the picture. Tilted ones look skewed in a wide view.
            DemoPanel message = DemoToast.CurrentPanel;
            if (message != null) message.Placement.billboard = DemoBillboard.Yaw;
            if (!HoldsCamera) return;
            Vector3 position = body.Head.position + ViewShift;
            if (ThirdPerson) position += body.Origin.rotation * ThirdPersonOffset;
            view.transform.position = position;
        }
    }
}
