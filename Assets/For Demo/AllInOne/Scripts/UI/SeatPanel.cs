using System;
using System.Collections.Generic;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Asks for a seat in a room where other people already are. The user is connected but has no body yet, so nobody sees
    /// anything before Enter. The list is live.
    /// </summary>
    public sealed class SeatPanel : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;

        [SerializeField] private SharedSession session;
        [SerializeField] private RoomConnection room;
        [SerializeField] private LocalRig rig;
        [Tooltip("Place in front of the visitor.")]
        [SerializeField] private Vector3 headsetPlace = new Vector3(0f, 1.45f, 1.45f);
        [SerializeField] private Vector3 desktopPlace = new Vector3(0f, 1.5f, 1.2f);

        private DemoPanel panel;
        private DemoScrollGrid seats;
        private DemoLabel title, activity, status;
        private DemoButton enter, asOperator;
        private TriadRole wanted;
        private float nextRefresh;

        public event Action<TriadRole> SeatChosen;

        public event Action OperatorChosen;

        public event Action LeavePressed;

        public DemoPanel Panel => panel;

        public bool IsShown => panel != null && panel.IsShown;

        public string StatusText => status != null ? status.Text : string.Empty;

        /// <summary>Shows the seats of the room. The wanted one is preselected when it is free. None = assign at random.</summary>
        public void Show(TriadRole role)
        {
            if (panel == null) Build();
            bool taken = role.HasSeat() && Roster.IsTaken(role);
            status.Text = taken ? $"The {role} seat is taken." : " ";
            wanted = taken || !role.HasSeat() ? Roster.RandomFreeSeat() : role;
            Pose visitor = SeatMap.Visitor;
            panel.ShowAt(visitor.position + visitor.rotation * (rig.HeadsetActive ? headsetPlace : desktopPlace), visitor.rotation);
            Refresh();
        }

        public void Hide()
        {
            if (panel != null) panel.Hide();
        }

        private void Build()
        {
            panel = DemoUi.Panel("seat", 1140f)
                .Label("seat-title", " ", DemoTextStyle.Title).Out(out title)
                .Label("seat-activity", " ", DemoTextStyle.Body).Out(out activity)
                .Cards("seat", new List<DemoCardData>(StartPanel.RoleCards(DemoUi.Theme)), OnSeat, 3, 1, 0f).Out(out seats)
                .Note(StartPanel.StudyNote)
                .Row(r => r
                    .Button("leave", "Leave", () => LeavePressed?.Invoke(), DemoStyle.Secondary, DemoIcon.Left, 190f)
                    .Label("seat-status", " ", DemoTextStyle.Caption, TMPro.TextAlignmentOptions.Center).Out(out status)
                    .Flex()
                    .Button("seat-operator", "Join as operator", () => OperatorChosen?.Invoke(), DemoStyle.Primary, DemoIcon.Play, 340f).Out(out asOperator)
                    .Primary("enter", "Enter", PressEnter, DemoIcon.Check, 240f).Out(out enter))
                .Build();
            panel.Hide(true);
        }

        private void OnSeat(string id) => wanted = TriadRoles.Parse(id);

        private void PressEnter()
        {
            if (wanted.HasSeat() && !Roster.IsTaken(wanted)) SeatChosen?.Invoke(wanted);
            else Refresh();
        }

        private void Update()
        {
            if (!IsShown || Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            title.Text = room.IsOffline ? "Solo room" : "Room " + room.RoomNumber;
            activity.Text = "This room: " + RoomNews.Describe(session) + (session.IsWaiting ? ", waiting." : ".");
            if (wanted.HasSeat() && Roster.IsTaken(wanted))
            {
                status.Text = $"The {wanted} seat is taken.";
                wanted = TriadRole.None;
            }
            if (!wanted.HasSeat()) wanted = Roster.FirstFreeSeat();
            foreach (TriadRole seat in TriadRoles.Seats)
            {
                bool taken = Roster.IsTaken(seat);
                seats.SetEnabled(seat.ToString().ToLowerInvariant(), !taken, taken ? "Taken" : seat == wanted ? "Your choice" : "Free");
            }
            bool full = !wanted.HasSeat();
            if (full) status.Text = "This room already has three people. Choose another room or join as operator.";
            else if (seats.SelectedIndex != (int)wanted - 1) seats.Select(wanted.ToString().ToLowerInvariant());
            SetVisible(enter, !full);
            SetVisible(asOperator, full);
        }

        private static void SetVisible(DemoButton button, bool visible)
        {
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
        }
    }
}
