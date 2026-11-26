using System;
using System.Collections.Generic;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>Watches for two people with the same role and moves the local user when it is their turn to give way.</summary>
    public sealed class RoleKeeper : MonoBehaviour
    {
        private const float SettleSeconds = 0.5f;

        private readonly List<RoleResolver.Claim> claims = new List<RoleResolver.Claim>();
        private readonly Dictionary<int, TriadRole> table = new Dictionary<int, TriadRole>();
        private float conflictTime;

        /// <summary>Raised with the new role, or None when all seats belong to others.</summary>
        public event Action<TriadRole> MustMove;

        private void Update()
        {
            if (!FindMove(out TriadRole target))
            {
                conflictTime = 0f;
                return;
            }
            // Both people must have been here for a moment, so that late packets do not cause a move.
            conflictTime += Time.deltaTime;
            if (conflictTime < SettleSeconds) return;
            conflictTime = 0f;
            MustMove?.Invoke(target);
        }

        private bool FindMove(out TriadRole target)
        {
            target = TriadRole.None;
            TriadPlayer me = Roster.Local;
            if (me == null || !me.IsParticipant) return false;
            claims.Clear();
            IReadOnlyList<TriadPlayer> players = Roster.All;
            for (int i = 0; i < players.Count; i++)
                if (players[i].IsParticipant) claims.Add(new RoleResolver.Claim(players[i].ClientId, players[i].Role));
            if (claims.Count < 2) return false;
            RoleResolver.Resolve(claims, table);
            return table.TryGetValue(me.ClientId, out target) && target != me.Role;
        }
    }
}
