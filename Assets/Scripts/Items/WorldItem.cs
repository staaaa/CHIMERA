using Interaction;
using Level_Generation;
using UnityEngine;

/// <summary>An item lying on the ground, it can be picked up. Items in the inventory are inactive.</summary>
[RequireComponent(typeof(Item))]
public class WorldItem : MonoBehaviour, IInteractable
{
    private const float DropDistance = 3.6f;
    private const float DropRadius = 0.3f;
    private const float FallAcceleration = 25f;
    private const float GroundGap = 0.02f;
    private const float PictureCellSize = 0.5f;
    private const float FullMessageTime = 1.5f;
    private static readonly Vector3 PickupMargin = Vector3.one * 0.2f;

    [Tooltip("How the item is turned when it lies on the ground.")]
    [SerializeField] private Vector3 groundRotation;

    private Item _item;
    private BoxCollider _collider;
    private GameObject _picture;
    private float _groundY;
    private float _fallSpeed;
    private bool _isFalling;
    private float _fullMessageEnd;

    public Item Item => _item != null ? _item : _item = GetComponent<Item>();
    public bool CanInteract => isActiveAndEnabled;
    public Vector3 Center => _collider != null ? _collider.bounds.center : transform.position;

    public string Prompt => Time.time < _fullMessageEnd ? "No space in the inventory" : $"[E] {Item.GetItemName()}";

    public void Interact(PlayerInteractor player)
    {
        if (!EquipmentManager.Instance.TryPutItemInInventory(Item)) _fullMessageEnd = Time.time + FullMessageTime;
    }

    /// <summary>Throws an item on the ground in front of the player.</summary>
    /// <param name="from">The middle of the player.</param>
    /// <param name="forward">Horizontal direction of the view.</param>
    public static void Drop(Item item, Vector3 from, Vector3 forward)
    {
        if (!item.TryGetComponent(out WorldItem worldItem)) worldItem = item.gameObject.AddComponent<WorldItem>();

        bool isBlocked = Physics.SphereCast(from, DropRadius, forward, out RaycastHit wall, DropDistance, GetGroundMask(), QueryTriggerInteraction.Ignore);
        Vector3 spot = from + forward * (isBlocked ? wall.distance : DropDistance);
        worldItem.Appear(spot, Quaternion.LookRotation(forward) * Quaternion.Euler(0f, 90f, 0f));
    }

    /// <summary>Shows the item at the spot, from there it falls on the ground.</summary>
    public void Appear(Vector3 spot, Quaternion rotation)
    {
        bool hasGround = Physics.Raycast(spot, Vector3.down, out RaycastHit ground, 200f, GetGroundMask(), QueryTriggerInteraction.Ignore);

        // Things left on a floor disappear together with it
        transform.SetParent(hasGround ? GetLevelPart(ground.collider) : null, true);
        transform.SetPositionAndRotation(spot, rotation * Quaternion.Euler(groundRotation));
        gameObject.SetActive(true);

        if (!ItemModel.Exists(Item)) ShowPicture();
        float lowest = _picture != null ? spot.y : ItemModel.GetBounds(transform, Matrix4x4.identity).min.y;
        FitCollider();

        _groundY = hasGround ? ground.point.y + GroundGap + spot.y - lowest : spot.y;
        _fallSpeed = 0f;
        _isFalling = hasGround;
    }

    private void Update()
    {
        if (!_isFalling) return;

        _fallSpeed += FallAcceleration * Time.deltaTime;
        Vector3 position = transform.position;
        position.y = Mathf.Max(_groundY, position.y - _fallSpeed * Time.deltaTime);
        transform.position = position;
        _isFalling = position.y > _groundY;
    }

    private static int GetGroundMask() => Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Enemy");

    private static Transform GetLevelPart(Collider ground)
    {
        Room room = ground.GetComponentInParent<Room>();
        if (room != null) return room.transform;
        Transition transition = ground.GetComponentInParent<Transition>();
        return transition != null ? transition.transform : null;
    }

    // An item without a model lies on the ground as its flat inventory picture
    private void ShowPicture()
    {
        if (_picture != null) return;

        Sprite sprite = Item.GetSprite();
        _picture = new GameObject("Picture");
        _picture.transform.SetParent(transform, false);
        _picture.transform.localRotation = Quaternion.Euler(90f, -90f, 0f);
        if (sprite == null) return;

        _picture.AddComponent<SpriteRenderer>().sprite = sprite;
        (int width, int height) = Item.GetBaseDimensions();
        Vector2 size = sprite.bounds.size;
        _picture.transform.localScale = new Vector3(width * PictureCellSize / size.x, height * PictureCellSize / size.y, 1f);
    }

    // A trigger, so the player and enemies don't trip over items and shots go through them
    private void FitCollider()
    {
        if (_collider == null && !TryGetComponent(out _collider)) _collider = gameObject.AddComponent<BoxCollider>();
        _collider.isTrigger = true;

        if (_picture != null)
        {
            (int width, int height) = Item.GetBaseDimensions();
            _collider.center = Vector3.zero;
            _collider.size = new Vector3(height * PictureCellSize, 0f, width * PictureCellSize) + PickupMargin;
            return;
        }
        Bounds bounds = ItemModel.GetBounds(transform, transform.worldToLocalMatrix);
        _collider.center = bounds.center;
        _collider.size = bounds.size + PickupMargin;
    }
}
