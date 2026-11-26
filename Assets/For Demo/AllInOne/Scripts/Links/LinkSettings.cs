using System;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    public enum LinkTopology { OneLink = 0, Broadcast = 1, Chain = 2, Ring = 3, Off = 4 }

    public enum HandChoice { Both = 0, Left = 1, Right = 2 }

    /// <summary>Who moves whom, through which channels, and how strongly.</summary>
    [Serializable]
    public struct LinkSettings : IEquatable<LinkSettings>
    {
        public bool on;
        public LinkTopology topology;
        public ModulationProfile.HandMode hands;
        public float handRatio;

        /// <summary>Share of the hand ratio per axis in the seat frame: sideways, up, forward. Blend only.</summary>
        public Vector3 axisRatio;

        public HandChoice whichHands;

        /// <summary>Reflects the other person's movement left-right. Blend only.</summary>
        public bool mirror;

        /// <summary>Time constant of the filter on the other person's hands, in seconds. Blend only.</summary>
        public float smoothing;

        public ModulationProfile.HeadMode position;
        public float positionRatio;

        /// <summary>The link of the original sessions: 30 percent of the Leader's hands on the Follower.</summary>
        public static LinkSettings Study => new LinkSettings
        {
            on = true,
            topology = LinkTopology.OneLink,
            hands = ModulationProfile.HandMode.Blend,
            handRatio = 0.3f,
            axisRatio = Vector3.one,
            whichHands = HandChoice.Both,
            smoothing = 0.2f,
            position = ModulationProfile.HeadMode.Off,
            positionRatio = 0.3f,
        };

        /// <summary>The role whose movement reaches the given role, or None.</summary>
        public TriadRole SourceOf(TriadRole role)
        {
            if (!on) return TriadRole.None;
            switch (topology)
            {
                case LinkTopology.OneLink:
                    return role == TriadRole.Follower ? TriadRole.Leader : TriadRole.None;
                case LinkTopology.Broadcast:
                    return role == TriadRole.Follower || role == TriadRole.Observer ? TriadRole.Leader : TriadRole.None;
                case LinkTopology.Chain:
                    return role == TriadRole.Follower ? TriadRole.Leader : role == TriadRole.Observer ? TriadRole.Follower : TriadRole.None;
                case LinkTopology.Ring:
                    return role == TriadRole.Leader ? TriadRole.Observer
                        : role == TriadRole.Follower ? TriadRole.Leader
                        : role == TriadRole.Observer ? TriadRole.Follower : TriadRole.None;
                default:
                    return TriadRole.None;
            }
        }

        public bool Equals(LinkSettings other) =>
            on == other.on && topology == other.topology && hands == other.hands && handRatio == other.handRatio
            && axisRatio == other.axisRatio && whichHands == other.whichHands && mirror == other.mirror
            && smoothing == other.smoothing && position == other.position && positionRatio == other.positionRatio;

        public override bool Equals(object other) => other is LinkSettings settings && Equals(settings);

        public override int GetHashCode() =>
            (on, topology, hands, handRatio, axisRatio, whichHands, mirror, (smoothing, position, positionRatio)).GetHashCode();
    }
}
