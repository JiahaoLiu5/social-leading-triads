using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>What a person in the room is. The first three have a seat and a body.</summary>
    public enum TriadRole { None = 0, Leader = 1, Follower = 2, Observer = 3, Operator = 4 }

    /// <summary>Helpers for roles.</summary>
    public static class TriadRoles
    {
        /// <summary>The three seats, in the order in which free seats are offered.</summary>
        public static readonly TriadRole[] Seats = { TriadRole.Leader, TriadRole.Follower, TriadRole.Observer };

        public static bool HasSeat(this TriadRole role) => role >= TriadRole.Leader && role <= TriadRole.Observer;

        public static Color Color(this TriadRole role) => DemoUi.Theme.Role(role.ToString());

        /// <summary>The seat with this name in any case, or None.</summary>
        public static TriadRole Parse(string text)
        {
            foreach (TriadRole role in Seats)
                if (string.Equals(role.ToString(), text, System.StringComparison.OrdinalIgnoreCase)) return role;
            return TriadRole.None;
        }
    }
}
