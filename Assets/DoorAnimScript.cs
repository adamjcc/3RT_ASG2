using UnityEngine;

[DisallowMultipleComponent]
public sealed class DoorAnimScript : MonoBehaviour
{
    private const string DoorOneName = "door1";
    private const string DoorTwoName = "door2";

    [Header("Door Movement")]
    [SerializeField, Min(0f)] private float slideDistance = 1.25f;
    [SerializeField, Min(0.01f)] private float moveSpeed = 2.5f;
    [SerializeField, Min(0f)] private float triggerPadding = 0.15f;

    private Vector3 closedLocalPosition;
    private Vector3 openLocalPosition;
    private Transform trackedPlayer;
    private bool shouldOpen;

    private bool hasFixedTriggerVolume;
    private bool fixedTriggerIsBox;
    private Matrix4x4 triggerWorldToLocal;
    private Vector3 triggerCenter;
    private Vector3 triggerHalfSize;
    private Bounds triggerWorldBounds;

    /// <summary>
    /// Records the panel positions and the trigger's original, stationary area.
    /// </summary>
    private void Awake()
    {
        closedLocalPosition = transform.localPosition;

        float direction = GetSlideDirection();
        openLocalPosition = closedLocalPosition + (Vector3.forward * direction * slideDistance);

        CacheTriggerVolume();
    }

    /// <summary>
    /// Moves toward the current target at a frame-rate-independent speed.
    /// </summary>
    private void Update()
    {
        if (trackedPlayer != null && hasFixedTriggerVolume)
        {
            shouldOpen = IsInsideOriginalTrigger(trackedPlayer.position);
        }
        else if (trackedPlayer == null)
        {
            shouldOpen = false;
        }

        Vector3 targetPosition = shouldOpen ? openLocalPosition : closedLocalPosition;
        transform.localPosition = Vector3.MoveTowards(
            transform.localPosition,
            targetPosition,
            moveSpeed * Time.deltaTime);
    }

    /// <summary>
    /// Starts tracking the player when any collider in the tagged player hierarchy enters.
    /// </summary>
    private void OnTriggerEnter(Collider other)
    {
        if (TryGetPlayerTransform(other, out Transform player))
        {
            trackedPlayer = player;
            shouldOpen = true;
        }
    }

    /// <summary>
    /// Handles cases where the component becomes enabled while the player is already inside.
    /// </summary>
    private void OnTriggerStay(Collider other)
    {
        if (TryGetPlayerTransform(other, out Transform player))
        {
            trackedPlayer = player;
            shouldOpen = true;
        }
    }

    /// <summary>
    /// Provides a fallback for non-box triggers; box triggers use their cached starting area.
    /// </summary>
    private void OnTriggerExit(Collider other)
    {
        if (!hasFixedTriggerVolume && TryGetPlayerTransform(other, out Transform player) && player == trackedPlayer)
        {
            shouldOpen = false;
        }
    }

    /// <summary>
    /// Makes door1 slide right and door2 slide left along the imported model's local Z axis.
    /// </summary>
    private float GetSlideDirection()
    {
        if (string.Equals(gameObject.name, DoorTwoName, System.StringComparison.OrdinalIgnoreCase))
        {
            return -1f;
        }

        if (!string.Equals(gameObject.name, DoorOneName, System.StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogWarning(
                $"{nameof(DoorAnimScript)} on '{gameObject.name}' expected a door named '{DoorOneName}' or '{DoorTwoName}'. " +
                $"It will use the '{DoorOneName}' direction.",
                this);
        }

        return 1f;
    }

    /// <summary>
    /// Saves the initial trigger shape so it remains stationary while this panel moves.
    /// </summary>
    private void CacheTriggerVolume()
    {
        Collider[] colliders = GetComponents<Collider>();

        foreach (Collider currentCollider in colliders)
        {
            if (!currentCollider.isTrigger)
            {
                continue;
            }

            hasFixedTriggerVolume = true;
            triggerWorldBounds = currentCollider.bounds;

            if (currentCollider is BoxCollider boxCollider)
            {
                fixedTriggerIsBox = true;
                triggerWorldToLocal = boxCollider.transform.worldToLocalMatrix;
                triggerCenter = boxCollider.center;
                triggerHalfSize = boxCollider.size * 0.5f;
            }

            return;
        }

        Debug.LogWarning(
            $"{nameof(DoorAnimScript)} on '{gameObject.name}' needs an enabled trigger Collider on the same GameObject.",
            this);
    }

    /// <summary>
    /// Tests the player against the trigger where it began, not where the sliding panel moved it.
    /// </summary>
    private bool IsInsideOriginalTrigger(Vector3 playerWorldPosition)
    {
        if (!fixedTriggerIsBox)
        {
            Bounds paddedBounds = triggerWorldBounds;
            paddedBounds.Expand(triggerPadding * 2f);
            return paddedBounds.Contains(playerWorldPosition);
        }

        Vector3 localPosition = triggerWorldToLocal.MultiplyPoint3x4(playerWorldPosition) - triggerCenter;
        Vector3 paddedHalfSize = triggerHalfSize + (Vector3.one * triggerPadding);

        return Mathf.Abs(localPosition.x) <= paddedHalfSize.x
            && Mathf.Abs(localPosition.y) <= paddedHalfSize.y
            && Mathf.Abs(localPosition.z) <= paddedHalfSize.z;
    }

    /// <summary>
    /// Finds the tagged player even when its collider is on a nested child object.
    /// </summary>
    private static bool TryGetPlayerTransform(Collider other, out Transform player)
    {
        Transform current = other.transform;

        while (current != null)
        {
            if (current.CompareTag("Player"))
            {
                player = current;
                return true;
            }

            current = current.parent;
        }

        player = null;
        return false;
    }

    /// <summary>
    /// Keeps Inspector values within valid runtime ranges.
    /// </summary>
    private void OnValidate()
    {
        slideDistance = Mathf.Max(0f, slideDistance);
        moveSpeed = Mathf.Max(0.01f, moveSpeed);
        triggerPadding = Mathf.Max(0f, triggerPadding);
    }
}
