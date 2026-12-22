using Equipment;
using UnityEngine;

/// <summary>Shows the models of items held in hands in front of the camera, and trails of their shots.</summary>
public class HeldItemView : MonoBehaviour
{
    private const float TrailTime = 0.05f;
    private const float TrailWidth = 0.03f;

    [SerializeField] private Transform playerCamera;
    [SerializeField] private Material trailMaterial;
    [Tooltip("Position of the right hand in front of the camera, the left one is mirrored.")]
    [SerializeField] private Vector3 handPosition = new Vector3(0.28f, -0.22f, 0.65f);
    [Tooltip("Smaller models close to the camera look the same, but don't go into walls.")]
    [SerializeField] private float modelScale = 0.6f;

    private readonly Hand _left = new Hand(GearType.LEFTHAND, -1f);
    private readonly Hand _right = new Hand(GearType.RIGHTHAND, 1f);

    private class Hand
    {
        public readonly GearType Slot;
        public readonly float Side;
        public Item Item;
        public GameObject Model;
        public Vector3 Muzzle;
        public LineRenderer Trail;
        public float TrailEnd;

        public Hand(GearType slot, float side)
        {
            Slot = slot;
            Side = side;
        }
    }

    public GameObject GetModel(GearType slot) => GetHand(slot).Model;

    public void ShowShot(GearType slot, Vector3 end)
    {
        Hand hand = GetHand(slot);
        Refresh(hand);
        if (hand.Model == null) return;

        if (hand.Trail == null) hand.Trail = CreateTrail();
        hand.Trail.SetPosition(0, hand.Model.transform.TransformPoint(hand.Muzzle));
        hand.Trail.SetPosition(1, end);
        hand.Trail.enabled = true;
        hand.TrailEnd = Time.time + TrailTime;
    }

    private void LateUpdate()
    {
        Refresh(_left);
        Refresh(_right);
    }

    private Hand GetHand(GearType slot) => slot == GearType.LEFTHAND ? _left : _right;

    private void Refresh(Hand hand)
    {
        if (hand.Trail != null && Time.time >= hand.TrailEnd) hand.Trail.enabled = false;

        Item item = null;
        if (EquipmentManager.Instance != null) EquipmentManager.Instance.GetItemInGearSlot(hand.Slot, out item);
        if (item == hand.Item) return;

        hand.Item = item;
        if (hand.Model != null) Destroy(hand.Model);
        hand.Model = null;
        if (item == null || !ItemModel.Exists(item)) return;

        hand.Model = ItemModel.CreateCopy(item, playerCamera);
        hand.Model.transform.localPosition = new Vector3(handPosition.x * hand.Side, handPosition.y, handPosition.z);
        hand.Model.transform.localScale = Vector3.one * modelScale;
        Bounds bounds = ItemModel.GetBounds(hand.Model.transform, hand.Model.transform.worldToLocalMatrix);
        hand.Muzzle = bounds.center + Vector3.forward * bounds.extents.z;
    }

    private LineRenderer CreateTrail()
    {
        var trail = new GameObject("Shot Trail").AddComponent<LineRenderer>();
        trail.transform.SetParent(transform, false);
        trail.sharedMaterial = trailMaterial;
        trail.widthMultiplier = TrailWidth;
        trail.positionCount = 2;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return trail;
    }
}
