using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 가방과 착용 슬롯에 장비 아이콘이나 이름을 표시하고, 강화 단계는 따로 보여 준다.
/// </summary>
[DisallowMultipleComponent]
public sealed class EquipmentSlotView : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text levelText;

    internal bool HasDisplayFields => nameText && levelText && iconImage
        && nameText != levelText && iconImage.gameObject != gameObject
        && nameText.GetComponentInParent<EquipmentSlotView>(true) == this;

    /// <summary>
    /// 가방 슬롯을 만들거나 모루를 초기화할 때 각 슬롯에 지정한 이름 텍스트를 사용한다.
    /// </summary>
    internal void BindDisplay()
    {
        Bind(nameText);
    }

    [SerializeField] private TMP_Text nameText;

    /// <summary>
    /// 가방과 장비창을 초기화할 때 기존 이름 텍스트로 이 슬롯의 표시 컴포넌트를 찾는다.
    /// </summary>
    public static EquipmentSlotView Bind(TMP_Text label)
    {
        // 장비창이 닫힌 상태에서도 착용 슬롯을 찾을 수 있어야 한다.
        var view = label.GetComponentInParent<EquipmentSlotView>(true);
        if (view == null)
            return null;

        if (view.iconImage == null || view.levelText == null || view.levelText == label || view.iconImage.gameObject == view.gameObject)
        {
            Debug.LogError("슬롯 자식의 Icon Image와 Level Text를 확인하세요. 이름과 강화 수치는 서로 다른 텍스트에 연결하세요.", view);
            return null;
        }

        view.nameText = label;
        // 아이콘과 글자가 슬롯의 좌클릭과 우클릭을 가로채지 않게 한다.
        view.iconImage.raycastTarget = false;
        view.nameText.raycastTarget = false;
        view.levelText.raycastTarget = false;
        view.iconImage.preserveAspect = true;
        return view;
    }

    /// <summary>
    /// 가방이나 장비창을 갱신할 때 호출한다. 빈칸은 이전 장비의 그림과 글자를 지운다.
    /// </summary>
    public void Refresh(EquipmentInstance item, bool selected = false)
    {
        Sprite icon = item == null ? null : item.Data.Icon;
        iconImage.sprite = icon;
        iconImage.enabled = icon != null;
        levelText.text = item == null ? "" : $"+{item.EnhacementLevel}";

        string label = item != null && icon == null ? item.Data.DisplayName : "";
        // 그림을 표시할 때도 강화 대상과 파괴 상태를 확인할 수 있게 한다.
        if (item != null && item.IsDestroyed)
            label += "(파괴됨)";
        if (item != null && selected)
            label = "[선택]" + label;

        nameText.text = label;
    }
}
