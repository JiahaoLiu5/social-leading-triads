namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Who argues which perspective (Task 2) and who buys or sells (Task 3). One shared seed replaces the clock that each
    /// headset used in the original scenes, with the same possible outcomes.
    /// </summary>
    public static class VariantRoles
    {
        /// <summary>Perspectives of Follower, Leader, Observer. P platform, S socio-educational, I individual.</summary>
        private static readonly string[] Task2 = { "PSI", "PIS", "SPI", "SIP", "IPS", "ISP" };

        public static char Perspective(int seed, TriadRole role) =>
            Task2[seed % 6][role == TriadRole.Follower ? 0 : role == TriadRole.Leader ? 1 : 2];

        /// <summary>B buyer, S seller, M mediator.</summary>
        public static char Negotiation(int seed, TriadRole role)
        {
            if (role == TriadRole.Observer) return 'M';
            return (role == TriadRole.Follower) == (seed / 6 % 2 == 0) ? 'B' : 'S';
        }

        public static string PerspectiveName(int seed, TriadRole role)
        {
            char c = Perspective(seed, role);
            return c == 'P' ? "Platform" : c == 'S' ? "Education" : "Individual";
        }

        public static string NegotiationName(int seed, TriadRole role)
        {
            char c = Negotiation(seed, role);
            return c == 'B' ? "Buyer" : c == 'S' ? "Seller" : "Mediator";
        }
    }
}
