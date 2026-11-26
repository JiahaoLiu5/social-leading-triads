using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>The movement link, live for everybody in free play. The second page has the rarer settings.</summary>
    public sealed class LinkPanel : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;
        private const string Basic = "basic", Advanced = "advanced";

        [SerializeField] private SharedSession session;
        [SerializeField] private RawHandMarkers markers;

        private DemoPanel panel;
        private DemoPages pages;
        private DemoLabel flow, scope;
        private DemoSwitch on, mirror, shown;
        private DemoToggleRow topology, hands, position, which;
        private DemoStepper ratio, smoothing, positionRatio;
        private readonly DemoStepper[] axes = new DemoStepper[3];
        private DemoButton more, reset;
        private float nextRefresh;

        public DemoPanel Panel
        {
            get
            {
                if (panel == null) Build();
                return panel;
            }
        }

        private delegate void Edit(ref LinkSettings settings);

        /// <summary>One line that says who moves whom.</summary>
        public static string DescribeFlow(in LinkSettings s)
        {
            string text = string.Empty;
            foreach (TriadRole target in TriadRoles.Seats)
            {
                TriadRole source = s.SourceOf(target);
                if (source != TriadRole.None) text += (text.Length > 0 ? ", " : string.Empty) + source + " moves " + target;
            }
            return text.Length > 0 ? text + "." : "Nobody moves anybody.";
        }

        private void Build()
        {
            panel = DemoUi.Panel("link", 940f, 0f, 36f)
                .Header("Movement link", "close", () => panel.Hide())
                .Label("link-flow", " ", DemoTextStyle.Strong).Out(out flow)
                .Label("link-scope", " ", DemoTextStyle.Caption).Out(out scope)
                .Pages("link-pages", p => p.Page(Basic, BasicPage).Page(Advanced, AdvancedPage)).Out(out pages)
                .Row(r => r
                    .Button("reset", "Reset", () => session.SetLink(LinkSettings.Study), DemoStyle.Quiet, DemoIcon.None, 0f, 68f).Out(out reset)
                    .Flex()
                    .Button("more", "More settings", TurnPage, DemoStyle.Secondary, DemoIcon.None, 0f, 68f).Out(out more), 14f)
                .Build();
            panel.Shown += _ => Refresh();
            panel.Hide(true);
        }

        private void BasicPage(DemoBuilder b)
        {
            b.Switch("on", "Link", true, v => Change((ref LinkSettings s) => s.on = v)).Out(out on)
                .Toggle("topology", "Topology", new[] { "One link", "Broadcast", "Chain", "Ring", "Off" }, 0,
                    i => Change((ref LinkSettings s) => s.topology = (LinkTopology)i), true).Out(out topology)
                .Toggle("hands", "Hands", new[] { "Off", "Blend", "Superimpose" }, 1,
                    i => Change((ref LinkSettings s) => s.hands = (ModulationProfile.HandMode)i), true).Out(out hands)
                .Stepper("ratio", "Hand ratio", 0f, 1f, 0.3f, v => Change((ref LinkSettings s) => s.handRatio = v), 0.05f, "0.00").Out(out ratio)
                .Stepper("smooth", "Smoothing (s)", 0f, 1f, 0.2f, v => Change((ref LinkSettings s) => s.smoothing = v), 0.05f, "0.00").Out(out smoothing)
                .Toggle("position", "Position", new[] { "Off", "Superimpose", "Blend" }, 0,
                    i => Change((ref LinkSettings s) => s.position = (ModulationProfile.HeadMode)i), true).Out(out position)
                .Stepper("posratio", "Position ratio", 0f, 1f, 0.3f, v => Change((ref LinkSettings s) => s.positionRatio = v), 0.05f, "0.00").Out(out positionRatio);
        }

        private void AdvancedPage(DemoBuilder b)
        {
            b.Toggle("which", "Linked hands", new[] { "Both", "Left", "Right" }, 0,
                    i => Change((ref LinkSettings s) => s.whichHands = (HandChoice)i), true).Out(out which)
                .Stepper("axisx", "Sideways share", 0f, 1f, 1f, v => Change((ref LinkSettings s) => s.axisRatio.x = v), 0.1f, "0.0").Out(out axes[0])
                .Stepper("axisy", "Up and down share", 0f, 1f, 1f, v => Change((ref LinkSettings s) => s.axisRatio.y = v), 0.1f, "0.0").Out(out axes[1])
                .Stepper("axisz", "Forward share", 0f, 1f, 1f, v => Change((ref LinkSettings s) => s.axisRatio.z = v), 0.1f, "0.0").Out(out axes[2])
                .Switch("mirror", "Mirror left and right", false, v => Change((ref LinkSettings s) => s.mirror = v)).Out(out mirror)
                .Switch("markers", "Show the tracked hands (only here)", false, visible => markers.Visible = visible).Out(out shown)
                .Caption("Shares and mirroring belong to the Blend mode of the hands.");
        }

        private void TurnPage()
        {
            pages.Go(pages.Current == Basic ? Advanced : Basic);
            more.Label = pages.Current == Basic ? "More settings" : "Basic settings";
        }

        /// <summary>Changes one value. The others stay what the room has, also when somebody else has just changed them.</summary>
        private void Change(Edit edit)
        {
            LinkSettings settings = session.FreePlayLink;
            edit(ref settings);
            session.SetLink(settings);
        }

        private void Update()
        {
            if (panel == null || !panel.IsShown || Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            Refresh();
        }

        private void Refresh()
        {
            LinkSettings s = session.ActiveLink;
            bool free = session.CanSetLink;
            bool blend = s.hands == ModulationProfile.HandMode.Blend;
            flow.Text = DescribeFlow(s);
            scope.Text = free ? "Changes apply to everybody in the room." : "A full session uses the original link. It cannot be changed here.";
            on.SetSilently(s.on);
            topology.SetSilently((int)s.topology);
            hands.SetSilently((int)s.hands);
            ratio.SetSilently(s.handRatio);
            smoothing.SetSilently(s.smoothing);
            position.SetSilently((int)s.position);
            positionRatio.SetSilently(s.positionRatio);
            which.SetSilently((int)s.whichHands);
            for (int i = 0; i < axes.Length; i++) axes[i].SetSilently(s.axisRatio[i]);
            mirror.SetSilently(s.mirror);
            shown.SetSilently(markers.Visible);

            on.Interactable = topology.Interactable = hands.Interactable = position.Interactable = reset.Interactable = free;
            ratio.Interactable = which.Interactable = free && s.hands != ModulationProfile.HandMode.Off;
            smoothing.Interactable = mirror.Interactable = free && blend;
            foreach (DemoStepper axis in axes) axis.Interactable = free && blend;
            positionRatio.Interactable = free && s.position != ModulationProfile.HeadMode.Off;
        }
    }
}
