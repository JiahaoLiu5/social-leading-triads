using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>Plays the part of a person who is not there: writes raw poses, fingers, and speech of a partner body.</summary>
    [DefaultExecutionOrder(-92)]
    [RequireComponent(typeof(TriadPlayer))]
    public sealed class SimulatedPartner : MonoBehaviour
    {
        private const int FirstClientId = 1000;
        private const float BlendSeconds = 0.8f;
        private const float VoteAfter = 2f;

        [SerializeField] private TriadPlayer player;
        [SerializeField] private MouthDriver mouth;

        private SharedSession session;
        private PlayerState state = PlayerState.Nobody;
        private BodyPose last;
        private float blend = 1f;
        private int lastRun = -1;
        private Experience lastExperience;
        private PartnerGesture lastGesture;

        public TriadPlayer Player => player;

        /// <summary>What the partner does in free play on this client.</summary>
        public PartnerGesture Gesture { get; set; }

        /// <summary>Replaces the movement in tests.</summary>
        public BodyPose? Override { get; set; }

        public void Begin(SharedSession shared, TriadRole role, int avatar)
        {
            session = shared;
            Pose seat = SeatMap.Seat(role);
            transform.SetPositionAndRotation(seat.position, seat.rotation);
            state.role = role;
            state.avatarId = avatar;
            state.ready = true;
            player.SetIdentity(FirstClientId + (int)role, false, true);
            player.Apply(state);
            Write(Current());
        }

        public void Wear(int avatar)
        {
            if (state.avatarId == avatar) return;
            state.avatarId = avatar;
            player.Apply(state);
        }

        private void Update()
        {
            if (session == null) return;
            // A change of step, experience, or gesture must not make the body jump.
            if (session.StepRun != lastRun || session.Experience != lastExperience || Gesture != lastGesture)
            {
                lastRun = session.StepRun;
                lastExperience = session.Experience;
                lastGesture = Gesture;
                blend = 0f;
            }
            blend = Mathf.MoveTowards(blend, 1f, Time.deltaTime / BlendSeconds);
            BodyPose pose = Override ?? Current();
            if (blend < 1f) pose = Mix(last, pose, blend * blend * (3f - 2f * blend));
            Write(pose);
            Vote();
        }

        private BodyPose Current()
        {
            int speakers = 0;
            foreach (TriadRole seat in TriadRoles.Seats) if (!Roster.IsTaken(seat)) speakers |= PartnerMotion.Bit(seat);
            if (session.IsNarrated) return PartnerMotion.Session(player.Role, session.Step, (float)session.Elapsed, session.Script, speakers);
            PartnerGesture gesture = session.Experience == Experience.FullSession ? PartnerGesture.Idle : Gesture;
            return PartnerMotion.FreePlay(player.Role, gesture, SessionClock.Now, speakers);
        }

        private void Write(in BodyPose pose)
        {
            last = pose;
            player.head.localPosition = pose.headPosition + pose.stand;
            player.head.localRotation = pose.headRotation;
            player.leftHand.localPosition = pose.left.position + pose.stand;
            player.leftHand.localRotation = pose.left.rotation;
            player.rightHand.localPosition = pose.right.position + pose.stand;
            player.rightHand.localRotation = pose.right.rotation;
            player.fingers.SetCurl(true, pose.curl);
            player.fingers.SetCurl(false, pose.curl);
            mouth.SimulatedLevel = pose.speech;
        }

        /// <summary>Partners raise the left hand when the group votes.</summary>
        private void Vote()
        {
            bool voting = session.IsNarrated && session.Script.Get(session.Step).done == DoneAction.HandRaised;
            HandVote vote = state.vote;
            if (voting && session.Elapsed > session.Script.Get(session.Step).ClipLength + VoteAfter) vote = HandVote.Left;
            else if (!voting && !session.IsFinished && session.Step != session.Script.Count) vote = HandVote.None;
            if (vote == state.vote) return;
            state.vote = vote;
            player.Apply(state);
        }

        private static BodyPose Mix(in BodyPose a, in BodyPose b, float t)
        {
            BodyPose pose = b;
            pose.headPosition = Vector3.Lerp(a.headPosition, b.headPosition, t);
            pose.headRotation = Quaternion.Slerp(a.headRotation, b.headRotation, t);
            pose.left = HandGoal.Lerp(a.left, b.left, t);
            pose.right = HandGoal.Lerp(a.right, b.right, t);
            pose.stand = Vector3.Lerp(a.stand, b.stand, t);
            return pose;
        }
    }
}
