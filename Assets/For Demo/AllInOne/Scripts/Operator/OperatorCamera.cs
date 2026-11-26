using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The view of an operator on a desktop: an orbit view, a top view like in the original monitor scene, and a view from
    /// behind each seat. The control panel covers the left part of the picture, so the room is moved to the right. The
    /// ceiling is hidden for the view from above.
    /// </summary>
    public sealed class OperatorCamera : MonoBehaviour
    {
        public enum View { Orbit, Top, Leader, Follower, Observer }

        /// <summary>Where the middle of the room appears, from the middle (0) to the right edge (1) of the picture.</summary>
        private const float RoomPlace = 0.5f;
        private const float OrbitDistance = 4.4f;
        private const float FieldOfView = 68f;

        private static readonly Color Background = new Color(0.145f, 0.140f, 0.135f);

        [SerializeField] private LocalRig rig;
        [SerializeField] private Renderer[] ceiling = Array.Empty<Renderer>();

        private View view = View.Orbit;
        private float yaw = 240f;
        private float pitch = 30f;
        private bool active;
        private float fieldOfView = 60f;

        public View Current { get => view; set => view = value; }

        public void Enter()
        {
            active = !rig.HeadsetActive;
            view = View.Orbit;
            if (!active) return;
            fieldOfView = rig.ViewCamera.fieldOfView;
            rig.ViewCamera.fieldOfView = FieldOfView;
            // The camera looks into the room from outside.
            rig.ViewCamera.clearFlags = CameraClearFlags.SolidColor;
            rig.ViewCamera.backgroundColor = Background;
            rig.Desktop.Rig.UserControl = false;
            rig.Desktop.HoldsCamera = false;
        }

        public void Exit()
        {
            if (active && rig.Desktop.IsRunning)
            {
                rig.ViewCamera.fieldOfView = fieldOfView;
                rig.ViewCamera.clearFlags = CameraClearFlags.Skybox;
                rig.Desktop.Rig.UserControl = true;
                rig.Desktop.HoldsCamera = true;
                rig.ViewCamera.transform.localRotation = Quaternion.identity;
            }
            active = false;
            ShowCeiling(true);
        }

        public void Cycle() => view = (View)(((int)view + 1) % 5);

        // After the desktop body, which places the camera for a participant.
        private void LateUpdate()
        {
            if (!active) return;
            Read();
            Pose pose = Find();
            Transform camera = rig.ViewCamera.transform;
            camera.SetPositionAndRotation(pose.position, pose.rotation);
            float distance = Vector3.Distance(pose.position, Vector3.up);
            float halfWidth = distance * Mathf.Tan(rig.ViewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * rig.ViewCamera.aspect;
            camera.position -= camera.right * (halfWidth * RoomPlace);
            ShowCeiling(view != View.Top);
        }

        private void Read()
        {
            Mouse mouse = Mouse.current;
            if (view != View.Orbit || mouse == null || !mouse.rightButton.isPressed) return;
            Vector2 move = mouse.delta.ReadValue();
            yaw += move.x * 0.2f;
            pitch = Mathf.Clamp(pitch - move.y * 0.15f, 5f, 75f);
        }

        private Pose Find()
        {
            switch (view)
            {
                case View.Top:
                    return new Pose(new Vector3(0f, 9f, 0f), Quaternion.Euler(90f, 0f, 0f));
                case View.Orbit:
                    Quaternion look = Quaternion.Euler(pitch, yaw, 0f);
                    return new Pose(new Vector3(0f, 1f, 0f) - look * Vector3.forward * OrbitDistance, look);
                default:
                    Pose seat = SeatMap.Seat((TriadRole)(view - View.Leader + 1));
                    Vector3 eye = seat.position + seat.rotation * new Vector3(0f, 2.1f, -1.3f);
                    return new Pose(eye, Quaternion.LookRotation(new Vector3(0f, 1.2f, 0f) - eye));
            }
        }

        private void ShowCeiling(bool show)
        {
            foreach (Renderer r in ceiling) if (r != null && r.enabled != show) r.enabled = show;
        }
    }
}
