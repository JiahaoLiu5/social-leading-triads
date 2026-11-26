using System;
using System.Collections.Generic;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>The start panel in the lobby: avatar, role, experience, join. It only fills LocalChoice and raises events.</summary>
    public sealed class StartPanel : MonoBehaviour
    {
        public const string StudyNote = "In the actual study, participants did not know that there were different roles or that "
            + "movement was modulated. Roles were assigned at random.";

        public const string NoKeyText = "Online rooms need a Normcore app key (see README). Solo works without it.";

        private const int Columns = 6;
        private const int Rows = 2;
        private const float PreviewDelay = 0.25f;
        private const string Random = "random";

        [SerializeField] private AvatarCatalog catalog;
        [SerializeField] private StudyScript script;
        [SerializeField] private RoomConnection room;
        [SerializeField] private LocalRig rig;
        [SerializeField] private Vector3 position = new Vector3(0f, 1.45f, -0.55f);
        [Tooltip("How much nearer the panel is on a desktop, where it cannot be leaned into.")]
        [SerializeField] private float desktopNearer = 0.25f;

        private DemoPanel panel;
        private DemoPages pages;
        private DemoProgressDots steps;
        private DemoScrollGrid avatars;
        private DemoButton back, next, online, operatorOnline, solo, operatorSolo, reconnect;
        private DemoToggleRow director, pace;
        private DemoStepper roomNumber;
        private DemoSwitch fillSeats;
        private DemoLabel status, directorText, paceText;
        private bool connecting, offersReconnect;
        private int pendingAvatar = -1;
        private float previewAt;

        /// <summary>Raised a moment after an avatar card was selected.</summary>
        public event Action<int> AvatarChosen;

        public event Action<JoinMode> JoinPressed;

        public event Action ReconnectPressed;

        /// <summary>Raised when the user does not want to wait for the connection any longer.</summary>
        public event Action CancelPressed;

        public DemoPanel Panel => panel;

        public string StatusText => status != null ? status.Text : string.Empty;

        // Showing ---------------------------------------------------------------------------------------------

        /// <summary>Shows the panel on the page the user saw last.</summary>
        public void ShowLobby()
        {
            if (panel == null) Build();
            connecting = offersReconnect = false;
            SetStatus(string.Empty, DemoTone.Neutral);
            // The avatar may have been changed in a room.
            if (avatars.SelectedIndex != LocalChoice.AvatarId) avatars.Select(LocalChoice.AvatarId.ToString());
            panel.ShowAt(rig.HeadsetActive ? position : position + new Vector3(0f, 0.05f, -desktopNearer), Quaternion.identity);
            Refresh();
        }

        public void ShowConnecting()
        {
            connecting = true;
            offersReconnect = false;
            bool online = LocalChoice.Mode == JoinMode.Online || LocalChoice.Mode == JoinMode.Operator;
            SetStatus(online ? $"Connecting to room {LocalChoice.RoomNumber} ..." : "Opening the room ...", DemoTone.Neutral);
            Refresh();
        }

        /// <summary>Shows a message on the page of the lobby that the user sees.</summary>
        public void ShowMessage(string message, DemoTone tone)
        {
            SetStatus(message, tone);
            DemoUi.Toast(message, tone, 6f);
        }

        public void OfferReconnect(string message)
        {
            offersReconnect = true;
            pages.Go("join");
            ShowMessage(message, DemoTone.Danger);
            Refresh();
        }

        public void Hide() => panel.Hide();

        // Building --------------------------------------------------------------------------------------------

        private void Build()
        {
            panel = DemoUi.Panel("start", 1140f)
                .Steps("steps", 0, "Avatar", "Role", "Experience", "Join").Out(out steps)
                .Pages("pages", p => p
                    .Page("avatar", AvatarPage)
                    .Page("role", RolePage)
                    .Page("experience", ExperiencePage)
                    .Page("join", JoinPage)).Out(out pages)
                .Row(r => r
                    .Button("back", "Back", PressBack, DemoStyle.Secondary, DemoIcon.Left, 190f).Out(out back)
                    .Label("status", " ", DemoTextStyle.Caption, TMPro.TextAlignmentOptions.Center).Out(out status)
                    .Flex()
                    .Button("reconnect", "Reconnect", () => ReconnectPressed?.Invoke(), DemoStyle.Primary, DemoIcon.None, 240f).Out(out reconnect)
                    .Primary("next", "Next", () => pages.Next(), DemoIcon.Right, 240f).Out(out next))
                .Build();
            pages.Changed += OnPage;
            panel.Hide(true);
        }

        private void AvatarPage(DemoBuilder b)
        {
            var cards = new List<DemoCardData>();
            for (int i = 0; i < catalog.Count; i++)
                cards.Add(new DemoCardData(i.ToString(), AvatarCatalog.Label(i), null, catalog.items[i].thumbnail));
            b.Title("Choose your avatar", "The figure wears your choice. Everyone in the room will see the same.")
                .Cards("avatar", cards, OnAvatar, Columns, Rows, 136f, LocalChoice.AvatarId).Out(out avatars);
        }

        private void RolePage(DemoBuilder b)
        {
            var cards = new List<DemoCardData>(RoleCards(b.Theme))
            {
                new DemoCardData(Random, "Assign at random", "You get one of the free seats.") { icon = DemoIcon.Dice },
            };
            b.Title("Choose your role", "Three people share the room, one in each role.")
                .Cards("role", cards, id => LocalChoice.WantedRole = TriadRoles.Parse(id), 2, 2, 0f, SelectedRole())
                .Note(StudyNote);
        }

        /// <summary>The three roles with one line each, as they are shown everywhere.</summary>
        public static IEnumerable<DemoCardData> RoleCards(DemoTheme theme)
        {
            yield return new DemoCardData("leader", "Leader", "Part of your hand movement appears on the Follower.") { color = theme.leader, icon = DemoIcon.Person };
            yield return new DemoCardData("follower", "Follower", "Your hands carry a share of the Leader's movement.") { color = theme.follower, icon = DemoIcon.Link };
            yield return new DemoCardData("observer", "Observer", "You take part without a movement link.") { color = theme.observer, icon = DemoIcon.People };
        }

        private static int SelectedRole() => LocalChoice.WantedRole.HasSeat() ? (int)LocalChoice.WantedRole - 1 : TriadRoles.Seats.Length;

        private void ExperiencePage(DemoBuilder b)
        {
            b.Title("Choose the experience", "Meet freely, or go through the whole session.")
                .Cards("exp", new[]
                {
                    new DemoCardData("free-play", "Free play", "Meet, talk, and try the movement links.") { icon = DemoIcon.Chat },
                    new DemoCardData("full-session", "Full session", "The study session: warm-up, brainstorming, debate, survey, negotiation.") { icon = DemoIcon.Clock },
                }, OnExperience, 2, 1, 0f, LocalChoice.Experience == Experience.FullSession ? 1 : 0)
                .Box(x => x
                    .Toggle("director", "Steps", new[] { "Automatic", "Operator" }, (int)LocalChoice.Director, OnDirector, false, 130f).Out(out director)
                    .Label("director-text", " ", DemoTextStyle.Caption).Out(out directorText)
                    .Toggle("pace", "Pace", new[] { "Study timing", "Quick preview" }, (int)LocalChoice.Pace, OnPace, false, 130f).Out(out pace)
                    .Label("pace-text", " ", DemoTextStyle.Caption).Out(out paceText), 24f, 10f)
                .Switch("fill", "Fill empty seats of an online room with simulated partners", LocalChoice.FillSeats, on => LocalChoice.FillSeats = on).Out(out fillSeats);
        }

        private void JoinPage(DemoBuilder b)
        {
            b.Title("Join", "People who choose the same room number meet in the same room.")
                .Columns(
                    c => c.Box(x => x
                        .Heading("Online room")
                        .Caption("Up to three people on their own devices. Online rooms use the microphone.")
                        .Stepper("room", "Room", 1f, RoomConnection.RoomCount, LocalChoice.RoomNumber, v => LocalChoice.RoomNumber = Mathf.RoundToInt(v)).Out(out roomNumber)
                        .Primary("join.online", "Join room", () => JoinPressed?.Invoke(JoinMode.Online), DemoIcon.People).Out(out online)
                        .Button("join.operator", "Join as operator", () => JoinPressed?.Invoke(JoinMode.Operator), DemoStyle.Secondary, DemoIcon.Play).Out(out operatorOnline), 28f, 16f),
                    c => c.Box(x => x
                        .Heading("Solo")
                        .Caption("Simulated partners take the other seats. They move but do not talk. No network, no microphone.")
                        .Status("solo-seats", "Seats", "You and two partners")
                        .Button("join.solo", "Start solo", () => JoinPressed?.Invoke(JoinMode.Solo), DemoStyle.Secondary, DemoIcon.Person).Out(out solo)
                        .Button("join.operator-solo", "Practise as operator", () => JoinPressed?.Invoke(JoinMode.OperatorSolo), DemoStyle.Secondary, DemoIcon.Play).Out(out operatorSolo), 28f, 16f))
                .Caption("An operator has no body, watches the room, and controls the steps of a full session.");
        }

        // Choices ---------------------------------------------------------------------------------------------

        private void OnAvatar(string id)
        {
            LocalChoice.AvatarId = int.Parse(id);
            pendingAvatar = LocalChoice.AvatarId;
            previewAt = Time.time + PreviewDelay;
        }

        private void OnExperience(string id)
        {
            LocalChoice.Experience = id == "full-session" ? Experience.FullSession : Experience.FreePlay;
            Refresh();
        }

        private void OnDirector(int index)
        {
            LocalChoice.Director = (Director)index;
            Refresh();
        }

        private void OnPace(int index)
        {
            LocalChoice.Pace = (Pace)index;
            Refresh();
        }

        private void PressBack()
        {
            if (connecting) CancelPressed?.Invoke();
            else pages.Back();
        }

        private void OnPage(int index)
        {
            SetStatus(string.Empty, DemoTone.Neutral);
            Refresh();
        }

        // State -----------------------------------------------------------------------------------------------

        private void Update()
        {
            if (pendingAvatar < 0 || Time.time < previewAt) return;
            AvatarChosen?.Invoke(pendingAvatar);
            pendingAvatar = -1;
        }

        private void SetStatus(string text, DemoTone tone)
        {
            status.Text = string.IsNullOrEmpty(text) ? " " : text;
            status.Color = tone == DemoTone.Neutral ? DemoUi.Theme.inkSoft : DemoUi.Theme.Tone(tone);
        }

        private void Refresh()
        {
            steps.Index = pages.Index;
            bool full = LocalChoice.Experience == Experience.FullSession;
            director.Interactable = full;
            pace.Interactable = full;
            directorText.Text = LocalChoice.Director == Director.Automatic
                ? "Steps advance by themselves, timed from the recorded instructions."
                : "An experimenter advances the steps.";
            paceText.Text = LocalChoice.Pace == Pace.StudyTiming
                ? $"The original response times, about {Minutes(Pace.StudyTiming)} minutes at most."
                : $"Full narration, short response times, about {Minutes(Pace.QuickPreview)} minutes.";

            bool hasKey = room.HasKey;
            if (pages.IsLast && !hasKey && !connecting && string.IsNullOrWhiteSpace(status.Text)) SetStatus(NoKeyText, DemoTone.Neutral);
            online.Interactable = operatorOnline.Interactable = hasKey && !connecting;
            roomNumber.Interactable = hasKey && !connecting;
            roomNumber.SetSilently(LocalChoice.RoomNumber);
            fillSeats.Interactable = hasKey;
            solo.Interactable = operatorSolo.Interactable = !connecting;
            online.Style = hasKey ? DemoStyle.Primary : DemoStyle.Secondary;
            solo.Style = hasKey ? DemoStyle.Secondary : DemoStyle.Primary;

            back.Interactable = connecting || !pages.IsFirst;
            back.Label = connecting ? "Cancel" : "Back";
            SetVisible(next, !pages.IsLast);
            SetVisible(reconnect, offersReconnect && pages.IsLast);
        }

        private int Minutes(Pace p) => Mathf.RoundToInt(script.TotalDuration(p) / 60f);

        private static void SetVisible(DemoButton button, bool visible)
        {
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
        }
    }
}
