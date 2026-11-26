using UnityEngine;
using UnityEngine.XR.Hands;

namespace SocialLeading.AllInOne
{
    public enum FingerState : byte { Untracked = 0, Tracked = 1, Controller = 2 }

    /// <summary>
    /// Packs the finger rotations of one hand into 77 bytes: a state byte and 19 joints as "smallest three" quaternions
    /// (2 bits for the largest component, 10 bits for each of the others).
    /// </summary>
    public static class FingerCodec
    {
        public const int JointCount = 19;
        public const int Size = 1 + JointCount * 4;

        private const float Range = 0.70710678f;
        private const float Scale = 1023f;

        /// <summary>The joints that are sent, with the bone names of the avatar rig (after the hand's prefix).</summary>
        public static readonly (XRHandJointID joint, string bone)[] Joints =
        {
            (XRHandJointID.ThumbMetacarpal, "Thumb1"), (XRHandJointID.ThumbProximal, "Thumb2"), (XRHandJointID.ThumbDistal, "Thumb3"),
            (XRHandJointID.IndexMetacarpal, "Index0"), (XRHandJointID.IndexProximal, "Index1"),
            (XRHandJointID.IndexIntermediate, "Index2"), (XRHandJointID.IndexDistal, "Index3"),
            (XRHandJointID.MiddleMetacarpal, "Middle0"), (XRHandJointID.MiddleProximal, "Middle1"),
            (XRHandJointID.MiddleIntermediate, "Middle2"), (XRHandJointID.MiddleDistal, "Middle3"),
            (XRHandJointID.RingMetacarpal, "Ring0"), (XRHandJointID.RingProximal, "Ring1"),
            (XRHandJointID.RingIntermediate, "Ring2"), (XRHandJointID.RingDistal, "Ring3"),
            (XRHandJointID.LittleMetacarpal, "Pinky0"), (XRHandJointID.LittleProximal, "Pinky1"),
            (XRHandJointID.LittleIntermediate, "Pinky2"), (XRHandJointID.LittleDistal, "Pinky3"),
        };

        /// <summary>True for the first joint of a finger, whose parent is the wrist.</summary>
        public static bool IsRoot(int index) => index == 0 || index >= 3 && (index - 3) % 4 == 0;

        public static void Write(byte[] target, FingerState state, Quaternion[] rotations)
        {
            target[0] = (byte)state;
            for (int i = 0; i < JointCount; i++)
            {
                uint packed = Pack(rotations[i]);
                int at = 1 + i * 4;
                target[at] = (byte)packed;
                target[at + 1] = (byte)(packed >> 8);
                target[at + 2] = (byte)(packed >> 16);
                target[at + 3] = (byte)(packed >> 24);
            }
        }

        /// <summary>Reads a hand. Returns Untracked for data that is missing or has the wrong size.</summary>
        public static FingerState Read(byte[] source, Quaternion[] rotations)
        {
            if (source == null || source.Length != Size) return FingerState.Untracked;
            for (int i = 0; i < JointCount; i++)
            {
                int at = 1 + i * 4;
                rotations[i] = Unpack((uint)(source[at] | source[at + 1] << 8 | source[at + 2] << 16 | source[at + 3] << 24));
            }
            return (FingerState)source[0];
        }

        public static uint Pack(Quaternion q)
        {
            int largest = 0;
            for (int i = 1; i < 4; i++)
                if (Mathf.Abs(q[i]) > Mathf.Abs(q[largest])) largest = i;
            float sign = q[largest] < 0f ? -1f : 1f;
            uint packed = (uint)largest;
            int shift = 2;
            for (int i = 0; i < 4; i++)
            {
                if (i == largest) continue;
                float unit = (q[i] * sign / Range + 1f) * 0.5f;
                packed |= (uint)Mathf.RoundToInt(Mathf.Clamp01(unit) * Scale) << shift;
                shift += 10;
            }
            return packed;
        }

        public static Quaternion Unpack(uint packed)
        {
            int largest = (int)(packed & 3u);
            var q = new Quaternion();
            float sum = 0f;
            int shift = 2;
            for (int i = 0; i < 4; i++)
            {
                if (i == largest) continue;
                float value = ((packed >> shift & 1023u) / Scale * 2f - 1f) * Range;
                q[i] = value;
                sum += value * value;
                shift += 10;
            }
            q[largest] = Mathf.Sqrt(Mathf.Max(0f, 1f - sum));
            return q;
        }
    }
}
