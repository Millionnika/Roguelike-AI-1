using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ShipDataSO))]
public sealed class ShipDataSOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        DrawIdentitySection();
        DrawMovementSection();
        DrawEnemyAiSection();
        DrawSurvivabilitySection();
        DrawShipAbilitySection();
        DrawLoadoutSection();
        DrawEngineVfxSection();
        DrawVisualSection();

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawIdentitySection()
    {
        EditorGUILayout.LabelField("Identity", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("displayName"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("role"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("description"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("roleRu"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("descriptionRu"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipClass"));
        EditorGUILayout.Space(6f);
    }

    private void DrawMovementSection()
    {
        EditorGUILayout.LabelField("Movement", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maxSpeed"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("acceleration"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("rotationSpeed"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("drag"));
        EditorGUILayout.Space(6f);
    }

    private void DrawEnemyAiSection()
    {
        EditorGUILayout.LabelField("Enemy AI Distance", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyBehaviorPreset"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyPreferredDistance"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyPreferredDistanceFromRange"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyPreferredDistanceVariance"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyDistanceTolerance"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyOutOfRangeApproachFactor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyLowDurabilityRetreatThreshold"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyLowDurabilityRetreatDistanceBonus"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyLowDurabilityRetreatSpeedMultiplier"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyStrafeJitterAmplitude"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("enemyStrafeJitterFrequency"));
        EditorGUILayout.Space(6f);
    }

    private void DrawSurvivabilitySection()
    {
        EditorGUILayout.LabelField("Survivability", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maxShield"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maxArmor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("maxHull"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("capacitor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("capacitorRechargeTime"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("capacitorRechargeRate"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("scoreReward"));
        EditorGUILayout.Space(6f);
    }

    private void DrawShipAbilitySection()
    {
        EditorGUILayout.LabelField("Ship Ability", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipAbility"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipAbilityDisplayName"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipAbilityCooldown"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipAbilityCapacitorCost"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipAbilityRangeFactor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipAbilitySafetyOffset"));

        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Repair Aura", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairAuraShieldFraction"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairAuraArmorFraction"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairAuraHullFraction"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairAuraCapacitorFraction"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairAuraPulseSprite"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairAuraPulseColor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairAuraRadius"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairAuraFollowOwner"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("targetArcAlphaMultiplier"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("targetArcColor"));
        EditorGUILayout.Space(6f);
    }

    private void DrawLoadoutSection()
    {
        SerializedProperty weaponSlotCount = serializedObject.FindProperty("weaponSlotCount");
        SerializedProperty moduleSlotCount = serializedObject.FindProperty("moduleSlotCount");
        SerializedProperty startingWeapons = serializedObject.FindProperty("startingWeapons");
        SerializedProperty startingModules = serializedObject.FindProperty("startingModules");

        EditorGUILayout.LabelField("Loadout", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        EditorGUILayout.PropertyField(weaponSlotCount);
        EditorGUILayout.PropertyField(moduleSlotCount);
        if (EditorGUI.EndChangeCheck())
        {
            int weapons = Mathf.Max(0, weaponSlotCount.intValue);
            int modules = Mathf.Max(0, moduleSlotCount.intValue);
            weaponSlotCount.intValue = weapons;
            moduleSlotCount.intValue = modules;
            Resize(startingWeapons, weapons);
            Resize(startingModules, modules);
        }

        EditorGUILayout.PropertyField(serializedObject.FindProperty("damageMultiplier"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("repairMultiplier"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipPrefab"));

        DrawSlotList(startingWeapons, "Starting Weapons");
        DrawSlotList(startingModules, "Starting Modules");

        if (GUILayout.Button("Sync Slot Lists"))
        {
            Resize(startingWeapons, Mathf.Max(0, weaponSlotCount.intValue));
            Resize(startingModules, Mathf.Max(0, moduleSlotCount.intValue));
        }

        EditorGUILayout.Space(6f);
    }

    private void DrawVisualSection()
    {
        EditorGUILayout.LabelField("Visual", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("accentColor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("auraColor"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("shipIcon"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("hullSpriteOverride"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("hullVisualScale"));
        EditorGUILayout.Space(6f);

        if (GUILayout.Button("Создать / Обновить отдельный префаб корабля"))
        {
            serializedObject.ApplyModifiedProperties();
            ShipDataSO ship = (ShipDataSO)target;
            string msg = ShipPrefabSplitterUtility.EnsureDedicatedPrefabForShip(ship);
            AssetDatabase.SaveAssets();
            Debug.Log(msg, ship);
        }
    }

    private void DrawEngineVfxSection()
    {
        EditorGUILayout.LabelField("Эффекты двигателя", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("engineVfxPrefab"),
            new GUIContent(
                "Engine VFX Prefab",
                "Префаб эффекта двигателя для этого корабля. Создаётся на всех точках двигателя внутри объекта Thruster."));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("engineIdleEmissionRate"),
            new GUIContent(
                "Idle Emission Rate",
                "Интенсивность эффекта двигателя, когда корабль почти не движется. 0 = двигатель визуально выключен."));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("engineMovingEmissionRate"),
            new GUIContent(
                "Moving Emission Rate",
                "Интенсивность эффекта двигателя при движении корабля."));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("engineAfterburnerEmissionMultiplier"),
            new GUIContent(
                "Afterburner Multiplier",
                "Множитель интенсивности эффекта двигателя при форсаже или максимальной тяге."));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("engineEmissionLerpSpeed"),
            new GUIContent(
                "Emission Lerp Speed",
                "Скорость плавного изменения интенсивности эффекта двигателя."));
        EditorGUILayout.PropertyField(
            serializedObject.FindProperty("engineVfxScale"),
            new GUIContent(
                "Engine VFX Scale",
                "Масштаб создаваемого префаба эффекта двигателя на точках двигателя."));
        EditorGUILayout.Space(6f);
    }

    private static void DrawSlotList(SerializedProperty property, string label)
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        EditorGUI.indentLevel++;
        for (int i = 0; i < property.arraySize; i++)
        {
            SerializedProperty element = property.GetArrayElementAtIndex(i);
            EditorGUILayout.PropertyField(element, new GUIContent("Slot " + (i + 1)));
        }
        EditorGUI.indentLevel--;
    }

    private static void Resize(SerializedProperty property, int targetCount)
    {
        while (property.arraySize < targetCount)
        {
            property.InsertArrayElementAtIndex(property.arraySize);
            property.GetArrayElementAtIndex(property.arraySize - 1).objectReferenceValue = null;
        }

        while (property.arraySize > targetCount)
        {
            property.DeleteArrayElementAtIndex(property.arraySize - 1);
        }
    }
}
