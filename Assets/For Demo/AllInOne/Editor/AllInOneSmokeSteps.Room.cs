using System.Collections;
using System.Linq;
using DemoKit;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SocialLeading.AllInOne.Editor
{
    /// <summary>Solo rooms, free play, links, and changes inside a room.</summary>
    internal static partial class AllInOneSmokeSteps
    {
        private const float RampAndFilter = 2.5f;

        private static IEnumerator SoloSeats()
        {
            foreach (TriadRole role in new[] { TriadRole.Leader, TriadRole.Follower, TriadRole.Observer, TriadRole.None })
            {
                yield return Join(role, Experience.FreePlay, Pace.StudyTiming, 19);
                yield return Seconds(1f);
                TriadPlayer me = Roster.Local;
                Pose seat = SeatMap.Seat(me.Role);
                string name = role == TriadRole.None ? "random" : role.ToString();
                Near(Vector3.Distance(me.transform.position, seat.position), 0f, 0.01f, name + " seat position");
                Near(Quaternion.Angle(me.transform.rotation, seat.rotation), 0f, 1f, name + " seat rotation");
                Near(rig.ViewCamera.transform.position.y - seat.position.y, SeatMap.EyeHeight, 0.01f, name + " eye height");
                Check(Roster.All.Count(p => p.IsLocal) == 1 && Roster.All.Count(p => p.IsPartner) == 2, name + " has two partners");
                Check(Roster.All.Select(p => p.Role).Distinct().Count() == 3, name + ": three different roles");
                Check(Roster.All.Select(p => p.AvatarId).Distinct().Count() == 3, name + ": three different avatars");
                Check(me.dresser.CurrentId == Catalog.items[me.AvatarId].id && me.AvatarId == 19, name + " wears what the network says");
                Check(!PlayerStateSync.Local.Voice.enabled, "the microphone stays closed in solo mode");
                foreach (TriadPlayer p in Roster.All)
                {
                    Check(p.dresser.Slots.Values.Any(s => s.enabled), p.Role + " is visible");
                    Near(Vector3.Distance(p.dresser.Bone("Head").position, p.headModulated.position), 0f, 0.005f, p.Role + " body follows the head");
                    Near(Vector3.Distance(p.dresser.Bone("LeftHand").position, p.leftModulated.position), 0f, 0.09f, p.Role + " body follows the hand");
                    Check(Vector3.Dot(p.transform.forward, -p.transform.position.normalized) > 0.99f, p.Role + " faces the centre");
                    foreach (IKFootSolver foot in p.GetComponentsInChildren<IKFootSolver>())
                        Near(foot.transform.position.y, SeatMap.FloorHeight + foot.footYPosOffset, 0.15f, p.Role + " stands on the floor");
                }
                menu.OnLeft();
                yield return Seconds(0.4f);
                if (role == TriadRole.Leader) yield return Shot("solo_leader");
                yield return Leave();
            }
        }

        private static IEnumerator Links()
        {
            yield return Join(TriadRole.Follower, Experience.FreePlay, Pace.StudyTiming, 12);
            yield return Until(() => link.Panel.IsShown, 3f, "the link panel is open in free play");
            yield return Seconds(0.5f);
            Sound(link.Panel);
            Has("link", "on", "topology.one-link", "topology.broadcast", "topology.chain", "topology.ring", "topology.off", "hands.off", "hands.blend", "hands.superimpose",
                "ratio.minus", "ratio.plus", "smooth.minus", "smooth.plus", "position.off", "position.superimpose", "position.blend", "posratio.minus", "posratio.plus", "more",
                "which.both", "which.left", "which.right", "axisx.minus", "axisy.plus", "axisz.minus", "mirror", "markers", "reset", "close");
            TriadPlayer me = Roster.Local, leader = Roster.ByRole(TriadRole.Leader), observer = Roster.ByRole(TriadRole.Observer);

            foreach (SimulatedPartner p in partners.Partners.Values) p.Override = StillPose();
            partners.Partners[TriadRole.Leader].Override = RaisedPose();
            yield return Seconds(RampAndFilter);
            CheckBlend(me, leader, 0.3f, "one link, 30 percent");
            CheckOwn(observer, "one link leaves the Observer alone");
            CheckOwn(leader, "one link leaves the Leader alone");
            yield return Seconds(2f);
            yield return Shot("freeplay_link_panel");
            yield return ShotFrom("freeplay_side_view", new Vector3(3.1f, 1.75f, -1.2f), new Vector3(-0.7f, 1.0f, 0.2f), 52f);

            var jumps = new JumpMonitor(1f / FrameRate);
            runner.StartCoroutine(jumps.Run());
            DemoUi.AnyClicked += (element, pointer) => jumps.Event = element.Path;
            yield return SetRatio(1f, 1.5f);
            CheckBlend(me, leader, 1f, "100 percent");
            yield return SetRatio(0.3f, 1.5f);
            yield return SetTopology("broadcast", LinkTopology.Broadcast);
            CheckBlend(observer, leader, 0.3f, "broadcast reaches the Observer");
            Motion(DemoDesktopRig.Motion.RaiseBoth);
            jumps.Pause = true;
            yield return SetTopology("chain", LinkTopology.Chain);
            CheckBlend(observer, me, 0.3f, "chain: the raw Follower moves the Observer");
            Motion(DemoDesktopRig.Motion.Idle);
            yield return Seconds(1.5f);
            jumps.Pause = false;
            yield return SetTopology("ring", LinkTopology.Ring);
            CheckBlend(leader, observer, 0.3f, "ring: the Observer moves the Leader");
            yield return SetTopology("off", LinkTopology.Off);
            foreach (TriadPlayer p in Roster.All) CheckOwn(p, "off: own movement of the " + p.Role);
            yield return SetTopology("one-link", LinkTopology.OneLink);
            Click("link/on", "link off");
            yield return Seconds(1.2f);
            CheckOwn(me, "link switched off");
            Click("link/on", "link on");
            yield return Seconds(RampAndFilter);

            Click("link/more", "second page");
            yield return Seconds(0.4f);
            Sound(link.Panel);
            yield return Shot("freeplay_link_more");
            DemoUi.SetValue("link/axisx", 0f);
            DemoUi.SetValue("link/axisz", 0f);
            yield return Seconds(1.5f);
            Vector3 offset = me.leftModulated.localPosition - me.leftHand.localPosition;
            Check(offset.y > 0.2f && Mathf.Abs(offset.x) < 0.01f && Mathf.Abs(offset.z) < 0.01f, $"only the vertical part is linked ({offset:0.000})");
            DemoUi.SetValue("link/axisx", 1f);
            DemoUi.SetValue("link/axisz", 1f);
            Click("link/which.left", "left hand only");
            yield return Seconds(RampAndFilter);
            CheckBlend(me, leader, 0.3f, "left hand only: left");
            Near(Vector3.Distance(me.rightModulated.localPosition, me.rightHand.localPosition), 0f, 0.001f, "left hand only: right");
            Click("link/which.both", "both hands");
            jumps.Pause = true;
            BodyPose leftRaised = StillPose();
            leftRaised.left = BodyGestures.Raised(-1f);
            partners.Partners[TriadRole.Leader].Override = leftRaised;
            yield return Seconds(RampAndFilter);
            jumps.Pause = false;
            Click("link/mirror", "mirror");
            yield return Seconds(RampAndFilter);
            Check(me.rightModulated.localPosition.y - me.rightHand.localPosition.y > 0.2f && Mathf.Abs(me.leftModulated.localPosition.y - me.leftHand.localPosition.y) < 0.05f,
                "mirror: the left hand of the Leader moves the right hand");
            Click("link/mirror", "mirror off");
            Click("link/markers", "markers");
            yield return Seconds(1f);
            Check(GameObject.Find("Raw Hand 1") != null && GameObject.Find("Raw Hand 3") == null, "markers of the one who is moved");
            Click("link/markers", "markers off");
            Click("link/more", "first page");
            yield return Seconds(RampAndFilter);

            DemoUi.SetValue("link/smooth", 0f);
            yield return Seconds(0.5f);
            CheckBlend(me, leader, 0.3f, "no smoothing, no lag");
            DemoUi.SetValue("link/smooth", 0.2f);
            Click("link/hands.superimpose", "superimpose");
            yield return Seconds(RampAndFilter);
            Check(me.GetComponentsInChildren<HandAddedFollowSystem>(true).All(m => m.enabled) && me.GetComponentsInChildren<HandMixedFollowSystem>(true).All(m => !m.enabled), "superimpose uses one modulator per hand");
            Check(!DemoUi.Find("link/smooth.plus").Interactable, "smoothing belongs to Blend");
            Check(jumps.Worst <= 0.026f, $"no hand jumps at a switch (worst {jumps.Worst * 100f:0.0} cm per frame, {jumps.Where})");

            jumps.Pause = true;
            partners.Partners[TriadRole.Leader].Override = RaisedPose();
            yield return Seconds(1.5f);
            float added = me.rightModulated.localPosition.y - me.rightHand.localPosition.y;
            Check(added > 0.15f, $"superimpose adds the movement of the Leader ({added:0.00} m)");
            jumps.Pause = false;
            Click("link/hands.blend", "blend");
            yield return Seconds(RampAndFilter);
            Check(jumps.Worst <= 0.026f, $"no hand jumps after superimpose (worst {jumps.Worst * 100f:0.0} cm per frame, {jumps.Where})");
            CheckBlend(me, leader, 0.3f, "blend after superimpose");
            Click("link/hands.off", "hands off");
            yield return Seconds(1.2f);
            CheckOwn(me, "hands off");
            jumps.Stop = true;
            Click("link/reset", "reset");
            yield return null;
            Check(session.FreePlayLink.Equals(LinkSettings.Study), "reset gives the original link");
            yield return Leave();
        }

        private static IEnumerator PositionChannel()
        {
            yield return Join(TriadRole.Follower, Experience.FreePlay, Pace.StudyTiming, 12);
            TriadPlayer me = Roster.Local;
            SimulatedPartner leader = partners.Partners[TriadRole.Leader];
            foreach (SimulatedPartner p in partners.Partners.Values) p.Override = StillPose();
            yield return Seconds(1.2f);
            Click("link/position.superimpose", "position channel");
            yield return Seconds(1.2f);
            yield return Walk(leader, 0f, 0.3f);
            Vector3 shift = Shift(me);
            Near(shift.z, 0.09f, 0.01f, "the displayed head moves by 30 percent");
            Near(Vector3.Distance(rig.ViewShift, rig.SeatRoot.TransformVector(shift)), 0f, 0.01f, "the view moves with it");
            Near(Vector3.Distance(rig.FeedHead.position, rig.Desktop.Head.position), 0f, 0.001f, "the raw pose does not");
            Click("link/position.off", "position off");
            yield return Seconds(2.5f);
            Check(Shift(me).magnitude < 0.005f && rig.ViewShift.magnitude < 0.005f, "the offset fades");
            yield return Seconds(1f);
            Check(Shift(me).magnitude < 0.005f, "and stays away");
            Click("link/position.superimpose", "position channel again");
            float worst = 0f;
            Vector3 before = Shift(me);
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                worst = Mathf.Max(worst, (Shift(me) - before).magnitude);
                before = Shift(me);
            }
            Check(worst < 0.02f, $"no jump when the channel comes back ({worst * 100f:0.0} cm)");

            // A recentre of the Leader moves the head in one frame. It is not added.
            leader.enabled = false;
            leader.Player.head.localPosition += new Vector3(0f, 0f, 0.8f);
            yield return Seconds(0.3f);
            Near(Vector3.Distance(Shift(me), before), 0f, 0.01f, "a jump of the Leader is ignored");
            leader.enabled = true;
            leader.Override = StillPose();
            Click("link/position.blend", "position blend");
            yield return Seconds(3f);
            yield return Walk(leader, 0f, 0.4f);
            Near(Shift(me).z, 0.12f, 0.02f, "blend takes 30 percent of the place of the Leader");
            yield return Leave();
            Near(rig.ViewShift.magnitude, 0f, 0.001f, "the view is free after leaving");
        }

        private static IEnumerator Walk(SimulatedPartner partner, float from, float to)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                partner.Override = StandAt(Mathf.Lerp(from, to, t));
                yield return null;
            }
            partner.Override = StandAt(to);
            yield return Seconds(0.8f);
        }

        private static Vector3 Shift(TriadPlayer p) => p.headModulated.localPosition - p.head.localPosition;

        private static IEnumerator SetRatio(float value, float seconds)
        {
            DemoUi.SetValue("link/ratio", value);
            Near(session.FreePlayLink.handRatio, value, 0.001f, "the ratio reaches the session");
            yield return Seconds(seconds);
        }

        private static IEnumerator SetTopology(string id, LinkTopology topology)
        {
            Click("link/topology." + id, "topology " + id);
            yield return Seconds(RampAndFilter);
            Check(session.FreePlayLink.topology == topology, "topology " + topology);
        }

        private static BodyPose StillPose() => new BodyPose
        {
            headPosition = new Vector3(0f, SeatMap.EyeHeight, 0f) + LocalRig.HeadOffset,
            headRotation = Quaternion.identity,
            left = BodyGestures.Rest(-1f, 0f),
            right = BodyGestures.Rest(1f, 0f),
        };

        private static BodyPose RaisedPose()
        {
            BodyPose pose = StillPose();
            pose.left = BodyGestures.Raised(-1f);
            pose.right = BodyGestures.Raised(1f);
            return pose;
        }

        private static BodyPose StandAt(float forward)
        {
            BodyPose pose = StillPose();
            pose.stand = new Vector3(0f, 0f, forward);
            return pose;
        }

        /// <summary>Compares a displayed hand with the published formula.</summary>
        private static void CheckBlend(TriadPlayer target, TriadPlayer source, float ratio, string what)
        {
            Vector3 own = target.leftHand.localPosition - target.head.localPosition;
            Vector3 other = source.leftHand.localPosition - source.head.localPosition;
            Vector3 from = source.head.localRotation * Vector3.forward, to = target.headModulated.localRotation * Vector3.forward;
            from.y = to.y = 0f;
            Quaternion yaw = Quaternion.AngleAxis(Vector3.SignedAngle(from, to, Vector3.up), Vector3.up);
            Vector3 expected = target.headModulated.localPosition + Vector3.Lerp(own, yaw * other, ratio);
            Near(Vector3.Distance(target.leftModulated.localPosition, expected), 0f, 0.01f, what);
            Check(Vector3.Distance(own, other) > 0.2f, what + ": the hands differ");
        }

        private static void CheckOwn(TriadPlayer p, string what) =>
            Near(Vector3.Distance(p.leftModulated.localPosition, p.leftHand.localPosition), 0f, 0.001f, what);

        /// <summary>Largest step of a displayed hand against its raw hand within one frame.</summary>
        private sealed class JumpMonitor
        {
            private readonly float frame;

            public JumpMonitor(float frame) => this.frame = frame;

            public float Worst { get; private set; }

            /// <summary>Which hand it was, and what had happened before.</summary>
            public string Where { get; private set; } = string.Empty;

            public string Event { get; set; } = string.Empty;

            /// <summary>Measures only this person. None = everybody.</summary>
            public TriadRole Only { get; set; }

            public bool Pause { get; set; }

            public bool Stop { get; set; }

            public IEnumerator Run()
            {
                var before = new Vector3[6];
                bool known = false;
                while (!Stop)
                {
                    yield return null;
                    int n = 0;
                    foreach (TriadPlayer p in Roster.All.Where(p => p.HasBody).Take(3))
                    {
                        Measure(ref before[n++], p.leftModulated.localPosition - p.leftHand.localPosition, known, p.Role + " left");
                        Measure(ref before[n++], p.rightModulated.localPosition - p.rightHand.localPosition, known, p.Role + " right");
                    }
                    known = !Pause;
                }
            }

            private void Measure(ref Vector3 before, Vector3 now, bool known, string hand)
            {
                float step = (now - before).magnitude;
                before = now;
                if (!known || Pause || Time.deltaTime > frame * 1.5f || step <= Worst) return;
                if (Only != TriadRole.None && !hand.StartsWith(Only.ToString(), System.StringComparison.Ordinal)) return;
                Worst = step;
                Where = hand + " after '" + Event + "'";
            }
        }

        /// <summary>A held controller closes the fingers, a tracked hand moves the fingertip that presses panels.</summary>
        private static IEnumerator OwnFingers(TriadPlayer me)
        {
            Transform joint = me.dresser.Bone("RightHandIndex2");
            Quaternion open = joint.localRotation;
            rig.RightFingers.Simulated = FingerState.Controller;
            rig.RightFingers.SimulatedCurl = 1f;
            yield return Seconds(1f);
            Check(me.fingers.RightState == FingerState.Controller && me.fingers.LeftState == FingerState.Untracked, "one hand holds a controller");
            Check(Quaternion.Angle(open, joint.localRotation) > 40f, "the trigger closes the fingers");
            rig.RightFingers.Simulated = FingerState.Tracked;
            yield return Seconds(0.2f);
            Near(Vector3.Distance(GameObject.Find("Right Fingertip").transform.position, me.dresser.Bone("RightHandIndex4").position), 0f, 0.002f, "the displayed fingertip presses panels");
            rig.RightFingers.Simulated = null;
            yield return Seconds(1f);
            Check(Quaternion.Angle(open, joint.localRotation) < 2f && GameObject.Find("Right Fingertip") == null, "a lost hand comes to rest");
        }

        private static IEnumerator InsideTheRoom()
        {
            yield return Join(TriadRole.Leader, Experience.FreePlay, Pace.StudyTiming, 19);
            TriadPlayer me = Roster.Local;
            LinkSettings changed = LinkSettings.Study;
            changed.topology = LinkTopology.Ring;
            Check(session.SetLink(changed), "the link can be changed");

            yield return OwnFingers(me);

            menu.OnLeft();
            menu.OnEntered();
            yield return Seconds(0.3f);
            Click("bar/menu", "the menu");
            yield return Seconds(0.6f);
            Check(side.Panel.IsShown && !link.Panel.IsShown, "the menu takes the place of the link panel");
            Click("bar/menu", "the menu again");
            yield return Seconds(0.4f);
            Check(!side.Panel.IsShown && !link.Panel.IsShown, "and closes");
            menu.Toggle();
            yield return Seconds(0.6f);
            Sound(side.Panel);
            Has("menu", "link", "room", "operator", "recentre", "mute", "captions", "mirrors.on", "mirrors.own-wall", "mirrors.off", "labels", "answers-delete",
                "p1.idle", "p1.step", "p2.idle", "p2.step", "leave", "close");
            Click("menu/labels", "role names");
            Click("menu/p1.wave", "a partner waves");
            Click("menu/p2.raise", "a partner raises the hands");
            yield return Seconds(1.6f);
            yield return Shot("freeplay_menu");
            Check(partners.At(0).Gesture == PartnerGesture.Wave && partners.At(1).Gesture == PartnerGesture.RaiseHands, "every partner has its own movement");
            Click("menu/p1.talk", "a partner talks");
            var mouth = partners.At(0).GetComponentInChildren<MouthDriver>();
            float loudest = 0f;
            for (int i = 0; i < 20 * FrameRate && loudest < 0.3f; i++)
            {
                yield return null;
                loudest = Mathf.Max(loudest, mouth.Level);
            }
            Check(loudest >= 0.3f, "and opens the mouth");
            foreach (string mode in new[] { "own-wall", "off", "on" }) Click("menu/mirrors." + mode, "mirrors");
            Click("menu/recentre", "recentre");
            Click("menu/labels", "role names off");

            Click("menu/room", "room panel");
            yield return Seconds(0.6f);
            Sound(roomPanel.Panel);
            Has("roomset", "avatar.0", "avatar.41", "role.leader", "role.follower", "role.observer", "exp.free-play", "exp.full-session", "director.automatic",
                "director.operator", "pace.study-timing", "pace.quick-preview", "fill", "start", "close");
            DemoUi.Get<DemoScrollGrid>("roomset/avatar").Reveal("5");
            yield return Seconds(0.2f);
            Click("roomset/avatar.5", "another avatar");
            yield return Until(() => me.dresser.CurrentId == Catalog.items[5].id && me.AvatarId == 5, 5f, "the body changes in the room");
            yield return Seconds(0.4f);
            yield return Shot("freeplay_room_panel");
            Click("roomset/role.observer", "another role");
            yield return Until(() => Roster.Local.Role == TriadRole.Observer, 2f, "the role changes in the room");
            yield return Until(() => Roster.All.Count == 3 && Roster.All.Select(p => p.Role).Distinct().Count() == 3, 3f, "the partners take the other seats");
            Near(Vector3.Distance(rig.SeatRoot.position, SeatMap.Seat(TriadRole.Observer).position), 0f, 0.01f, "the user stands on the new seat");
            yield return Until(() => Roster.All.All(p => p.dresser.CurrentId != null), 5f, "the new partner is dressed");

            rig.Desktop.ThirdPerson = true;
            menu.OnLeft();
            menu.OnEntered();
            Motion(DemoDesktopRig.Motion.Wave);
            yield return Seconds(1.2f);
            menu.Toggle();
            yield return Seconds(0.4f);
            yield return Shot("freeplay_third_person", false);
            rig.Desktop.ThirdPerson = false;
            Motion(DemoDesktopRig.Motion.Idle);

            menu.ShowRoom();
            yield return Seconds(0.4f);
            Click("roomset/exp.full-session", "full session");
            yield return Seconds(0.4f);
            Check(session.IsWaiting, "the room waits for a session");
            Click("roomset/director.operator", "operator");
            Click("roomset/pace.quick-preview", "quick preview");
            yield return Seconds(0.4f);
            Check(session.Director == Director.Operator && session.Pace == Pace.QuickPreview, "director and pace change in the waiting room");
            menu.OnLeft();
            menu.OnEntered();
            yield return Seconds(0.3f);
            Click("bar/auto", "switch to automatic");
            yield return Seconds(0.3f);
            Click("bar/ready", "Ready");
            yield return Until(() => session.Step == 1, 4f, "the session starts");
            Check(session.ActiveLink.Equals(LinkSettings.Study), "a session uses the original link");
            yield return GoTo(23, 0.5f);
            Click("finish/stay", "free play");
            yield return Until(() => session.Experience == Experience.FreePlay, 2f, "free play after the session");
            Check(session.FreePlayLink.Equals(changed), "the link of before is back");
            yield return Seconds(0.5f);
            Check(hud.Bar.IsShown && !hud.Finish.IsShown, "the bar is back");
            Check(session.SetExperience(Experience.FullSession, Director.Automatic, Pace.QuickPreview), "another session after free play");
            yield return Seconds(2.5f);
            Check(session.IsWaiting && !Roster.Local.Ready, "the Ready of the session before does not count");
            session.ReturnToFreePlay();
            yield return Seconds(0.3f);
            menu.AskToLeave();
            yield return Seconds(0.3f);
            Click("leave-no", "stay");
            menu.AskToLeave();
            yield return Seconds(0.3f);
            Click("leave-yes", "leave");
            yield return Until(() => app.Current == AllInOneApp.State.Lobby, 3f, "leaving through the menu");
            yield return Seconds(0.3f);
        }
    }
}
