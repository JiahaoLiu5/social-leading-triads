using System.Collections.Generic;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Puts simulated partners on empty seats: always in solo mode, on request in online rooms. Partners are plain local
    /// objects. Their avatars follow from what the people in the room wear, so every client shows the same ones.
    /// </summary>
    public sealed class PartnerManager : MonoBehaviour
    {
        [SerializeField] private SharedSession session;
        [SerializeField] private RoomConnection room;
        [SerializeField] private AvatarCatalog catalog;
        [SerializeField] private SimulatedPartner prefab;
        [Tooltip("Avatars of the Leader, the Follower, and the Observer.")]
        [SerializeField] private string[] avatars = { "Male_6-3", "Female_7-2", "Female_6-2" };

        private readonly Dictionary<TriadRole, SimulatedPartner> partners = new Dictionary<TriadRole, SimulatedPartner>();

        private int[] defaults;

        public IReadOnlyDictionary<TriadRole, SimulatedPartner> Partners => partners;

        private bool Wanted => room.IsConnected && Roster.Local != null && (room.IsOffline || session.FillSeats);

        /// <summary>The partners in the order of the seats, or null.</summary>
        public SimulatedPartner At(int index)
        {
            foreach (TriadRole role in TriadRoles.Seats)
                if (partners.TryGetValue(role, out SimulatedPartner partner) && index-- == 0) return partner;
            return null;
        }

        private void Awake()
        {
            defaults = new int[avatars.Length];
            for (int i = 0; i < defaults.Length; i++) defaults[i] = Mathf.Max(0, catalog.IndexOf(avatars[i]));
        }

        private void Update()
        {
            bool wanted = Wanted;
            foreach (TriadRole role in TriadRoles.Seats)
            {
                if (!wanted || Roster.IsTaken(role)) Remove(role);
                else if (partners.TryGetValue(role, out SimulatedPartner partner)) partner.Wear(AvatarFor(role));
                else Create(role);
            }
        }

        public void RemoveAll()
        {
            foreach (TriadRole role in TriadRoles.Seats) Remove(role);
        }

        private void Create(TriadRole role)
        {
            SimulatedPartner partner = Instantiate(prefab);
            partner.name = "Partner " + role;
            partner.Begin(session, role, AvatarFor(role));
            partners.Add(role, partner);
        }

        private void Remove(TriadRole role)
        {
            if (!partners.TryGetValue(role, out SimulatedPartner partner)) return;
            partners.Remove(role);
            if (partner == null) return;
            partner.gameObject.SetActive(false);
            Destroy(partner.gameObject);
        }

        /// <summary>The avatar of the role, or one of another model while a person wears it.</summary>
        private int AvatarFor(TriadRole role)
        {
            int index = defaults[(int)role - 1];
            for (int tries = 0; tries < catalog.Count && IsWorn(index); tries++) index = (index + 3) % catalog.Count;
            return index;
        }

        private static bool IsWorn(int index)
        {
            IReadOnlyList<TriadPlayer> players = Roster.All;
            for (int i = 0; i < players.Count; i++)
                if (players[i].IsParticipant && players[i].AvatarId == index) return true;
            return false;
        }
    }
}
