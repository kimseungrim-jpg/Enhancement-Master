using TMPro;
using UnityEngine;

/// <summary>
/// 인벤토리와 지갑을 생성하고 장비 추가/제거/강화를 연결
/// 슬롯 버튼은 Inspector에서 연결하고 데이터가 바뀐 직후 화면을 갱신
/// </summary>
public sealed class EnhancementTestUI : MonoBehaviour
{
    [SerializeField, Min(1)] private int initialCapacity = 15;

    [Header("테스트할 장비")]
    [SerializeField] private EquipmentData equipmentData;

    [Range(0, EquipmentInstance.MaxEchancementLevel)]
    [SerializeField] private int startingLevel;

    [Header("골드 테스트")]
    [Min(0)][SerializeField] private int startingGold = 1000;
    [Min(0)][SerializeField] private int goldToAdd = 500;
    [SerializeField] private TMP_Text goldText;
    [SerializeField] private TMP_Text debtText;

    [Header("인벤토리와 강화칸")]
    [SerializeField] private InventoryWindowUI inventoryWindow;
    [SerializeField] private EquipmentSlotView anvilView;

    [SerializeField] private TMP_Text selectedEquipmentText;
    [SerializeField] private TMP_Text resultText;

    [SerializeField] private TMP_Text enhancementInfoText;

    [Header("의뢰 테스트")]
    [SerializeField] private CommissionTestUI commissionUI;
    private bool CommissionBlocksActions => commissionUI != null && commissionUI.BlocksInventoryAction;

    [SerializeField] private EquipmentWindowUI equipmentWindowUI;
    private PlayerEquipment playerEquipment;

    private EquipmentInventory inventory;
    private EnhancementService enhancementService;
    private GoldWallet wallet;

    private int selectedSlotIndex = -1;

    private EquipmentInstance SelectedEquipment => selectedSlotIndex < 0 ? null : inventory.GetEquipment(selectedSlotIndex);

    /// <summary>
    /// 의뢰 제출이나 포기를 시작하면 장비를 고를 수 있도록 가방을 연다.
    /// </summary>
    public void OpenInventoryForCommission()
    {
        if (inventory != null) inventoryWindow.Open();
    }

    /// <summary>
    /// 가방 확장 시 원하는 전체 칸 수를 받는다. 
    /// 현재보다 작은 값으로 장비가 사라지는 것을 막는다.
    /// </summary>
    public void ExpandInventoryTo(int capacity)
    {
        if (inventory == null || capacity <= inventory.Capacity || CommissionBlocksActions) return;
        inventory.ExpandTo(capacity);
        RefreshUI();
    }
    
    /// <summary>
    /// 씬이 시작되면 가방과 모루를 연결하고 장비창과 의뢰창에 같은 가방을 전달
    /// </summary>
    private void Awake()
    {

        if (!inventoryWindow || !anvilView || !anvilView.HasDisplayFields)
        {
            Debug.LogError("가방 UI와 모루의 이름, 아이콘, 강화 단계 연결을 확인하세요.", this);
            return;
        }

        var bag = new EquipmentInventory(Mathf.Max(1, initialCapacity));
        if (!inventoryWindow.Initialize(this, bag, equipmentWindowUI)) return;
        inventory = bag;
        anvilView.BindDisplay();

        enhancementService = new EnhancementService();
        wallet = new GoldWallet(startingGold);

        playerEquipment = new PlayerEquipment(inventory);
        if (equipmentWindowUI != null)
            equipmentWindowUI.Initialize(inventory, playerEquipment, () => CommissionBlocksActions,
                RefreshAfterEquipmentChange, ShowMessage);

        RefreshUI();

        if (commissionUI != null)
            commissionUI.Initialize(this, inventory, wallet);
    }

    /// <summary>
    /// 테스트 장비 생성 버튼에서 호출
    /// 장비를 생성할 때마다 새 EquipmentInstance를 만들어 같은 종류의 장비라도 강화 단계와 파괴 여부를 따로 저장
    /// </summary>
    public void OnCreateEquipmentButtonClicked()
    {
        if (CommissionBlocksActions) return;

        if (inventory == null) return;

        if (equipmentData == null || equipmentData.EnhancementTable == null)
        {
            ShowMessage("테스트 장비 SO와 그 안의 강화표를 지정하세요");
            return;
        }

        EquipmentInstance newEquipment = new EquipmentInstance(equipmentData, startingLevel);

        bool added = inventory.TryAdd(newEquipment);

        ShowMessage(added ? "장비를 추가했습니다." : "장비 추가를 실패했습니다.");

        RefreshUI();
    }

    /// <summary>
    /// 가방의 슬롯 버튼을 누르면 생성할 때 지정한 칸 번호를 받는다.
    /// 빈칸을 누르면 선택을 해제하고 장비가 있으면 그 칸을 선택
    /// </summary>
    public void OnSlotClicked(int slotIndex)
    {
        if (inventory == null) return;

        if (slotIndex < 0 || slotIndex >= inventory.Capacity)
        {
            ShowMessage($"슬롯 번호는 0부터 {inventory.Capacity - 1}까지입니다.");
            return;
        }

        if (commissionUI != null && commissionUI.HandleSlotClick(inventory.GetEquipment(slotIndex))) return;

        selectedSlotIndex = inventory.GetEquipment(slotIndex) == null ? -1 : slotIndex;

        ShowMessage(selectedSlotIndex < 0 ? "선택을 해제했습니다." : commissionUI != null &&
            commissionUI.IsGoldEquipment(SelectedEquipment) ? "의뢰목표 달성 장비입니다! 제출해주세요!" : 
            "장비를 선택했습니다.");

        RefreshUI();
    }

    /// <summary>
    /// 강화 버튼에서 호출, 선택한 장비와 강화에 필요한 골드를 Service에 전달
    /// 결과 반영 후 슬롯과 강화칸, 잔액 표시를 갱신
    /// </summary>
    public void OnEnhanceButtonClicked()
    {
        if (CommissionBlocksActions) return;

        if (inventory == null) return;

        EquipmentInstance equipment = SelectedEquipment;

        if (equipment == null)
        {
            ShowMessage("강화할 장비를 선택하세요.");
            return;
        }

        EnhancementResult result = enhancementService.TryEnhance(equipment, wallet);

        switch (result)
        {
            case EnhancementResult.Success:
                ShowMessage("강화 성공");
                break;

            case EnhancementResult.Failure:
                ShowMessage("강화 실패 : 단계가 유지됩니다.");
                break;

            case EnhancementResult.Destroyed:
                ShowMessage("장비가 파괴되었습니다.");
                break;

            case EnhancementResult.InsufficientGold:
                ShowMessage("골드가 부족합니다.");
                break;

            case EnhancementResult.NotAttempted:
                ShowMessage(equipment.IsDestroyed ? "파괴된 장비입니다." : "최대 강화 단계입니다.");
                break;
        }

        if (commissionUI != null && commissionUI.IsGoldEquipment(equipment))
        {
            string previous = resultText != null ? resultText.text : result.ToString();
            ShowMessage(previous + "\n의뢰목표 달성한 장비입니다! 제출해주세요!");
        }

        RefreshUI();
    }

    /// <summary>
    /// 선택 장비 제거
    /// 제거한 장비를 계속 강화 대상으로 사용하지 않도록 선택도 해제
    /// </summary>
    public void OnRemoveSelectedButtonClicked()
    {
        if (CommissionBlocksActions) return;

        if (inventory == null) return;

        if (SelectedEquipment == null)
        {
            ShowMessage("제거할 장비를 선택하세요.");
            return;
        }

        if (!inventory.TryRemove(selectedSlotIndex))
        {
            ShowMessage("선택한 장비를 제거하지 못했습니다.");
            return;
        }

        selectedSlotIndex = -1;

        ShowMessage("선택한 장비를 제거했습니다.");

        RefreshUI();
    }

    /// <summary>
    /// 골드 추가 버튼에서 호출하여 같은 지갑에 테스트 금액을 지급
    /// </summary>
    public void OnAddGoldButtonClicked()
    {
        if (CommissionBlocksActions) return;

        if (wallet == null) return;

        wallet.AddGold(goldToAdd);

        ShowMessage($"{goldToAdd:N0} 골드를 추가했습니다.");
        RefreshUI();
    }

    /// <summary>
    /// 회수된 장비를 선택한 채로 남기지 않고 슬롯과 잔액을 갱신
    /// </summary>
    public void RefreshAfterCommissionChange()
    {
        selectedSlotIndex = -1;
        RefreshUI();
    }

    /// <summary>
    /// 장착 또는 해제가 끝나면 기존 강화 선택을 풀고 가방을 다시 표시한다.
    /// </summary>
    private void RefreshAfterEquipmentChange()
    {
        selectedSlotIndex = -1;
        RefreshUI();
    }

    /// <summary>
    /// 초기화와 각 버튼 처리 후 호출
    /// 강화 후 변경된 장비 일므과 강화 단계를 인벤토리 슬롯과 강화칸에 다시 표시
    /// </summary>
    private void RefreshUI()
    {
        inventoryWindow.Refresh(selectedSlotIndex);
        anvilView.Refresh(SelectedEquipment);

        if (selectedEquipmentText != null)
        {
            selectedEquipmentText.text = $"강화 대상: {GetEquipmentLabel(SelectedEquipment)}";
        }

        RefreshEnhancementInfo();

        if (goldText != null)
            goldText.text = $"골드: {wallet.Gold:N0}" + (debtText == null ? $"빚: {wallet.Debt:N0}" :"");
        if (debtText != null) debtText.text = $"빚: {wallet.Debt:N0}";
    }

    /// <summary>
    /// 강화 정보 표시 RefreshUI에서 호출하여 다음 강화의 확률과 비용을 표시
    /// 장비가 없거나 강화할 수 없는 상태라면 이전 장비의 수치 대신 안내를 표시한다.
    /// </summary>
    private void RefreshEnhancementInfo()
    {
        if (enhancementInfoText == null) return;

        EquipmentInstance equipment = SelectedEquipment;
        if (equipment == null)
        {
            enhancementInfoText.text = "";
            return;
        }

        if (equipment.IsDestroyed)
        {
            enhancementInfoText.text = "파괴된 장비는 강화할 수 없습니다.";
            return;
        }

        if (equipment.EnhacementLevel >= EquipmentInstance.MaxEchancementLevel)
        {
            enhancementInfoText.text = "최대 단계입니다.";
            return;
        }

        EnhancementTable table = equipment.Data.EnhancementTable;
        if (table == null)
        {
            enhancementInfoText.text = "장비 SO에 강화표가 없습니다.";
            return;
        }

        EnhancemenetStepData step = table.GetStep(equipment.EnhacementLevel);
        enhancementInfoText.text = $"성공: {step.SuccessChance:0.####}% 실패: {step.FailureChance:0.####}%\n" +
            $"파괴: {step.DestructionChance:0.####}% 골드: {step.GoldCost:N0}G";
    }

    /// <summary>
    /// RefreshUI에서 호출하여 장비 상태를 표시할 문자열을 생성
    /// </summary>
    private string GetEquipmentLabel(EquipmentInstance item)
    {
        if (item == null) return "비어 있음";

        string state = item.IsDestroyed ? "(파괴됨)" : "";

        return $"{item.Data.DisplayName} + {item.EnhacementLevel}{state}";
    }

    /// <summary>
    /// 각 버튼 처리 중 호출하여 안내와 결과를 Console 및 연결된 텍스트에 표시
    /// </summary>
    private void ShowMessage(string message)
    {
        Debug.Log(message, this);

        if(resultText != null)
            resultText.text = message;
    }
}
