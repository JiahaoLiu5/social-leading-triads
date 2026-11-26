using System;
using Normal.Realtime;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The session that everybody in the room shares. It is the only class that touches the model, and it checks who may
    /// change what. Narration, boards, captions, and countdowns are derived from step and start time, so people who join
    /// late land in the right place.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public sealed class SharedSession : RealtimeComponent<SessionModel>
    {
        /// <summary>Step 0: everybody presses Ready. Steps 1 to 22: narrated. Step 23: finished.</summary>
        public const int WaitingRoom = 0;

        public const int VariantCount = 12;

        [SerializeField] private StudyScript script;

        private bool dirty;

        /// <summary>Raised once per frame in which something changed.</summary>
        public event Action Changed;

        public StudyScript Script => script;
        public Experience Experience => model != null ? (Experience)model.experience : Experience.Unset;
        public Director Director => model != null ? (Director)model.director : Director.Automatic;
        public Pace Pace => model != null ? (Pace)model.pace : Pace.StudyTiming;
        public int Step => model != null ? model.step : 0;

        /// <summary>Grows whenever a step starts, also when the same step starts again.</summary>
        public int StepRun => model != null ? model.stepRun : 0;

        public double StepStartTime => model != null ? model.stepStartTime : 0.0;
        public bool Paused => model != null && model.paused;
        public int VariantSeed => model != null ? model.variantSeed : -1;
        public bool FillSeats => model != null && model.fillSeats;

        /// <summary>An operator writes the movement of everybody to files on the own device.</summary>
        public bool Recording => model != null && model.recording;

        public bool IsWaiting => Experience == Experience.FullSession && Step == WaitingRoom;
        public bool IsNarrated => Experience == Experience.FullSession && Step >= 1 && Step <= script.Count;
        public bool IsFinished => Experience == Experience.FullSession && Step > script.Count;
        public bool IsNarrationPlaying => IsNarrated && Elapsed < script.Get(Step).ClipLength;

        /// <summary>Everybody waits, because the steps belong to an operator and there is none.</summary>
        public bool LacksOperator => Experience == Experience.FullSession && !IsFinished && Director == Director.Operator && Roster.FirstOperator == null;

        /// <summary>Seconds since the step began. Stands still while the session is paused.</summary>
        public double Elapsed
        {
            get
            {
                if (model == null || !SessionClock.IsValid || Step == WaitingRoom) return 0.0;
                return Math.Max(0.0, (model.paused ? model.pauseStartTime : SessionClock.Now) - model.stepStartTime);
            }
        }

        /// <summary>The link that free play uses.</summary>
        public LinkSettings FreePlayLink => model == null ? LinkSettings.Study : new LinkSettings
        {
            on = model.linkOn,
            topology = (LinkTopology)model.topology,
            hands = (ModulationProfile.HandMode)model.handMode,
            handRatio = model.handRatio,
            axisRatio = new Vector3(model.axisX, model.axisY, model.axisZ),
            whichHands = (HandChoice)model.whichHands,
            mirror = model.mirrorLink,
            smoothing = model.smoothing,
            position = (ModulationProfile.HeadMode)model.positionMode,
            positionRatio = model.positionRatio,
        };

        /// <summary>The link that is in effect. A full session always uses the original one.</summary>
        public LinkSettings ActiveLink => Experience == Experience.FullSession ? LinkSettings.Study : FreePlayLink;

        // Rights ----------------------------------------------------------------------------------------------

        /// <summary>
        /// The person whose client advances the steps of an automatic session: the participant with the lowest client id.
        /// When that person leaves, the next one continues from the same step and start time.
        /// </summary>
        public TriadPlayer Authority => Roster.FirstParticipant;

        public bool IsLocalAuthority
        {
            get
            {
                TriadPlayer authority = Authority;
                return authority != null ? authority.IsLocal : LocalIsOperator;
            }
        }

        /// <summary>A model of a room that the client is not in must not be written: it would reach the next empty room.</summary>
        private bool Ready => model != null && SessionClock.IsValid;

        public bool IsOffline => realtime != null && realtime.room != null && realtime.room.offlineMode;

        /// <summary>True for an operator, and for the one person in an offline room, who has all rights.</summary>
        public bool LocalIsOperator
        {
            get
            {
                TriadPlayer me = Roster.Local;
                return me != null && (me.IsOperator || IsOffline);
            }
        }

        private static bool LocalIsParticipant
        {
            get
            {
                TriadPlayer me = Roster.Local;
                return me != null && me.IsParticipant;
            }
        }

        private bool IsBetweenSessions => Experience != Experience.FullSession || IsWaiting || IsFinished;

        private bool MaySteer => Ready && Experience == Experience.FullSession && (LocalIsOperator || Director == Director.Automatic && IsLocalAuthority);

        public bool CanSetExperience => Ready && (LocalIsOperator || IsBetweenSessions && LocalIsParticipant);

        public bool CanSetDirector => Ready && (LocalIsOperator || LocalIsParticipant && Roster.FirstOperator == null);

        public bool CanSetPace => Ready && Step == WaitingRoom && (LocalIsOperator || LocalIsParticipant);

        public bool CanPause => Ready && IsNarrated && (LocalIsOperator || Director == Director.Automatic && LocalIsParticipant);

        public bool CanRestart => Ready && Experience == Experience.FullSession && (LocalIsOperator || IsFinished && LocalIsParticipant);

        public bool CanSetLink => Ready && Experience == Experience.FreePlay && (LocalIsParticipant || LocalIsOperator);

        public bool CanSetFillSeats => Ready && (Experience == Experience.FreePlay || IsWaiting) && (LocalIsParticipant || LocalIsOperator);

        // Commands --------------------------------------------------------------------------------------------

        /// <summary>Chooses what the room does. Allowed before and after a session, and always for the operator.</summary>
        public bool SetExperience(Experience experience, Director director, Pace pace)
        {
            if (!CanSetExperience) return false;
            model.experience = (int)experience;
            model.director = (int)director;
            model.pace = (int)pace;
            model.variantSeed = -1;
            WriteStep(WaitingRoom);
            return true;
        }

        public bool SetDirector(Director director)
        {
            if (!CanSetDirector || director == Director) return false;
            // Waiting for an operator must not use up the response time.
            if (director == Director.Automatic && IsNarrated && Elapsed > script.Get(Step).ClipLength)
            {
                model.stepStartTime = SessionClock.Now - script.Get(Step).ClipLength;
                if (model.paused) model.pauseStartTime = SessionClock.Now;
            }
            model.director = (int)director;
            return true;
        }

        public bool SetPace(Pace pace)
        {
            if (!CanSetPace) return false;
            model.pace = (int)pace;
            return true;
        }

        public bool SetFillSeats(bool fill)
        {
            if (!CanSetFillSeats) return false;
            model.fillSeats = fill;
            return true;
        }

        /// <summary>Starts the narrated steps and draws who argues what. A draw of the operator is kept.</summary>
        public bool StartSession()
        {
            if (!MaySteer || !IsWaiting) return false;
            Draw();
            WriteStep(1);
            return true;
        }

        /// <summary>The automatic director: from the step that has ended to the given one.</summary>
        public bool Advance(int from, int to)
        {
            if (!MaySteer || Step != from) return false;
            WriteStep(Mathf.Clamp(to, WaitingRoom, script.Count + 1));
            return true;
        }

        /// <summary>The next step. Refused while the narration is playing, as in the original sessions.</summary>
        public bool Next()
        {
            if (!MaySteer || !IsNarrated || IsNarrationPlaying) return false;
            WriteStep(Step + 1);
            return true;
        }

        public bool Previous() => Step > 1 && GoTo(Step - 1);

        public bool Repeat() => Step >= 1 && GoTo(Step);

        /// <summary>Jumps to a step. For operators.</summary>
        public bool GoTo(int step)
        {
            if (!Ready || !LocalIsOperator || Experience != Experience.FullSession) return false;
            if (step > WaitingRoom) Draw();
            WriteStep(Mathf.Clamp(step, WaitingRoom, script.Count + 1));
            return true;
        }

        /// <summary>Goes to the end of the narration. For operators.</summary>
        public bool SkipNarration()
        {
            if (!Ready || !LocalIsOperator || !IsNarrationPlaying || model.paused) return false;
            model.stepStartTime = SessionClock.Now - script.Get(Step).ClipLength;
            return true;
        }

        /// <summary>Back to the waiting room, with a new draw.</summary>
        public bool Restart()
        {
            if (!CanRestart) return false;
            model.variantSeed = -1;
            WriteStep(WaitingRoom);
            return true;
        }

        /// <summary>Sets the draw, or -1 for a new one: at the start, or at once in a running session. For operators.</summary>
        public bool SetVariantSeed(int seed)
        {
            if (!Ready || !LocalIsOperator) return false;
            model.variantSeed = Mathf.Clamp(seed, -1, VariantCount - 1);
            if (IsNarrated) Draw();
            return true;
        }

        public bool SetPaused(bool paused)
        {
            if (!CanPause || paused == model.paused) return false;
            if (paused) model.pauseStartTime = SessionClock.Now;
            else model.stepStartTime += SessionClock.Now - model.pauseStartTime;
            model.paused = paused;
            return true;
        }

        /// <summary>Ends a session or the waiting room.</summary>
        public bool ReturnToFreePlay() => SetExperience(Experience.FreePlay, Director, Pace);

        /// <summary>Changes the link for everybody. Only in free play.</summary>
        public bool SetLink(in LinkSettings link)
        {
            if (!CanSetLink) return false;
            model.linkOn = link.on;
            model.topology = (int)link.topology;
            model.handMode = (int)link.hands;
            model.handRatio = link.handRatio;
            model.axisX = link.axisRatio.x;
            model.axisY = link.axisRatio.y;
            model.axisZ = link.axisRatio.z;
            model.whichHands = (int)link.whichHands;
            model.mirrorLink = link.mirror;
            model.smoothing = link.smoothing;
            model.positionMode = (int)link.position;
            model.positionRatio = link.positionRatio;
            return true;
        }

        /// <summary>Says that movement is recorded. An operator sets it; the authority clears what a lost operator left behind.</summary>
        public bool SetRecording(bool recording)
        {
            if (!Ready || !(LocalIsOperator || !recording && IsLocalAuthority)) return false;
            model.recording = recording;
            return true;
        }

        private void Draw()
        {
            if (model.variantSeed < 0) model.variantSeed = UnityEngine.Random.Range(0, VariantCount);
        }

        /// <summary>All values of a step change in one frame, so they travel in one packet.</summary>
        private void WriteStep(int step)
        {
            model.paused = false;
            model.step = step;
            model.stepStartTime = step == WaitingRoom ? 0.0 : SessionClock.Now;
            model.stepRun++;
        }

        // Model -----------------------------------------------------------------------------------------------

        private void Update()
        {
            if (!dirty) return;
            dirty = false;
            Changed?.Invoke();
        }

        protected override void OnRealtimeModelReplaced(SessionModel previousModel, SessionModel currentModel)
        {
            if (previousModel != null) Unsubscribe(previousModel);
            if (currentModel != null) Subscribe(currentModel);
            dirty = true;
        }

        private void Subscribe(SessionModel m)
        {
            m.experienceDidChange += OnInt;
            m.directorDidChange += OnInt;
            m.paceDidChange += OnInt;
            m.stepDidChange += OnInt;
            m.stepRunDidChange += OnInt;
            m.stepStartTimeDidChange += OnDouble;
            m.pausedDidChange += OnBool;
            m.variantSeedDidChange += OnInt;
            m.linkOnDidChange += OnBool;
            m.topologyDidChange += OnInt;
            m.handModeDidChange += OnInt;
            m.handRatioDidChange += OnFloat;
            m.smoothingDidChange += OnFloat;
            m.positionModeDidChange += OnInt;
            m.positionRatioDidChange += OnFloat;
            m.fillSeatsDidChange += OnBool;
            m.whichHandsDidChange += OnInt;
            m.axisXDidChange += OnFloat;
            m.axisYDidChange += OnFloat;
            m.axisZDidChange += OnFloat;
            m.mirrorLinkDidChange += OnBool;
            m.recordingDidChange += OnBool;
        }

        private void Unsubscribe(SessionModel m)
        {
            m.experienceDidChange -= OnInt;
            m.directorDidChange -= OnInt;
            m.paceDidChange -= OnInt;
            m.stepDidChange -= OnInt;
            m.stepRunDidChange -= OnInt;
            m.stepStartTimeDidChange -= OnDouble;
            m.pausedDidChange -= OnBool;
            m.variantSeedDidChange -= OnInt;
            m.linkOnDidChange -= OnBool;
            m.topologyDidChange -= OnInt;
            m.handModeDidChange -= OnInt;
            m.handRatioDidChange -= OnFloat;
            m.smoothingDidChange -= OnFloat;
            m.positionModeDidChange -= OnInt;
            m.positionRatioDidChange -= OnFloat;
            m.fillSeatsDidChange -= OnBool;
            m.whichHandsDidChange -= OnInt;
            m.axisXDidChange -= OnFloat;
            m.axisYDidChange -= OnFloat;
            m.axisZDidChange -= OnFloat;
            m.mirrorLinkDidChange -= OnBool;
            m.recordingDidChange -= OnBool;
        }

        private void OnInt(SessionModel changed, int value) => dirty = true;

        private void OnBool(SessionModel changed, bool value) => dirty = true;

        private void OnFloat(SessionModel changed, float value) => dirty = true;

        private void OnDouble(SessionModel changed, double value) => dirty = true;
    }
}
