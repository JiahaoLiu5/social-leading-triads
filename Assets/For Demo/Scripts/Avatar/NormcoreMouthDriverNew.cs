using System.Collections;
using System.Collections.Generic;
using Normal.Realtime;
using UnityEngine;

/// <summary>
/// Opens the avatar's mouth with the loudness of the user's voice. The local avatar reads the microphone level from
/// RealtimeAvatarVoice, remote avatars read the level of the received audio from AudioOutput.
/// </summary>
public class NormcoreMouthDriverNew : MonoBehaviour
{
    private const float SearchIntervalSeconds = 0.5f;

    [Header("Settings")]
    [Tooltip("Voice level multiplier before clamping to 0..1. Higher values reach a fully open mouth sooner.")]
    public float sensitivity = 8.0f;

    [Tooltip("Smoothing rate. Higher values react faster and smooth less.")]
    public float smoothSpeed = 15.0f;

    [Tooltip("Multiplier for every blendshape weight. The glTF avatars in this project use weights from 0 to 1, "
        + "so weights above 1 exaggerate the shape.")]
    public float weightGain = 1.5f;

    [Tooltip("Received audio at or below this level counts as silence, in decibels. 0 dB opens the mouth fully.")]
    public float silenceDb = -42f;

    [Header("BlendShape Names")]
    public string mouthOpenName = "mouthOpen";
    public string mouthSmileName = "mouthSmile";

    [Header("Mesh Rules")]
    [Tooltip("Meshes whose name contains one of these texts are ignored.")]
    public string[] ignoredMeshNames = { "EyeLeft", "EyeRight" };

    [Tooltip("Meshes whose name contains this text use the head values.")]
    public string headMeshName = "Wolf3D_Head";
    public float headMaxOpen = 1.5f;
    public float headMaxSmile = 0.39f;

    [Tooltip("Meshes whose name contains this text use the teeth value.")]
    public string teethMeshName = "Wolf3D_Teeth";
    public float teethMaxOpen = 0.8f;

    [Tooltip("Value for every other mesh that has the mouth blendshape.")]
    public float otherMaxOpen = 1.0f;

    [Header("Debug (Auto-Filled)")]
    [SerializeField] private RealtimeAvatarVoice avatarVoice;
    [SerializeField] private AudioOutput audioOutput;
    [SerializeField] private RealtimeView rootRealtimeView;

    /// <summary>One driven mesh with its blendshape indices and limits.</summary>
    private class MeshConfig
    {
        public SkinnedMeshRenderer renderer;
        public int openIndex;
        public int smileIndex;
        public float maxOpenValue;
        public float maxSmileValue;
    }

    private readonly List<MeshConfig> targetMeshes = new List<MeshConfig>();
    private float smoothedVolume;
    private bool isLocal;
    private bool isInitialized;

    private void Start()
    {
        rootRealtimeView = transform.root.GetComponent<RealtimeView>();
        if (rootRealtimeView == null) rootRealtimeView = GetComponentInParent<RealtimeView>();
        avatarVoice = GetComponent<RealtimeAvatarVoice>();

        StartCoroutine(InitializeRoutine());
    }

    private IEnumerator InitializeRoutine()
    {
        // The avatar meshes are assigned at runtime, so wait until they are there.
        while (!CollectMeshes()) yield return new WaitForSeconds(SearchIntervalSeconds);

        isLocal = rootRealtimeView != null && rootRealtimeView.isOwnedLocallySelf;
        while (!isLocal && audioOutput == null)
        {
            audioOutput = GetComponentInChildren<AudioOutput>();
            if (audioOutput == null) yield return new WaitForSeconds(SearchIntervalSeconds);
        }

        Debug.Log($"[MouthDriver] Driving {targetMeshes.Count} meshes of the {(isLocal ? "local" : "remote")} avatar.");
        isInitialized = true;
    }

    private bool CollectMeshes()
    {
        targetMeshes.Clear();
        foreach (SkinnedMeshRenderer candidate in transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (candidate.sharedMesh == null || IsIgnored(candidate.name)) continue;

            int openIndex = candidate.sharedMesh.GetBlendShapeIndex(mouthOpenName);
            if (openIndex == -1) continue;

            var config = new MeshConfig
            {
                renderer = candidate,
                openIndex = openIndex,
                smileIndex = candidate.sharedMesh.GetBlendShapeIndex(mouthSmileName),
                maxOpenValue = otherMaxOpen,
                maxSmileValue = 0f,
            };
            if (candidate.name.Contains(headMeshName))
            {
                config.maxOpenValue = headMaxOpen;
                config.maxSmileValue = headMaxSmile;
            }
            else if (candidate.name.Contains(teethMeshName))
            {
                config.maxOpenValue = teethMaxOpen;
            }
            targetMeshes.Add(config);
        }
        return targetMeshes.Count > 0;
    }

    private bool IsIgnored(string meshName)
    {
        foreach (string ignored in ignoredMeshNames)
            if (!string.IsNullOrEmpty(ignored) && meshName.Contains(ignored)) return true;
        return false;
    }

    private void Update()
    {
        if (!isInitialized) return;

        // Smooth the level first, then scale it per mesh.
        float targetVolume = Mathf.Clamp01(ReadVolume() * sensitivity);
        smoothedVolume = Mathf.Lerp(smoothedVolume, targetVolume, Time.deltaTime * smoothSpeed);

        foreach (MeshConfig config in targetMeshes)
        {
            if (config.renderer == null) continue;

            config.renderer.SetBlendShapeWeight(config.openIndex, smoothedVolume * config.maxOpenValue * weightGain);
            if (config.smileIndex != -1 && config.maxSmileValue > 0f)
                config.renderer.SetBlendShapeWeight(config.smileIndex, smoothedVolume * config.maxSmileValue * weightGain);
        }
    }

    private float ReadVolume()
    {
        if (isLocal) return avatarVoice != null ? avatarVoice.voiceVolume : 0f;
        if (audioOutput == null) return 0f;

        // The comparison also rejects a level that is not a number, which would stay in the smoothed value forever.
        float level = audioOutput.dbLevel;
        return level >= silenceDb ? Mathf.InverseLerp(silenceDb, 0f, level) : 0f;
    }
}
