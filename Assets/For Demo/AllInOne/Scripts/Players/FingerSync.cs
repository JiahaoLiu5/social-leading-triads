using Normal.Realtime;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Sends the local user's finger rotations 20 times per second and shows those of the others. One packed model takes
    /// the place of 52 networked transforms per user.
    /// </summary>
    [DefaultExecutionOrder(9)]
    public sealed class FingerSync : RealtimeComponent<FingerModel>
    {
        private const float SendInterval = 0.05f;
        private const int BufferCount = 4;

        [SerializeField] private FingerRig rig;

        private readonly Quaternion[] rotations = new Quaternion[FingerCodec.JointCount];
        private readonly byte[][] leftBuffers = new byte[BufferCount][];
        private readonly byte[][] rightBuffers = new byte[BufferCount][];
        private int next;
        private float nextSend;
        private bool leftSent, rightSent;

        private void Awake()
        {
            for (int i = 0; i < BufferCount; i++)
            {
                leftBuffers[i] = new byte[FingerCodec.Size];
                rightBuffers[i] = new byte[FingerCodec.Size];
            }
        }

        private void LateUpdate()
        {
            if (model == null || rig == null) return;
            if (isOwnedLocallyInHierarchy) ShowAndSend();
            else
            {
                Show(true, model.left);
                Show(false, model.right);
            }
        }

        private void ShowAndSend()
        {
            LocalRig local = LocalRig.Instance;
            if (local == null) return;
            bool send = Time.time >= nextSend;
            if (send)
            {
                nextSend = Time.time + SendInterval;
                next = (next + 1) % BufferCount;
            }
            byte[] packet = Own(local.LeftFingers, true, send, leftBuffers[next], ref leftSent);
            if (packet != null) model.left = packet;
            packet = Own(local.RightFingers, false, send, rightBuffers[next], ref rightSent);
            if (packet != null) model.right = packet;
        }

        /// <summary>Shows a hand of the local user and returns the packet to send, or null.</summary>
        private byte[] Own(HandPoseSource source, bool leftSide, bool send, byte[] buffer, ref bool sent)
        {
            FingerState state = source != null ? source.State : FingerState.Untracked;
            if (state == FingerState.Tracked) rig.SetTracked(leftSide, source.Rotations);
            else if (state == FingerState.Controller) rig.SetCurl(leftSide, source.Curl);
            else rig.SetRest(leftSide);

            // One last message says that the hand is gone.
            if (!send || state == FingerState.Untracked && !sent) return null;
            sent = state != FingerState.Untracked;
            rig.ReadGoal(leftSide, rotations);
            FingerCodec.Write(buffer, state, rotations);
            return buffer;
        }

        /// <summary>Shows a hand of somebody else. Normcore writes new packets into the same array.</summary>
        private void Show(bool leftSide, byte[] packet)
        {
            FingerState state = FingerCodec.Read(packet, rotations);
            if (state == FingerState.Untracked) rig.SetRest(leftSide);
            else rig.SetTracked(leftSide, rotations);
        }
    }
}
