using System.Collections.Generic;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Settles conflicting role choices. Every client computes the same table from the same roster and writes only its
    /// own role, so a conflict is over after one round: the lower client id keeps the role, the other person moves.
    /// </summary>
    public static class RoleResolver
    {
        public readonly struct Claim
        {
            public readonly int clientId;
            public readonly TriadRole role;

            public Claim(int clientId, TriadRole role)
            {
                this.clientId = clientId;
                this.role = role;
            }
        }

        /// <summary>
        /// Fills the result with one role per client id. Claims must be sorted by client id. None means that all three
        /// seats belong to others.
        /// </summary>
        public static void Resolve(IReadOnlyList<Claim> claims, Dictionary<int, TriadRole> result)
        {
            result.Clear();
            for (int i = 0; i < claims.Count; i++)
            {
                TriadRole role = claims[i].role;
                if (!role.HasSeat() || result.ContainsValue(role))
                {
                    role = FirstFree(claims, i, result, true);
                    if (role == TriadRole.None) role = FirstFree(claims, i, result, false);
                }
                result[claims[i].clientId] = role;
            }
        }

        private static TriadRole FirstFree(IReadOnlyList<Claim> claims, int index, Dictionary<int, TriadRole> used, bool respectWishes)
        {
            foreach (TriadRole seat in TriadRoles.Seats)
            {
                if (used.ContainsValue(seat)) continue;
                bool wished = false;
                for (int k = index + 1; respectWishes && k < claims.Count; k++) wished |= claims[k].role == seat;
                if (!wished) return seat;
            }
            return TriadRole.None;
        }
    }
}
