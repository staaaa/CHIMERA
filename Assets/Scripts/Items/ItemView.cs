using System.Collections;
using Equipment;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//this class represents an item in inventory.
//the rectTransform is a border/parent reference of itemView prefab
public class ItemView : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private RectTransform rectTransform;
    [SerializeField] private RectTransform iconRectTransform;
    [SerializeField] private Image icon;
    

    private IItemLayerManager _itemLayer;
    private Item _itemRef;
    private Coroutine _hoverCoroutine;

    public void Setup(Item item)
    {
        Sprite iconSprite = item.GetSprite();
        int width = item.GetDimensions().Item1;
        int height = item.GetDimensions().Item2;
        
        rectTransform.sizeDelta = new Vector2(width * EquipmentManager.CellSize, height * EquipmentManager.CellSize);

        //set sprite and ref to item
        icon.sprite = iconSprite;
        _itemRef = item;
        UpdateOrientation();
    }
    
    public void UpdateOrientation()
    {
        var (effWidth, effHeight) = _itemRef.GetDimensions();
        rectTransform.sizeDelta = new Vector2(effWidth * EquipmentManager.CellSize, effHeight * EquipmentManager.CellSize);

        var (baseWidth, baseHeight) = _itemRef.GetBaseDimensions();

        iconRectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        iconRectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        iconRectTransform.pivot = new Vector2(0.5f, 0.5f);
        iconRectTransform.anchoredPosition = Vector2.zero;
        iconRectTransform.sizeDelta = new Vector2(baseWidth * EquipmentManager.CellSize, baseHeight * EquipmentManager.CellSize);

        float rotationZ = _itemRef.GetOrientation() == Orientation.ROTATED ? 90f : 0f;
        iconRectTransform.localRotation = Quaternion.Euler(0, 0, rotationZ);
    }

    public Item GetItemRef()
    {
        return _itemRef;
    }

    public RectTransform GetRectTransform()
    {
        return rectTransform;
    }

    public void SetItemLayer(IItemLayerManager itemLayer)
    {
        _itemLayer = itemLayer;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // Intentionally empty — drag starts in OnBeginDrag, not on click
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        CancelHover();
        EquipmentManager.Instance.HideTooltip();
        DragHandler.Instance.StartDrag(this, _itemLayer, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        DragHandler.Instance.OnDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        DragHandler.Instance.EndDrag(eventData);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (DragHandler.Instance != null && DragHandler.Instance.IsDragging) return;
        _hoverCoroutine = StartCoroutine(ShowTooltipAfterDelay(0.15f));
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        CancelHover();
        EquipmentManager.Instance.HideTooltip();
    }

    private IEnumerator ShowTooltipAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        
        if (DragHandler.Instance != null && DragHandler.Instance.IsDragging)
            yield break;
        
        EquipmentManager.Instance.ShowTooltip(_itemRef);
        _hoverCoroutine = null;
    }

    private void CancelHover()
    {
        if (_hoverCoroutine != null)
        {
            StopCoroutine(_hoverCoroutine);
            _hoverCoroutine = null;
        }
    }
}
