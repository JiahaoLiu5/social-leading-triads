using UnityEngine;

/// <summary>On-screen controls for the three-person desktop demo: pick a movement topology and tune the link.</summary>
public class TopologyDemoController : MonoBehaviour
{
    [System.Serializable]
    public class Member
    {
        public string label;
        public SimulatedRig rig;
        public GetPartnerTransform link;
        public RawPoseGhost ghost;
        public string tag;
    }

    public Member[] members = new Member[3];
    public ModulationProfile profile;
    public int topology;
    public bool showPanel = true;
    public bool showGhosts = true;

    private static readonly string[] Names = { "One link", "Broadcast", "Chain", "Ring", "Off" };
    private static readonly string[] Motions = { "Idle", "Wave", "Raise", "Talk", "Reach", "Step" };

    // For each topology, the member that drives member i (-1 means nobody).
    private static readonly int[][] Sources =
    {
        new[] { -1, 0, -1 },
        new[] { -1, 0, 0 },
        new[] { -1, 0, 1 },
        new[] { 2, 0, 1 },
        new[] { -1, -1, -1 },
    };

    private ModulationProfile live;

    private void Start()
    {
        live = Instantiate(profile);
        foreach (var applier in FindObjectsOfType<ModulationProfileApplier>()) applier.profile = live;
        Apply();
    }

    public void Apply()
    {
        for (int i = 0; i < members.Length; i++)
        {
            int source = Sources[topology][i];
            members[i].link.linkEnabled = source >= 0;
            members[i].link.sourceTag = source >= 0 ? members[source].tag : "";
            if (members[i].ghost != null) members[i].ghost.visible = showGhosts && source >= 0;
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab)) showPanel = !showPanel;
        for (int i = 0; i < Names.Length; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { topology = i; Apply(); }
    }

    private void OnGUI()
    {
        if (!showPanel || live == null) return;
        GUILayout.BeginArea(new Rect(16, 16, 340, 470), GUI.skin.box);
        GUILayout.Label("Social Leading Triads: desktop demo");
        GUILayout.Label("Topology (keys 1-5)");
        int next = GUILayout.SelectionGrid(topology, Names, 3);
        bool ghosts = GUILayout.Toggle(showGhosts, " Show tracked hands");
        if (next != topology || ghosts != showGhosts) { topology = next; showGhosts = ghosts; Apply(); }

        GUILayout.Space(6);
        live.handRatio = Slider("Hand ratio", live.handRatio, 0f, 1f);
        live.partnerSmoothing = Slider("Smoothing (s)", live.partnerSmoothing, 0f, 1f);

        GUILayout.Space(6);
        foreach (Member member in members)
        {
            GUILayout.Label(member.label + " motion");
            member.rig.motion = (SimulatedRig.MotionKind)GUILayout.Toolbar((int)member.rig.motion, Motions);
        }
        GUILayout.Space(6);
        GUILayout.Label("Right-drag: orbit   Scroll: zoom   Tab: hide panel");
        GUILayout.EndArea();
    }

    private static float Slider(string label, float value, float min, float max)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}: {value:0.00}", GUILayout.Width(130));
        value = GUILayout.HorizontalSlider(value, min, max);
        GUILayout.EndHorizontal();
        return value;
    }
}
