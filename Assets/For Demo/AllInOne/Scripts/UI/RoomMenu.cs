using System;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Opens and closes the panels inside a room: menu, link, room, and, for one person alone, the operator panel. One of
    /// them is open at a time. It opens with the menu button or gesture, with the left palm turned to the face, or with Tab.
    /// </summary>
    public sealed class RoomMenu : MonoBehaviour
    {
        private const float Scale = 0.6f;
        private const float HeadsetDistance = 1.1f, HeadsetHeight = -0.16f, HeadsetAngle = -48f;
        private const float DesktopDistance = 1.2f, DesktopHeight = -0.05f;
        private const float PalmSeconds = 0.7f, PalmDistance = 0.65f, PalmFacing = 0.82f;

        [SerializeField] private SharedSession session;
        [SerializeField] private LocalRig rig;
        [SerializeField] private SidePanel main;
        [SerializeField] private LinkPanel link;
        [SerializeField] private RoomPanel room;
        [SerializeField] private OperatorPanel steering;

        private IDemoPress press;
        private DemoPanel question;
        private bool inRoom, held, palmUsed;
        private float palmTime;

        public event Action LeavePressed;

        public event Action<TriadRole> RoleChosen;

        private void Awake()
        {
            press = DemoPress.Menu();
            main.LinkPressed += ToggleLink;
            main.RoomPressed += () => Show(room.Panel);
            main.OperatorPressed += ShowSteering;
            main.LeavePressed += AskToLeave;
            room.RoleChosen += role => RoleChosen?.Invoke(role);
        }

        private void OnDestroy() => (press as IDisposable)?.Dispose();

        public void OnEntered()
        {
            inRoom = true;
            // In free play the link is what there is to see.
            if (session.Experience == Experience.FreePlay) ToggleLink();
        }

        public void OnLeft()
        {
            inRoom = false;
            HideAll();
            if (question != null) question.Hide();
        }

        /// <summary>Opens the menu, also in place of another panel, or closes it.</summary>
        public void Toggle()
        {
            if (!inRoom) return;
            if (main.Panel.IsShown) HideAll();
            else Show(main.Panel);
        }

        public void ToggleLink()
        {
            if (!inRoom) return;
            if (link.Panel.IsShown) link.Panel.Hide();
            else Show(link.Panel);
        }

        public void ShowRoom() => Show(room.Panel);

        public void AskToLeave()
        {
            if (!inRoom) return;
            if (question == null)
                question = DemoUi.Panel("leave-ask", 620f)
                    .Title("Leave the room?", "You come back to the start panel.")
                    .Row(r => r
                        .Button("leave-no", "Stay", () => question.Hide(), DemoStyle.Secondary, DemoIcon.None, 200f)
                        .Flex()
                        .Primary("leave-yes", "Leave", () => LeavePressed?.Invoke(), DemoIcon.Home, 200f))
                    .Build();
            question.OnTop();
            question.ShowInFrontOf(null, 1f, -0.05f);
        }

        private void ShowSteering()
        {
            HideAll();
            steering.ShowAsMenu(rig);
        }

        private void Show(DemoPanel panel)
        {
            if (!inRoom) return;
            HideAll();
            panel.Scale(Scale);
            if (rig.HeadsetActive) panel.ShowInFrontOf(null, HeadsetDistance, HeadsetHeight, DemoFollow.None, DemoBillboard.Yaw, HeadsetAngle);
            else DesktopDock.Beside(panel, rig, DesktopDistance, DesktopHeight);
        }

        private void HideAll()
        {
            main.Panel.Hide();
            link.Panel.Hide();
            room.Panel.Hide();
            if (steering.IsMenu) steering.Hide();
        }

        private void Update()
        {
            if (!inRoom) return;
            bool now = press.IsPressed;
            bool pressed = now && !held;
            held = now;
            if (pressed || PalmHeld()) Toggle();
        }

        /// <summary>The left palm is turned to the face for a moment. Not in a session, where hands talk and follow instructions.</summary>
        private bool PalmHeld()
        {
            if (!rig.HeadsetActive || session.IsNarrated) return false;
            Vector3 toEyes = rig.Eyes.position - rig.FeedLeft.position;
            bool palm = rig.LeftFingers.State == FingerState.Tracked && toEyes.magnitude < PalmDistance
                && Vector3.Dot(-rig.FeedLeft.up, toEyes.normalized) > PalmFacing;
            palmTime = palm ? palmTime + Time.deltaTime : 0f;
            if (!palm) palmUsed = false;
            if (palmUsed || palmTime < PalmSeconds) return false;
            palmUsed = true;
            return true;
        }
    }
}
