using Equipment;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class DragHandler : MonoBehaviour
{
    public static DragHandler Instance;

    [SerializeField] private RectTransform dragLayer;
    [SerializeField] private InputActionReference rotateItem;

    private ItemView _dragView;
    private IItemLayerManager _source;
    private Vector2 _dragOffset;
    private bool _isDragging;
    public bool IsDragging => _isDragging;
    private Camera _pressEventCamera;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
    }

    public void StartDrag(ItemView itemView, IItemLayerManager source, PointerEventData eventData)
    {
        _dragView = itemView;
        _source = source;
        _isDragging = true;
        _pressEventCamera = eventData.pressEventCamera;
        
        source.EraseFromRepositoryOnly(_dragView.GetItemRef());
        
        // Reset view to standard grid size (un-stretch if it came from GearLayer)
        _dragView.UpdateOrientation();

        RectTransform itemRect = _dragView.GetRectTransform();
        itemRect.localScale = Vector3.one;
        
        // Find the absolute top-left corner before changing pivot
        Vector3[] corners = new Vector3[4];
        itemRect.GetWorldCorners(corners);
        Vector3 topLeftWorld = corners[1];
        
        // Force standard pivot (0,1) for uniform dragging math
        itemRect.anchorMin = new Vector2(0, 1);
        itemRect.anchorMax = new Vector2(0, 1);
        itemRect.pivot = new Vector2(0, 1);
        
        itemRect.SetParent(dragLayer, true);

        // Snap visual top-left to where it was before reparenting/pivoting
        itemRect.position = topLeftWorld;

        Vector2 itemScreenPos = RectTransformUtility.WorldToScreenPoint(eventData.pressEventCamera, itemRect.position);
        _dragOffset = itemScreenPos - eventData.position;
        rotateItem.action.Enable();
        rotateItem.action.performed += RotateItem;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDragging) return;

        RectTransform itemRect = _dragView.GetRectTransform();
        Vector2 targetScreenPos = eventData.position + _dragOffset;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            dragLayer, targetScreenPos, eventData.pressEventCamera, out Vector2 localPoint);

        itemRect.localPosition = localPoint;
    }

    public void EndDrag(PointerEventData eventData)
    {
        if (!_isDragging) return;
        _isDragging = false;

        Item item = _dragView.GetItemRef();
        Camera camera = eventData.pressEventCamera;

        // Calculate the raw top-left corner of the item's visual representation.
        // ScreenToGridPlacement in InventoryLayer will handle adding half a cell safely in local space.
        RectTransform itemRect = _dragView.GetRectTransform();
        Vector2 dropScreenPos = RectTransformUtility.WorldToScreenPoint(camera, itemRect.position);

        // We use the mouse position to determine WHICH inventory panel the user is dropping into.
        IItemLayerManager target = EquipmentManager.Instance.GetLayerUnderScreenPosition(eventData.position, camera);

        if (target != null && target.TryPlaceItemAtScreenPosition(item, dropScreenPos, eventData.position, camera))
        {
            Destroy(_dragView.gameObject);
        }
        else
        {
            _source.PutItemIntoLayer(item);
            Destroy(_dragView.gameObject);
        }

        _dragView = null;
        _source = null;
        rotateItem.action.Disable();
        rotateItem.action.performed -= RotateItem;
    }

    private void RotateItem(InputAction.CallbackContext context)
    {
        _dragView.GetItemRef().RotateItem();
        _dragView.UpdateOrientation();

        RectTransform itemRect = _dragView.GetRectTransform();
        
        // Find the center of the item in screen space
        Vector3 centerLocal = new Vector3(itemRect.rect.width / 2f, -itemRect.rect.height / 2f, 0);
        Vector3 centerWorld = itemRect.TransformPoint(centerLocal);
        
        Vector2 centerScreen = RectTransformUtility.WorldToScreenPoint(_pressEventCamera, centerWorld);
        Vector2 topLeftScreen = RectTransformUtility.WorldToScreenPoint(_pressEventCamera, itemRect.position);

        // Snap offset so the center of the item is exactly under the mouse
        _dragOffset = topLeftScreen - centerScreen;
        
        // Immediately apply position to snap visually without waiting for mouse move
        Vector2 targetScreenPos = Mouse.current.position.ReadValue() + _dragOffset;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            dragLayer, targetScreenPos, _pressEventCamera, out Vector2 localPoint);
        itemRect.localPosition = localPoint;
    }
}