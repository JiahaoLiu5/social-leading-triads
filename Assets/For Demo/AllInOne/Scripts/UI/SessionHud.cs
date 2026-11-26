using System;
using DemoKit;
using UnityEngine;
using UnityEngine.UI;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The bar that follows the user in a room: step, hint, countdown, and what the user can do. It hangs low, so that it
    /// hides neither the others nor the boards. Also the panel at the end of a session.
    /// </summary>
    public sealed class SessionHud : MonoBehaviour
    {
        private const float HeadsetDistance = 1.1f, HeadsetHeight = -0.70f, HeadsetScale = 0.82f;
        private const float DesktopDistance = 1.35f, DesktopHeight = -0.83f, DesktopScale = 0.84f;
        private const float RefreshSeconds = 0.1f;
        private const float MenuHintSeconds = 10f;

        [SerializeField] private SharedSession session;
        [SerializeField] private SessionDirector director;
        [SerializeField] private LocalRig rig;
        [SerializeField] private RoomMenu menu;

        private DemoPanel bar, finish;
        private DemoLabel title, step, hint, time, votes;
        private DemoButton ready, automatic, fill, agree, disagree;
        private bool active;
        private float nextRefresh, shownAt;

        public event Action LeavePressed;

        public DemoPanel Bar => bar;

        public DemoPanel Finish => finish;

        public void Show()
        {
            if (bar == null) Build();
            active = true;
            shownAt = Time.time;
            Refresh();
        }

        public void Hide()
        {
            active = false;
            if (bar == null) return;
            bar.Hide();
            finish.Hide();
        }

        /// <summary>Minutes and seconds.</summary>
        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return s / 60 + ":" + (s % 60).ToString("00");
        }

        private void Build()
        {
            bar = DemoUi.Panel("bar", 1000f, 232f, 26f)
                .Row(r => r
                    .Column(c => c
                        .Label("bar-title", " ", DemoTextStyle.Heading).Out(out title)
                        .Label("bar-step", " ", DemoTextStyle.Caption).Out(out step), 1f, 0f)
                    .Label("bar-time", " ", DemoTextStyle.Title, TMPro.TextAlignmentOptions.Right).Out(out time)
                    .Button("menu", "Menu", () => menu.Toggle(), DemoStyle.Quiet, DemoIcon.None, 130f, 64f), 18f)
                .Row(r => r
                    .Label("bar-hint", " ", DemoTextStyle.Body).Out(out hint)
                    .Flex()
                    .Button("fill", "Fill seats", () => session.SetFillSeats(!session.FillSeats), DemoStyle.Secondary, DemoIcon.None, 0f, 70f).Out(out fill)
                    .Button("auto", "Switch to automatic", () => session.SetDirector(Director.Automatic), DemoStyle.Secondary, DemoIcon.None, 0f, 70f).Out(out automatic)
                    .Button("agree", "Agreement", () => director.Vote(HandVote.Left), DemoStyle.Secondary, DemoIcon.None, 210f, 70f).Out(out agree)
                    .Button("disagree", "No agreement", () => director.Vote(HandVote.Right), DemoStyle.Secondary, DemoIcon.None, 270f, 70f).Out(out disagree)
                    .Primary("ready", "Ready", () => director.PressReady(), DemoIcon.Check, 190f, 70f).Out(out ready), 16f)
                .Build();
            // The clock keeps its width, so that the text beside it does not move.
            var clock = time.gameObject.AddComponent<LayoutElement>();
            clock.minWidth = clock.preferredWidth = 130f;
            clock.flexibleWidth = 0f;
            bar.Placement.lazyAngle = 26f;
            bar.Placement.lazyDistance = 0.4f;
            bar.Hide(true);

            finish = DemoUi.Panel("finish", 860f)
                .Title("Session finished", "In the study, a questionnaire outside VR followed.")
                .Label("finish-votes", " ", DemoTextStyle.Body).Out(out votes)
                .Caption("Again and Free play act for everybody in the room.")
                .Row(r => r
                    .Button("menu-return", "Leave", () => LeavePressed?.Invoke(), DemoStyle.Quiet, DemoIcon.Home, 190f)
                    .Flex()
                    .Button("stay", "Free play", () => session.ReturnToFreePlay(), DemoStyle.Secondary, DemoIcon.Chat)
                    .Primary("again", "Again", () => session.Restart(), DemoIcon.Play, 210f))
                .Build();
            finish.Hide(true);
        }

        private void Update()
        {
            if (!active || Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            bool finished = session.IsFinished;
            if (bar.IsShown == finished)
            {
                if (finished) bar.Hide();
                else PlaceBar();
            }
            if (finish.IsShown != finished)
            {
                if (finished) ShowFinish();
                else finish.Hide();
            }
            if (finished) return;

            bool waiting = session.IsWaiting, lacksOperator = session.LacksOperator;
            SetVisible(automatic, lacksOperator && session.CanSetDirector);
            SetVisible(fill, waiting && !session.IsOffline && session.CanSetFillSeats && Roster.ParticipantCount < TriadRoles.Seats.Length);
            fill.Label = session.FillSeats ? "Empty the seats" : "Fill seats";
            SetVisible(agree, director.CanVote);
            SetVisible(disagree, director.CanVote);
            SetVisible(ready, director.CanPressReady);
            if (waiting) RefreshWaiting(lacksOperator);
            else if (session.IsNarrated) RefreshStep(lacksOperator);
            else RefreshFreePlay();
        }

        private void PlaceBar()
        {
            bar.Scale(rig.HeadsetActive ? HeadsetScale : DesktopScale);
            // On a desktop the bar stands parallel to the picture. A tilted one looks skewed in a wide view.
            if (rig.HeadsetActive) bar.ShowInFrontOf(null, HeadsetDistance, HeadsetHeight, DemoFollow.Lazy, DemoBillboard.Full);
            else bar.ShowInFrontOf(null, DesktopDistance, DesktopHeight, DemoFollow.Lazy);
        }

        private void RefreshFreePlay()
        {
            title.Text = "Free play";
            step.Text = session.Recording ? "Movement is recorded" : string.Empty;
            time.Text = string.Empty;
            hint.Text = Time.time - shownAt < MenuHintSeconds
                ? rig.HeadsetActive ? "Menu: this button, the menu button, or your left palm turned to your face." : "Press Tab for the menu."
                : LinkPanel.DescribeFlow(session.ActiveLink);
        }

        private void RefreshWaiting(bool lacksOperator)
        {
            director.CountDone(out int done, out int total);
            title.Text = "Waiting room";
            step.Text = session.Director == Director.Operator ? Count(total, "person is here", "people are here")
                : $"{total} of 3 people are here, {done} ready";
            time.Text = string.Empty;
            hint.Text = lacksOperator ? OperatorHint
                : session.Director == Director.Operator ? "The operator starts the session."
                : director.CanPressReady ? "Press Ready when you want to start."
                : "Waiting for the others.";
        }

        private void RefreshStep(bool lacksOperator)
        {
            StudyStep data = session.Script.Get(session.Step);
            float elapsed = (float)session.Elapsed;
            bool speaking = elapsed < data.ClipLength;
            bool byOperator = session.Director == Director.Operator;
            float left = session.Script.Remaining(session.Step, elapsed, session.Pace);

            title.Text = data.title;
            if (session.Recording) step.Text = $"Step {session.Step} of {session.Script.Count}, movement is recorded";
            else if (!byOperator && data.CanFinishEarly && !speaking)
            {
                director.CountDone(out int done, out int total);
                step.Text = $"Step {session.Step} of {session.Script.Count}, {done} of {total} ready";
            }
            else step.Text = $"Step {session.Step} of {session.Script.Count}" + (session.Pace == Pace.QuickPreview ? ", quick preview" : string.Empty);

            bool counts = !string.IsNullOrEmpty(data.countdownLabel) && (!speaking || data.windowIncludesClip);
            time.Text = counts ? Clock(left) : string.Empty;
            hint.Text = session.Paused ? "Paused."
                : lacksOperator && !speaking ? OperatorHint
                : director.Remark.Length > 0 ? director.Remark
                : byOperator && !speaking && left <= 0f ? "Please wait."
                : Hint(data, byOperator);
        }

        /// <summary>Somebody who is alone can steer the steps from the menu.</summary>
        private string OperatorHint => session.IsOffline ? "Waiting for an operator. The menu has the panel." : "Waiting for an operator.";

        private string Hint(StudyStep data, bool byOperator)
        {
            if (session.Pace == Pace.QuickPreview && data.windowIncludesClip)
                return $"Quick preview: the last minute lasts {Mathf.RoundToInt(session.Script.Duration(session.Step, session.Pace))} seconds.";
            if (session.Pace == Pace.QuickPreview && data.done == DoneAction.SurveySubmitted) return "Quick preview: you do not have to finish.";
            return byOperator || string.IsNullOrEmpty(data.readyHint) ? data.userHint : data.readyHint;
        }

        private void ShowFinish()
        {
            int left = 0, right = 0;
            foreach (TriadPlayer p in Roster.All)
            {
                if (p.IsGhost) continue;
                if (p.Vote == HandVote.Left) left++;
                if (p.Vote == HandVote.Right) right++;
            }
            votes.Text = left + right == 0 ? "Nobody raised a hand at the vote."
                : $"At the vote, {Count(left, "person", "people")} raised the left hand (agreement) and {Count(right, "person", "people")} the right hand (no agreement).";
            finish.ShowInFrontOf(null, 1.3f, -0.02f);
        }

        private static string Count(int n, string one, string many) => n + " " + (n == 1 ? one : many);

        private static void SetVisible(DemoButton button, bool visible)
        {
            if (button.gameObject.activeSelf != visible) button.gameObject.SetActive(visible);
        }
    }
}
