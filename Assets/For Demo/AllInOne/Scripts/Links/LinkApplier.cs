using System;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Brings the modulators of one avatar to the wanted link without a jump. Ratios move in ramps, and every change of
    /// wiring (another source, another mode, other hands) first ramps the ratio down to 0, then rewires, then ramps up.
    /// When the source leaves the room, its last pose stays until the link has faded.
    /// Exactly one hand modulator per hand and one head modulator are enabled, because two would write the same transform.
    /// </summary>
    [DefaultExecutionOrder(-74)]
    public sealed class LinkApplier : MonoBehaviour
    {
        private const float RampSeconds = 0.7f;
        private const float MaxHandOffset = 0.5f;
        private const float MaxHeadOffset = 0.6f;
        private const float SmallOffset = 0.002f;
        private const float FadedOffset = 0.01f;

        /// <summary>Head and hands, the first children of an avatar (see GetPartnerTransform).</summary>
        private const int RawPoses = 3;

        /// <summary>A value that moves to a goal with smooth ends.</summary>
        private struct Ramp
        {
            private float from;
            private float goal;
            private float time;

            public float Value { get; private set; }

            /// <summary>1, and falling to 0 while the value goes to 0.</summary>
            public float Remaining => goal <= 0f && from > 0f ? Value / from : 1f;

            public void Toward(float wanted, float dt)
            {
                if (wanted != goal)
                {
                    from = Value;
                    goal = wanted;
                    time = 0f;
                }
                time += dt;
                Value = time >= RampSeconds ? goal : Mathf.Lerp(from, goal, Mathf.SmoothStep(0f, 1f, time / RampSeconds));
            }
        }

        private HandMixedFollowSystem[] blendHands;
        private HandAddedFollowSystem[] addHands;
        private bool[] blendIsLeft, addIsLeft;
        private HeadMixedFollowSystem[] blendHeads;
        private HeadAddedFollowSystem[] addHeads;
        private SlowFollowSystem[] filters;
        private GetPartnerTransform link;

        private LinkSettings wanted = LinkSettings.Study;
        private TriadPlayer wantedSource;
        private LinkSettings wired = LinkSettings.Study;
        private TriadPlayer source;
        private Transform echo;
        private Vector3 axis = Vector3.one;
        private Ramp hand, head;
        private float headOffset;

        /// <summary>Who moves this avatar right now, or null.</summary>
        public TriadPlayer Source => source;

        private void Awake()
        {
            link = GetComponent<GetPartnerTransform>();
            blendHands = GetComponentsInChildren<HandMixedFollowSystem>(true);
            addHands = GetComponentsInChildren<HandAddedFollowSystem>(true);
            blendIsLeft = Array.ConvertAll(blendHands, IsLeft);
            addIsLeft = Array.ConvertAll(addHands, IsLeft);
            blendHeads = GetComponentsInChildren<HeadMixedFollowSystem>(true);
            addHeads = GetComponentsInChildren<HeadAddedFollowSystem>(true);
            filters = GetComponentsInChildren<SlowFollowSystem>(true);
            echo = new GameObject("Source Pose").transform;
            echo.SetParent(transform, false);
            for (int i = 0; i < RawPoses; i++) new GameObject("Pose " + i).transform.SetParent(echo, false);
            Write();
        }

        /// <summary>Says how this avatar should be moved, and by whom.</summary>
        public void Want(in LinkSettings settings, TriadPlayer from)
        {
            wanted = settings;
            wantedSource = from;
        }

        private void Update()
        {
            // A source that was destroyed is not the same as no source: its link has to fade first.
            bool newSource = !ReferenceEquals(wantedSource, source);
            bool newHands = newSource || wanted.hands != wired.hands || wanted.whichHands != wired.whichHands || wanted.mirror != wired.mirror;
            bool newHead = newSource || wanted.position != wired.position;
            float dt = Time.deltaTime;
            hand.Toward(newHands || ReferenceEquals(source, null) || wired.hands == ModulationProfile.HandMode.Off ? 0f : wanted.handRatio, dt);
            head.Toward(newHead || ReferenceEquals(source, null) || wired.position == ModulationProfile.HeadMode.Off ? 0f : wanted.positionRatio, dt);
            axis = Vector3.MoveTowards(axis, wanted.axisRatio, dt / RampSeconds);
            wired.smoothing = wanted.smoothing;

            // An added head offset fades after the ratio has reached 0.
            bool handsFree = hand.Value <= 0f, headFree = head.Value <= 0f && headOffset < FadedOffset;
            if (newSource && handsFree && headFree) source = wantedSource;
            if (newHands && handsFree)
            {
                wired.hands = wanted.hands;
                wired.whichHands = wanted.whichHands;
                wired.mirror = wanted.mirror;
            }
            if (newHead && headFree) wired.position = wanted.position;
            FollowSource();
            Write();
        }

        /// <summary>Copies the raw pose of the source. Without a source the last pose stays.</summary>
        private void FollowSource()
        {
            if (source == null) return;
            Transform root = source.transform;
            for (int i = 0; i < RawPoses; i++)
            {
                Transform from = root.GetChild(i), to = echo.GetChild(i);
                to.localPosition = from.localPosition;
                to.localRotation = from.localRotation;
            }
        }

        private void LateUpdate()
        {
            headOffset = 0f;
            for (int i = 0; i < addHeads.Length; i++)
                if (addHeads[i].enabled) headOffset = Vector3.Distance(addHeads[i].transform.localPosition, addHeads[i].myHead.localPosition);
        }

        private void Write()
        {
            bool linked = !ReferenceEquals(source, null);
            link.explicitSource = linked ? echo : null;
            link.linkEnabled = linked;

            bool addHand = wired.hands == ModulationProfile.HandMode.Superimpose;
            for (int i = 0; i < blendHands.Length; i++)
            {
                HandMixedFollowSystem m = blendHands[i];
                if (m.enabled == addHand) m.enabled = !addHand;
                m.followRatio = wired.hands == ModulationProfile.HandMode.Blend && Includes(blendIsLeft[i]) ? hand.Value : 0f;
                m.axisRatio = axis;
                m.mirror = wired.mirror;
            }
            for (int i = 0; i < addHands.Length; i++)
            {
                HandAddedFollowSystem m = addHands[i];
                if (m.enabled != addHand) m.enabled = addHand;
                m.addRatio = Includes(addIsLeft[i]) ? hand.Value : 0f;
                // The offset that has been added shrinks together with the ratio, otherwise it would end in a jump.
                m.maxOffset = Mathf.Max(SmallOffset, MaxHandOffset * hand.Remaining);
            }

            // With the position channel off, the adding modulator stays on and lets its offset fade.
            bool blendHead = wired.position == ModulationProfile.HeadMode.Blend;
            for (int i = 0; i < blendHeads.Length; i++)
            {
                HeadMixedFollowSystem m = blendHeads[i];
                if (m.enabled != blendHead) m.enabled = blendHead;
                m.followRatio = head.Value;
            }
            for (int i = 0; i < addHeads.Length; i++)
            {
                HeadAddedFollowSystem m = addHeads[i];
                if (m.enabled == blendHead) m.enabled = !blendHead;
                m.addRatio = wired.position == ModulationProfile.HeadMode.Superimpose ? head.Value : 0f;
                m.maxOffset = MaxHeadOffset;
            }

            for (int i = 0; i < filters.Length; i++) filters[i].lerpTime = wired.smoothing;
        }

        private bool Includes(bool leftHand) => wired.whichHands == HandChoice.Both || (wired.whichHands == HandChoice.Left) == leftHand;

        private static bool IsLeft(Component c) => c.name.StartsWith("Left", StringComparison.Ordinal);
    }
}
