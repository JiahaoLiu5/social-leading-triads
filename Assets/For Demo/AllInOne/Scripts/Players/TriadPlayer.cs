using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// One person in the room: a networked player, a simulated partner, or an operator without a body.
    /// Everything else finds people through the Roster and reads them here.
    /// </summary>
    public sealed class TriadPlayer : MonoBehaviour
    {
        [Header("Raw pose")]
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;

        [Header("Displayed pose")]
        public Transform headModulated;
        public Transform leftModulated;
        public Transform rightModulated;

        [Header("Parts (empty for an operator)")]
        public GetPartnerTransform link;
        public LinkApplier applier;
        public AvatarDresser dresser;
        public FingerRig fingers;

        private PlayerState state = PlayerState.Nobody;
        private bool ghost;

        public TriadRole Role => state.role;
        public int AvatarId => state.avatarId;
        public bool Ready => state.ready;
        public int DoneMark => state.doneMark;
        public HandVote Vote => state.vote;
        public DeviceKind Device => state.device;
        public bool Muted => state.muted;
        public string UserKey => state.userKey;
        public int Connection => state.connection;

        /// <summary>Client id of the owner. Partners use 1000 + role, so people always come first.</summary>
        public int ClientId { get; private set; } = -1;

        public bool IsLocal { get; private set; }
        public bool IsPartner { get; private set; }
        public bool HasBody => dresser != null;
        public bool IsOperator => Role == TriadRole.Operator && !ghost;

        /// <summary>A person with a seat who is not simulated and not a ghost.</summary>
        public bool IsParticipant => !IsPartner && !ghost && ClientId >= 0 && Role.HasSeat();

        /// <summary>
        /// True for what a lost connection left behind: the same person is in the room again with a newer connection. A
        /// ghost is hidden and counts for nothing until the server removes it.
        /// </summary>
        public bool IsGhost
        {
            get => ghost;
            internal set
            {
                if (ghost == value) return;
                ghost = value;
                if (dresser != null) dresser.Hidden = value;
            }
        }

        private void OnEnable() => Roster.Add(this);

        private void OnDisable() => Roster.Remove(this);

        public void SetIdentity(int clientId, bool isLocal, bool isPartner)
        {
            ClientId = clientId;
            IsLocal = isLocal;
            IsPartner = isPartner;
            Roster.Refresh();
        }

        public void Apply(in PlayerState newState)
        {
            bool dress = newState.avatarId != state.avatarId;
            state = newState;
            if (dress && dresser != null) dresser.Wear(state.avatarId);
            Roster.Refresh();
        }
    }
}
