using System.Collections.Generic;
using Normal.Realtime;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// Opens the mouth of an avatar with the loudness of the voice. Networked players read the voice level of Normcore
    /// (microphone or received audio), simulated partners set SimulatedLevel.
    /// </summary>
    public sealed class MouthDriver : MonoBehaviour
    {
        /// <summary>One mesh with its blend shape and its largest weight.</summary>
        private struct Shape
        {
            public SkinnedMeshRenderer renderer;
            public int open;
            public int smile;
            public float openMax;
            public float smileMax;
        }

        [SerializeField] private AvatarDresser dresser;
        [Tooltip("Empty for simulated partners.")]
        [SerializeField] private RealtimeAvatarVoice voice;
        [SerializeField] private float sensitivity = 1.5f;
        [SerializeField] private float smoothSpeed = 20f;
        [Tooltip("The glTF avatars use weights from 0 to 1. Weights above 1 exaggerate the shape.")]
        [SerializeField] private float weightGain = 1.5f;

        /// <summary>A smaller level is silence. A weight of exactly 0 costs nothing to draw.</summary>
        private const float Silence = 0.002f;

        private readonly List<Shape> shapes = new List<Shape>();
        private float level;

        /// <summary>Speech level from 0 to 1 for people without a voice.</summary>
        public float SimulatedLevel { get; set; }

        /// <summary>Smoothed level.</summary>
        public float Level => level;

        private void OnEnable()
        {
            dresser.Dressed += Collect;
            Collect();
        }

        private void OnDisable() => dresser.Dressed -= Collect;

        private void Collect()
        {
            shapes.Clear();
            AddShape("Wolf3D_Head", 1.5f, 0.39f);
            AddShape("Wolf3D_Teeth", 0.8f, 0f);
        }

        private void AddShape(string mesh, float openMax, float smileMax)
        {
            if (!dresser.Slots.TryGetValue(mesh, out SkinnedMeshRenderer slot) || slot.sharedMesh == null) return;
            int open = slot.sharedMesh.GetBlendShapeIndex("mouthOpen");
            if (open < 0) return;
            int smile = slot.sharedMesh.GetBlendShapeIndex("mouthSmile");
            shapes.Add(new Shape { renderer = slot, open = open, smile = smile, openMax = openMax, smileMax = smileMax });
        }

        private void Update()
        {
            float input = voice != null && voice.enabled ? voice.voiceVolume : SimulatedLevel;
            float before = level;
            level = Mathf.Lerp(level, Mathf.Clamp01(input * sensitivity), Time.deltaTime * smoothSpeed);
            if (level < Silence) level = 0f;
            if (level == before) return;
            for (int i = 0; i < shapes.Count; i++)
            {
                Shape shape = shapes[i];
                shape.renderer.SetBlendShapeWeight(shape.open, level * shape.openMax * weightGain);
                if (shape.smile >= 0 && shape.smileMax > 0f)
                    shape.renderer.SetBlendShapeWeight(shape.smile, level * shape.smileMax * weightGain);
            }
        }
    }
}
