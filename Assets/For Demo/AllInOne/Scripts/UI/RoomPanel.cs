using System;
using System.Collections.Generic;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>Changes inside a room: own avatar, own role, and what the room does.</summary>
    public sealed class RoomPanel : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;

        [SerializeField] private SharedSession session;
        [SerializeField] private SessionDirector director;
        [SerializeField] private RoomConnection room;
        [SerializeField] private AvatarCatalog catalog;

        private DemoPanel panel;
        private DemoScrollGrid avatars, roles;
        private DemoToggleRow experience, steps, pace;
        private DemoSwitch fill;
        private DemoButton start;
        private float nextRefresh;

        public event Action<TriadRole> RoleChosen;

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
            panel = DemoUi.Panel("roomset", 1160f, 0f, 36f)
                .Header("Room and avatar", "close", () => panel.Hide())
                .Columns(AvatarColumn, RoleColumn)
                .Box(x => x
                    .Toggle("exp", "Room", new[] { "Free play", "Full session" }, 0, OnExperience, false, 110f).Out(out experience)
                    .Toggle("director", "Steps", new[] { "Automatic", "Operator" }, 0, i => session.SetDirector((Director)i), false, 110f).Out(out steps)
                    .Toggle("pace", "Pace", new[] { "Study timing", "Quick preview" }, 0, i => session.SetPace((Pace)i), false, 110f).Out(out pace), 22f, 12f)
                .Row(r => r
                    .Switch("fill", "Fill empty seats with simulated partners", false, on => session.SetFillSeats(on)).Out(out fill)
                    .Flex()
                    .Primary("start", "Ready", OnStart, DemoIcon.Check, 220f, 76f).Out(out start), 20f)
                .Build();
            panel.Shown += _ => Refresh();
            panel.Hide(true);
        }

        private void AvatarColumn(DemoBuilder b)
        {
            var cards = new List<DemoCardData>();
            for (int i = 0; i < catalog.Count; i++) cards.Add(new DemoCardData(i.ToString(), AvatarCatalog.Label(i), null, catalog.items[i].thumbnail));
            b.Heading("Your avatar").Cards("avatar", cards, OnAvatar, 3, 2, 108f, Mathf.Max(0, LocalChoice.AvatarId)).Out(out avatars);
        }

        private void RoleColumn(DemoBuilder b)
        {
            var cards = new[]
            {
                new DemoCardData("leader", "Leader") { color = b.Theme.leader, icon = DemoIcon.Person },
                new DemoCardData("follower", "Follower") { color = b.Theme.follower, icon = DemoIcon.Link },
                new DemoCardData("observer", "Observer") { color = b.Theme.observer, icon = DemoIcon.People },
            };
            b.Heading("Your role").Cards("role", cards, OnRole, 1, 3, 0f).Out(out roles).Note(StartPanel.StudyNote);
        }

        private void OnAvatar(string id)
        {
            if (PlayerStateSync.Local == null || !CanChangeAvatar) return;
            LocalChoice.AvatarId = int.Parse(id);
            PlayerStateSync.Local.SetAvatar(LocalChoice.AvatarId);
        }

        private void OnRole(string id)
        {
            RoleChosen?.Invoke(TriadRoles.Parse(id));
            Refresh();
        }

        private void OnExperience(int index)
        {
            bool done = index == 0 ? session.ReturnToFreePlay() : session.SetExperience(Experience.FullSession, session.Director, session.Pace);
            if (!done) DemoUi.Toast("A session is running.", DemoTone.Warning);
            Refresh();
        }

        private void OnStart()
        {
            if (session.Director == Director.Operator) session.StartSession();
            else director.PressReady();
            panel.Hide();
        }

        private bool CanChangeAvatar => session.Experience == Experience.FreePlay || session.IsWaiting || session.IsFinished;

        private void Update()
        {
            if (panel == null || !panel.IsShown || Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            TriadPlayer me = Roster.Local;
            if (me == null) return;
            string worn = me.AvatarId.ToString();
            if (avatars.SelectedId != worn && me.AvatarId >= 0) avatars.Select(worn);
            avatars.SetEnabled(CanChangeAvatar);

            bool mayMove = session.Experience == Experience.FreePlay || session.IsWaiting;
            foreach (TriadRole seat in TriadRoles.Seats)
            {
                bool taken = Roster.IsTaken(seat, me);
                TriadPlayer holder = Roster.ByRole(seat);
                roles.SetEnabled(seat.ToString().ToLowerInvariant(), mayMove && !taken || seat == me.Role,
                    seat == me.Role ? "You" : taken ? "Taken" : holder != null && holder.IsPartner ? "Simulated" : "Free");
            }
            if (me.Role.HasSeat() && roles.SelectedIndex != (int)me.Role - 1) roles.Select(me.Role.ToString().ToLowerInvariant());

            bool full = session.Experience == Experience.FullSession;
            experience.SetSilently(full ? 1 : 0);
            steps.SetSilently((int)session.Director);
            pace.SetSilently((int)session.Pace);
            fill.SetSilently(session.FillSeats || room.IsOffline);
            experience.Interactable = session.CanSetExperience;
            steps.Interactable = full && session.CanSetDirector;
            pace.Interactable = full && session.CanSetPace;
            fill.Interactable = !room.IsOffline && session.CanSetFillSeats;

            bool starts = session.IsWaiting && session.Director == Director.Operator && session.LocalIsOperator;
            start.Label = starts ? "Start session" : "Ready";
            start.Interactable = starts || session.IsWaiting && director.CanPressReady;
        }
    }
}
