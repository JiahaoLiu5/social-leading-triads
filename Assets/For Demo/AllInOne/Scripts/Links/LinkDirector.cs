using System.Collections.Generic;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Connects the avatars on every client: for each body it looks up who moves it and tells its modulators. Nothing but
    /// the roles and the settings is networked. Modulators read raw poses, so chains and rings cannot feed back.
    /// </summary>
    [DefaultExecutionOrder(-75)]
    public sealed class LinkDirector : MonoBehaviour
    {
        [SerializeField] private SharedSession session;

        private void Update()
        {
            LinkSettings settings = session.ActiveLink;
            IReadOnlyList<TriadPlayer> players = Roster.All;
            for (int i = 0; i < players.Count; i++)
            {
                TriadPlayer player = players[i];
                if (!player.HasBody) continue;
                TriadRole source = player.IsGhost ? TriadRole.None : settings.SourceOf(player.Role);
                player.applier.Want(settings, source == TriadRole.None ? null : Roster.ByRole(source));
            }
        }
    }
}
