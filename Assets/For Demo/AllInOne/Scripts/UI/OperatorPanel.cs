using System;
using System.Collections.Generic;
using DemoKit;
using UnityEngine;
using UnityEngine.UI;

namespace SocialLeading.AllInOne
{
    /// <summary>Control panel of the operator: steps, people, draw, and session settings.</summary>
    public sealed class OperatorPanel : MonoBehaviour
    {
        private const float RefreshSeconds = 0.2f;
        private const float DesktopScale = 0.204f, HeadsetScale = 0.56f, MenuScale = 0.54f, CarriedScale = 0.38f;
        private const float LinkScale = 0.17f, HeadsetLinkScale = 0.6f;
        private const float StepWidth = 334f, StepTimeWidth = 141f;

        /// <summary>A desk between the operator and the back of the Leader: low and tilted, so that the room stays in view.</summary>
        private static readonly Pose HeadsetDesk = new Pose(new Vector3(0f, 1.05f, -2.75f), Quaternion.Euler(40f, 0f, 0f));

        [SerializeField] private SharedSession session;
        [SerializeField] private SessionDirector director;
        [SerializeField] private StepPresenter presenter;
        [SerializeField] private RoomConnection room;
        [SerializeField] private LinkPanel link;
        [SerializeField] private MovementLog log;
        [SerializeField] private OperatorCamera view;

        private readonly Dictionary<int, DemoButton> stepButtons = new Dictionary<int, DemoButton>();
        private readonly DemoStatus[] people = new DemoStatus[3];
        private DemoPanel panel;
        private DemoLabel title, caption, draw;
        private DemoProgressBar progress;
        private DemoStatus connection;
        private DemoToggleRow mode, pace;
        private DemoStepper seed;
        private DemoSwitch narration, talk, record;
        private DemoButton start, next, pause, skip, restart, previous, repeat, free, linkButton, cameraButton, move;
        private LocalRig rig;
        private bool carried;
        private float nextRefresh;

        public event Action LeavePressed;

        public DemoPanel Panel => panel;

        /// <summary>True while a participant who is alone uses the panel.</summary>
        public bool IsMenu { get; private set; }

        /// <summary>Shows the panel to an operator.</summary>
        public void Show(LocalRig owner)
        {
            Prepare(owner, false);
            if (rig.HeadsetActive) PlaceForHeadset();
            else DesktopDock.Fix(panel, rig.ViewCamera, true, DesktopScale);
            Refresh();
        }

        /// <summary>Shows the panel to a participant who is alone in an offline room.</summary>
        public void ShowAsMenu(LocalRig owner)
        {
            Prepare(owner, true);
            panel.Scale(MenuScale);
            if (rig.HeadsetActive) panel.ShowInFrontOf(null, 1.2f, -0.1f, DemoFollow.None, DemoBillboard.Yaw, -46f);
            else DesktopDock.Beside(panel, rig, 1.2f, -0.03f);
            Refresh();
        }

        public void Hide()
        {
            IsMenu = false;
            if (panel == null) return;
            DesktopDock.Release(panel);
            link.Panel.transform.SetParent(null, true);
            link.Panel.Hide();
        }

        private void Prepare(LocalRig owner, bool asMenu)
        {
            rig = owner;
            IsMenu = asMenu;
            carried = false;
            if (panel == null) Build();
            panel.transform.SetParent(null, true);
            SetVisible(cameraButton, !asMenu && !rig.HeadsetActive);
            SetVisible(move, !asMenu && rig.HeadsetActive);
            talk.gameObject.SetActive(!asMenu);
            record.gameObject.SetActive(!asMenu);
        }

        private void PlaceForHeadset()
        {
            panel.Scale(HeadsetScale);
            panel.ShowAt(HeadsetDesk.position, HeadsetDesk.rotation);
        }

        /// <summary>Carries the panel above the left hand, or puts it back.</summary>
        private void Move()
        {
            carried = !carried;
            if (!carried)
            {
                PlaceForHeadset();
                return;
            }
            panel.Scale(CarriedScale);
            panel.ShowAttached(rig.FeedLeft, new Vector3(0f, 0.22f, 0.05f), Quaternion.Euler(20f, 0f, 0f), DemoHand.Left);
        }

        // Building --------------------------------------------------------------------------------------------

        private void Build()
        {
            panel = DemoUi.Panel("op", 1760f, 0f, 40f)
                .Row(r => r
                    .Label("op-title", "Operator", DemoTextStyle.Heading).Out(out title)
                    .Flex()
                    .Button("panel-move", "Move panel", Move, DemoStyle.Quiet, DemoIcon.None, 0f, 60f).Out(out move)
                    .Button("camera", "Camera", () => view.Cycle(), DemoStyle.Quiet, DemoIcon.None, 0f, 60f).Out(out cameraButton)
                    .Button("leave", "Leave", PressLeave, DemoStyle.Quiet, DemoIcon.Home, 0f, 60f))
                .Row(r => r
                    .Column(Steps, 974f, 8f)
                    .Column(Controls, 660f, 12f), 40f, TextAnchor.UpperLeft)
                .Build();
            panel.Hide(true);
        }

        private void PressLeave()
        {
            if (IsMenu) Hide();
            else LeavePressed?.Invoke();
        }

        private void Steps(DemoBuilder b)
        {
            int count = session.Script.Count, rows = (count + 1) / 2;
            for (int i = 1; i <= rows; i++)
            {
                int first = i, second = i + rows;
                b.Row(r =>
                {
                    StepButton(r, first);
                    if (second <= count) StepButton(r, second);
                }, 8f);
            }
            b.Caption("Narration + response time (study timing). Press a step to go there.");
        }

        private void StepButton(DemoBuilder b, int step)
        {
            StudyStep data = session.Script.Get(step);
            b.Button("step." + step, step + "  " + data.title, () => session.GoTo(step), DemoStyle.Secondary, DemoIcon.None, StepWidth, 60f)
                .Out(out DemoButton button)
                .Label("step-time." + step, SessionHud.Clock(data.ClipLength) + " + " + SessionHud.Clock(data.window), DemoTextStyle.Caption).Out(out DemoLabel times);
            var column = times.gameObject.AddComponent<LayoutElement>();
            column.minWidth = column.preferredWidth = StepTimeWidth;
            column.flexibleWidth = 0f;
            times.Mesh.enableWordWrapping = false;
            stepButtons.Add(step, button);
        }

        private void Controls(DemoBuilder b)
        {
            b.Box(x => x
                    .Label("op-caption", " ", DemoTextStyle.Caption).Out(out caption)
                    .Progress("op-progress", "Step", 0f, "0:00").Out(out progress), 18f, 8f)
                .Row(r => r
                    .Button("prev", "Back", () => session.Previous(), DemoStyle.Secondary, DemoIcon.None, 130f, 70f).Out(out previous)
                    .Button("repeat", "Repeat", () => session.Repeat(), DemoStyle.Secondary, DemoIcon.None, 140f, 70f).Out(out repeat)
                    .Button("pause", "Pause", () => session.SetPaused(!session.Paused), DemoStyle.Secondary, DemoIcon.None, 140f, 70f).Out(out pause)
                    .Flex()
                    .Primary("start", "Start", () => session.StartSession(), DemoIcon.None, 150f, 70f).Out(out start)
                    .Primary("next", "Next", Advance, DemoIcon.None, 150f, 70f).Out(out next), 10f)
                .Row(r => r
                    .Button("skip", "Skip narration", () => session.SkipNarration(), DemoStyle.Quiet, DemoIcon.None, 0f, 58f).Out(out skip)
                    .Button("restart", "Restart", () => session.Restart(), DemoStyle.Quiet, DemoIcon.None, 0f, 58f).Out(out restart)
                    .Button("free", "Free play", ToggleFree, DemoStyle.Quiet, DemoIcon.None, 0f, 58f).Out(out free)
                    .Button("link-open", "Link", ToggleLink, DemoStyle.Quiet, DemoIcon.None, 0f, 58f).Out(out linkButton), 8f)
                .Divider()
                .Status("op-room", "Room", "-").Out(out connection)
                .Status("op-leader", "Leader", "-").Out(out people[0])
                .Status("op-follower", "Follower", "-").Out(out people[1])
                .Status("op-observer", "Observer", "-").Out(out people[2])
                .Divider()
                .Row(r => r
                    .Stepper("seed", "Draw", SeedNames(), 0, i => session.SetVariantSeed(i - 1)).Out(out seed)
                    .Button("seed-random", "Random", () => session.SetVariantSeed(-1), DemoStyle.Quiet, DemoIcon.None, 0f, 60f), 12f)
                .Label("op-draw", " ", DemoTextStyle.Caption).Out(out draw)
                .Toggle("director", "Steps", new[] { "Automatic", "Operator" }, 1, i => session.SetDirector((Director)i), false, 100f).Out(out mode)
                .Toggle("pace", "Pace", new[] { "Study timing", "Quick preview" }, 0, i => session.SetPace((Pace)i), false, 100f).Out(out pace)
                .Row(r => r
                    .Column(c => c.Switch("narration", "Narration", true, on => presenter.NarrationOn = on).Out(out narration), 1f)
                    .Column(c => c.Switch("talk", "Talk", false, Talk).Out(out talk), 1f), 30f)
                .Switch("record", "Record movement on this device", false, on => log.Record(on)).Out(out record);
        }

        private static string[] SeedNames()
        {
            var names = new string[SharedSession.VariantCount + 1];
            names[0] = "Random";
            for (int i = 1; i < names.Length; i++) names[i] = (i - 1).ToString();
            return names;
        }

        // Actions ---------------------------------------------------------------------------------------------

        /// <summary>The main action: starts the session, then goes from step to step.</summary>
        public void Advance()
        {
            if (session.IsWaiting) session.StartSession();
            else if (!session.Next() && session.IsNarrationPlaying) DemoUi.Toast("Wait until the narration has ended, or skip it.", DemoTone.Warning);
        }

        private void ToggleFree()
        {
            if (session.Experience == Experience.FullSession) session.ReturnToFreePlay();
            else session.SetExperience(Experience.FullSession, Director.Operator, session.Pace);
        }

        private void ToggleLink()
        {
            if (link.Panel.IsShown)
            {
                link.Panel.transform.SetParent(null, true);
                link.Panel.Hide(true);
                return;
            }
            if (!rig.HeadsetActive && !IsMenu) DesktopDock.Fix(link.Panel, rig.ViewCamera, false, LinkScale);
            else
            {
                // To the right and above the desk.
                link.Panel.Scale(HeadsetLinkScale);
                link.Panel.ShowInFrontOf(null, 1.1f, 0.07f, DemoFollow.None, DemoBillboard.Yaw, 44f);
            }
        }

        private static void Talk(bool on)
        {
            if (PlayerStateSync.Local != null) PlayerStateSync.Local.SetMuted(!on);
        }

        // State -----------------------------------------------------------------------------------------------

        private void Update()
        {
            if (panel == null || !panel.IsShown || Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            bool full = session.Experience == Experience.FullSession, narrated = session.IsNarrated;
            StudyStep step = narrated ? session.Script.Get(session.Step) : null;
            float elapsed = (float)session.Elapsed;
            float total = narrated ? session.Script.Duration(session.Step, session.Pace) : 0f;
            bool windowOver = narrated && session.Director == Director.Operator && elapsed >= total;

            title.Text = !full ? "Free play" : session.IsWaiting ? "Waiting room" : session.IsFinished ? "Finished"
                : $"Step {session.Step} of {session.Script.Count}: {step.title}";
            caption.Text = !full ? "People meet freely. Press Full session to start one."
                : session.IsWaiting ? "Press Start when everybody is there."
                : session.IsFinished ? "The session is over."
                : windowOver ? step.countdownGroup != 0 && !step.windowIncludesClip ? "One minute left: press Next." : "The response time is over: press Next."
                : presenter.Caption.Length > 0 ? presenter.Caption : step.userHint;
            if (narrated)
            {
                progress.Label = session.Paused ? "Paused" : elapsed < step.ClipLength ? "Narration" : "Response time";
                progress.Set(total > 0f ? elapsed / total : 0f, SessionHud.Clock(elapsed) + " / " + SessionHud.Clock(total));
            }
            else progress.Set(0f, "0:00");

            foreach (KeyValuePair<int, DemoButton> b in stepButtons)
            {
                b.Value.Interactable = full;
                b.Value.Selected = narrated && b.Key == session.Step;
            }
            SetVisible(start, !narrated);
            SetVisible(next, narrated);
            start.Interactable = session.IsWaiting;
            next.Interactable = !session.IsNarrationPlaying;
            // Blinks when it is time to go on.
            next.Style = windowOver && Mathf.Repeat(Time.time, 1f) > 0.5f ? DemoStyle.Secondary : DemoStyle.Primary;
            previous.Interactable = full && session.Step > 1;
            repeat.Interactable = pause.Interactable = narrated;
            pause.Label = session.Paused ? "Resume" : "Pause";
            skip.Interactable = session.IsNarrationPlaying && !session.Paused;
            restart.Interactable = session.CanRestart && session.Step > 0;
            free.Label = full ? "Free play" : "Full session";
            linkButton.Interactable = !full;

            connection.Set(room.IsOffline ? "Offline" : $"Room {room.RoomNumber}, {room.PingMilliseconds} ms", DemoTone.Good);
            for (int i = 0; i < people.Length; i++) ShowPerson(people[i], TriadRoles.Seats[i]);
            seed.SetSilently(session.VariantSeed + 1);
            draw.Text = session.VariantSeed < 0 ? "Drawn when the session starts." : DescribeDraw(session.VariantSeed);
            mode.SetSilently((int)session.Director);
            mode.Interactable = full;
            pace.SetSilently((int)session.Pace);
            pace.Interactable = full && session.CanSetPace;
            narration.SetSilently(presenter.NarrationOn);
            PlayerStateSync me = PlayerStateSync.Local;
            talk.Interactable = me != null && me.CanSpeak;
            talk.SetSilently(me != null && me.CanSpeak && !me.Player.Muted);
            record.SetSilently(log.IsRecording);
        }

        private void ShowPerson(DemoStatus line, TriadRole role)
        {
            TriadPlayer player = Roster.ByRole(role);
            if (player == null)
            {
                line.Set("Empty", DemoTone.Neutral);
                return;
            }
            bool done = director.IsDone(player);
            string text = player.IsPartner ? "Simulated"
                : AvatarCatalog.Label(player.AvatarId) + (player.Device == DeviceKind.Headset ? ", headset" : ", desktop");
            if (session.IsWaiting && session.Director == Director.Automatic) text += done ? ", ready" : ", not ready";
            else if (session.IsNarrated && done) text += ", done";
            if (player.Vote != HandVote.None) text += player.Vote == HandVote.Left ? ", left hand" : ", right hand";
            line.Set(text, done || session.Experience == Experience.FreePlay ? DemoTone.Good : DemoTone.Neutral);
        }

        private static string DescribeDraw(int draw)
        {
            string text = string.Empty;
            foreach (TriadRole role in TriadRoles.Seats)
                text += (text.Length > 0 ? "\n" : string.Empty) + role + ": " + VariantRoles.PerspectiveName(draw, role) + ", " + VariantRoles.NegotiationName(draw, role);
            return text;
        }

        private static void SetVisible(DemoButton button, bool visible)
        {
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
        }
    }
}
