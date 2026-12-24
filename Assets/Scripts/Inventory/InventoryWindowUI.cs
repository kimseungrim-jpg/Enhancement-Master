using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 가방 창을 열고 닫으며, 가방 칸 수에 맞춰 슬롯을 만들고 각 칸의 좌클릭과 우클릭을 연결한다.
/// </summary>
public sealed class InventoryWindowUI : MonoBehaviour
{
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private RectTransform content;
    [SerializeField] private EquipmentSlotView slotPrefab;

    private readonly List<EquipmentSlotView> views = new List<EquipmentSlotView>();
    private readonly List<UnityAction> listeners = new List<UnityAction>();
    private EnhancementTestUI owner;
    private EquipmentWindowUI gear;
    private EquipmentInventory inventory;

    /// <summary>
    /// EnhancementTestUI.Awake에서 가방을 만든 직후 프리팹 연결을 확인하고 첫 화면의 가방을 닫는다.
    /// </summary>
    internal bool Initialize(EnhancementTestUI source, EquipmentInventory bag, EquipmentWindowUI window)
    {
        if (!inventoryPanel || !content || !slotPrefab || !content.IsChildOf(inventoryPanel.transform)
            || content.childCount != 0 || !slotPrefab.GetComponent<Button>()
            || !slotPrefab.GetComponent<EquipmentSlotClick>() || !slotPrefab.HasDisplayFields
            || slotPrefab.GetComponent<Button>().onClick.GetPersistentEventCount() != 0)
        {
            Debug.LogError("가방 패널과 빈 Content, 슬롯 프리팹의 Button(빈 On Click), EquipmentSlotClick, 이름·아이콘·단계를 확인하세요.", this);
            return false;
        }

        owner = source;
        inventory = bag;
        gear = window;
        inventoryPanel.SetActive(false);
        return true;
    }

    /// <summary>
    /// 가방 버튼과 닫기 버튼에서 호출한다. 
    /// 창을 닫아도 모루에 올린 장비는 유지한다.
    /// </summary>
    public void ToggleInventoryWindow()
    {
        if (inventory == null) return;
        if (gear) gear.CloseGearMenu();
        inventoryPanel.SetActive(!inventoryPanel.activeSelf);
    }

    /// <summary>
    /// 의뢰 제출이나 포기에서 장비를 선택해야 할 때 이미 열려 있는 가방은 그대로 둔다.
    /// </summary>
    internal void Open()
    {
        if (inventory == null) return;
        if (gear) gear.CloseGearMenu();
        inventoryPanel.SetActive(true);
    }

    /// <summary>
    /// EnhancementTestUI.RefreshUI에서 호출한다. 
    /// 처음 표시하거나 가방을 확장했을 때 부족한 칸만 만든다.
    /// </summary>
    internal void Refresh(int selectedIndex)
    {
        while (views.Count < inventory.Capacity)
        {
            int index = views.Count;
            var view = Instantiate(slotPrefab, content);
            view.BindDisplay();
            // 복제한 버튼마다 생성 시점의 번호를 기억한다. 창을 다시 열 때는 등록하지 않는다.
            UnityAction select = () => owner.OnSlotClicked(index);
            view.GetComponent<Button>().onClick.AddListener(select);
            if (gear)
                view.GetComponent<EquipmentSlotClick>().RightClick = pos =>
                {
                    if (gear) gear.OpenBagMenu(index, pos);
                };
            listeners.Add(select);
            views.Add(view);
            view.gameObject.SetActive(true);
        }

        for (int i = 0; i < views.Count; i++)
            views[i].Refresh(inventory.GetEquipment(i), i == selectedIndex);
    }

    /// <summary>
    /// 가방 UI가 제거되면 남아 있는 슬롯이 이전 UI에 클릭을 전달하지 않도록 연결을 해제한다.
    /// </summary>
    private void OnDestroy()
    {
        for (int i = 0; i < views.Count; i++)
        {
            if (!views[i]) continue;
            var button = views[i].GetComponent<Button>();
            var click = views[i].GetComponent<EquipmentSlotClick>();
            if (button) button.onClick.RemoveListener(listeners[i]);
            if (click) click.RightClick = null;
        }
    }
}
