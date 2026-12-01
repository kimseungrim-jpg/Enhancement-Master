using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 슬롯에서 우클릭한 위치를 장비 메뉴로 전달한다. 
/// 기존 버튼의 좌클릭 연결은 유지한다.
/// </summary>
public sealed class EquipmentSlotClick : MonoBehaviour, IPointerClickHandler
{
    internal Action<Vector2> RightClick;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right)
            RightClick?.Invoke(eventData.position);
    }
}