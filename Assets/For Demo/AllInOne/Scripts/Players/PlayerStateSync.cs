using DemoKit;
using Normal.Realtime;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Connects a TriadPlayer to its networked state. The creator writes avatar and role into the fresh model, so both
    /// travel with the new player. Every client, the owner included, dresses only from the model: what users see of
    /// themselves in the mirror is what the others see.
    /// </summary>
    [RequireComponent(typeof(TriadPlayer))]
    public sealed class PlayerStateSync : RealtimeComponent<PlayerStateModel>
    {
        [Tooltip("Disabled in the prefab, because it opens the microphone.")]
        [SerializeField] private RealtimeAvatarVoice voice;
        [Tooltip("The microphone stays closed until the owner talks. For operators.")]
        [SerializeField] private bool pushToTalk;

        private TriadPlayer player;
        private int owner = -1;

        /// <summary>The state of the local user, or null outside a room.</summary>
        public static PlayerStateSync Local { get; private set; }

        public TriadPlayer Player => player;

        public RealtimeAvatarVoice Voice => voice;

        /// <summary>False in offline rooms: they have no voice stream, the component would only keep the microphone open.</summary>
        public bool CanSpeak => voice != null && !LocalChoice.VoiceOff && realtime != null && realtime.room != null && !realtime.room.offlineMode;

        private void Awake() => player = GetComponent<TriadPlayer>();

        protected override void OnRealtimeModelReplaced(PlayerStateModel previousModel, PlayerStateModel currentModel)
        {
            if (previousModel != null)
            {
                previousModel.avatarIdDidChange -= OnInt;
                previousModel.roleDidChange -= OnInt;
                previousModel.readyDidChange -= OnBool;
                previousModel.doneMarkDidChange -= OnInt;
                previousModel.handVoteDidChange -= OnInt;
                previousModel.deviceDidChange -= OnInt;
                previousModel.userKeyDidChange -= OnString;
                previousModel.connectionDidChange -= OnInt;
                previousModel.mutedDidChange -= OnBool;
            }
            if (currentModel == null) return;

            if (currentModel.isFreshModel)
            {
                currentModel.avatarId = LocalChoice.Role == TriadRole.Operator ? -1 : LocalChoice.AvatarId;
                currentModel.role = (int)LocalChoice.Role;
                currentModel.device = (int)(DemoXr.IsHeadsetActive() ? DeviceKind.Headset : DeviceKind.Desktop);
                currentModel.userKey = LocalChoice.UserKey;
                currentModel.connection = LocalChoice.Connection;
                currentModel.muted = pushToTalk || LocalChoice.Muted;
            }
            currentModel.avatarIdDidChange += OnInt;
            currentModel.roleDidChange += OnInt;
            currentModel.readyDidChange += OnBool;
            currentModel.doneMarkDidChange += OnInt;
            currentModel.handVoteDidChange += OnInt;
            currentModel.deviceDidChange += OnInt;
            currentModel.userKeyDidChange += OnString;
            currentModel.connectionDidChange += OnInt;
            currentModel.mutedDidChange += OnBool;

            Identify();
            if (voice != null)
            {
                voice.enabled = CanSpeak && !(pushToTalk && player.IsLocal);
                if (player.IsLocal) voice.mute = currentModel.muted;
            }
            Push();
        }

        private void Update()
        {
            if (model != null && realtimeView.ownerIDSelf != owner) Identify();
        }

        private void OnDestroy()
        {
            if (Local == this) Local = null;
        }

        public void SetAvatar(int id) { if (model != null) model.avatarId = id; }

        public void SetRole(TriadRole role) { if (model != null) model.role = (int)role; }

        public void SetReady(bool ready) { if (model != null) model.ready = ready; }

        public void SetDone(int stepRun) { if (model != null) model.doneMark = stepRun; }

        public void SetVote(HandVote vote) { if (model != null) model.handVote = (int)vote; }

        /// <summary>Switches the own microphone. It is opened the first time somebody talks.</summary>
        public void SetMuted(bool muted)
        {
            if (model == null) return;
            model.muted = muted;
            if (voice == null) return;
            if (!muted && CanSpeak) voice.enabled = true;
            voice.mute = muted;
        }

        private void Identify()
        {
            owner = realtimeView.ownerIDSelf;
            bool local = realtimeView.isOwnedLocallySelf;
            if (local) Local = this;
            player.SetIdentity(owner, local, false);
        }

        private void OnInt(PlayerStateModel changed, int value) => Push();

        private void OnBool(PlayerStateModel changed, bool value) => Push();

        private void OnString(PlayerStateModel changed, string value) => Push();

        private void Push() => player.Apply(new PlayerState
        {
            role = (TriadRole)model.role,
            avatarId = model.avatarId,
            ready = model.ready,
            doneMark = model.doneMark,
            vote = (HandVote)model.handVote,
            device = (DeviceKind)model.device,
            muted = model.muted,
            userKey = model.userKey,
            connection = model.connection,
        });

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Local = null;
    }
}
