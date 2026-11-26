using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Drives a desktop build from the command line and writes what it sees to a file, so that several clients can be
    /// compared after a test. Does nothing without -slt options. The microphone stays closed.
    /// </summary>
    public sealed class AutoPilot : MonoBehaviour
    {
        private const float SampleSeconds = 2f;
        private const float OperatorPause = 3f;
        private const int FrameRate = 60;

        [SerializeField] private AllInOneApp app;
        [SerializeField] private SharedSession session;
        [SerializeField] private SessionDirector director;
        [SerializeField] private LocalRig rig;
        [SerializeField] private SeatPanel seatPanel;

        private readonly StringBuilder report = new StringBuilder();
        private readonly Dictionary<TriadPlayer, Vector3> lastHands = new Dictionary<TriadPlayer, Vector3>();
        private CommandLineOptions options;
        private int lastRun = -1;
        private bool rejoined, dropped;
        private string lastStatus = string.Empty;

        private void Awake()
        {
            options = CommandLineOptions.FromProcess();
            if (!options.Join && string.IsNullOrEmpty(options.Report) && options.QuitAfter <= 0f) enabled = false;
        }

        private IEnumerator Start()
        {
            LocalChoice.VoiceOff = true;
            LocalChoice.AvatarId = options.Avatar;
            LocalChoice.WantedRole = TriadRoles.Parse(options.Role);
            LocalChoice.RoomNumber = options.Room;
            LocalChoice.Experience = options.Experience;
            LocalChoice.Director = options.Director;
            LocalChoice.Pace = options.Pace;
            LocalChoice.FillSeats = options.Fill;
            if (options.Mute) AudioListener.volume = 0f;
            // Several clients share one machine.
            Application.targetFrameRate = FrameRate;
            while (app.Current != AllInOneApp.State.Lobby) yield return null;
            rig.Desktop.Rig.UserControl = false;
            if (options.Join) app.Join(options.Mode);
            float nextSample = 0f;
            while (options.QuitAfter <= 0f || Time.realtimeSinceStartup < options.QuitAfter)
            {
                Act();
                PressDue();
                if (Time.realtimeSinceStartup >= nextSample)
                {
                    nextSample = Time.realtimeSinceStartup + SampleSeconds;
                    Sample();
                }
                if (!string.IsNullOrEmpty(options.Picture) && Time.realtimeSinceStartup >= options.PictureAt) TakePicture();
                if (Due(options.RejoinAt, ref rejoined)) yield return Rejoin();
                if (Due(options.DropAt, ref dropped)) Drop();
                yield return null;
            }
            Write();
            app.Leave();
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private static bool Due(float at, ref bool done)
        {
            if (done || at <= 0f || Time.realtimeSinceStartup < at) return false;
            done = true;
            return true;
        }

        private IEnumerator Rejoin()
        {
            Line("event", "leaving");
            app.Leave();
            yield return new WaitForSecondsRealtime(2f);
            Line("event", "joining again");
            app.Join(options.Mode);
        }

        /// <summary>Ends the connection behind the back of the app, then uses its button.</summary>
        private void Drop()
        {
            Line("event", "connection dropped");
            app.Room.Realtime.Disconnect();
            app.Reconnect();
        }

        private void Act()
        {
            LogStep();
            string status = app.Current + (app.Current == AllInOneApp.State.Lobby ? " " + app.StartPanel.StatusText.Trim()
                : seatPanel.IsShown ? " " + seatPanel.StatusText.Trim() : string.Empty);
            if (status != lastStatus)
            {
                lastStatus = status;
                Line("state", status);
            }
            if (seatPanel.IsShown && options.AutoReady && SessionClock.Now >= options.EnterAt) TakeSeat();
            if (app.Current != AllInOneApp.State.InRoom) return;
            if (app.IsOperator)
            {
                Operate();
                return;
            }
            bool wave = Mathf.Repeat(Time.realtimeSinceStartup, 6f) > 3f;
            rig.Desktop.Rig.CurrentMotion = wave ? DemoDesktopRig.Motion.Wave : DemoDesktopRig.Motion.Idle;
            if (options.AutoReady && session.IsWaiting) director.PressReady();
            // Fingers: without a headset the hands close and open like controller hands.
            rig.LeftFingers.Simulated = FingerState.Controller;
            rig.RightFingers.Simulated = FingerState.Controller;
            rig.LeftFingers.SimulatedCurl = rig.RightFingers.SimulatedCurl = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 2f);
        }

        /// <summary>Presses the widgets of the command line, as a user would.</summary>
        private void PressDue()
        {
            if (options.Clicks.Count == 0 || Time.realtimeSinceStartup < options.Clicks.Peek().time) return;
            string id = options.Clicks.Dequeue().id;
            // Cards on other pages are turned to first.
            int dot = id.LastIndexOf('.');
            var grid = dot > 0 ? DemoUi.Get<DemoScrollGrid>(id.Substring(0, dot)) : null;
            if (grid != null) grid.Reveal(id.Substring(dot + 1));
            Line("event", "press " + id + (DemoUi.Click(id) ? string.Empty : " (not possible)"));
        }

        /// <summary>An operator starts when two people are there, and goes on a few seconds after each narration.</summary>
        private void Operate()
        {
            if (options.Seed >= 0 && session.IsWaiting && session.VariantSeed < 0) session.SetVariantSeed(options.Seed);
            if (!options.AutoReady || session.Director != Director.Operator) return;
            if (session.IsWaiting && Roster.ParticipantCount > 1) session.StartSession();
            else if (session.IsNarrated && session.Elapsed > session.Script.Get(session.Step).ClipLength + OperatorPause) session.Next();
        }

        private void TakeSeat()
        {
            TriadRole wanted = TriadRoles.Parse(options.Role);
            TriadRole seat = wanted.HasSeat() && !Roster.IsTaken(wanted) ? wanted : Roster.FirstFreeSeat();
            if (seat.HasSeat()) app.TakeSeat(seat);
        }

        private void LogStep()
        {
            if (session.StepRun == lastRun) return;
            lastRun = session.StepRun;
            Line("step", $"{session.Step} start {Num(session.StepStartTime)} seed {session.VariantSeed} authority {(session.Authority != null ? session.Authority.ClientId : -1)}");
        }

        private void Sample()
        {
            var text = new StringBuilder();
            foreach (TriadPlayer p in Roster.All)
            {
                string moved = "-", linked = "-";
                if (p.HasBody)
                {
                    linked = Num((p.rightModulated.localPosition - p.rightHand.localPosition).magnitude);
                    Vector3 at = p.rightHand.localPosition;
                    if (lastHands.TryGetValue(p, out Vector3 before)) moved = Num((at - before).magnitude);
                    lastHands[p] = at;
                }
                text.Append($"[{p.ClientId} {p.Role} avatar {p.AvatarId} wears {(p.HasBody ? p.dresser.CurrentId : "-")} moved {moved} linked {linked} curl {Curl(p)}"
                    + $"{(p.IsLocal ? " local" : string.Empty)}{(p.IsGhost ? " ghost" : string.Empty)}] ");
            }
            Line("roster", text.ToString());
            Write();
        }

        /// <summary>Angle of one finger joint, to see whether finger data arrives.</summary>
        private static string Curl(TriadPlayer p)
        {
            Transform bone = p.HasBody ? p.dresser.Bone("RightHandIndex2") : null;
            return bone != null ? Num(Quaternion.Angle(Quaternion.identity, bone.localRotation)) : "-";
        }

        /// <summary>Saves what the user sees.</summary>
        private void TakePicture()
        {
            Camera view = rig.ViewCamera;
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 8 };
            view.targetTexture = target;
            view.Render();
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(options.Picture, image.EncodeToPNG());
            view.targetTexture = null;
            RenderTexture.active = null;
            Destroy(image);
            target.Release();
            options.Picture = null;
        }

        private void Line(string kind, string text) =>
            report.Append(Num(Time.realtimeSinceStartup)).Append('\t').Append(Num(SessionClock.Now)).Append('\t').Append(kind).Append('\t').Append(text).Append('\n');

        private static string Num(double value) => value.ToString("0.000", CultureInfo.InvariantCulture);

        private void Write()
        {
            if (!string.IsNullOrEmpty(options.Report)) File.WriteAllText(options.Report, report.ToString());
        }
    }
}
