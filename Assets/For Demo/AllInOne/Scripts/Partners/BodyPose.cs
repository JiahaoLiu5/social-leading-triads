using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>A hand position with the directions of the fingers and of the back of the hand.</summary>
    public readonly struct HandGoal
    {
        public readonly Vector3 position;
        public readonly Quaternion rotation;

        public HandGoal(Vector3 position, Vector3 fingers, Vector3 back)
        {
            this.position = position;
            rotation = Quaternion.LookRotation(fingers, back);
        }

        private HandGoal(Vector3 position, Quaternion rotation)
        {
            this.position = position;
            this.rotation = rotation;
        }

        public static HandGoal Lerp(in HandGoal a, in HandGoal b, float t) =>
            new HandGoal(Vector3.Lerp(a.position, b.position, t), Quaternion.Slerp(a.rotation, b.rotation, t));
    }

    /// <summary>Pose of head and hands of a simulated body, in the space of its seat.</summary>
    public struct BodyPose
    {
        public Vector3 headPosition;
        public Quaternion headRotation;
        public HandGoal left;
        public HandGoal right;

        /// <summary>How far the body has stepped toward the room centre.</summary>
        public Vector3 stand;

        /// <summary>0 = open hands, 1 = fists.</summary>
        public float curl;

        /// <summary>0 = silent, 1 = loud.</summary>
        public float speech;
    }

    /// <summary>
    /// Gestures of simulated bodies: pure functions of time, so that every client computes the same movement without
    /// network traffic. Positions are relative to a person of 1.60 m eye height standing at the origin, facing +z.
    /// </summary>
    public static class BodyGestures
    {
        public static HandGoal Rest(float side, float t) => new HandGoal(
            new Vector3(side * 0.27f + 0.008f * Mathf.Sin(t * 0.9f + side), 0.90f + 0.010f * Mathf.Sin(t * 1.3f + side * 2f), 0.10f),
            new Vector3(-side * 0.06f, -1f, 0.22f), new Vector3(side, 0f, 0.15f));

        public static HandGoal Raised(float side) => new HandGoal(
            new Vector3(side * 0.30f, 1.84f, 0.16f), new Vector3(0f, 1f, 0.06f), new Vector3(0f, 0.06f, -1f));

        public static HandGoal Wave(float side, float t) => new HandGoal(
            new Vector3(side * 0.36f + 0.11f * Mathf.Sin(t * 7.5f), 1.60f, 0.28f),
            new Vector3(0.35f * Mathf.Sin(t * 7.5f), 1f, 0.1f), new Vector3(0f, 0.1f, -1f));

        public static HandGoal Reach(float side, float yaw) => Turned(
            new HandGoal(new Vector3(side * 0.10f, 1.15f, 0.45f), Vector3.forward, new Vector3(side, 0.1f, 0f)), yaw);

        public static HandGoal HighFive(float side) => new HandGoal(
            new Vector3(side * 0.18f, 1.58f, 0.40f), new Vector3(0f, 1f, 0.15f), new Vector3(0f, 0.15f, -1f));

        public static HandGoal Front(float side) => new HandGoal(
            new Vector3(side * 0.17f, 1.22f, 0.45f), new Vector3(0f, 0.1f, 1f), Vector3.up);

        public static HandGoal Clap(float side, float t)
        {
            float gap = 0.05f + 0.10f * Mathf.Abs(Mathf.Sin(t * 9f));
            return new HandGoal(new Vector3(side * gap, 1.20f, 0.34f), new Vector3(-side * 0.15f, 0.75f, 0.65f), new Vector3(side, 0.1f, 0f));
        }

        public static HandGoal Talk(float side, float t)
        {
            float a = 0.5f + 0.5f * Mathf.Sin(t * 1.7f + side * 0.8f), b = 0.5f + 0.5f * Mathf.Sin(t * 1.15f + side * 1.7f);
            return new HandGoal(
                new Vector3(side * (0.20f + 0.13f * a), 1.06f + 0.17f * b, 0.32f + 0.08f * a),
                new Vector3(side * 0.10f, 0.25f + 0.35f * b, 1f), new Vector3(side * 0.9f, 0.35f - 0.5f * a, 0f));
        }

        /// <summary>The index finger goes over a board in front of the body.</summary>
        public static HandGoal Touch(float side, float t)
        {
            float x = 0.10f * Mathf.Sin(Mathf.Floor(t / 1.2f) * 2.4f), y = 0.12f * Mathf.Sin(Mathf.Floor(t / 1.2f) * 1.7f);
            return new HandGoal(new Vector3(side * 0.12f + x, 1.36f + y, 0.42f), new Vector3(0f, 0.1f, 1f), Vector3.up);
        }

        /// <summary>0 outside, 1 inside, with smooth edges.</summary>
        public static float Pulse(float t, float from, float to, float edge = 0.7f)
        {
            float up = Mathf.Clamp01((t - from) / edge), down = Mathf.Clamp01((to - t) / edge);
            float x = Mathf.Min(up, down);
            return x * x * (3f - 2f * x);
        }

        private static HandGoal Turned(HandGoal goal, float yaw)
        {
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            return new HandGoal(q * goal.position, q * (goal.rotation * Vector3.forward), q * (goal.rotation * Vector3.up));
        }
    }
}
