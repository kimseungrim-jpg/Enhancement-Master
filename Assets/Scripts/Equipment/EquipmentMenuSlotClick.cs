using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 장비 메뉴 위에서 우클릭하면 마우스 아래의 가방 또는 착용 슬롯으로 클릭을 전달한다.
/// </summary>
[DisallowMultipleComponent]
public sealed class EquipmentMenuSlotClick : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private RectTransform menuLayer;

    private readonly List<RaycastResult> hits = new List<RaycastResult>();

    /// <summary>
    /// 메뉴 배경이나 장착·해제 버튼을 우클릭했을 때, 메뉴 바로 뒤에 보이는 슬롯을 찾는다.
    /// </summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Right || menuLayer == null)
            return;

        EventSystem.current.RaycastAll(eventData, hits);
        foreach (RaycastResult hit in hits)
        {
            if (hit.gameObject.transform.IsChildOf(menuLayer))
                continue;

            // 다른 창이 슬롯을 덮고 있으면 그 창 뒤의 장비까지 선택하지 않는다.
            GameObject target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit.gameObject);
            if (target != null && target.TryGetComponent(out EquipmentSlotClick slot) && slot.isActiveAndEnabled)
                slot.OnPointerClick(eventData);

            break;
        }
        hits.Clear();
    }
}
