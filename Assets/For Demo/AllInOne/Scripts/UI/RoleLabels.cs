using System.Collections.Generic;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>Role names above the heads of the others, in free play and only on this client.</summary>
    public sealed class RoleLabels : MonoBehaviour
    {
        private const float Height = 0.38f;
        private const float Size = 1.6f;

        [SerializeField] private SharedSession session;
        [SerializeField] private LocalRig rig;

        private readonly Dictionary<TriadRole, DemoPanel> labels = new Dictionary<TriadRole, DemoPanel>();

        public bool Visible { get; set; }

        private void LateUpdate()
        {
            if (labels.Count == 0 && !Visible) return;
            foreach (TriadRole seat in TriadRoles.Seats)
            {
                TriadPlayer player = Roster.ByRole(seat);
                bool show = Visible && session.Experience == Experience.FreePlay && player != null && player.HasBody && !player.IsLocal;
                if (!labels.TryGetValue(seat, out DemoPanel label))
                {
                    if (!show) continue;
                    label = Create(seat);
                    labels.Add(seat, label);
                }
                if (show != label.IsShown)
                {
                    if (show) label.Show();
                    else label.Hide();
                }
                if (!show) continue;
                Vector3 at = player.headModulated.position + Vector3.up * Height;
                Vector3 away = at - rig.Eyes.position;
                away.y = 0f;
                label.transform.SetPositionAndRotation(at, away.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(away) : Quaternion.identity);
            }
        }

        private static DemoPanel Create(TriadRole seat)
        {
            DemoPanel label = DemoUi.Panel("label-" + seat.ToString().ToLowerInvariant(), 230f, 0f, 14f)
                .Label("label-text", seat.ToString(), DemoTextStyle.Strong, TMPro.TextAlignmentOptions.Center).Out(out DemoLabel text)
                .Build();
            text.Color = seat.Color();
            label.BlocksPointers = false;
            label.Scale(Size);
            return label;
        }
    }
}
