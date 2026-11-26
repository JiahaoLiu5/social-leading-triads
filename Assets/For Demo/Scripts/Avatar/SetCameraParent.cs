using Normal.Realtime;
using UnityEngine;

/// <summary>
/// Attaches the scene camera to this transform when the avatar belongs to the local user, so the user looks through
/// the avatar's head. The camera goes back to its previous parent when the connection drops or the avatar is destroyed.
/// </summary>
public class SetCameraParent : MonoBehaviour
{
    [Tooltip("Camera to attach. Camera.main is used while this is empty.")]
    public Camera mainCamera;

    [Tooltip("Avatar root that carries the RealtimeView.")]
    public GameObject rootPrefab;

    private Realtime realtime;
    private Transform previousParent;
    private bool attached;

    private void Start()
    {
        RealtimeView view = rootPrefab != null ? rootPrefab.GetComponent<RealtimeView>() : null;
        if (view == null)
        {
            Debug.LogError("[SetCameraParent] Root Prefab needs a RealtimeView.", this);
            return;
        }
        if (!view.isOwnedLocallySelf) return;

        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null)
        {
            Debug.LogError("[SetCameraParent] No main camera found in the scene.", this);
            return;
        }

        Transform cameraTransform = mainCamera.transform;
        previousParent = cameraTransform.parent;
        cameraTransform.SetParent(transform, false);
        cameraTransform.localPosition = Vector3.zero;
        cameraTransform.localRotation = Quaternion.identity;
        attached = true;

        realtime = view.realtime;
        if (realtime != null) realtime.didDisconnectFromRoom += OnDisconnected;
    }

    private void OnDestroy()
    {
        if (realtime != null) realtime.didDisconnectFromRoom -= OnDisconnected;
        ReleaseCamera();
    }

    private void OnDisconnected(Realtime source)
    {
        ReleaseCamera();
    }

    private void ReleaseCamera()
    {
        if (!attached) return;
        attached = false;

        // Nothing to hand back while the scene itself is unloading.
        if (mainCamera == null || !gameObject.scene.isLoaded) return;

        if (mainCamera.transform.parent == transform)
            mainCamera.transform.SetParent(previousParent != null ? previousParent : null, true);
    }
}
