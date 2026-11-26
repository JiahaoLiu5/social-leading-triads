using UnityEngine;
using Normal.Realtime;
using System.Collections;

public class NormcoreMouthDriver : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Sensitivity for mouth opening. Increase if mouth doesn't open enough.")]
    public float sensitivity = 8.0f; 

    [Tooltip("Smoothing speed. Higher = smoother but slower.")]
    public float smoothSpeed = 15.0f;
    
    [Tooltip("Maximum mouth openness (0-100). Prevents explosion.")]
    public float maxMouthOpen = 80.0f;

    [Header("Debug (Auto-Filled)")]
    [SerializeField] private SkinnedMeshRenderer targetMesh;
    [SerializeField] private RealtimeAvatarVoice avatarVoice;
    [SerializeField] private AudioOutput audioOutput; // Reference to the remote audio output
    [SerializeField] private RealtimeView rootRealtimeView;

    // Cache BlendShape Indices
    private int jawIndex = -1; // viseme_aa
    private int silIndex = -1; // viseme_sil
    
    private float currentWeight = 0f;
    private bool isLocal = false;
    private bool isInitialized = false;

    void Start()
    {
        // 1. Find the Root RealtimeView (to check ownership)
        rootRealtimeView = transform.root.GetComponent<RealtimeView>();
        if (rootRealtimeView == null) rootRealtimeView = GetComponentInParent<RealtimeView>();

        // 2. Find Normcore Components
        avatarVoice = GetComponent<RealtimeAvatarVoice>();
        
        // AudioOutput is usually added dynamically by Normcore at runtime, so we might need to wait for it
        StartCoroutine(InitializeRoutine());
    }

    IEnumerator InitializeRoutine()
    {
        // --- Step 1: Find the Mesh ---
        while (targetMesh == null)
        {
            var renderers = transform.root.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var r in renderers)
            {
                if (r.sharedMesh != null && r.sharedMesh.GetBlendShapeIndex("viseme_aa") != -1)
                {
                    targetMesh = r;
                    break;
                }
            }
            if (targetMesh == null) yield return new WaitForSeconds(0.5f);
        }

        // Cache indices
        jawIndex = targetMesh.sharedMesh.GetBlendShapeIndex("viseme_aa");
        silIndex = targetMesh.sharedMesh.GetBlendShapeIndex("viseme_sil");

        // --- Step 2: Identify Player Type ---
        if (rootRealtimeView != null && rootRealtimeView.isOwnedLocallySelf)
        {
            isLocal = true;
            Debug.Log("[MouthDriver] 👤 Local Player detected. Using RealtimeAvatarVoice.");
        }
        else
        {
            isLocal = false;
            Debug.Log("[MouthDriver] 🌐 Remote Player detected. Waiting for AudioOutput...");
            
            // For remote players, we need to find the AudioOutput component
            // Normcore adds this component at runtime to play incoming audio
            while (audioOutput == null)
            {
                audioOutput = GetComponent<AudioOutput>(); // Usually attached to the same object as RealtimeAvatarVoice
                if (audioOutput == null) audioOutput = GetComponentInChildren<AudioOutput>();
                
                yield return new WaitForSeconds(0.5f);
            }
            Debug.Log("[MouthDriver] ✅ AudioOutput found!");
        }

        isInitialized = true;
    }

    void Update()
    {
        if (!isInitialized || targetMesh == null) return;

        float rawVolume = 0f;

        // --- CORE LOGIC: Get Volume Data ---
        
        if (isLocal)
        {
            // Case A: Local Player -> Use VoiceVolume (Linear 0-1)
            if (avatarVoice != null)
            {
                rawVolume = avatarVoice.voiceVolume;
            }
        }
        else
        {
            // Case B: Remote Player -> Use AudioOutput dbLevel
            if (audioOutput != null)
            {
                // Convert Decibels (-42 to 0) to Linear (0 to 1) for animation
                float db = audioOutput.dbLevel;
                
                // Normal.Realtime uses -42 as the noise floor/silence
                if (db >= -42f)
                {
                    // Map -42dB...0dB to 0...1 range roughly
                    // Formula: pow(10, db/20) gives linear amplitude, but a simple remap often looks better for animation
                    // Let's use a normalized remap: (db + 42) / 42
                    float normalized = (db + 42f) / 42f;
                    rawVolume = Mathf.Clamp01(normalized);
                    
                    // Optional: Make small sounds more visible (non-linear curve)
                    rawVolume = rawVolume * rawVolume; 
                }
            }
        }

        // --- Animation Drive ---

        // 1. Calculate Target Weight
        float targetWeight = rawVolume * sensitivity * 100f;

        // 2. Safety Clamp
        targetWeight = Mathf.Clamp(targetWeight, 0f, maxMouthOpen);

        // 3. Smooth Interpolation
        currentWeight = Mathf.Lerp(currentWeight, targetWeight, Time.deltaTime * smoothSpeed);

        // 4. Apply to Mesh
        if (jawIndex != -1)
        {
            targetMesh.SetBlendShapeWeight(jawIndex, currentWeight);
        }

        // 5. Force Silence Viseme to 0 (to prevent conflict)
        if (silIndex != -1)
        {
            targetMesh.SetBlendShapeWeight(silIndex, 0f);
        }
    }
}






