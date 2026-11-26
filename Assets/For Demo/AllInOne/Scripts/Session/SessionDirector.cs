using System.Collections.Generic;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Advances the steps on the client that has the authority, and turns what the local user does (Ready, hand raise,
    /// submitted surveys) into the user's state.
    /// </summary>
    [DefaultExecutionOrder(-70)]
    public sealed class SessionDirector : MonoBehaviour
    {
        private const float AuthoritySeconds = 1f;

        [SerializeField] private SharedSession session;
        [SerializeField] private HandRaiseDetector hands;
        [SerializeField] private BoardSet boards;

        private int shownRun = -1;
        private int writtenFrame = -10;
        private float authorityTime;

        /// <summary>A remark for the local user that replaces the hint of the step, or empty.</summary>
        public string Remark { get; private set; } = string.Empty;

        /// <summary>True when the Ready button does something.</summary>
        public bool CanPressReady
        {
            get
            {
                TriadPlayer me = Roster.Local;
                if (me == null || !me.IsParticipant || session.Director == Director.Operator) return false;
                if (session.IsWaiting) return !me.Ready;
                if (!session.IsNarrated || session.Paused) return false;
                StudyStep step = session.Script.Get(session.Step);
                return step.CanFinishEarly && step.done == DoneAction.ReadyButton && !IsMarked(me) && session.Elapsed >= step.ClipLength;
            }
        }

        /// <summary>True when the local user is asked to raise a hand.</summary>
        public bool CanVote
        {
            get
            {
                TriadPlayer me = Roster.Local;
                return me != null && me.IsParticipant && session.IsNarrated && !session.Paused
                    && session.Script.Get(session.Step).done == DoneAction.HandRaised && !IsMarked(me);
            }
        }

        private void OnEnable() => boards.AllSubmitted += OnSurveysSubmitted;

        private void OnDisable() => boards.AllSubmitted -= OnSurveysSubmitted;

        public void PressReady()
        {
            if (!CanPressReady || PlayerStateSync.Local == null) return;
            if (session.IsWaiting) PlayerStateSync.Local.SetReady(true);
            else PlayerStateSync.Local.SetDone(session.StepRun);
        }

        /// <summary>Left = agreement, right = no agreement, as in the recording.</summary>
        public void Vote(HandVote vote)
        {
            if (!CanVote || PlayerStateSync.Local == null) return;
            PlayerStateSync.Local.SetVote(vote);
            PlayerStateSync.Local.SetDone(session.StepRun);
            Remark = "Thank you.";
        }

        /// <summary>How many people are done with the step (or ready in the waiting room), simulated partners included.</summary>
        public void CountDone(out int done, out int total)
        {
            done = total = 0;
            IReadOnlyList<TriadPlayer> players = Roster.All;
            for (int i = 0; i < players.Count; i++)
            {
                TriadPlayer p = players[i];
                if (!p.IsParticipant && !p.IsPartner) continue;
                total++;
                if (IsDone(p)) done++;
            }
        }

        /// <summary>True when this person has finished the step, or is ready in the waiting room.</summary>
        public bool IsDone(TriadPlayer player)
        {
            if (session.IsWaiting) return player.IsPartner || player.Ready;
            if (!session.IsNarrated) return false;
            if (!player.IsPartner) return IsMarked(player);
            StudyStep step = session.Script.Get(session.Step);
            return step.partnerDoneDelay < 0f || session.Elapsed >= step.ClipLength + step.partnerDoneDelay;
        }

        private bool IsMarked(TriadPlayer player) => player.DoneMark == session.StepRun;

        private void Update()
        {
            // A new authority waits a moment: the person before may only be late.
            authorityTime = session.IsLocalAuthority ? authorityTime + Time.deltaTime : 0f;
            bool leads = authorityTime >= AuthoritySeconds;
            if (leads && session.Recording && Roster.FirstOperator == null && !session.LocalIsOperator) session.SetRecording(false);
            if (!SessionClock.IsValid)
            {
                shownRun = -1;
                return;
            }
            TrackStep();
            if (session.Experience != Experience.FullSession) return;
            ReadGestures();
            if (leads && session.Director == Director.Automatic) Advance();
        }

        /// <summary>
        /// A step that starts, also the same one again, starts with a clean personal state. Free play counts as a step, so
        /// that nobody comes out of it ready for the next session.
        /// </summary>
        private void TrackStep()
        {
            if (session.StepRun == shownRun) return;
            shownRun = session.StepRun;
            Remark = string.Empty;
            hands.Restart();
            PlayerStateSync me = PlayerStateSync.Local;
            if (me == null || !me.Player.IsParticipant) return;
            // The result of the vote is kept until the last panel.
            if (session.Step <= VoteStep) me.SetVote(HandVote.None);
            if (session.Step == SharedSession.WaitingRoom) me.SetReady(false);
        }

        private int VoteStep
        {
            get
            {
                for (int i = 1; i <= session.Script.Count; i++)
                    if (session.Script.Get(i).done == DoneAction.HandRaised) return i;
                return 0;
            }
        }

        private void ReadGestures()
        {
            if (!session.IsNarrated || session.Paused) return;
            StudyStep step = session.Script.Get(session.Step);
            if (step.done == DoneAction.SurveySubmitted && hands.LeftRaised)
                Remark = boards.HasOpenSurveys ? "Press Confirm first." : "Hand seen. Thank you.";
            if (!CanVote || !hands.LeftRaised && !hands.RightRaised) return;
            if (hands.LeftRaised && hands.RightRaised)
            {
                Remark = "Raise only one hand.";
                hands.Restart();
                return;
            }
            Vote(hands.LeftRaised ? HandVote.Left : HandVote.Right);
        }

        private void OnSurveysSubmitted()
        {
            if (!session.IsNarrated || PlayerStateSync.Local == null) return;
            if (session.Script.Get(session.Step).done == DoneAction.SurveySubmitted) PlayerStateSync.Local.SetDone(session.StepRun);
        }

        private void Advance()
        {
            // A written value is read back in the next frame.
            if (session.Paused || Time.frameCount - writtenFrame < 2) return;
            CountDone(out int done, out int total);
            bool all = total > 0 && done == total;

            if (session.IsWaiting)
            {
                if (all && Roster.ParticipantCount > 0 && session.StartSession()) writtenFrame = Time.frameCount;
                return;
            }
            if (!session.IsNarrated) return;

            StudyStep step = session.Script.Get(session.Step);
            double elapsed = session.Elapsed;
            bool timeUp = elapsed >= session.Script.Duration(session.Step, session.Pace);
            bool early = !timeUp && step.CanFinishEarly && all && elapsed >= step.ClipLength + session.Script.MinHold(session.Step, session.Pace);
            if (!timeUp && !early) return;
            int target = early && step.earlyFinishTarget != 0 ? step.earlyFinishTarget : session.Step + 1;
            if (session.Advance(session.Step, target)) writtenFrame = Time.frameCount;
        }
    }
}
