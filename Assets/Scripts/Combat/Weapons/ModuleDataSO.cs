using UnityEngine;

[CreateAssetMenu(menuName = "Roguelike/Module Data", fileName = "ModuleData")]
public sealed class ModuleDataSO : ScriptableObject
{
    [Tooltip("Название модуля для UI.")]
    public string displayName = "Module";

    [Tooltip("Иконка модуля для UI.")]
    public Sprite icon;

    [Tooltip("Категория модуля для инвентаря и будущих фильтров магазина.")]
    public ModuleCategory category = ModuleCategory.Utility;

    [Tooltip("Редкость модуля для цвета рамки и описания в UI.")]
    public ModuleRarity rarity = ModuleRarity.Common;

    [Tooltip("Базовая стоимость модуля для магазина.")]
    [Min(0)] public int scrapCost = 10;

    [Tooltip("Вес модуля в таблицах выпадения.")]
    [Min(0f)] public float dropWeight = 1f;

    [Tooltip("Можно ли модуль подбирать и складывать в инвентарь.")]
    public bool droppable = true;

    [Header("Grid Size")]
    [Tooltip("Ширина модуля в ячейках сетки (колонки). Например, 2x1 или 2x2.")]
    [Min(1)] public int slotWidth = 1;

    [Tooltip("Высота модуля в ячейках сетки (строки, до 2). Например, 1x2 или 2x2.")]
    [Min(1)] public int slotHeight = 1;

    [Tooltip("Г-образная форма (3 клетки углом) — поддерживает поворот (R) и зеркало (F).")]
    public bool isLShaped = false;

    public int SlotWidth => Mathf.Clamp(slotWidth, 1, 3);
    public int SlotHeight => Mathf.Clamp(slotHeight, 1, 2);
    public int TotalSlotCount => isLShaped ? 3 : SlotWidth * SlotHeight;

    [Header("Runtime Bonuses")]
    [Tooltip("Плоский бонус к максимальному объему энергии корабля.")]
    [Min(0f)] public float capacitorFlatBonus = 0f;

    [Tooltip("Плоский бонус к силе импульса энергии корабля.")]
    [Min(0f)] public float capacitorRechargeRateBonus = 0f;

    [Header("Durability Bonuses")]
    [Tooltip("Дополнительный максимальный щит.")]
    [Min(0f)] public float shieldFlatBonus = 0f;

    [Tooltip("Дополнительная максимальная броня.")]
    [Min(0f)] public float armorFlatBonus = 0f;

    [Tooltip("Дополнительный максимальный корпус.")]
    [Min(0f)] public float hullFlatBonus = 0f;

    [Header("Mobility Bonuses")]
    [Tooltip("Дополнительная скорость корабля.")]
    [Min(0f)] public float speedFlatBonus = 0f;

    [Tooltip("Дополнительное ускорение корабля.")]
    [Min(0f)] public float accelerationFlatBonus = 0f;

    private void OnValidate()
    {
        slotWidth = Mathf.Clamp(slotWidth, 1, 3);
        slotHeight = Mathf.Clamp(slotHeight, 1, 2);
    }
}
