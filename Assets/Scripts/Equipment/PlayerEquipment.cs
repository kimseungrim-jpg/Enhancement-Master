using System;

public enum WearSlot { Weapon, Top, Bottom, Helmet, Shoes, Gloves }

/// <summary>
/// 착용한 장비를 부위별로 보관하고 가방과 장착 칸 사이에서 같은 장비 객체를 옮긴다.
/// </summary>
public sealed class PlayerEquipment
{
    private readonly EquipmentInventory inventory;
    private readonly EquipmentInstance[] worn = new EquipmentInstance[6];

    public PlayerEquipment(EquipmentInventory inventory)
    {
        this.inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
    }

    public EquipmentInstance GetEquipped(WearSlot slot) => worn[(int)slot];

    /// <summary>
    /// 가방의 장착 메뉴를 누르면 기존 장비를 선택한 가방 칸으로 돌려놓고 새 장비를 착용한다.
    /// </summary>
    public bool TryEquipFromInventory(int index, EquipmentInstance selected)
    {
        if (index < 0 || index >= inventory.Capacity || selected == null || selected.IsDestroyed)
            return false;

        WearSlot slot;

        switch (selected.Data.Type)
        {
            case EquipmentType.Sword:
            case EquipmentType.Bow:
            case EquipmentType.Staff: slot = WearSlot.Weapon; break;
            case EquipmentType.Top: slot = WearSlot.Top; break;
            case EquipmentType.Bottom: slot = WearSlot.Bottom; break;
            case EquipmentType.Helmet: slot = WearSlot.Helmet; break;
            case EquipmentType.Shoes: slot = WearSlot.Shoes; break;
            case EquipmentType.Gloves: slot = WearSlot.Gloves; break;
            default: return false;
        }

        // 메뉴가 열린 사이 가방 칸의 내용이 바뀌었다면 다른 장비를 대신 착용하지 않는다.
        if (!inventory.TryReplaceForEquip(index, selected, GetEquipped(slot))) return false;
        worn[(int)slot] = selected;
        return true;
    }

    /// <summary>
    /// 장비창의 해제 메뉴를 누르면 가방에 빈칸이 있을 때만 착용을 해제한다.
    /// </summary>
    public bool TryUnequip(WearSlot slot, EquipmentInstance selected)
    {
        if (selected == null || !ReferenceEquals(selected, GetEquipped(slot))) return false;
        if (!inventory.TryAdd(selected)) return false;
        worn[(int)slot] = null;
        return true;
    }
}