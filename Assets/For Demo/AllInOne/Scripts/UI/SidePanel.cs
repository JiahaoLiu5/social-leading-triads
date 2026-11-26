using System;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>The menu inside a room: the way to the other panels, and what only concerns the local user.</summary>
    public sealed class SidePanel : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;

        private static readonly string[] Gestures = { "Idle", "Wave", "Raise", "Talk", "Reach", "Step" };

        [SerializeField] private SharedSession session;
        [SerializeField] private RoomConnection room;
        [SerializeField] private PartnerManager partners;
        [SerializeField] private StepPresenter presenter;
        [SerializeField] private MirrorWalls mirrors;
        [SerializeField] private RoleLabels labels;
        [SerializeField] private LocalRig rig;

        private DemoPanel panel;
        private DemoStatus connection, operatorLine;
        private DemoButton link, steering, pause, delete;
        private DemoSwitch microphone, captions, names;
        private DemoToggleRow mirrorMode;
        private readonly DemoToggleRow[] gestures = new DemoToggleRow[2];
        private readonly DemoLabel[] gestureNames = new DemoLabel[2];
        private DemoLabel answers;
        private float nextRefresh;

        public event Action LinkPressed;
        public event Action RoomPressed;
        public event Action OperatorPressed;
        public event Action LeavePressed;

        public DemoPanel Panel
        {
            get
            {
                if (panel == null) Build();
                return panel;
            }
        }

        private void Build()
        {
            panel = DemoUi.Panel("menu", 860f, 0f, 36f)
                .Header("Menu", "close", () => panel.Hide())
                .Status("menu-room", "Room", "-").Out(out connection)
                .Status("menu-operator", "Operator", "-").Out(out operatorLine)
                .Row(r => r
                    .Button("link", "Movement link", () => LinkPressed?.Invoke(), DemoStyle.Secondary, DemoIcon.Link, 0f, 72f).Out(out link)
                    .Button("room", "Room and avatar", () => RoomPressed?.Invoke(), DemoStyle.Secondary, DemoIcon.People, 0f, 72f), 14f)
                .Button("operator", "Operator panel", () => OperatorPressed?.Invoke(), DemoStyle.Secondary, DemoIcon.Play, 0f, 72f).Out(out steering)
                .Button("pause", "Pause the session", () => session.SetPaused(!session.Paused), DemoStyle.Secondary, DemoIcon.Pause, 0f, 72f).Out(out pause)
                .Divider()
                .Switch("mute", "Microphone", true, on => OnMicrophone(on)).Out(out microphone)
                .Switch("captions", "Captions", true, on => presenter.ShowsCaptions = on).Out(out captions)
                .Switch("labels", "Role names above heads", false, on => labels.Visible = on).Out(out names)
                .Toggle("mirrors", "Mirrors", new[] { "On", "Own wall", "Off" }, 0, i => mirrors.Mode = (MirrorMode)i, false, 130f).Out(out mirrorMode)
                .Column(PartnerRows, 1f, 8f)
                .Divider()
                .Row(r => r
                    .Label("menu-answers", " ", DemoTextStyle.Caption).Out(out answers)
                    .Flex()
                    .Button("answers-delete", "Delete saved answers", DeleteAnswers, DemoStyle.Quiet, DemoIcon.None, 320f, 60f).Out(out delete), 12f)
                .Row(r => r
                    .Button("recentre", "Recentre", () => rig.Recentre(), DemoStyle.Secondary, DemoIcon.Person, 0f, 72f)
                    .Flex()
                    .Button("leave", "Leave room", () => LeavePressed?.Invoke(), DemoStyle.Secondary, DemoIcon.Home, 0f, 72f), 14f)
                .Build();
            panel.Hide(true);
        }

        private void PartnerRows(DemoBuilder b)
        {
            for (int i = 0; i < gestures.Length; i++)
            {
                int row = i;
                b.Label("menu-partner" + i, " ", DemoTextStyle.Caption).Out(out gestureNames[i])
                    .Toggle("p" + (i + 1), null, Gestures, 0, g => OnGesture(row, g)).Out(out gestures[i]);
            }
        }

        private static void OnMicrophone(bool on)
        {
            if (PlayerStateSync.Local != null) PlayerStateSync.Local.SetMuted(!on);
            LocalChoice.Muted = !on;
        }

        private void OnGesture(int row, int gesture)
        {
            SimulatedPartner partner = partners.At(row);
            if (partner != null) partner.Gesture = (PartnerGesture)gesture;
        }

        private void DeleteAnswers()
        {
            int count = LocalAnswerStore.DeleteAll();
            DemoUi.Toast(count == 0 ? "There were no saved answers." : $"Deleted {count} files with answers.", DemoTone.Good);
            Refresh();
        }

        private void Update()
        {
            if (panel == null || !panel.IsShown || Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            bool free = session.Experience == Experience.FreePlay;
            connection.Set(room.IsOffline ? "Solo, offline" : $"Room {room.RoomNumber}, {room.PingMilliseconds} ms", DemoTone.Good);
            bool hasOperator = Roster.FirstOperator != null;
            operatorLine.Set(session.Recording ? "Records movement" : hasOperator ? "Connected" : "None",
                session.Recording ? DemoTone.Warning : hasOperator ? DemoTone.Good : DemoTone.Neutral);
            link.Interactable = free;
            SetVisible(steering.gameObject, room.IsOffline && session.Director == Director.Operator && !free);
            SetVisible(pause.gameObject, session.CanPause);
            pause.Label = session.Paused ? "Go on with the session" : "Pause the session";

            PlayerStateSync me = PlayerStateSync.Local;
            microphone.Interactable = me != null && me.CanSpeak;
            microphone.SetSilently(me != null && me.CanSpeak && !me.Player.Muted);
            captions.SetSilently(presenter.ShowsCaptions);
            names.SetSilently(labels.Visible);
            names.Interactable = free;
            mirrorMode.SetSilently((int)mirrors.Mode);
            for (int i = 0; i < gestures.Length; i++) RefreshPartner(i, free);

            int files = LocalAnswerStore.Count;
            answers.Text = files == 0 ? "No survey answers on this device." : $"{files} files with survey answers in\n{LocalAnswerStore.Folder}";
            delete.Interactable = files > 0;
        }

        private void RefreshPartner(int i, bool free)
        {
            SimulatedPartner partner = partners.At(i);
            SetVisible(gestures[i].gameObject, free && partner != null);
            SetVisible(gestureNames[i].gameObject, free && partner != null);
            if (partner == null) return;
            gestureNames[i].Text = $"Simulated {partner.Player.Role}";
            gestures[i].SetSilently((int)partner.Gesture);
        }

        private static void SetVisible(GameObject target, bool visible)
        {
            if (target.activeSelf != visible) target.SetActive(visible);
        }
    }
}
