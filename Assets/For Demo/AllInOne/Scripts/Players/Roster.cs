using System;
using System.Collections.Generic;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>Everybody in the room, sorted by client id: people first, then simulated partners.</summary>
    public static class Roster
    {
        private static readonly List<TriadPlayer> Players = new List<TriadPlayer>();

        /// <summary>Raised when somebody joins, leaves, or changes role, avatar, or state.</summary>
        public static event Action Changed;

        public static IReadOnlyList<TriadPlayer> All => Players;

        public static TriadPlayer Local => Find(p => p.IsLocal);

        /// <summary>The participant with the lowest client id, or null.</summary>
        public static TriadPlayer FirstParticipant => Find(p => p.IsParticipant);

        /// <summary>The operator with the lowest client id, or null.</summary>
        public static TriadPlayer FirstOperator => Find(p => p.IsOperator && p.ClientId >= 0);

        public static int ParticipantCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Players.Count; i++) if (Players[i].IsParticipant) n++;
                return n;
            }
        }

        /// <summary>People other than the local user, operators included, partners not.</summary>
        public static int OthersCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Players.Count; i++)
                    if (!Players[i].IsLocal && (Players[i].IsParticipant || Players[i].IsOperator && Players[i].ClientId >= 0)) n++;
                return n;
            }
        }

        /// <summary>Who has this role. People come before partners, lower client ids before higher ones.</summary>
        public static TriadPlayer ByRole(TriadRole role)
        {
            for (int i = 0; i < Players.Count; i++)
                if (Players[i].Role == role && Players[i].ClientId >= 0 && !Players[i].IsGhost) return Players[i];
            return null;
        }

        /// <summary>True when a person (not a partner) other than the given one has this role.</summary>
        public static bool IsTaken(TriadRole role, TriadPlayer except = null)
        {
            for (int i = 0; i < Players.Count; i++)
                if (Players[i] != except && Players[i].IsParticipant && Players[i].Role == role) return true;
            return false;
        }

        /// <summary>The first free seat, or None.</summary>
        public static TriadRole FirstFreeSeat()
        {
            foreach (TriadRole seat in TriadRoles.Seats) if (!IsTaken(seat)) return seat;
            return TriadRole.None;
        }

        /// <summary>One of the free seats, or None.</summary>
        public static TriadRole RandomFreeSeat()
        {
            int free = 0;
            TriadRole choice = TriadRole.None;
            foreach (TriadRole seat in TriadRoles.Seats)
                if (!IsTaken(seat) && UnityEngine.Random.Range(0, ++free) == 0) choice = seat;
            return choice;
        }

        internal static void Add(TriadPlayer player)
        {
            if (!Players.Contains(player)) Players.Add(player);
            Refresh();
        }

        internal static void Remove(TriadPlayer player)
        {
            if (Players.Remove(player)) Refresh();
        }

        /// <summary>Forgets everybody. The objects of a room disappear only at the end of the frame after leaving.</summary>
        internal static void Clear()
        {
            Players.Clear();
            Changed?.Invoke();
        }

        /// <summary>Sorts the list and finds the ghosts after a change.</summary>
        internal static void Refresh()
        {
            // Insertion sort: the list has a handful of entries and is almost always in order.
            for (int i = 1; i < Players.Count; i++)
                for (int k = i; k > 0 && Players[k].ClientId < Players[k - 1].ClientId; k--)
                    (Players[k], Players[k - 1]) = (Players[k - 1], Players[k]);
            for (int i = 0; i < Players.Count; i++) Players[i].IsGhost = HasNewerConnection(Players[i]);
            Changed?.Invoke();
        }

        private static bool HasNewerConnection(TriadPlayer player)
        {
            if (string.IsNullOrEmpty(player.UserKey)) return false;
            // The local user, before the new player exists.
            if (player.UserKey == LocalChoice.UserKey && player.Connection < LocalChoice.Connection && !player.IsPartner) return true;
            for (int i = 0; i < Players.Count; i++)
                if (Players[i].UserKey == player.UserKey && Players[i].Connection > player.Connection) return true;
            return false;
        }

        private static TriadPlayer Find(Func<TriadPlayer, bool> match)
        {
            for (int i = 0; i < Players.Count; i++) if (match(Players[i])) return Players[i];
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Players.Clear();
            Changed = null;
        }
    }
}
