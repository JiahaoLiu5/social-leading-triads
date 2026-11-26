using System.Collections;
using System.Linq;
using DemoKit;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>What goes wrong in real rooms: lost connections, people who come and go, hasty hands, slow frames.</summary>
    internal static partial class AllInOneSmokeSteps
    {
        /// <summary>After a lost connection the old place is offered, and other choices are respected.</summary>
        private static IEnumerator ReturnAfterLoss()
        {
            yield return Join(TriadRole.Follower, Experience.FreePlay);
            yield return Lose();
            LocalChoice.WantedRole = TriadRole.Observer;
            Click("start/join.solo", "another choice instead of Reconnect");
            yield return Until(() => Roster.Local != null, 5f, "joining with another role");
            Check(Roster.Local.Role == TriadRole.Observer, "the new choice counts, not the old seat");
            yield return Leave();

            app.Join(JoinMode.OperatorSolo);
            yield return Until(() => app.IsOperator, 5f, "joining as operator");
            yield return Seconds(0.3f);
            yield return Lose();
            Click("start/reconnect", "Reconnect");
            yield return Until(() => app.Current == AllInOneApp.State.InRoom, 5f, "back in the room");
            Check(app.IsOperator && Object.FindObjectsOfType<TriadPlayer>().Count(p => p.IsLocal) == 1, "an operator comes back as operator");
            yield return Leave();
            Check(!DemoUi.IsVisible("start/reconnect"), "Reconnect is gone after leaving");
        }

        private static IEnumerator Lose()
        {
            app.Room.Realtime.Disconnect();
            yield return Until(() => app.Current == AllInOneApp.State.Lobby, 3f, "the connection is lost");
            yield return Seconds(0.5f);
            Check(DemoUi.IsVisible("start/reconnect"), "Reconnect is offered");
        }

        /// <summary>Authority that moves on, sources that leave, joining while somebody else leads.</summary>
        private static IEnumerator PeopleComeAndGo()
        {
            yield return Join(TriadRole.Follower, Experience.FreePlay, Pace.StudyTiming, 12);
            TriadPlayer me = Roster.Local;
            partners.Partners[TriadRole.Leader].Override = RaisedPose();
            yield return Seconds(RampAndFilter);
            var jumps = new JumpMonitor(1f / FrameRate) { Only = TriadRole.Follower };
            runner.StartCoroutine(jumps.Run());
            yield return Seconds(0.2f);
            float linked = me.leftModulated.localPosition.y - me.leftHand.localPosition.y;
            Check(linked > 0.2f, "the Leader moves the Follower");
            // The Leader leaves and somebody else takes the seat.
            partners.RemoveAll();
            yield return Seconds(RampAndFilter);
            jumps.Stop = true;
            Check(jumps.Worst <= 0.026f, $"a source that leaves fades (worst {jumps.Worst * 100f:0.0} cm per frame, {jumps.Where})");
            Check(me.applier.Source == Roster.ByRole(TriadRole.Leader), "the new Leader is the source");
            yield return Leave();

            yield return Join(TriadRole.Leader, Experience.FullSession);
            yield return StartSession();
            PlayerStateSync.Local.Player.SetIdentity(9, true, false);
            TriadPlayer first = Fake(2, TriadRole.Observer);
            yield return GoTo(2);
            Check(session.Authority == first && !session.IsLocalAuthority, "the lowest client id leads");
            SessionClock.AdvanceForTest(session.Script.Duration(2, Pace.StudyTiming) + 1.0);
            yield return Seconds(2f);
            Check(session.Step == 2, "nobody else advances the step");
            double start = session.StepStartTime;
            RemoveFakes();
            Check(session.IsLocalAuthority && session.StepStartTime == start, "the authority moves on, the step stays");
            yield return Seconds(0.5f);
            Check(session.Step == 2, "a new authority waits a moment");
            yield return Until(() => session.Step == 3, 2f, "and then goes on");

            // A person who is not done holds the step open and no longer does so after leaving.
            Fake(12, TriadRole.Observer);
            yield return GoTo(8);
            SessionClock.AdvanceForTest(Clip(8) + 15.0);
            yield return Seconds(0.3f);
            director.PressReady();
            yield return Seconds(1f);
            Check(session.Step == 8, "the step waits for everybody");
            RemoveFakes();
            yield return Until(() => session.Step == 9, 3f, "somebody who has left is not waited for");
            yield return Leave();
        }

        /// <summary>Double clicks and changes faster than avatars load.</summary>
        private static IEnumerator HastyInput()
        {
            DemoUi.Get<DemoPages>("start/pages").Go("join");
            yield return Seconds(0.3f);
            LocalChoice.WantedRole = TriadRole.Leader;
            LocalChoice.Experience = Experience.FreePlay;
            Click("start/join.solo", "join");
            DemoUi.Click("start/join.solo");
            DemoUi.Click("start/join.operator-solo");
            yield return Until(() => app.Current == AllInOneApp.State.InRoom, 5f, "joined");
            yield return Seconds(0.5f);
            Check(!app.IsOperator && Roster.All.Count(p => p.IsLocal) == 1, "two clicks give one body");

            menu.ShowRoom();
            yield return Seconds(0.4f);
            TriadPlayer me = Roster.Local;
            foreach (int avatar in new[] { 3, 36, 14, 3, 40 })
            {
                PlayerStateSync.Local.SetAvatar(avatar);
                yield return null;
            }
            yield return Until(() => me.dresser.CurrentId == Catalog.items[40].id, 6f, "the last avatar is worn");
            yield return Seconds(1f);
            Check(me.dresser.CurrentId == Catalog.items[40].id && me.AvatarId == 40, "and stays");
            int worn = Roster.ByRole(TriadRole.Observer).AvatarId;
            PlayerStateSync.Local.SetAvatar(worn);
            yield return Until(() => Roster.ByRole(TriadRole.Observer).AvatarId != worn && Roster.All.All(p => p.dresser.CurrentId == Catalog.items[p.AvatarId].id), 6f, "a partner never wears the avatar of a person");
            PlayerStateSync.Local.SetAvatar(40);
            yield return Until(() => Roster.ByRole(TriadRole.Observer).AvatarId == worn, 2f, "and goes back to its own");
            foreach (TriadRole seat in new[] { TriadRole.Observer, TriadRole.Follower, TriadRole.Observer })
            {
                DemoUi.Click("roomset/role." + seat.ToString().ToLowerInvariant());
                yield return null;
            }
            yield return Seconds(1f);
            Check(me.Role == TriadRole.Observer && Roster.All.Select(p => p.Role).Distinct().Count() == 3, "three people on three seats after quick changes");
            Near(Vector3.Distance(rig.SeatRoot.position, SeatMap.Seat(TriadRole.Observer).position), 0f, 0.01f, "the body is where the role says");

            // Pause from the menu, twice.
            session.SetExperience(Experience.FullSession, Director.Automatic, Pace.StudyTiming);
            yield return StartSession();
            menu.OnLeft();
            menu.OnEntered();
            menu.Toggle();
            yield return Seconds(0.5f);
            Sound(side.Panel);
            Click("menu/pause", "Pause in the menu");
            yield return Seconds(0.4f);
            Check(session.Paused && ShowsText(hud.Bar, "Paused"), "the session is paused");
            Check(!presenter.Narration.isPlaying, "the narration stops");
            Click("menu/pause", "Go on");
            yield return Seconds(0.4f);
            Check(!session.Paused, "the session goes on");
            menu.AskToLeave();
            yield return Seconds(0.3f);
            Click("leave-yes", "leave");
            DemoUi.Click("leave-yes");
            yield return Until(() => app.Current == AllInOneApp.State.Lobby, 3f, "left once");
            yield return Seconds(0.5f);
        }

        /// <summary>The same rules at ten frames per second.</summary>
        private static IEnumerator SlowFrames()
        {
            Time.captureFramerate = 10;
            yield return Join(TriadRole.Follower, Experience.FreePlay, Pace.StudyTiming, 12);
            TriadPlayer me = Roster.Local, leader = Roster.ByRole(TriadRole.Leader);
            foreach (SimulatedPartner p in partners.Partners.Values) p.Override = StillPose();
            partners.Partners[TriadRole.Leader].Override = RaisedPose();
            yield return Seconds(4f);
            CheckBlend(me, leader, 0.3f, "the link at ten frames per second");
            Check(session.SetExperience(Experience.FullSession, Director.Automatic, Pace.QuickPreview), "a session at ten frames per second");
            foreach (SimulatedPartner p in partners.Partners.Values) p.Override = null;
            yield return StartSession();
            for (int step = 1; step <= 3; step++)
            {
                yield return Until(() => session.Step == step, 30f, "step " + step + " at ten frames per second");
                Near((float)session.Elapsed, 0.1f, 0.35f, "it starts on time");
            }
            foreach (IKFootSolver foot in me.GetComponentsInChildren<IKFootSolver>())
                Near(foot.transform.position.y, SeatMap.FloorHeight + foot.footYPosOffset, 0.15f, "feet stay on the floor");
            yield return Leave();
            Time.captureFramerate = FrameRate;
            yield return Seconds(0.2f);
        }

        /// <summary>What a room costs: draw calls and triangles of one view, and managed memory per frame.</summary>
        private static IEnumerator Cost()
        {
            yield return Join(TriadRole.Leader, Experience.FreePlay);
            yield return Seconds(1.5f);
            yield return Shot("solo_view");
            Check(drawCalls > 0 && drawCalls <= 100 && triangles <= 180000, $"a view of three people takes {drawCalls} draw calls and {triangles} triangles");
            using (ProfilerRecorder memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 120))
            {
                yield return Seconds(1.5f);
                long sum = 0;
                for (int i = 0; i < memory.Count; i++) sum += memory.GetSample(i).Value;
                long mean = memory.Count > 0 ? sum / memory.Count : 0;
                Check(mean < 512, $"hardly any managed memory per frame ({mean} bytes)");
            }
            yield return Leave();
        }

        /// <summary>The scene can be loaded again, from inside a room, without leftovers.</summary>
        private static IEnumerator SceneReload()
        {
            yield return Join(TriadRole.Leader, Experience.FullSession);
            yield return StartSession();
            yield return GoTo(13, 0.6f);
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            yield return null;
            yield return null;
            yield return Until(() => AllInOneApp.Instance != null && AllInOneApp.Instance.Current == AllInOneApp.State.Lobby, 10f, "the lobby opens after loading the scene again");
            FindParts(AllInOneApp.Instance);
            UseTestKey(string.Empty);
            rig.Desktop.Rig.UserControl = false;
            yield return Seconds(1f);
            Check(Roster.All.Count == 0 && Object.FindObjectsOfType<TriadPlayer>().Length == 0, "nobody is left");
            Check(DemoInput.Pointers.Count == 1, $"one mouse pointer ({DemoInput.Pointers.Count})");
            Check(app.StartPanel.Panel.IsShown && boards.Shown.Count == 0, "only the start panel is there");
            yield return Join(TriadRole.Observer, Experience.FreePlay);
            Check(Roster.Local.Role == TriadRole.Observer, "joining works after loading the scene again");
            yield return Leave();
        }
    }
}
