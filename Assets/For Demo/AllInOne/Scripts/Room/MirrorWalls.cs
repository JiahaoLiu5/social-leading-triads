using System;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    public enum MirrorMode { All = 0, OwnWall = 1, Off = 2 }

    /// <summary>
    /// The three wall mirrors. Each is a fixed camera that renders into a texture. The cameras are rendered from here with
    /// a budget: on a headset at most one per frame, only those in view, and the wall in front of the own seat most often.
    /// </summary>
    public sealed class MirrorWalls : MonoBehaviour
    {
        /// <summary>A mirror, its camera, and the role that faces it.</summary>
        [Serializable]
        public sealed class Wall
        {
            public Renderer mirror;
            public Camera camera;
            public TriadRole role;
            [NonSerialized] public RenderTexture texture;
            [NonSerialized] public int lastFrame = -1000;
        }

        private static readonly int MainTex = Shader.PropertyToID("_MainTex");

        /// <summary>Boards and panels are private, mirrored text is unreadable, and markers belong to the own view.</summary>
        private static readonly string[] HiddenLayers = { "UI", "Hide For Mirror" };

        [SerializeField] private Wall[] walls = Array.Empty<Wall>();
        [SerializeField] private SharedSession session;
        [SerializeField] private LocalRig rig;
        [Tooltip("Frames between two pictures on a headset.")]
        [SerializeField] private int ownInterval = 2;
        [SerializeField] private int otherInterval = 6;

        private readonly Plane[] frustum = new Plane[6];

        public MirrorMode Mode { get; set; } = MirrorMode.All;

        private void Start()
        {
            bool mobile = Application.isMobilePlatform;
            var block = new MaterialPropertyBlock();
            foreach (Wall wall in walls)
            {
                wall.texture = mobile
                    ? new RenderTexture(768, 480, 24) { antiAliasing = 1 }
                    : new RenderTexture(1600, 1000, 24) { antiAliasing = 2 };
                wall.texture.name = "Mirror " + wall.role;
                wall.camera.enabled = false;
                wall.camera.targetTexture = wall.texture;
                wall.camera.stereoTargetEye = StereoTargetEyeMask.None;
                wall.camera.farClipPlane = 20f;
                wall.camera.cullingMask = ~LayerMask.GetMask(HiddenLayers);
                if (mobile) wall.camera.allowHDR = false;
                block.SetTexture(MainTex, wall.texture);
                wall.mirror.SetPropertyBlock(block);
            }
        }

        private void OnDestroy()
        {
            foreach (Wall wall in walls)
                if (wall.texture != null) wall.texture.Release();
        }

        private void LateUpdate()
        {
            TriadPlayer me = Roster.Local;
            TriadRole own = me != null && me.Role.HasSeat() ? me.Role : TriadRole.Leader;
            bool forced = session.IsNarrated && session.Script.Get(session.Step).mirrorsForced;
            MirrorMode mode = forced && Mode == MirrorMode.Off ? MirrorMode.OwnWall : Mode;
            if (mode == MirrorMode.Off) return;

            GeometryUtility.CalculateFrustumPlanes(rig.ViewCamera, frustum);
            Wall due = null;
            float mostOverdue = 0f;
            foreach (Wall wall in walls)
            {
                if (mode == MirrorMode.OwnWall && wall.role != own || !InView(wall)) continue;
                if (!Application.isMobilePlatform)
                {
                    wall.camera.Render();
                    continue;
                }
                float overdue = (Time.frameCount - wall.lastFrame) / (float)(wall.role == own ? ownInterval : otherInterval);
                if (overdue < 1f || overdue <= mostOverdue) continue;
                mostOverdue = overdue;
                due = wall;
            }
            if (due == null) return;
            due.lastFrame = Time.frameCount;
            due.camera.Render();
        }

        private bool InView(Wall wall)
        {
            Bounds bounds = wall.mirror.bounds;
            Vector3 toViewer = rig.ViewCamera.transform.position - bounds.center;
            return Vector3.Dot(toViewer, wall.camera.transform.forward) > 0f && GeometryUtility.TestPlanesAABB(frustum, bounds);
        }
    }
}
