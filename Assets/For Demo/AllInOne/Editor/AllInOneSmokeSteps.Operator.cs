using System;
using System.Collections;
using System.IO;
using System.Linq;
using DemoKit;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>Operator, recording, leaving, and a project without a key.</summary>
    internal static partial class AllInOneSmokeSteps
    {
        /// <summary>One person alone who chose operator steps.</summary>
        private static IEnumerator AloneWithOperatorSteps()
        {
            yield return Join(TriadRole.Follower, Experience.FullSession, Pace.StudyTiming, 24, Director.Operator);
            yield return Seconds(1.5f);
            Check(session.IsWaiting && ShowsText(hud.Bar, "Waiting for an operator"), "the bar says that there is no operator");
            Check(!director.CanPressReady, "Ready belongs to automatic sessions");
            menu.Toggle();
            yield return Seconds(0.4f);
            Click("menu/operator", "the operator panel in the menu");
            yield return Seconds(0.5f);
            Check(steering.IsMenu && steering.Panel.IsShown, "the user steers alone");
            Sound(steering.Panel);
            Click("op/start", "Start");
            yield return Until(() => session.Step == 1, 2f, "step 1");
            Click("op/step.8", "go to step 8");
            yield return Seconds(0.5f);
            Check(ShowsText(hud.Bar, "Read the board.") && !ShowsText(hud.Bar, "Press Ready"), "no word of Ready when an operator advances the steps");
            Click("op/step.5", "go to step 5");
            yield return Until(() => session.Step == 5, 2f, "step 5");
            Click("op/leave", "close the operator panel");
            yield return Seconds(0.3f);
            SessionClock.AdvanceForTest(session.Script.Duration(5, Pace.StudyTiming) + 5.0);
            yield return Seconds(0.8f);
            Check(session.Step == 5 && ShowsText(hud.Bar, "Waiting for an operator"), "without an operator the step stays");
            double start = session.StepStartTime;
            Click("bar/auto", "switch to automatic in the middle");
            yield return Seconds(1.5f);
            Check(session.Director == Director.Automatic && session.Step == 5 && session.StepStartTime > start, "the response time starts again");
            yield return Until(() => session.Step == 6, 6f, "and then the session goes on");
            yield return Leave();
        }

        private static IEnumerator OperatorMode()
        {
            LocalChoice.Pace = Pace.StudyTiming;
            app.Join(JoinMode.OperatorSolo);
            yield return Until(() => app.IsOperator && Roster.All.Count == 4, 5f, "joining as operator");
            yield return Until(() => Roster.All.Where(p => p.HasBody).All(p => p.dresser.CurrentId != null), 8f, "three simulated people");
            yield return Seconds(4f);
            Check(Roster.Local.IsOperator && !Roster.Local.HasBody && Roster.Local.AvatarId == -1, "an operator has no body");
            Check(session.IsWaiting && session.Director == Director.Operator, "the room waits for the operator");
            yield return Shot("operator_waiting");
            DemoPanel panel = steering.Panel;
            Sound(panel);
            Has("op", "start", "next", "repeat", "prev", "pause", "skip", "restart", "step.1", "step.22", "director.automatic", "director.operator", "pace.study-timing",
                "pace.quick-preview", "seed.minus", "seed.plus", "seed-random", "narration", "talk", "record", "camera", "free", "panel-move", "leave");
            Click("op/seed.plus", "draw");
            Check(session.VariantSeed == 0, "the draw can be set");
            Click("op/seed-random", "random draw");
            Check(session.VariantSeed == -1, "and be left to chance");
            yield return Seconds(1f);
            Check(session.IsWaiting, "simulated people do not start the session");
            Click("op/start", "Start");
            yield return Until(() => session.Step == 1, 2f, "step 1");
            yield return Seconds(1f);
            Check(!DemoUi.Find("op/next").Interactable && !session.Next(), "Next waits for the narration");
            SessionClock.AdvanceForTest(60.0);
            yield return Seconds(1.2f);
            Check(session.Step == 1, "an operator session does not advance by itself");
            Check(ShowsText(panel, "press Next"), "the panel says when the response time is over");
            Click("op/next", "Next");
            yield return Until(() => session.Step == 2, 2f, "step 2");
            yield return Seconds(0.4f);
            Click("op/prev", "Back");
            yield return Until(() => session.Step == 1, 2f, "back in step 1");
            Click("op/repeat", "Repeat");
            Click("op/step.11", "go to a step");
            yield return Until(() => session.Step == 11, 2f, "step 11");
            Click("op/seed-random", "a new draw in a running session");
            Check(session.VariantSeed >= 0, "boards always have a draw");
            SessionClock.AdvanceForTest(8.0);
            yield return Seconds(1.2f);
            yield return Shot("operator_step");
            Sound(panel);
            Click("op/pause", "Pause");
            yield return Seconds(0.3f);
            Check(session.Paused && !DemoUi.Find("op/skip").Interactable, "paused");
            Click("op/pause", "Resume");
            yield return Seconds(0.3f);
            Click("op/skip", "Skip narration");
            yield return Seconds(0.2f);
            Check(session.Step == 11 && !session.IsNarrationPlaying, "the narration is skipped, the step stays");
            Click("op/narration", "narration off");
            Check(!presenter.NarrationOn, "narration is muted here");
            Click("op/narration", "narration on");

            Click("op/step.19", "go to the negotiation");
            yield return Until(() => session.Step == 19, 2f, "step 19");
            SessionClock.AdvanceForTest(Clip(19) + 245.0);
            yield return Seconds(1f);
            Check(ShowsText(panel, "One minute left"), "the panel reminds of the last minute");
            Click("op/director.automatic", "automatic");
            yield return Seconds(1.2f);
            Check(session.Step == 19 && session.Director == Director.Automatic, "the response time starts again");
            Click("op/director.operator", "operator again");

            SessionClock.AdvanceForTest(30.0);
            operatorView.Current = OperatorCamera.View.Top;
            yield return Seconds(0.8f);
            yield return Shot("operator_top_view");
            operatorView.Current = OperatorCamera.View.Follower;
            yield return Seconds(0.5f);
            yield return Shot("operator_seat_view");
            Click("op/camera", "camera");
            Click("op/restart", "Restart");
            yield return Until(() => session.IsWaiting && session.VariantSeed < 0, 2f, "waiting room after a restart");
            Click("op/free", "free play");
            yield return Until(() => session.Experience == Experience.FreePlay, 2f, "free play");
            operatorView.Current = OperatorCamera.View.Orbit;
            yield return Seconds(0.4f);
            Click("op/link-open", "link panel");
            yield return Seconds(0.5f);
            Click("link/topology.broadcast", "the operator changes the link");
            yield return Seconds(4f);
            yield return Shot("operator_free_play");
            Check(session.FreePlayLink.topology == LinkTopology.Broadcast, "the link changes for everybody");
            Click("op/link-open", "link panel closed");
            Click("op/leave", "Leave");
            yield return Until(() => app.Current == AllInOneApp.State.Lobby && Roster.All.Count == 0, 5f, "leaving as operator");
            yield return Seconds(0.3f);
        }

        private static IEnumerator Recording()
        {
            app.Join(JoinMode.OperatorSolo);
            yield return Until(() => app.IsOperator && Roster.All.Count == 4, 5f, "joining as operator");
            Check(!movementLog.IsRecording, "recording is off after a join");
            yield return Until(() => DemoUi.IsVisible("op/record"), 3f, "the record switch is there");
            Click("op/record", "record");
            yield return Seconds(2f);
            Check(session.Recording, "everybody is told");
            Click("op/record", "stop");
            yield return Seconds(0.2f);
            Check(!session.Recording && !movementLog.IsRecording, "the recording has ended");
            string[] files = Directory.Exists(movementLog.FullFolder) ? Directory.GetFiles(movementLog.FullFolder, "*.csv") : Array.Empty<string>();
            Check(files.Length == 2 && files.All(f => Path.GetFileName(f).StartsWith("Simulated_", StringComparison.Ordinal)), "two files, marked as simulated");
            CheckFile(files.FirstOrDefault(f => f.Contains("SystemTrackingData")), MovementLog.MovementHeader);
            CheckFile(files.FirstOrDefault(f => f.Contains("ViewAngleData")), MovementLog.ViewHeader);
            yield return Leave();
        }

        private static void CheckFile(string file, string header)
        {
            if (file == null) return;
            string[] lines = File.ReadAllLines(file);
            Check(lines[0] == header && lines.Length > 80 && lines.Length < 125, $"{lines.Length - 1} rows in two seconds");
            Check(lines.Skip(1).All(l => l.Split(',').Length == header.Split(',').Length), "every row has all columns");
        }

        private static IEnumerator LeaveAndReturn()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return Join(TriadRoles.Seats[i], i == 1 ? Experience.FullSession : Experience.FreePlay, Pace.QuickPreview, i * 7);
                if (i == 1)
                {
                    yield return StartSession();
                    yield return GoTo(8, 0.6f);
                }
                yield return Leave();
                yield return Seconds(0.8f);
                Check(Object.FindObjectsOfType<TriadPlayer>().Length == 0, "nobody is left in the scene");
                Check(boards.Shown.Count == 0 && !presenter.Narration.isPlaying, "no boards and no narration are left");
                Check(!hud.Bar.IsShown && !side.Panel.IsShown && !link.Panel.IsShown, "no panels are left");
                Check(app.StartPanel.Panel.IsShown, "the start panel is back");
                Near(Vector3.Distance(rig.SeatRoot.position, SeatMap.Lobby.position), 0f, 0.01f, "the user is back in the lobby");
                Check(session.Experience == Experience.Unset && SessionClock.Now == 0.0, "the session is forgotten");
            }

            // Leaving and joining without a pause.
            yield return Join(TriadRole.Leader, Experience.FreePlay);
            app.Leave();
            yield return Join(TriadRole.Follower, Experience.FreePlay);
            Check(Roster.All.Count(p => p.IsLocal) == 1, "one body after joining again at once");

            // A connection that ends by itself.
            app.Room.Realtime.Disconnect();
            yield return Until(() => app.Current == AllInOneApp.State.Lobby, 3f, "a lost connection leads to the lobby");
            yield return Seconds(0.5f);
            Check(app.StartPanel.StatusText.Contains("Connection lost"), "the panel says so");
            Click("start/reconnect", "Reconnect");
            yield return Until(() => Roster.Local != null && Roster.Local.Role == TriadRole.Follower, 5f, "back on the same seat");
            yield return Leave();
        }

        private static IEnumerator KeyHandling()
        {
            Check(!app.Room.HasKey, "a blank key is recognised");
            DemoUi.Get<DemoPages>("start/pages").Go("join");
            app.StartPanel.ShowLobby();
            yield return Seconds(0.4f);
            Check(!DemoUi.Find("start/join.online").Interactable && !DemoUi.Find("start/join.operator").Interactable, "online rooms are locked without a key");
            Check(app.StartPanel.StatusText == StartPanel.NoKeyText, "the panel says why");
            Sound(app.StartPanel.Panel);
            yield return Shot("start_4_join_no_key");
            Click("start/join.solo", "solo works without a key");
            yield return Until(() => app.Current == AllInOneApp.State.InRoom, 5f, "solo room");
            Check(app.Room.IsOffline && app.Room.Realtime.clientID == 0, "the room is offline");
            yield return Leave();
        }
    }
}
