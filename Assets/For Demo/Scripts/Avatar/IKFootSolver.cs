using UnityEngine;

/// <summary>
/// Procedural foot placement. A foot stays planted until the ground point below the body has moved far enough,
/// then it steps there along an arc. The two feet never step at the same time.
/// </summary>
public class IKFootSolver : MonoBehaviour
{
    [Tooltip("Set at runtime: true when the last step went mostly forward or backward.")]
    public bool isMovingForward;

    [SerializeField] LayerMask terrainLayer = default;
    [SerializeField] Transform body = default;
    [SerializeField] IKFootSolver otherFoot = default;
    [SerializeField] float speed = 4;
    [SerializeField] float stepDistance = .2f;
    [SerializeField] float stepLength = .2f;
    [SerializeField] float sideStepLength = .1f;

    [SerializeField] float stepHeight = .3f;
    [SerializeField] Vector3 footOffset = default;

    public Vector3 footRotOffset;
    public float footYPosOffset = 0.1f;

    public float rayStartYOffset = 0;
    public float rayLength = 1.5f;

    private float footSpacing;
    private Vector3 oldPosition, currentPosition, newPosition;
    private float lerp;

    private void Start()
    {
        footSpacing = transform.localPosition.x;
        currentPosition = newPosition = oldPosition = transform.position;
        lerp = 1;
    }

    private void Update()
    {
        if (body == null) return;

        transform.position = currentPosition + Vector3.up * footYPosOffset;
        transform.localRotation = Quaternion.Euler(footRotOffset);

        Vector3 origin = body.position + body.right * footSpacing + Vector3.up * rayStartYOffset;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, terrainLayer.value) && ShouldStep(hit.point))
            StartStep(hit.point);

        if (lerp < 1)
        {
            currentPosition = Vector3.Lerp(oldPosition, newPosition, lerp);
            currentPosition.y += Mathf.Sin(lerp * Mathf.PI) * stepHeight;
            lerp += Time.deltaTime * speed;
        }
        else
        {
            oldPosition = newPosition;
        }
    }

    /// <summary>Puts the foot on the ground below the body at once. Call it after the avatar was moved to another place.</summary>
    public void Snap()
    {
        if (body == null) return;
        Vector3 origin = body.position + body.right * footSpacing + Vector3.up * rayStartYOffset;
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, rayLength, terrainLayer.value))
            oldPosition = currentPosition = newPosition = hit.point;
        lerp = 1f;
        transform.position = currentPosition + Vector3.up * footYPosOffset;
    }

    public bool IsMoving()
    {
        return lerp < 1;
    }

    private bool ShouldStep(Vector3 groundPoint)
    {
        bool otherFootMoving = otherFoot != null && otherFoot.IsMoving();
        return lerp >= 1 && !otherFootMoving && Vector3.Distance(newPosition, groundPoint) > stepDistance;
    }

    private void StartStep(Vector3 groundPoint)
    {
        lerp = 0;
        Vector3 direction = Vector3.ProjectOnPlane(groundPoint - currentPosition, Vector3.up).normalized;

        float angle = Vector3.Angle(body.forward, direction);
        isMovingForward = angle < 50 || angle > 130;

        float length = isMovingForward ? stepLength : sideStepLength;
        newPosition = groundPoint + direction * length + footOffset;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(newPosition, 0.1f);
    }
}
