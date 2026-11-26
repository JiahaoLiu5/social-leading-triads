using System;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>Shows the part of a board that belongs to the local role and the shared draw.</summary>
    public sealed class VariantBoard : MonoBehaviour
    {
        public enum Kind { Perspective, Negotiation }

        /// <summary>An object of the board and the letter it stands for.</summary>
        [Serializable]
        public sealed class Part
        {
            public string letter;
            public GameObject target;
        }

        [SerializeField] private Kind kind;
        [SerializeField] private Part[] parts = Array.Empty<Part>();

        public char Shown { get; private set; }

        public void Apply(int seed, TriadRole role)
        {
            if (seed < 0) return;
            Shown = kind == Kind.Perspective ? VariantRoles.Perspective(seed, role) : VariantRoles.Negotiation(seed, role);
            foreach (Part part in parts) part.target.SetActive(part.letter[0] == Shown);
        }
    }
}
