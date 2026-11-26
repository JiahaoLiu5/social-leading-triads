using UnityEngine;
using Normal.Realtime;
using System.Collections;
using System.Collections.Generic;

public class NormcoreMouthDriverNew : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Sensitivity for mouth opening. Controls how easily the volume reaches max values.")]
    public float sensitivity = 8.0f; 

    [Tooltip("Smoothing speed. Higher = smoother but slower response.")]
    public float smoothSpeed = 15.0f;
    
    [Header("BlendShape Names")]
    public string mouthOpenName = "mouthOpen";
    public string mouthSmileName = "mouthSmile";

    [Header("Debug (Auto-Filled)")]
    [SerializeField] private RealtimeAvatarVoice avatarVoice;
    [SerializeField] private AudioOutput audioOutput;
    [SerializeField] private RealtimeView rootRealtimeView;

    // --- Internal Class to hold per-mesh configuration ---
    private class MeshConfig
    {
        public SkinnedMeshRenderer renderer;
        public int openIndex;
        public int smileIndex;
        
        // We store the "Max Value" as a multiplier. 
        // Example: If Max is 1.5, when volume is 1.0, output is 1.5 * 100 = 150.
        public float maxOpenValue;  
        public float maxSmileValue; 
    }

    private List<MeshConfig> targetMeshes = new List<MeshConfig>();
    
    // We now smooth the VOLUME, not the weight, so we can distribute it to different meshes differently
    private float smoothedVolume = 0f; 
    private bool isLocal = false;
    private bool isInitialized = false;

    void Start()
    {
        rootRealtimeView = transform.root.GetComponent<RealtimeView>();
        if (rootRealtimeView == null) rootRealtimeView = GetComponentInParent<RealtimeView>();

        avatarVoice = GetComponent<RealtimeAvatarVoice>();
        
        StartCoroutine(InitializeRoutine());
    }

    IEnumerator InitializeRoutine()
    {
        targetMeshes.Clear();

        // Retry loop until we find the meshes
        while (targetMeshes.Count == 0)
        {
            var allRenderers = transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            
            foreach (var r in allRenderers)
            {
                if (r.sharedMesh == null) continue;

                string meshName = r.name;

                // --- RULE 1: Ignore Eyes ---
                if (meshName.Contains("EyeLeft") || meshName.Contains("EyeRight"))
                {
                    continue; // Do not add to list
                }

                // Check if this mesh actually has the mouthOpen blendshape
                int openIdx = r.sharedMesh.GetBlendShapeIndex(mouthOpenName);
                if (openIdx == -1) continue;

                // Get Smile Index (might be -1 if not present, which is fine)
                int smileIdx = r.sharedMesh.GetBlendShapeIndex(mouthSmileName);

                // Create Config Object
                MeshConfig config = new MeshConfig();
                config.renderer = r;
                config.openIndex = openIdx;
                config.smileIndex = smileIdx;

                // --- RULE 2: Configure Wolf3D_Head ---
                if (meshName.Contains("Wolf3D_Head"))
                {
                    // Max Open = 1.5, Max Smile = 0.39
                    config.maxOpenValue = 1.5f;
                    config.maxSmileValue = 0.39f;
                }
                // --- RULE 3: Configure Wolf3D_Teeth ---
                else if (meshName.Contains("Wolf3D_Teeth"))
                {
                    // Max Open = 0.8, Smile = 0 (No drive)
                    config.maxOpenValue = 0.8f;
                    config.maxSmileValue = 0f;
                }
                // --- Fallback for other parts (like Beard/Facewear) ---
                else
                {
                    // Default values if you add other accessories later
                    config.maxOpenValue = 1.0f;
                    config.maxSmileValue = 0.0f;
                }

                targetMeshes.Add(config);
            }

            if (targetMeshes.Count == 0) yield return new WaitForSeconds(0.5f);
        }

        Debug.Log($"[MouthDriver] Initialized. Driving {targetMeshes.Count} meshes with specific rules.");
        
        // Network Init Logic (Unchanged)
        if (rootRealtimeView != null && rootRealtimeView.isOwnedLocallySelf)
        {
            isLocal = true;
            Debug.Log("[MouthDriver] 👤 Local Player detected.");
        }
        else
        {
            isLocal = false;
            Debug.Log("[MouthDriver] 🌐 Remote Player detected. Waiting for AudioOutput...");
            while (audioOutput == null)
            {
                audioOutput = GetComponent<AudioOutput>();
                if (audioOutput == null) audioOutput = GetComponentInChildren<AudioOutput>();
                if (audioOutput == null) yield return new WaitForSeconds(0.5f);
            }
            Debug.Log("[MouthDriver] ✅ AudioOutput found!");
        }

        isInitialized = true;
    }

    void Update()
    {
        if (!isInitialized || targetMeshes.Count == 0) return;

        float rawVolume = 0f;

        // --- Core Logic: Get Volume (Unchanged) ---
        if (isLocal)
        {
            if (avatarVoice != null) rawVolume = avatarVoice.voiceVolume;
        }
        else
        {
            if (audioOutput != null)
            {
                float db = audioOutput.dbLevel;
                if (db >= -42f)
                {
                    float normalized = (db + 42f) / 42f;
                    rawVolume = Mathf.Clamp01(normalized);
                    // rawVolume = rawVolume * rawVolume; // Optional curve kept if you want
                }
            }
        }

        // --- Animation Drive ---

        // 1. Calculate Target Normalized Intensity (0.0 to 1.0 based on Sensitivity)
        float targetIntensity = rawVolume * sensitivity;
        targetIntensity = Mathf.Clamp01(targetIntensity); // Clamp to 0-1 range

        // 2. Smooth the INTENSITY globally
        smoothedVolume = Mathf.Lerp(smoothedVolume, targetIntensity, Time.deltaTime * smoothSpeed);

        // 3. Apply to meshes using their specific Max Values
        foreach (var config in targetMeshes)
        {
            if (config.renderer != null)
            {
                // Logic: FinalWeight = SmoothedVolume (0-1) * MaxValue * 100 (Unity Scale)
                
                // Drive Open
                float openWeight = smoothedVolume * config.maxOpenValue * 1.5f;
                config.renderer.SetBlendShapeWeight(config.openIndex, openWeight);

                // Drive Smile (Only if index exists and max value > 0)
                if (config.smileIndex != -1 && config.maxSmileValue > 0f)
                {
                    float smileWeight = smoothedVolume * config.maxSmileValue * 1.5f;
                    config.renderer.SetBlendShapeWeight(config.smileIndex, smileWeight);
                }
            }
        }
    }
}
