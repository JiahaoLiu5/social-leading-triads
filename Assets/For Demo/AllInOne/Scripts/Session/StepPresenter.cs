using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Shows the current step on this client: narration, captions, boards. Everything follows from the shared step and its
    /// start time, also for people who join in the middle.
    /// </summary>
    public sealed class StepPresenter : MonoBehaviour
    {
        private const float MaxDrift = 0.3f;
        private const float MinRemainder = 0.5f;
        private const float FastSpeed = 1.01f;

        [SerializeField] private SharedSession session;
        [SerializeField] private BoardSet boards;
        [SerializeField] private AudioSource narration;
        [SerializeField] private LocalRig rig;

        private DemoCaptionBar bar;
        private int step = -1;
        private int run = -1;
        private TriadRole role;
        private int seed = -1;
        private AudioClip current;

        /// <summary>The sentence that is being spoken, or an empty string.</summary>
        public string Caption { get; private set; } = string.Empty;

        /// <summary>Whether captions are shown.</summary>
        public bool ShowsCaptions { get; set; } = true;

        /// <summary>Whether the narration can be heard on this client.</summary>
        public bool NarrationOn { get; set; } = true;

        public AudioSource Narration => narration;

        private void Update()
        {
            if (!SessionClock.IsValid || !session.IsNarrated)
            {
                Clear();
                return;
            }

            TriadPlayer me = Roster.Local;
            TriadRole myRole = me != null ? me.Role : TriadRole.None;
            StudyStep data = session.Script.Get(session.Step);
            bool changed = session.StepRun != run;
            if (session.Step != step) Preload(session.Step);
            if (changed || myRole != role || session.VariantSeed != seed)
            {
                boards.Show(myRole, data.boards, session.VariantSeed, session.Pace == Pace.QuickPreview);
                rig.ShowRays(boards.HasOpenSurveys);
            }
            step = session.Step;
            run = session.StepRun;
            role = myRole;
            seed = session.VariantSeed;

            float elapsed = (float)session.Elapsed;
            Speak(session.Script.CaptionAt(step, elapsed));
            Play(data.clip, elapsed, changed);
        }

        private void Speak(string sentence)
        {
            if (bar == null) bar = DemoCaptionBar.Create();
            Caption = sentence;
            // The operator reads the sentences on the panel.
            TriadPlayer me = Roster.Local;
            string shown = ShowsCaptions && me != null && !me.IsOperator ? sentence : string.Empty;
            if (shown != bar.Text)
            {
                if (shown.Length > 0) bar.Show(shown);
                else bar.Stop();
            }
            // On a desktop the bar stands parallel to the picture. A tilted one looks skewed in a wide view.
            if (!rig.HeadsetActive) bar.Bar.Placement.billboard = DemoBillboard.Yaw;
        }

        /// <summary>Plays the clip of the step at the right offset and corrects it when it drifts.</summary>
        private void Play(AudioClip clip, float elapsed, bool restart)
        {
            if (clip == null) return;
            if (clip != current || restart)
            {
                narration.Stop();
                current = clip;
            }
            narration.mute = !NarrationOn || SessionClock.TestSpeed > FastSpeed;
            bool due = elapsed < clip.length - (narration.isPlaying ? 0f : MinRemainder);
            if (!due || session.Paused)
            {
                if (narration.isPlaying) narration.Pause();
                return;
            }
            if (clip.loadState != AudioDataLoadState.Loaded)
            {
                clip.LoadAudioData();
                return;
            }
            float at = Mathf.Clamp(elapsed, 0f, clip.length - 0.05f);
            if (!narration.isPlaying)
            {
                narration.clip = clip;
                narration.time = at;
                narration.Play();
            }
            else if (Mathf.Abs(narration.time - elapsed) > MaxDrift) narration.time = at;
        }

        /// <summary>Loads the next clip and drops the one before. The clips are not loaded with the scene.</summary>
        private void Preload(int number)
        {
            StudyScript script = session.Script;
            for (int i = number; i <= Mathf.Min(number + 1, script.Count); i++)
                if (script.Get(i).clip != null) script.Get(i).clip.LoadAudioData();
            if (number > 1 && script.Get(number - 1).clip != null) script.Get(number - 1).clip.UnloadAudioData();
        }

        private void Clear()
        {
            if (step < 0) return;
            step = run = seed = -1;
            role = TriadRole.None;
            current = null;
            Caption = string.Empty;
            if (bar != null) bar.Stop();
            narration.Stop();
            narration.clip = null;
            boards.HideAll();
            rig.ShowRays(false);
        }
    }
}
