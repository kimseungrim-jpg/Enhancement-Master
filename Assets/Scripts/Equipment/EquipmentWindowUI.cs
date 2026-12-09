using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 가방과 장착 칸의 우클릭을 받아 장비 메뉴를 열고 착용한 장비를 화면에 표시한다.
/// </summary>
public sealed class EquipmentWindowUI : MonoBehaviour
{
    [Header("장비창")]
    [SerializeField] private GameObject equipmentPanel;
    [SerializeField] private EquipmentSlotClick[] bagClicks = new EquipmentSlotClick[5];
    [SerializeField] private EquipmentSlotClick[] wornClicks = new EquipmentSlotClick[6];
    [SerializeField] private TMP_Text[] wornLabels = new TMP_Text[6];

    private readonly EquipmentSlotView[] wornViews = new EquipmentSlotView[6];

    [Header("우클릭 메뉴")]
    [SerializeField] private RectTransform menuLayer;
    [SerializeField] private RectTransform actionButton;
    [SerializeField] private TMP_Text actionLabel;

    private static readonly string[] WearNames = { "무기", "상의", "하의", "투구", "신발", "장갑" };
    private PlayerEquipment playerEquipment;
    private EquipmentInstance menuItem;
    private int menuIndex;
    private bool fromBag;

    private EquipmentInventory inventory;
    private Func<bool> isBlocked;
    private Action inventoryChanged;
    private Action<string> showMessage;
    private bool GearBlocked => isBlocked();

    /// <summary>
    /// Awake에서 기존 가방을 만든 직후 슬롯에 우클릭 동작을 연결한다.
    /// </summary>
    public void Initialize(EquipmentInventory bag, PlayerEquipment gear, Func<bool> blocked, Action changed, Action<string> message)
    {
        if (playerEquipment != null) return;
        if (bag == null || gear == null || blocked == null || changed == null || message == null)
            throw new ArgumentException("장비창에 필요한 가방, 착용 정보 또는 UI 함수가 없습니다.");

        if (!equipmentPanel || !menuLayer || !actionButton || !actionLabel ||
            !ValidSlots(bagClicks, bag.Capacity) || !ValidSlots(wornClicks, 6) ||
            !ValidSlots(wornLabels, 6))
        {
            Debug.LogError("장비창 패널, 메뉴, 가방 슬롯과 착용 슬롯 연결을 확인하세요.", this);
            return;
        }

        inventory = bag;
        playerEquipment = gear;
        isBlocked = blocked;
        inventoryChanged = changed;
        showMessage = message;
        for (int i = 0; i < bagClicks.Length; i++)
        {
            int index = i;
            bagClicks[i].RightClick = pos => OpenGearMenu(true, index, pos);
        }
        for (int i = 0; i < wornClicks.Length; i++)
        {
            int index = i;

            wornViews[i] = EquipmentSlotView.Bind(wornLabels[i]);

            wornClicks[i].RightClick = pos => OpenGearMenu(false, index, pos);
        }
        // 슬롯과 UI는 같은 씬에서 함께 사용하며, Awake에서 한 번만 연결한다.
        CloseGearMenu();
        equipmentPanel.SetActive(false);
        RefreshWornSlots();
    }

    private void OnDisable() => CloseGearMenu();

    private void OnDestroy()
    {
        if (playerEquipment == null) return;
        // 가방 슬롯이 장비창보다 오래 남아도 사라진 장비창에 입력을 보내지 않게 한다.
        foreach (var slot in bagClicks) if (slot) slot.RightClick = null;
        foreach (var slot in wornClicks) if (slot) slot.RightClick = null;
    }

    private static bool ValidSlots<T>(T[] values, int count) where T : UnityEngine.Object
        => values != null && values.Length == count && Array.TrueForAll(values, x => x != null);

    /// <summary>
    /// 장비창 버튼에서 패널을 열고, 다시 누르거나 닫기를 누르면 닫는다.
    /// </summary>
    public void ToggleEquipmentWindow()
    {
        if (playerEquipment == null) return;
        CloseGearMenu();

        // 의뢰 처리 중에도 이미 열린 장비창은 닫을 수 있다.
        if (!equipmentPanel.activeSelf && GearBlocked) return;
        equipmentPanel.SetActive(!equipmentPanel.activeSelf);
        if (equipmentPanel.activeSelf) RefreshWornSlots();
    }

    /// <summary>
    /// 슬롯을 우클릭하면 그 칸의 장비를 기억하고 마우스 위치에 장착 또는 해제 메뉴를 띄운다.
    /// </summary>
    private void OpenGearMenu(bool bag, int index, Vector2 position)
    {
        CloseGearMenu();
        if (!isActiveAndEnabled || GearBlocked) return;
        menuItem = bag ? inventory.GetEquipment(index) : playerEquipment.GetEquipped((WearSlot)index);
        if (menuItem == null) return;
        if (bag && menuItem.IsDestroyed)
        {
            showMessage("파괴된 장비는 착용할 수 없습니다.");
            menuItem = null;
            return;
        }
        fromBag = bag;
        menuIndex = index;
        actionLabel.text = bag ? "장착" : "해제";
        menuLayer.SetAsLastSibling();
        menuLayer.gameObject.SetActive(true);
        Canvas.ForceUpdateCanvases();
        var canvas = menuLayer.GetComponentInParent<Canvas>().rootCanvas;
        var cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(menuLayer, position, cam, out var p))
        {
            // 버튼의 피벗은 좌측 상단. 화면 가장자리에서도 메뉴 전체가 보이게 한다.
            Rect r = menuLayer.rect;
            actionButton.localPosition = new Vector3(
                Mathf.Clamp(p.x, r.xMin, r.xMax - actionButton.rect.width),
                Mathf.Clamp(p.y, r.yMin + actionButton.rect.height, r.yMax), 0);
        }
    }

    /// <summary>
    /// 메뉴 버튼에서 우클릭했던 장비를 다시 확인하고 성공하면 가방과 장비창을 함께 갱신한다.
    /// </summary>
    public void ConfirmGearAction()
    {
        var item = menuItem;
        CloseGearMenu();
        if (item == null || GearBlocked) return;
        bool ok = fromBag ? playerEquipment.TryEquipFromInventory(menuIndex, item)
                          : playerEquipment.TryUnequip((WearSlot)menuIndex, item);
        if (!ok)
        {
            showMessage(fromBag ? "선택한 장비를 착용할 수 없습니다." : "해제할 수 없습니다. 가방의 빈칸을 확인하세요.");
            return;
        }
        inventoryChanged();
        RefreshWornSlots();
        showMessage(fromBag ? "장비를 착용했습니다." : "장비를 해제했습니다.");
    }

    /// <summary>
    /// 메뉴 바깥을 클릭하거나 작업을 확정하면 우클릭 대상을 잊고 메뉴를 닫는다.
    /// </summary>
    public void CloseGearMenu()
    {
        menuItem = null;
        if (menuLayer) menuLayer.gameObject.SetActive(false);
    }

    private void RefreshWornSlots()
    {
        for (int i = 0; i < wornLabels.Length; i++)
        {
            var item = playerEquipment.GetEquipped((WearSlot)i);

            if (wornViews[i] != null)
            {
                wornViews[i].Refresh(item);
                continue;
            }

            wornLabels[i].text = WearNames[i] + "\n" + (item == null ? "비어 있음" :
                $"{item.Data.DisplayName} +{item.EnhacementLevel}");
        }
    }
}