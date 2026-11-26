using System.Collections.Generic;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Small spheres at the tracked hands of everybody who is moved by somebody else, next to the displayed hands. Only on
    /// this client, and not in the mirrors.
    /// </summary>
    [DefaultExecutionOrder(20)]
    public sealed class RawHandMarkers : MonoBehaviour
    {
        private const int HandCount = 6;

        [SerializeField] private Material material;
        [SerializeField] private float radius = 0.02f;

        private readonly Transform[] markers = new Transform[HandCount];

        public bool Visible { get; set; }

        private void Start()
        {
            for (int i = 0; i < HandCount; i++)
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(go.GetComponent<Collider>());
                go.name = "Raw Hand " + (i + 1);
                go.layer = gameObject.layer;
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * (radius * 2f);
                go.SetActive(false);
                markers[i] = go.transform;
            }
        }

        private void LateUpdate()
        {
            int used = 0;
            IReadOnlyList<TriadPlayer> players = Roster.All;
            for (int i = 0; Visible && i < players.Count && used < HandCount; i++)
            {
                TriadPlayer p = players[i];
                if (!p.HasBody || p.IsGhost || p.applier.Source == null) continue;
                Place(used++, p.leftHand.position);
                Place(used++, p.rightHand.position);
            }
            for (int i = used; i < HandCount; i++)
                if (markers[i].gameObject.activeSelf) markers[i].gameObject.SetActive(false);
        }

        private void Place(int index, Vector3 position)
        {
            markers[index].position = position;
            if (!markers[index].gameObject.activeSelf) markers[index].gameObject.SetActive(true);
        }
    }
}
