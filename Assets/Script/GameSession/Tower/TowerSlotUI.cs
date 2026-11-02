using UnityEngine;
using UnityEngine.EventSystems;

public class TowerSlotUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    #region Variables & Properties
    public int SlotIndex { get; private set; }

    private TowerPlacement towerPlacement;
    #endregion

    #region Public Methods
    public void Initialize(int slotIndex, TowerPlacement placement)
    {
        SlotIndex = slotIndex;
        towerPlacement = placement;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (towerPlacement == null) return;

        towerPlacement.OnSlotPointerDown(SlotIndex, eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (towerPlacement == null) return;

        towerPlacement.OnSlotDrag(eventData.position);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (towerPlacement == null) return;

        towerPlacement.OnSlotPointerUp(eventData.position);
    }
    #endregion
}
