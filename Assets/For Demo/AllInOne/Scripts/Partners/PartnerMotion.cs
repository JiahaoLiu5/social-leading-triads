using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>What simulated partners do in free play.</summary>
    public enum PartnerGesture { Idle = 0, Wave = 1, RaiseHands = 2, Talk = 3, Reach = 4, Step = 5 }

    /// <summary>
    /// Movement of a simulated partner as a function of role, step, and time. All clients get the same result.
    /// </summary>
    public static class PartnerMotion
    {
        private const float Near = 1.25f;
        private const float Mid = 0.8f;
        private const float AtBoard = 0.9f;
        private const float WalkSeconds = 2.5f;
        private const float NeighbourAngle = 30f;

        /// <summary>Movement in free play. Speakers has one bit for each simulated seat, the first one for the Leader.</summary>
        public static BodyPose FreePlay(TriadRole role, PartnerGesture gesture, double time, int speakers)
        {
            float phase = (int)role * 1.9f;
            // Room time is in seconds since 1970, too large for a float.
            float t = (float)(time % 3600.0) + phase;
            BodyPose pose = Stand(t, Vector3.zero);
            switch (gesture)
            {
                case PartnerGesture.Wave:
                    Right(ref pose, BodyGestures.Wave(1f, t), Cycle(t, 4.5f, 3.4f));
                    break;
                case PartnerGesture.RaiseHands:
                    Left(ref pose, BodyGestures.Raised(-1f), Cycle(t, 6f, 2.6f));
                    Right(ref pose, BodyGestures.Raised(1f), Cycle(t + 3f, 6f, 2.6f));
                    break;
                case PartnerGesture.Talk:
                    TalkInTurns(ref pose, role, t, (float)(time % 3600.0), 9f, speakers);
                    break;
                case PartnerGesture.Reach:
                    Right(ref pose, BodyGestures.Reach(1f, 0f), Cycle(t, 5f, 2.8f));
                    break;
                case PartnerGesture.Step:
                    Move(ref pose, new Vector3(0f, 0f, 0.4f * Cycle(t, 5f, 2.8f)));
                    break;
                default:
                    LookAround(ref pose, t);
                    break;
            }
            return pose;
        }

        /// <summary>Movement in a step of the full session.</summary>
        public static BodyPose Session(TriadRole role, int step, float elapsed, StudyScript script, int speakers)
        {
            float phase = (int)role * 1.9f;
            float t = elapsed + phase;
            float stand = Mathf.Lerp(Place(step - 1), Place(step), Ease((elapsed - WalkStart(step)) / WalkSeconds));
            BodyPose pose = Stand(t, new Vector3(0f, 0f, stand));
            float clip = step >= 1 && step <= script.Count ? script.Get(step).ClipLength : 0f;
            float inWindow = elapsed - clip;

            switch (step)
            {
                case 1:
                    Right(ref pose, BodyGestures.Wave(1f, t), BodyGestures.Pulse(elapsed, 6.4f + phase * 0.15f, 11.4f + phase * 0.15f));
                    break;
                case 2:
                    Right(ref pose, BodyGestures.Reach(1f, -NeighbourAngle), BodyGestures.Pulse(elapsed, 5f, 9f));
                    Right(ref pose, BodyGestures.Reach(1f, NeighbourAngle), BodyGestures.Pulse(elapsed, 9.5f, 13.5f));
                    Look(ref pose, -NeighbourAngle * BodyGestures.Pulse(elapsed, 5f, 9f) + NeighbourAngle * BodyGestures.Pulse(elapsed, 9.5f, 13.5f), 0f);
                    break;
                case 3:
                    Right(ref pose, BodyGestures.HighFive(1f), BodyGestures.Pulse(elapsed, 7.3f, 13.3f));
                    break;
                case 4:
                    if (inWindow > 0f) TalkInTurns(ref pose, role, t, inWindow, 15f, speakers);
                    break;
                case 5:
                    WarmUp(ref pose, elapsed, t);
                    break;
                case 6:
                    FreeMovement(ref pose, t);
                    break;
                case 8:
                case 11:
                case 18:
                    Look(ref pose, 2f * Mathf.Sin(t * 0.7f), 8f);
                    break;
                case 9:
                case 12:
                    if (inWindow > 0f) TalkInTurns(ref pose, role, t, inWindow, 20f, speakers);
                    break;
                case 10:
                    float clap = BodyGestures.Pulse(elapsed, 6.2f, 9.6f);
                    Left(ref pose, BodyGestures.Clap(-1f, t), clap);
                    Right(ref pose, BodyGestures.Clap(1f, t), clap);
                    break;
                case 13:
                case 14:
                case 15:
                    AnswerSurvey(ref pose, t, inWindow, script.Get(step).partnerDoneDelay);
                    break;
                case 16:
                    FreeMovement(ref pose, t);
                    break;
                case 17:
                    LookAround(ref pose, t);
                    Look(ref pose, 0f, 10f * Mathf.Max(0f, Mathf.Sin((elapsed - 47f) * 5f)) * BodyGestures.Pulse(elapsed, 47f, 49.5f));
                    break;
                case 19:
                case 20:
                    if (step == 20 || inWindow > 0f) TalkInTurns(ref pose, role, t, step == 20 ? elapsed : inWindow, 15f, speakers);
                    break;
                case 21:
                    Left(ref pose, BodyGestures.Raised(-1f), BodyGestures.Pulse(inWindow, 1.6f, 8f));
                    break;
                case 22:
                    Right(ref pose, BodyGestures.Wave(1f, t), BodyGestures.Pulse(elapsed, 8.5f, 15f));
                    break;
                default:
                    LookAround(ref pose, t);
                    break;
            }
            return pose;
        }

        // Cues ------------------------------------------------------------------------------------------------

        private static void WarmUp(ref BodyPose pose, float elapsed, float t)
        {
            float nod = BodyGestures.Pulse(elapsed, 13.8f, 17f);
            Look(ref pose, 0f, 14f * Mathf.Sin(t * 3f) * nod);
            float both = BodyGestures.Pulse(elapsed, 32.3f, 35.5f);
            float left = Mathf.Max(BodyGestures.Pulse(elapsed, 18.7f, 21.7f), both);
            float right = Mathf.Max(BodyGestures.Pulse(elapsed, 25.5f, 28.5f), both);
            Left(ref pose, BodyGestures.Raised(-1f), left);
            Right(ref pose, BodyGestures.Raised(1f), right);
            float front = BodyGestures.Pulse(elapsed, 39f, 46f);
            Left(ref pose, BodyGestures.Front(-1f), front);
            Right(ref pose, BodyGestures.Front(1f), front);
            pose.curl = BodyGestures.Pulse(elapsed, 41f, 42.8f, 0.4f);
        }

        private static void FreeMovement(ref BodyPose pose, float t)
        {
            Left(ref pose, BodyGestures.Raised(-1f), Cycle(t, 9f, 2.6f));
            Right(ref pose, BodyGestures.Raised(1f), Cycle(t + 4f, 9f, 2.6f));
            Move(ref pose, new Vector3(0f, 0f, 0.3f * Cycle(t + 6.5f, 9f, 2.4f)));
        }

        private static void AnswerSurvey(ref BodyPose pose, float t, float inWindow, float doneAfter)
        {
            if (inWindow < 0f) return;
            Look(ref pose, 0f, 8f * BodyGestures.Pulse(inWindow, 0f, doneAfter));
            Right(ref pose, BodyGestures.Touch(1f, t), BodyGestures.Pulse(inWindow, 0.5f, doneAfter));
            Left(ref pose, BodyGestures.Raised(-1f), BodyGestures.Pulse(inWindow, doneAfter, doneAfter + 3f));
        }

        /// <summary>The simulated seats take turns. People talk when they like.</summary>
        private static void TalkInTurns(ref BodyPose pose, TriadRole role, float t, float clock, float turn, int speakers)
        {
            TriadRole speaker = Speaker((int)(clock / turn), speakers);
            float within = clock % turn;
            float active = BodyGestures.Pulse(within, 0.4f, turn - 0.4f);
            if (speaker == role)
            {
                Left(ref pose, BodyGestures.Talk(-1f, t), active);
                Right(ref pose, BodyGestures.Talk(1f, t), active);
                float syllables = Mathf.Max(0f, Mathf.Sin(t * 11f) * 0.6f + Mathf.Sin(t * 17.3f + 1f) * 0.4f);
                float phrase = Mathf.Clamp01(Mathf.Sin(t * 0.9f) * 2.2f + 1.2f);
                pose.speech = active * syllables * phrase;
                Look(ref pose, NeighbourAngle * 0.8f * Mathf.Sin(t * 0.45f) * active, 0f);
                return;
            }
            float side = SeatMap.LeftNeighbour(role) == speaker ? -1f : 1f;
            float nod = Mathf.Max(0f, Mathf.Sin(t * 5f)) * Cycle(t, 6f, 1.6f);
            Look(ref pose, side * NeighbourAngle * 0.8f * active, 9f * nod);
        }

        private static TriadRole Speaker(int turn, int speakers)
        {
            int count = 0;
            foreach (TriadRole seat in TriadRoles.Seats) if ((speakers & Bit(seat)) != 0) count++;
            if (count == 0) return TriadRole.None;
            int index = turn % count;
            foreach (TriadRole seat in TriadRoles.Seats)
                if ((speakers & Bit(seat)) != 0 && index-- == 0) return seat;
            return TriadRole.None;
        }

        /// <summary>The bit of a seat in a set of speakers.</summary>
        public static int Bit(TriadRole seat) => 1 << ((int)seat - 1);

        private static void LookAround(ref BodyPose pose, float t) =>
            Look(ref pose, NeighbourAngle * 0.7f * (Cycle(t, 11f, 4f) - Cycle(t + 5.5f, 11f, 4f)), 0f);

        // Body ------------------------------------------------------------------------------------------------

        private static float Place(int step)
        {
            switch (step)
            {
                case 2:
                case 3: return Near;
                case 4:
                case 9:
                case 12:
                case 19:
                case 20:
                case 21:
                case 22: return Mid;
                case 13:
                case 14:
                case 15: return AtBoard;
                default: return 0f;
            }
        }

        private static float WalkStart(int step) => step == 2 ? 2.3f : 0.6f;

        private static BodyPose Stand(float t, Vector3 stand)
        {
            var pose = new BodyPose
            {
                headPosition = new Vector3(0.008f * Mathf.Sin(t * 0.8f), SeatMap.EyeHeight + 0.004f * Mathf.Sin(t * 1.6f), 0f) + LocalRig.HeadOffset,
                headRotation = Quaternion.Euler(2f * Mathf.Sin(t * 0.7f), 2.5f * Mathf.Sin(t * 0.5f), 0f),
                left = BodyGestures.Rest(-1f, t),
                right = BodyGestures.Rest(1f, t),
            };
            Move(ref pose, stand);
            return pose;
        }

        private static void Move(ref BodyPose pose, Vector3 offset) => pose.stand += offset;

        private static void Look(ref BodyPose pose, float yaw, float pitch) =>
            pose.headRotation = Quaternion.Euler(pitch, yaw, 0f) * pose.headRotation;

        private static void Left(ref BodyPose pose, in HandGoal goal, float weight) => pose.left = HandGoal.Lerp(pose.left, goal, weight);

        private static void Right(ref BodyPose pose, in HandGoal goal, float weight) => pose.right = HandGoal.Lerp(pose.right, goal, weight);

        private static float Cycle(float t, float period, float length) => BodyGestures.Pulse(Mathf.Repeat(t, period), 0f, length);

        private static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
