using System;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    public enum Experience { Unset = 0, FreePlay = 1, FullSession = 2 }

    public enum Director { Automatic = 0, Operator = 1 }

    public enum Pace { StudyTiming = 0, QuickPreview = 1 }

    public enum JoinMode { Solo, Online, Operator, OperatorSolo }

    /// <summary>What the local user chose on the start panel. Kept until the app ends.</summary>
    public static class LocalChoice
    {
        private const int DefaultAvatar = 19;

        public static int AvatarId;

        /// <summary>The role the user asked for. None = assign at random.</summary>
        public static TriadRole WantedRole;

        /// <summary>The role the user got. It is written into the player's model when the player is created.</summary>
        public static TriadRole Role;

        public static Experience Experience;
        public static Director Director;
        public static Pace Pace;
        public static JoinMode Mode;
        public static int RoomNumber;
        public static bool FillSeats;
        public static bool Muted;

        /// <summary>Keeps the microphone closed, for automated tests.</summary>
        public static bool VoiceOff;

        /// <summary>Random per start of the app, to recognise the same person after a lost connection. No personal data.</summary>
        public static string UserKey;

        /// <summary>Counts the connections of this start of the app.</summary>
        public static int Connection;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AvatarId = DefaultAvatar;
            WantedRole = TriadRole.None;
            Role = TriadRole.None;
            Experience = Experience.FreePlay;
            Director = Director.Automatic;
            Pace = Pace.StudyTiming;
            Mode = JoinMode.Solo;
            RoomNumber = 1;
            FillSeats = false;
            Muted = false;
            VoiceOff = false;
            UserKey = Guid.NewGuid().ToString("N").Substring(0, 8);
            Connection = 0;
        }
    }
}
