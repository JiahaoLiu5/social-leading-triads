using System.Collections;
using System.Collections.Generic;
using DemoKit;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using CommonUsages = UnityEngine.XR.CommonUsages;
using InputDevice = UnityEngine.XR.InputDevice;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The local user: XR rig or desktop body, and the feed transforms that the networked avatar copies.
    /// The avatar root is the seat and stays where it is when the user recentres, so seat frames never turn. With the
    /// position channel on, the view moves with the displayed head and the feed stays the raw pose.
    /// </summary>
    [DefaultExecutionOrder(-92)]
    public sealed class LocalRig : MonoBehaviour
    {
        private const float HeadsetWaitSeconds = 1.5f;
        private const float DisplayWaitSeconds = 8f;
        private const float MaxWaitStep = 0.1f;
        private const float TrackingWaitSeconds = 3f;
        private const float MaxViewShift = 0.6f;
        private const float ViewShiftSpeed = 1.5f;
        private const float LostSeconds = 0.5f;
        private const float RestBlendSeconds = 0.3f;
        private const float ModeHoldSeconds = 0.2f;

        /// <summary>Offset of the avatar's head target from the eyes, as in the study rig.</summary>
        public static readonly Vector3 HeadOffset = new Vector3(0f, -0.08f, -0.05f);

        /// <summary>One hand: its sources, its feed, and the state of the blend to the rest pose.</summary>
        [System.Serializable]
        private sealed class Hand
        {
            [Tooltip("Follows the controller, with the offset from the grip to the wrist.")]
            public Transform controllerWrist;
            public Transform feed;
            public HandPoseSource fingers;
            [System.NonSerialized] public FingerState mode;
            [System.NonSerialized] public float otherMode;
            [System.NonSerialized] public float lost;
            [System.NonSerialized] public float rest;
            [System.NonSerialized] public Quaternion lastRotation = Quaternion.identity;
        }

        [Header("Avatar feed")]
        [SerializeField] private Transform seatRoot;
        [SerializeField] private Transform feedHead;

        [Header("XR rig")]
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private Transform cameraOffset;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Transform headTarget;
        [SerializeField] private Hand left;
        [SerializeField] private Hand right;
        [SerializeField] private LocalFingertips fingertips;

        [Header("Without a headset")]
        [SerializeField] private DesktopBody desktop;

        private readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
        private DemoHands pointers;
        private Vector3 viewShift;
        private float offsetHeight;
        private bool recentre;

        public static LocalRig Instance { get; private set; }

        /// <summary>False until it is known whether there is a headset.</summary>
        public bool IsReady { get; private set; }

        public bool HeadsetActive { get; private set; }

        public Transform SeatRoot => seatRoot;
        public Transform FeedHead => feedHead;
        public Transform FeedLeft => left.feed;
        public Transform FeedRight => right.feed;
        public HandPoseSource LeftFingers => left.fingers;
        public HandPoseSource RightFingers => right.fingers;
        public Camera ViewCamera => viewCamera;
        public DesktopBody Desktop => desktop;

        /// <summary>The eyes, for placing panels.</summary>
        public Transform Eyes => HeadsetActive ? viewCamera.transform : desktop.Eyes;

        /// <summary>How far the view is moved by the position channel, in world space.</summary>
        public Vector3 ViewShift => viewShift;

        public bool LeftTracked => !HeadsetActive || left.fingers.State != FingerState.Untracked;

        public bool RightTracked => !HeadsetActive || right.fingers.State != FingerState.Untracked;

        private void Awake()
        {
            Instance = this;
            offsetHeight = xrOrigin.CameraYOffset;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (XRInputSubsystem input in inputs) input.trackingOriginUpdated -= OnOriginUpdated;
        }

        private IEnumerator Start()
        {
            if (!Application.isBatchMode && !CommandLineOptions.ForcesDesktop) yield return WaitForHeadset();
            HeadsetActive = DemoXr.IsHeadsetActive();
            for (float time = TrackingWaitSeconds; HeadsetActive && time > 0f && !IsHeadTracked(); time -= Time.deltaTime) yield return null;
            if (HeadsetActive) StartHeadset();
            else StartDesktop();
            DemoUi.Head = Eyes;
            IsReady = true;
            PlaceAt(SeatMap.Lobby);
        }

        /// <summary>
        /// A headset starts to render some frames after the first scene was loaded, a standalone headset only when somebody
        /// puts it on. On a computer without a display subsystem there is no headset to wait for.
        /// </summary>
        private static IEnumerator WaitForHeadset()
        {
            var displays = new List<XRDisplaySubsystem>();
            for (float waited = 0f; !DemoXr.IsHeadsetActive(); waited += Mathf.Min(Time.unscaledDeltaTime, MaxWaitStep))
            {
                SubsystemManager.GetSubsystems(displays);
                if (!Application.isMobilePlatform && waited >= (displays.Count > 0 ? DisplayWaitSeconds : HeadsetWaitSeconds)) yield break;
                yield return null;
            }
        }

        private void StartHeadset()
        {
            desktop.enabled = false;
            DemoPoseDriver leftAim = DemoPoseDriver.Create(cameraOffset, DemoHand.Left);
            DemoPoseDriver rightAim = DemoPoseDriver.Create(cameraOffset, DemoHand.Right);
            pointers = DemoInput.AddHands(leftAim.transform, rightAim.transform, fingertips.Left, fingertips.Right);

            // When the user recentres with the system button, the tracking space moves under the user.
            SubsystemManager.GetSubsystems(inputs);
            foreach (XRInputSubsystem input in inputs) input.trackingOriginUpdated += OnOriginUpdated;
        }

        private void OnOriginUpdated(XRInputSubsystem input) => recentre = true;

        /// <summary>Somebody who puts on the headset in the lobby stands in front of the start panel.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (!paused && IsReady && HeadsetActive && Roster.Local == null) recentre = true;
        }

        private static bool IsHeadTracked()
        {
            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return head.isValid && head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
        }

        private void StartDesktop()
        {
            // Without a device these components would hold the camera and the hands at the origin.
            viewCamera.GetComponent<TrackedPoseDriver>().enabled = false;
            foreach (ActionBasedController c in xrOrigin.GetComponentsInChildren<ActionBasedController>(true)) c.enabled = false;
            xrOrigin.enabled = false;
            desktop.Begin(viewCamera);
            DemoInput.AddMouse(viewCamera);
        }

        /// <summary>Shows the pointer rays all the time, for panels that are far away.</summary>
        public void ShowRays(bool always)
        {
            if (!HeadsetActive) return;
            DemoPointerRay.LineMode mode = always ? DemoPointerRay.LineMode.Always : DemoPointerRay.LineMode.NearPanel;
            pointers.leftRay.Line = mode;
            pointers.rightRay.Line = mode;
        }

        /// <summary>
        /// Moves the user to a seat: the avatar root goes to the seat, the tracking space is turned and shifted so that the
        /// user stands there and looks along the seat, and the eyes come to the height that the avatars are made for.
        /// </summary>
        public void PlaceAt(Pose seat)
        {
            viewShift = Vector3.zero;
            ApplyViewShift();
            seatRoot.SetPositionAndRotation(seat.position, seat.rotation);
            if (HeadsetActive)
            {
                xrOrigin.MatchOriginUpCameraForward(Vector3.up, seat.rotation * Vector3.forward);
                Vector3 offset = seat.position - viewCamera.transform.position;
                offsetHeight += offset.y + SeatMap.EyeHeight;
                offset.y = 0f;
                xrOrigin.transform.position += offset;
                ApplyViewShift();
            }
            else if (desktop.IsRunning) desktop.PlaceAt(seat);
            Feed(0f);
        }

        /// <summary>Brings the user back to the seat after walking or turning the tracking space.</summary>
        public void Recentre() => PlaceAt(new Pose(seatRoot.position, seatRoot.rotation));

        /// <summary>Moves the user in the room, for thumb sticks.</summary>
        public void Walk(Vector3 worldStep)
        {
            Vector3 head = viewCamera.transform.position;
            Vector3 goal = SeatMap.ClampToRoom(new Vector3(head.x + worldStep.x, 0f, head.z + worldStep.z));
            xrOrigin.transform.position += new Vector3(goal.x - head.x, 0f, goal.z - head.z);
        }

        public void Turn(float degrees) => xrOrigin.RotateAroundCameraUsingOriginUp(degrees);

        private void Update()
        {
            if (!IsReady) return;
            if (recentre && (!HeadsetActive || IsHeadTracked()))
            {
                recentre = false;
                Recentre();
            }
            Feed(Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!IsReady) return;
            // The shift of this frame is known now: the modulators have run. The camera renders with it.
            TriadPlayer me = Roster.Local;
            Vector3 wanted = Vector3.zero;
            if (me != null && me.HasBody)
                wanted = Vector3.ClampMagnitude(seatRoot.TransformVector(me.headModulated.localPosition - me.head.localPosition), MaxViewShift);
            wanted.y = 0f;
            viewShift = Vector3.MoveTowards(viewShift, wanted, ViewShiftSpeed * Time.deltaTime);
            ApplyViewShift();
            Feed(0f);
        }

        private void ApplyViewShift()
        {
            if (HeadsetActive)
                cameraOffset.localPosition = new Vector3(0f, offsetHeight, 0f) + xrOrigin.transform.InverseTransformVector(viewShift);
            else if (desktop.IsRunning) desktop.ViewShift = viewShift;
        }

        /// <summary>Writes the raw pose. It always subtracts the shift that the view has at this moment.</summary>
        private void Feed(float dt)
        {
            if (!HeadsetActive)
            {
                if (!desktop.IsRunning) return;
                feedHead.SetPositionAndRotation(desktop.Head.position, desktop.Head.rotation);
                left.feed.SetPositionAndRotation(desktop.Left.position, desktop.Left.rotation);
                right.feed.SetPositionAndRotation(desktop.Right.position, desktop.Right.rotation);
                return;
            }
            feedHead.SetPositionAndRotation(headTarget.position - viewShift, headTarget.rotation);
            FeedHand(left, -1f, dt);
            FeedHand(right, 1f, dt);
        }

        private void FeedHand(Hand hand, float side, float dt)
        {
            ChooseMode(hand, dt);
            // Tracked hands report the wrist itself, controllers the grip.
            Pose pose = hand.mode == FingerState.Tracked ? hand.fingers.Wrist
                : new Pose(hand.controllerWrist.position, hand.controllerWrist.rotation);
            Vector3 position = pose.position - viewShift;
            Quaternion rotation = pose.rotation;

            hand.rest = Mathf.MoveTowards(hand.rest, hand.lost > LostSeconds ? 1f : 0f, dt / RestBlendSeconds);
            if (hand.rest <= 0f) hand.lastRotation = rotation;
            else
            {
                Quaternion yaw = Quaternion.Euler(0f, feedHead.eulerAngles.y, 0f);
                Vector3 restPosition = feedHead.position + yaw * new Vector3(0.27f * side, -0.62f, 0.10f);
                position = Vector3.Lerp(position, restPosition, hand.rest);
                rotation = Quaternion.Slerp(rotation, hand.lastRotation, hand.rest);
            }
            hand.feed.SetPositionAndRotation(position, rotation);
        }

        /// <summary>The source changes only after the device has been another one for a moment.</summary>
        private static void ChooseMode(Hand hand, float dt)
        {
            FingerState state = hand.fingers.State;
            if (state == FingerState.Untracked)
            {
                hand.lost += dt;
                return;
            }
            hand.lost = 0f;
            hand.otherMode = state == hand.mode ? 0f : hand.otherMode + dt;
            if (hand.mode != FingerState.Untracked && hand.otherMode < ModeHoldSeconds) return;
            hand.mode = state;
            hand.otherMode = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;
    }
}
