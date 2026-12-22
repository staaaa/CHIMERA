using System.Collections.Generic;
using UnityEngine;

/// <summary>A flat piece of a wall. Neighbouring segments of one wall count as the same surface.</summary>
public readonly struct WallSurface
{
    private const float MinSameDirection = 0.95f;
    private const float MaxSameDistance = 0.5f;

    public readonly Vector3 Normal;
    private readonly float _offset;

    public WallSurface(Vector3 normal, Vector3 point)
    {
        Normal = normal;
        _offset = Vector3.Dot(normal, point);
    }

    public bool IsSameAs(WallSurface other)
    {
        return Vector3.Dot(Normal, other.Normal) > MinSameDirection && Mathf.Abs(_offset - other._offset) < MaxSameDistance;
    }
}

/// <summary>Finds walls around the player. CharacterController decides if they are good for a wallrun.</summary>
public class WallrunChecker : MonoBehaviour
{
    // Ceilings, floors and door sills are tagged as walls too, only a vertical surface can be used for wallrun
    private const float MaxVerticalNormal = 0.3f;
    private const int SolidMask = Physics.DefaultRaycastLayers;

    [Tooltip("How far from the player's middle a wall still holds the player during a wallrun.")]
    [SerializeField] private float wallReach = 0.9f;
    [Tooltip("A wallrun can't start with the floor closer than this to the player's feet.")]
    [SerializeField] private float minGroundClearance = 0.5f;

    private readonly List<WallSurface> _touched = new List<WallSurface>();
    private float _touchTime = float.NegativeInfinity;
    private CapsuleCollider _capsule;

    private void Awake()
    {
        _capsule = GetComponent<CapsuleCollider>();
    }

    /// <summary>Walls touched in the last physics step.</summary>
    public IReadOnlyList<WallSurface> GetTouchedWalls()
    {
        if (Time.fixedTime - _touchTime > Time.fixedDeltaTime * 1.5f) _touched.Clear();
        return _touched;
    }

    /// <summary>Looks for the wall that the player runs on, also when they do not touch at the moment.</summary>
    public bool TryFollow(WallSurface wall, out WallSurface current)
    {
        current = wall;
        if (!Physics.Raycast(transform.position, -wall.Normal, out RaycastHit hit, wallReach, SolidMask, QueryTriggerInteraction.Ignore)
            || !hit.collider.CompareTag("Wall") || Mathf.Abs(hit.normal.y) > MaxVerticalNormal) return false;

        current = CreateSurface(hit.normal, hit.point);
        return true;
    }

    public bool IsHighEnough()
    {
        float distance = _capsule.height / 2f + minGroundClearance;
        return !Physics.Raycast(transform.position, Vector3.down, distance, SolidMask, QueryTriggerInteraction.Ignore);
    }

    private void OnCollisionStay(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Wall")) return;

        if (!Mathf.Approximately(_touchTime, Time.fixedTime)) _touched.Clear();
        _touchTime = Time.fixedTime;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            if (Mathf.Abs(contact.normal.y) <= MaxVerticalNormal) _touched.Add(CreateSurface(contact.normal, contact.point));
        }
    }

    private static WallSurface CreateSurface(Vector3 normal, Vector3 point)
    {
        normal.y = 0f;
        return new WallSurface(normal.normalized, point);
    }
}
