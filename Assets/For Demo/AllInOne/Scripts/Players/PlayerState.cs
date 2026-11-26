namespace SocialLeading.AllInOne
{
    public enum HandVote { None = 0, Left = 1, Right = 2 }

    public enum DeviceKind { Unknown = 0, Headset = 1, Desktop = 2 }

    /// <summary>What everybody in the room knows about one person.</summary>
    public struct PlayerState
    {
        public TriadRole role;

        /// <summary>Index in the AvatarCatalog, -1 for nobody.</summary>
        public int avatarId;

        public bool ready;

        /// <summary>The step run (SharedSession.StepRun) this person has finished. A repeated step has a new run.</summary>
        public int doneMark;

        public HandVote vote;
        public DeviceKind device;
        public bool muted;

        /// <summary>Random per start of the app. Two players with the same key are one person who has reconnected.</summary>
        public string userKey;

        /// <summary>Counts the connections of one start of the app.</summary>
        public int connection;

        public static PlayerState Nobody => new PlayerState { avatarId = -1, userKey = string.Empty };
    }
}
