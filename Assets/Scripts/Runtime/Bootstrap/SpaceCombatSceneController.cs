using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public partial class SpaceCombatSceneController : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Inspector: health bar")]
    [SerializeField] private Slider healthBar;
    [Tooltip("Inspector: score text")]
    [SerializeField] private TMP_Text scoreText;
    [Tooltip("Inspector: wave text")]
    [SerializeField] private TMP_Text waveText;
    [Tooltip("Inspector: equipment ui controller")]
    [SerializeField] private EquipmentUIController equipmentUiController;
    [Tooltip("Inspector: slot ui prefab")]
    [SerializeField] private SlotUI slotUiPrefab;
    [Header("РђСѓРґРёРѕ Р±РѕСЏ")]
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚, РѕС‚РІРµС‡Р°СЋС‰РёР№ Р·Р° Р·РІСѓРє РІС‹СЃС‚СЂРµР»РѕРІ РѕСЂСѓР¶РёСЏ. Р•СЃР»Рё РїРѕР»Рµ РїСѓСЃС‚РѕРµ, РєРѕРЅС‚СЂРѕР»Р»РµСЂ РЅР°Р№РґРµС‚ РєРѕРјРїРѕРЅРµРЅС‚ РЅР° СЃС†РµРЅРµ РёР»Рё РґРѕР±Р°РІРёС‚ РµРіРѕ Р°РІС‚РѕРјР°С‚РёС‡РµСЃРєРё.")]
    [SerializeField] private CombatAudioController combatAudioController;
    [Header("Р–СѓСЂРЅР°Р» Р±РѕСЏ")]
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚, РѕС‚РІРµС‡Р°СЋС‰РёР№ Р·Р° С…СЂР°РЅРµРЅРёРµ Рё РѕС‚РѕР±СЂР°Р¶РµРЅРёРµ Р¶СѓСЂРЅР°Р»Р° Р±РѕСЏ. Р•СЃР»Рё РїРѕР»Рµ РїСѓСЃС‚РѕРµ, РєРѕРЅС‚СЂРѕР»Р»РµСЂ РЅР°Р№РґРµС‚ РєРѕРјРїРѕРЅРµРЅС‚ РЅР° СЃС†РµРЅРµ РёР»Рё РґРѕР±Р°РІРёС‚ РµРіРѕ Р°РІС‚РѕРјР°С‚РёС‡РµСЃРєРё.")]
    [SerializeField] private CombatLogPresenter combatLogPresenter;
    [Header("РљР°РјРµСЂР° Р±РѕСЏ")]
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚, РѕС‚РІРµС‡Р°СЋС‰РёР№ Р·Р° РѕСЃРЅРѕРІРЅСѓСЋ РєР°РјРµСЂСѓ Р±РѕСЏ: РЅР°СЃС‚СЂРѕР№РєСѓ, СЃР»РµРґРѕРІР°РЅРёРµ Р·Р° РёРіСЂРѕРєРѕРј Рё zoom. Р•СЃР»Рё РїРѕР»Рµ РїСѓСЃС‚РѕРµ, РєРѕРЅС‚СЂРѕР»Р»РµСЂ РЅР°Р№РґРµС‚ РєРѕРјРїРѕРЅРµРЅС‚ РЅР° СЃС†РµРЅРµ РёР»Рё РґРѕР±Р°РІРёС‚ РµРіРѕ Р°РІС‚РѕРјР°С‚РёС‡РµСЃРєРё.")]
    [SerializeField] private CombatCameraController combatCameraController;
    [Header("Р›РѕРєР°С†РёРё")]
    [Tooltip("РљРѕРЅС‚СЂРѕР»Р»РµСЂ run/encounter flow: РІС‹Р±РѕСЂ Р»РѕРєР°С†РёР№, Р·Р°РІРµСЂС€РµРЅРёРµ encounter, РЅРµР±РѕРµРІС‹Рµ Р·Р°РіР»СѓС€РєРё Рё СЃРІСЏР·СЊ СЃ RunManager.")]
    [SerializeField] private EncounterFlowController encounterFlowController;
    [Tooltip("РљРѕРЅС‚СЂРѕР»Р»РµСЂ runtime-СЃРїР°РІРЅР° WaveTimelineSO: С‚Р°Р№РјРµСЂ, РІРѕР»РЅС‹, РїР°С‚С‚РµСЂРЅС‹ Рё РїРѕР·РёС†РёРё СЃРїР°РІРЅР° Р·Р° СЌРєСЂР°РЅРѕРј.")]
    [SerializeField] private TimelineSpawnController timelineSpawnController;
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚, СЃРѕР·РґР°СЋС‰РёР№ Рё РЅР°СЃС‚СЂР°РёРІР°СЋС‰РёР№ РІСЂР°Р¶РµСЃРєРёРµ РєРѕСЂР°Р±Р»Рё РёР· ShipDataSO. РЎРїРёСЃРѕРє РІСЂР°РіРѕРІ РѕСЃС‚Р°РµС‚СЃСЏ РІ SpaceCombatSceneController.")]
    [SerializeField] private EnemySpawner enemySpawner;
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚, РѕС‚РІРµС‡Р°СЋС‰РёР№ Р·Р° РІС‹Р±РѕСЂ С‚РµРєСѓС‰РµР№ С†РµР»Рё, СЂР°РјРєСѓ/Р»РёРЅРёСЋ С†РµР»Рё Рё Р°РєС‚РёРІР°С†РёСЋ TargetRing РЅР° РІС‹Р±СЂР°РЅРЅРѕРј РІСЂР°РіРµ.")]
    [SerializeField] private TargetingController targetingController;
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚ РІРёР·СѓР°Р»РёР·Р°С†РёРё РєРѕРјР°РЅРґС‹ РґРІРёР¶РµРЅРёСЏ: Р»РёРЅРёСЏ Рє С‚РѕС‡РєРµ Рё РјР°СЂРєРµСЂ С†РµР»Рё. РќРµ РІР»РёСЏРµС‚ РЅР° РёРіСЂРѕРІСѓСЋ РјРµС…Р°РЅРёРєСѓ РґРІРёР¶РµРЅРёСЏ.")]
    [SerializeField] private MoveCommandVisualController moveCommandVisualController;
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚ СЃРёСЃС‚РµРјС‹ РјРёРЅРёРєР°СЂС‚С‹: РєР°РјРµСЂР°, RenderTexture, РїСЂРёРІСЏР·РєР° Рє РїР°РЅРµР»Рё Рё РѕР±РЅРѕРІР»РµРЅРёРµ РїРѕР·РёС†РёРё.")]
    [SerializeField] private MinimapController minimapController;
    [Header("Р¤РѕРЅ Рё РїР°СЂР°Р»Р»Р°РєСЃ")]
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚ С„РѕРЅР° Рё РїР°СЂР°Р»Р»Р°РєСЃР°. РћС‚РІРµС‡Р°РµС‚ Р·Р° СЃР»РѕРё Р·РІРµР·Рґ/С‚СѓРјР°РЅРЅРѕСЃС‚Рё, runtime-fallback Рё РѕР±РЅРѕРІР»РµРЅРёРµ С„РѕРЅР° РїРѕ РїРѕР·РёС†РёРё РёРіСЂРѕРєР°.")]
    [SerializeField] private BackgroundController backgroundController;
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚, СЃРѕР·РґР°СЋС‰РёР№ РєРѕСЂР°Р±Р»СЊ РёРіСЂРѕРєР°, РїСЂРёРјРµРЅСЏСЋС‰РёР№ ShipDataSO, СЌРєРёРїРёСЂРѕРІРєСѓ, СЃР»РѕРё Рё РїСЂРёРµРј СѓСЂРѕРЅР°.")]
    [SerializeField] private PlayerShipController playerShipController;
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚, РІР»Р°РґРµСЋС‰РёР№ runtime-РјРѕРґСѓР»СЏРјРё РёРіСЂРѕРєР°: СЃРѕР·РґР°РЅРёРµ, Р±РёРЅРґРёРЅРі HUD-СЃР»РѕС‚РѕРІ Рё РїРµСЂРµРєР»СЋС‡РµРЅРёРµ РєР»Р°РІРёС€Р°РјРё/РєР»РёРєРѕРј.")]
    [SerializeField] private PlayerModuleController playerModuleController;
    [Header("Р‘РѕРµРІРѕР№ HUD")]
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚ РѕС‚РѕР±СЂР°Р¶РµРЅРёСЏ Р±РѕРµРІРѕРіРѕ HUD: СЃС‚Р°С‚СѓСЃ РёРіСЂРѕРєР°, С†РµР»СЊ, РѕР±Р·РѕСЂ РІСЂР°РіРѕРІ Рё РїР°РЅРµР»СЊ СЌРєРёРїРёСЂРѕРІРєРё.")]
    [SerializeField] private CombatHudPresenter combatHudPresenter;
    [Tooltip("Presenter РјРµРЅСЋ РїР°СѓР·С‹: HUD-РєРЅРѕРїРєР°, РїР°РЅРµР»СЊ РїР°СѓР·С‹ Рё РѕР±СЂР°Р±РѕС‚РєР° UI-РЅР°Р¶Р°С‚РёР№.")]
    [SerializeField] private PauseMenuPresenter pauseMenuPresenter;
    [Tooltip("Presenter РґРёР°Р»РѕРіР° РїРѕРґС‚РІРµСЂР¶РґРµРЅРёСЏ: РїРѕРєР°Р· РІРѕРїСЂРѕСЃР° Рё РѕР±СЂР°Р±РѕС‚РєР° РєРЅРѕРїРѕРє Р”Р°/РќРµС‚.")]
    [SerializeField] private ConfirmationDialogPresenter confirmationDialogPresenter;
    [Tooltip("Presenter СЌРєСЂР°РЅР° РїРѕСЂР°Р¶РµРЅРёСЏ: РїРѕРєР°Р· РїР°РЅРµР»Рё Game Over Рё РѕР±СЂР°Р±РѕС‚РєР° РєРЅРѕРїРѕРє РїРѕРІС‚РѕСЂР°, РјРµРЅСЋ Рё РІС‹С…РѕРґР°.")]
    [SerializeField] private GameOverPresenter gameOverPresenter;
    [Tooltip("Presenter РІС‹Р±РѕСЂР° СѓР»СѓС‡С€РµРЅРёСЏ РїСЂРё РїРѕРІС‹С€РµРЅРёРё СѓСЂРѕРІРЅСЏ. РћС‚РІРµС‡Р°РµС‚ Р·Р° РїР°РЅРµР»СЊ, С‚РµРєСЃС‚С‹ РІР°СЂРёР°РЅС‚РѕРІ Рё UI-РІРІРѕРґ РІС‹Р±РѕСЂР°.")]
    [SerializeField] private PerkSelectionPresenter perkSelectionPresenter;
    [Tooltip("РљРѕРјРїРѕРЅРµРЅС‚ РїСЂРѕРіСЂРµСЃСЃР° РёРіСЂРѕРєР°: РѕРїС‹С‚, РїРѕРІС‹С€РµРЅРёРµ СѓСЂРѕРІРЅСЏ, РІС‹Р±РѕСЂ СѓР»СѓС‡С€РµРЅРёР№ Рё Р±Р»РѕРєРёСЂРѕРІРєР° gameplay РІРѕ РІСЂРµРјСЏ РІС‹Р±РѕСЂР°.")]
    [SerializeField] private PlayerProgressionController playerProgressionController;
    [Tooltip("Presenter СЃС‚Р°СЂС‚РѕРІРѕРіРѕ РјРµРЅСЋ, Р°РЅРіР°СЂР° Рё РЅР°СЃС‚СЂРѕРµРє. РћС‚РІРµС‡Р°РµС‚ Р·Р° UI, СЃС‚СЂР°РЅРёС†С‹ Рё РѕР±СЂР°Р±РѕС‚РєСѓ РЅР°Р¶Р°С‚РёР№ РјРµРЅСЋ.")]
    [SerializeField] private StartMenuPresenter startMenuPresenter;
    [Tooltip("Presenter РїР°РЅРµР»Рё РІС‹Р±РѕСЂР° СЃР»РµРґСѓСЋС‰РµР№ Р»РѕРєР°С†РёРё. РћС‚РІРµС‡Р°РµС‚ С‚РѕР»СЊРєРѕ Р·Р° РїРѕРєР°Р· РІР°СЂРёР°РЅС‚РѕРІ Рё РѕР±СЂР°Р±РѕС‚РєСѓ РЅР°Р¶Р°С‚РёР№ UI.")]
    [SerializeField] private EncounterChoicePresenter encounterChoicePresenter;
    [Tooltip("Presenter РїР°РЅРµР»Рё РЅРµР±РѕРµРІРѕР№ Р»РѕРєР°С†РёРё. РћС‚РІРµС‡Р°РµС‚ С‚РѕР»СЊРєРѕ Р·Р° РїРѕРєР°Р· Р·Р°РіР»СѓС€РєРё Рё РѕР±СЂР°Р±РѕС‚РєСѓ РєРЅРѕРїРєРё РґРµР№СЃС‚РІРёСЏ.")]
    [SerializeField] private NonCombatEncounterPresenter nonCombatEncounterPresenter;
    [Tooltip("Presenter РїР°РЅРµР»Рё РІС‹Р±РѕСЂР° РЅР°РіСЂР°РґС‹ РїРѕСЃР»Рµ Р·Р°РІРµСЂС€РµРЅРёСЏ Р»РѕРєР°С†РёРё.")]
    [SerializeField] private RewardChoicePresenter rewardChoicePresenter;
    [Tooltip("РљРѕРЅС‚СЂРѕР»Р»РµСЂ РїСЂРёРјРµРЅРµРЅРёСЏ РЅР°РіСЂР°Рґ MVP Рё Scrap.")]
    [SerializeField] private RunRewardController runRewardController;
    [Tooltip("РљРѕРЅС‚СЂРѕР»Р»РµСЂ С†РµР»РµР№ СЃРµРєС‚РѕСЂР°: СЃР±РѕСЂ РєРѕРЅС‚РµР№РЅРµСЂРѕРІ, СѓРґРµСЂР¶Р°РЅРёРµ Р·РѕРЅС‹ Рё СЃРєР°РЅРёСЂРѕРІР°РЅРёРµ Р°РЅРѕРјР°Р»РёРё.")]
    [SerializeField] private SectorObjectiveController sectorObjectiveController;
    [Tooltip("Inspector: shield hit material")]
    [SerializeField] private Material shieldHitMaterial;
    [Tooltip("Р•СЃР»Рё РІРєР»СЋС‡РµРЅРѕ, РІСЃС‚СЂРѕРµРЅРЅРѕРµ СЃС‚Р°СЂС‚-РјРµРЅСЋ РѕС‚РєР»СЋС‡Р°РµС‚СЃСЏ Рё Р±РѕР№ РЅР°С‡РёРЅР°РµС‚СЃСЏ СЃСЂР°Р·Сѓ РїРѕСЃР»Рµ Р·Р°РіСЂСѓР·РєРё СЃС†РµРЅС‹.")]
    [SerializeField] private bool startDirectlyFromExternalMenu = true;
    [Tooltip("РРјСЏ СЃС†РµРЅС‹ РѕС‚РґРµР»СЊРЅРѕРіРѕ РіР»Р°РІРЅРѕРіРѕ РјРµРЅСЋ.")]
    [SerializeField] private string mainMenuSceneName = "MainMenuScene";

    [Header("РЎСЃС‹Р»РєРё СЃС†РµРЅС‹")]
    [Tooltip("Р•РґРёРЅС‹Р№ РєРѕРЅС‚РµР№РЅРµСЂ СЃС†РµРЅРѕРІС‹С… СЃСЃС‹Р»РѕРє Рё runtime-root РѕР±СЉРµРєС‚РѕРІ.")]
    [SerializeField] private CombatSceneReferences combatSceneReferences;

    [Header("Р”Р°РЅРЅС‹Рµ")]
    [Tooltip("РЎРїРёСЃРѕРє РєРѕСЂР°Р±Р»РµР№, РґРѕСЃС‚СѓРїРЅС‹С… РёРіСЂРѕРєСѓ РґР»СЏ РІС‹Р±РѕСЂР° РІ СЃС‚Р°СЂС‚РѕРІРѕРј РјРµРЅСЋ.")]
    [SerializeField] private List<ShipDataSO> availableShips = new List<ShipDataSO>();
    [Tooltip("Р СѓС‡РЅРѕР№ С‚Р°Р№РјР»Р°Р№РЅ РґР»СЏ С‚РµСЃС‚РёСЂРѕРІР°РЅРёСЏ Р±РѕСЏ. РСЃРїРѕР»СЊР·СѓРµС‚СЃСЏ РєР°Рє СЂРµР·РµСЂРІРЅС‹Р№ РІР°СЂРёР°РЅС‚, РµСЃР»Рё RunManager РЅРµ РёРјРµРµС‚ РІС‹Р±СЂР°РЅРЅРѕР№ EncounterSO СЃ WaveTimelineSO.")]
    [SerializeField] public WaveTimelineSO currentTimeline;
    [SerializeField, HideInInspector] private List<EncounterSO> testNextEncounters = new List<EncounterSO>();

    [Header("Р¤РѕРЅ")]
    [Tooltip("Legacy-РЅР°СЃС‚СЂРѕР№РєРё СЃР»РѕРµРІ С„РѕРЅР°. РСЃРїРѕР»СЊР·СѓСЋС‚СЃСЏ С‚РѕР»СЊРєРѕ РєР°Рє СЂРµР·РµСЂРІ РґР»СЏ BackgroundController, С‡С‚РѕР±С‹ РЅРµ РїРѕС‚РµСЂСЏС‚СЊ СЃС‚Р°СЂС‹Рµ РЅР°СЃС‚СЂРѕР№РєРё СЃС†РµРЅС‹ РїСЂРё РїРµСЂРµРЅРѕСЃРµ.")]
    [SerializeField] private List<BackgroundLayerConfig> backgroundLayers = new List<BackgroundLayerConfig>();
    [Header("Р‘Р°Р·С‹ Рё С†РµР»СЊ СЃРµРєС‚РѕСЂР°")]
    [Tooltip("РџСЂРµС„Р°Р± РїРёСЂР°С‚СЃРєРѕР№ Р±Р°Р·С‹.")]
    [SerializeField] private GameObject pirateBasePrefab;
    [Tooltip("РџСЂРµС„Р°Р± СЂРµР№РґРµСЂСЃРєРѕР№ Р±Р°Р·С‹.")]
    [SerializeField] private GameObject raiderBasePrefab;
    [Tooltip("РњРёРЅРёРјСѓРј РІСЂР°Р¶РµСЃРєРёС… Р±Р°Р· РІ СЃРµРєС‚РѕСЂРµ.")]
    [SerializeField, Min(1)] private int minEnemyBasesPerSector = 1;
    [Tooltip("РњР°РєСЃРёРјСѓРј РІСЂР°Р¶РµСЃРєРёС… Р±Р°Р· РІ СЃРµРєС‚РѕСЂРµ.")]
    [SerializeField, Min(1)] private int maxEnemyBasesPerSector = 3;
    [Tooltip("РњРёРЅРёРјР°Р»СЊРЅР°СЏ РґРёСЃС‚Р°РЅС†РёСЏ СЃРїР°РІРЅР° РІСЂР°Р¶РµСЃРєРёС… Р±Р°Р· РѕС‚ РёРіСЂРѕРєР°.")]
    [SerializeField, Min(4f)] private float enemyBaseSpawnRadiusMin = 18f;
    [Tooltip("РњР°РєСЃРёРјР°Р»СЊРЅР°СЏ РґРёСЃС‚Р°РЅС†РёСЏ СЃРїР°РІРЅР° РІСЂР°Р¶РµСЃРєРёС… Р±Р°Р· РѕС‚ РёРіСЂРѕРєР°.")]
    [SerializeField, Min(6f)] private float enemyBaseSpawnRadiusMax = 34f;
    [Tooltip("РњРёРЅРёРјР°Р»СЊРЅР°СЏ РґРёСЃС‚Р°РЅС†РёСЏ РјРµР¶РґСѓ РІСЂР°Р¶РµСЃРєРёРјРё Р±Р°Р·Р°РјРё РІРЅСѓС‚СЂРё СЃРµРєС‚РѕСЂР°.")]
    [SerializeField, Min(6f)] private float enemyBaseMinSeparation = 16f;
    [Tooltip("Р”РѕРїРѕР»РЅРёС‚РµР»СЊРЅС‹Р№ РјРЅРѕР¶РёС‚РµР»СЊ СЂР°Р·РІРµРґРµРЅРёСЏ Р±Р°Р· РјРµР¶РґСѓ СЃРѕР±РѕР№.")]
    [SerializeField, Min(1f)] private float enemyBaseSeparationMultiplier = 1.6f;
    [Tooltip("РћС‚СЃС‚СѓРї РѕС‚ РіСЂР°РЅРёС†С‹ СЌРєСЂР°РЅР°, С‡С‚РѕР±С‹ Р±Р°Р·С‹ РїРѕСЏРІР»СЏР»РёСЃСЊ РІРЅРµ РєР°РґСЂР°.")]
    [SerializeField, Min(0f)] private float enemyBaseOutOfViewPadding = 8f;
    [Tooltip("Р•СЃР»Рё РІРєР»СЋС‡РµРЅРѕ, РєРѕРЅС‚СЂРѕР»Р»РµСЂ РїРµСЂРµР·Р°РїРёС€РµС‚ РїР°СЂР°РјРµС‚СЂС‹ СЃРїР°РІРЅР° РЅР° РєР°Р¶РґРѕР№ Р±Р°Р·Рµ Р·РЅР°С‡РµРЅРёСЏРјРё РЅРёР¶Рµ.")]
    [SerializeField] private bool overrideEnemyBaseSpawnSettings;
    [Tooltip("РЎРєРѕР»СЊРєРѕ РІСЂР°РіРѕРІ СЃРїР°РІРЅРёС‚ РєР°Р¶РґР°СЏ Р±Р°Р·Р° Р·Р° РѕРґРёРЅ С†РёРєР» (РёСЃРїРѕР»СЊР·СѓРµС‚СЃСЏ С‚РѕР»СЊРєРѕ РїСЂРё override).")]
    [SerializeField, Min(1)] private int enemyBaseSpawnCountPerCycle = 2;
    [Tooltip("РџР°СѓР·Р° РјРµР¶РґСѓ С†РёРєР»Р°РјРё СЃРїР°РІРЅР° РІСЂР°РіРѕРІ Сѓ Р±Р°Р·С‹ (РёСЃРїРѕР»СЊР·СѓРµС‚СЃСЏ С‚РѕР»СЊРєРѕ РїСЂРё override).")]
    [SerializeField, Min(0.5f)] private float enemyBaseSpawnCycleInterval = 8f;
    [Tooltip("Р—Р°РґРµСЂР¶РєР° РїРµСЂРµРґ РїРµСЂРІС‹Рј С†РёРєР»РѕРј СЃРїР°РІРЅР° Сѓ Р±Р°Р·С‹ (РёСЃРїРѕР»СЊР·СѓРµС‚СЃСЏ С‚РѕР»СЊРєРѕ РїСЂРё override).")]
    [SerializeField, Min(0f)] private float enemyBaseSpawnStartDelay = 2f;
    [Tooltip("РџСЂРµС„Р°Р± СЃРѕСЋР·РЅРѕР№ СЂРµРјРѕРЅС‚РЅРѕР№ Р±Р°Р·С‹.")]
    [SerializeField] private GameObject alliedRepairBasePrefab;
    [Tooltip("РЎРѕР·РґР°РІР°С‚СЊ Р»Рё СЃРѕСЋР·РЅСѓСЋ СЂРµРјРѕРЅС‚РЅСѓСЋ Р±Р°Р·Сѓ РІ СЃРµРєС‚РѕСЂРµ.")]
    [SerializeField] private bool spawnAlliedRepairBase = true;
    [Tooltip("Р”РёСЃС‚Р°РЅС†РёСЏ СЃРѕСЋР·РЅРѕР№ Р±Р°Р·С‹ РѕС‚ РёРіСЂРѕРєР° РїСЂРё СЃС‚Р°СЂС‚Рµ СЃРµРєС‚РѕСЂР°.")]
    [SerializeField, Min(4f)] private float alliedBaseSpawnRadius = 14f;
    [Tooltip("Р’СЃРµРіРґР° СЃРѕР·РґР°РІР°С‚СЊ СЃРѕСЋР·РЅСѓСЋ Р±Р°Р·Сѓ Рё СЃС‚Р°СЂС‚РѕРІС‹Р№ РїРѕСЂС‚Р°Р» РІ РґРѕРјР°С€РЅРµРј СЃРµРєС‚РѕСЂРµ.")]
    [SerializeField] private bool forceHomeSectorSafeZone = true;
    [Tooltip("Р”РёСЃС‚Р°РЅС†РёСЏ СЃС‚Р°СЂС‚РѕРІРѕРіРѕ РїРѕСЂС‚Р°Р»Р° РѕС‚ РёРіСЂРѕРєР° РІ РґРѕРјР°С€РЅРµРј СЃРµРєС‚РѕСЂРµ.")]
    [SerializeField, Min(6f)] private float homePortalSpawnRadius = 18f;
    [Tooltip("Р”РёСЃС‚Р°РЅС†РёСЏ, СЃ РєРѕС‚РѕСЂРѕР№ РјРѕР¶РЅРѕ Р°РєС‚РёРІРёСЂРѕРІР°С‚СЊ СЃС‚Р°СЂС‚РѕРІС‹Р№ РїРѕСЂС‚Р°Р» РІ РґРѕРјР°С€РЅРµРј СЃРµРєС‚РѕСЂРµ.")]
    [SerializeField, Min(1f)] private float homePortalInteractDistance = 4.5f;
    [Tooltip("Р’СЂРµРјСЏ РѕС‚СЃС‡РµС‚Р° Сѓ РїРѕСЂС‚Р°Р»Р° РїРµСЂРµРґ РѕС‚РєСЂС‹С‚РёРµРј РІС‹Р±РѕСЂР° РЅР°РїСЂР°РІР»РµРЅРёСЏ.")]
    [SerializeField, Min(0.5f)] private float homePortalCountdownDuration = 3f;
    [Tooltip("Р’РµСЂС‚РёРєР°Р»СЊРЅС‹Р№ РѕС„С„СЃРµС‚ world-С‚РµРєСЃС‚Р° РѕС‚СЃС‡РµС‚Р° РЅР°Рґ РїРѕСЂС‚Р°Р»РѕРј.")]
    [SerializeField, Min(0f)] private float homePortalCountdownTextHeight = 2.8f;
    [Tooltip("Р Р°Р·РјРµСЂ world-С‚РµРєСЃС‚Р° РѕС‚СЃС‡РµС‚Р° РїРѕСЂС‚Р°Р»Р°.")]
    [SerializeField, Min(0.2f)] private float homePortalCountdownTextSize = 5.2f;
    [Header("РђРІС‚РѕРїСЂРёС†РµР» РёРіСЂРѕРєР°")]
    [Tooltip("Р•СЃР»Рё РёРіСЂРѕРє РЅРµ РІС‹Р±СЂР°Р» С†РµР»СЊ РІСЂСѓС‡РЅСѓСЋ, РєРѕСЂР°Р±Р»СЊ Р°РІС‚РѕРјР°С‚РёС‡РµСЃРєРё Р±РµСЂРµС‚ Р±Р»РёР¶Р°Р№С€СѓСЋ С†РµР»СЊ РІ СЂР°РґРёСѓСЃРµ РїРѕСЂР°Р¶РµРЅРёСЏ.")]
    [SerializeField] private bool autoAcquireTargetInWeaponRange = true;
    [Tooltip("Р•СЃР»Рё РІРєР»СЋС‡РµРЅРѕ, РєРѕСЂРїСѓСЃ РєРѕСЂР°Р±Р»СЏ Р°РІС‚РѕРјР°С‚РёС‡РµСЃРєРё РґРѕРІРѕСЂР°С‡РёРІР°РµС‚СЃСЏ РІ СЃС‚РѕСЂРѕРЅСѓ РІС‹Р±СЂР°РЅРЅРѕР№ С†РµР»Рё. РџРѕ СѓРјРѕР»С‡Р°РЅРёСЋ РІС‹РєР»СЋС‡РµРЅРѕ, С‡С‚РѕР±С‹ СЃРѕС…СЂР°РЅРёС‚СЊ РїСЂРёРѕСЂРёС‚РµС‚ СЂСѓС‡РЅРѕРіРѕ СѓРїСЂР°РІР»РµРЅРёСЏ.")]
    [SerializeField] private bool enableHullAutoAim;
    [Tooltip("Р—Р°РґРµСЂР¶РєР° (СЃРµРє) РїРѕСЃР»Рµ РїРѕСЃР»РµРґРЅРµРіРѕ СЂСѓС‡РЅРѕРіРѕ РІРІРѕРґР° РїРµСЂРµРґ РІРєР»СЋС‡РµРЅРёРµРј Р°РІС‚Рѕ-РїРѕРґР»РµС‚Р° Рє С†РµР»Рё.")]
    [SerializeField, Min(0f)] private float autoApproachInputGrace = 0.3f;
    [Tooltip("Р–РµР»Р°РµРјР°СЏ РґРёСЃС‚Р°РЅС†РёСЏ СѓРґРµСЂР¶Р°РЅРёСЏ РґРѕ РІС‹Р±СЂР°РЅРЅРѕР№ С†РµР»Рё РєР°Рє РґРѕР»СЏ РѕС‚ РґР°Р»СЊРЅРѕСЃС‚Рё РѕСЂСѓР¶РёСЏ.")]
    [SerializeField, Range(0.35f, 1.25f)] private float autoApproachStandoffFactor = 0.82f;
    [Tooltip("РЎРєРѕСЂРѕСЃС‚СЊ РїР»Р°РІРЅРѕРіРѕ РґРѕРІРѕСЂРѕС‚Р° РєРѕСЂРїСѓСЃР° РёРіСЂРѕРєР° Рє С†РµР»Рё (РіСЂР°Рґ/СЃРµРє).")]
    [SerializeField, Min(10f)] private float playerAimTurnSpeed = 140f;
    [Tooltip("РЎРёР»Р° Р»РµС‡РµРЅРёСЏ СЃРѕСЋР·РЅРѕР№ Р±Р°Р·С‹ Р·Р° С‚РёРє.")]
    [SerializeField, Range(0f, 1f)] private float alliedBaseHealStrength = 0.2f;
    [Tooltip("РљСѓР»РґР°СѓРЅ Р»РµС‡РµРЅРёСЏ СЃРѕСЋР·РЅРѕР№ Р±Р°Р·С‹ (СЃРµРєСѓРЅРґС‹).")]
    [SerializeField, Min(1f)] private float alliedBaseHealCooldown = 30f;

    [Header("Shield Visuals")]
    [Tooltip("Р С’Р СР С—Р В»Р С‘РЎвЂљРЎС“Р Т‘Р В° Р С—РЎС“Р В»РЎРЉРЎРѓР В°РЎвЂ Р С‘Р С‘ Р С—РЎР‚Р С•Р В·РЎР‚Р В°РЎвЂЎР Р…Р С•РЎРѓРЎвЂљР С‘ РЎвЂ°Р С‘РЎвЂљР В° (fallback, Р ВµРЎРѓР В»Р С‘ ShipShieldVisual Р Р…Р Вµ Р Р…Р В°Р В·Р Р…Р В°РЎвЂЎР ВµР Р…).")]
    [SerializeField, Range(0f, 0.6f)] private float shieldPulseAlpha = 0.12f;
    [Tooltip("Р РЋР С”Р С•РЎР‚Р С•РЎРѓРЎвЂљРЎРЉ Р С—РЎС“Р В»РЎРЉРЎРѓР В°РЎвЂ Р С‘Р С‘ РЎвЂ°Р С‘РЎвЂљР В° (fallback, Р ВµРЎРѓР В»Р С‘ ShipShieldVisual Р Р…Р Вµ Р Р…Р В°Р В·Р Р…Р В°РЎвЂЎР ВµР Р…).")]
    [SerializeField, Min(0.1f)] private float shieldPulseSpeed = 3.2f;
    [Tooltip("Р вЂќР С•Р С—Р С•Р В»Р Р…Р С‘РЎвЂљР ВµР В»РЎРЉР Р…Р В°РЎРЏ РЎРЏРЎР‚Р С”Р С•РЎРѓРЎвЂљРЎРЉ РЎвЂ°Р С‘РЎвЂљР В° Р Р† Р СР С•Р СР ВµР Р…РЎвЂљ Р С—Р С•Р С—Р В°Р Т‘Р В°Р Р…Р С‘РЎРЏ (fallback).")]
    [SerializeField, Range(0f, 2f)] private float shieldHitAlphaBoost = 0.55f;
    [Tooltip("Р РЋР С‘Р В»Р В° Р С—Р С•Р Т‘Р С”РЎР‚Р В°РЎв‚¬Р С‘Р Р†Р В°Р Р…Р С‘РЎРЏ РЎвЂ°Р С‘РЎвЂљР В° Р С—РЎР‚Р С‘ Р С—Р С•Р С—Р В°Р Т‘Р В°Р Р…Р С‘Р С‘ (fallback).")]
    [SerializeField, Range(0f, 1f)] private float shieldHitTintStrength = 0.65f;
    [Tooltip("Р В¦Р Р†Р ВµРЎвЂљ Р С—Р С•Р Т‘РЎРѓР Р†Р ВµРЎвЂљР С”Р С‘ РЎвЂ°Р С‘РЎвЂљР В° Р С—РЎР‚Р С‘ Р С—Р С•Р С—Р В°Р Т‘Р В°Р Р…Р С‘Р С‘ (fallback).")]
    [SerializeField] private Color shieldHitTint = new Color(0.72f, 0.95f, 1f, 1f);

    private enum LanguageOption
    {
        RU,
        ENG
    }

    private readonly List<EnemyShip> enemies = new List<EnemyShip>();
    private readonly ShipEquipmentState equipmentState = new ShipEquipmentState();
    private readonly int[] fpsOptions = { 60, 90, 120, 144 };
    private const string MasterVolumePrefKey = "space_master_volume";

    private IPlatformService platformService;
    private IInputService inputService;
    private IMovementService movementService;
    private ICombatService combatService;
    private IPoolService poolService;
    private ILocalizationService localizationService;
    private ISpaceCombatUiFactory uiFactory;
    private IBackgroundParallaxService backgroundParallaxService;

    private Camera mainCamera;
    private PlayerShip player;
    private Transform worldRoot;
    private Transform enemyRoot;
    private Transform projectileRoot;
    private Transform baseRoot;
    private Transform gateTransform;
    private Canvas hudCanvas;
    private TMP_Text gateHintText;
    private TMP_Text statusText;
    private TMP_Text joystickHintText;
    private GameObject joystickRootObject;
    private RectTransform modulePanelRect;
    private RectTransform joystickAreaRect;
    private Image joystickKnobImage;

    private Font uiFont;
    private Sprite squareSprite;
    private Sprite circleSprite;
    private Sprite ringSprite;

    private int wave = 1;
    private bool gameOver;
    private bool gameStarted;
    private bool gamePaused;
    private bool pauseSettingsOpened;
    private float encounterStartHullPercent = 1f;
    private int selectedShipIndex;
    private int selectedFpsIndex = 2;
    private float masterVolume = 1f;
    private LanguageOption currentLanguage = LanguageOption.RU;
    private bool useVirtualJoystick;
    private bool joystickDragging;
    private Vector2 joystickVector;
    private bool suppressPointerMovementUntilRelease;
    private int enemySpawnSequence;
    private readonly List<EnemyBaseLair> activeEnemyBases = new List<EnemyBaseLair>();
    private readonly List<AlliedRepairBase> activeAlliedBases = new List<AlliedRepairBase>();
    private AlliedRepairBase alliedRepairBaseInstance;
    private bool sectorUsesBaseObjective;
    private float homePortalCountdownTimer = -1f;
    private bool homePortalTransitionTriggered;
    private TextMeshPro homePortalCountdownWorldText;
    private bool autoApproachCommandActive;
    private float lastOverviewClickTime = -999f;
    private Vector2 lastOverviewClickPosition;
    private float lastWorldClickTime = -999f;
    private Vector2 lastWorldClickPosition;
    private float timeSinceManualMoveInput = 0f;
    private const float OverviewDoubleClickInterval = 0.28f;
    private const float OverviewDoubleClickMaxDistance = 24f;
    private const float WorldDoubleClickInterval = 0.28f;
    private const float WorldDoubleClickMaxDistance = 24f;

    private enum ConfirmAction
    {
        None,
        ReturnToMainMenu,
        ExitGame
    }

    private ConfirmAction pendingConfirmAction = ConfirmAction.None;

    public event Action<ShipEquipmentState> EquipmentStateChanged;
    public ShipEquipmentState CurrentEquipmentState => playerShipController != null ? playerShipController.EquipmentState : equipmentState;
    internal IReadOnlyList<EnemyShip> ActiveEnemies => enemies;
    internal IReadOnlyList<EnemyBaseLair> ActiveEnemyBases => activeEnemyBases;
    internal IReadOnlyList<AlliedRepairBase> ActiveAlliedBases => activeAlliedBases;
    internal Transform ActivePortalTransform => gateTransform != null && gateTransform.gameObject.activeInHierarchy ? gateTransform : null;







































    private PlayerShip ResolveActivePlayer()
    {
        if (player != null && player.Transform != null)
        {
            return player;
        }

        if (playerShipController != null && playerShipController.Player != null && playerShipController.Player.Transform != null)
        {
            player = playerShipController.Player;
            return player;
        }

        return null;
    }

    private void RefreshPlayerBindings(PlayerShip currentPlayer)
    {
        player = currentPlayer;

        targetingController?.SetPlayer(currentPlayer);
        moveCommandVisualController?.SetPlayer(currentPlayer);
        minimapController?.SetPlayer(currentPlayer);
        backgroundController?.SetPlayer(currentPlayer);
        playerModuleController?.SetPlayer(currentPlayer);
        playerProgressionController?.SetPlayer(currentPlayer);
        combatCameraController?.SetTarget(currentPlayer != null ? currentPlayer.Transform : null);
        combatAudioController?.SetPlayerTransform(currentPlayer != null ? currentPlayer.Transform : null);
    }

























    private void Awake()
    {
        EnsureServices();
        EnsureCombatSceneReferences();
        LoadSettings();
        EnsureCombatAudioController();
        EnsureCombatLogPresenter();
        EnsureCombatCameraController();
        EnsureEncounterChoicePresenter();
        EnsureNonCombatEncounterPresenter();
        EnsureRewardChoicePresenter();
        EnsureRunRewardController();
        EnsurePauseMenuPresenter();
        EnsureConfirmationDialogPresenter();
        EnsureGameOverPresenter();
        EnsurePerkSelectionPresenter();
        EnsurePlayerProgressionController();
        EnsureStartMenuPresenter();
        EnsureEncounterFlowController();
        EnsureSectorObjectiveController();
        EnsureTimelineSpawnController();
        ValidateSerializedReferences();
        useVirtualJoystick = platformService.ShouldUseVirtualJoystick();
        CreateSprites();
        CreateStarterShips();
        BuildWorld();
        EnsureSectorObjectiveController();
        EnsurePlayerShipController();
        EnsurePlayerModuleController();
        EnsurePlayerProgressionController();
        EnsureEnemySpawner();
        EnsureTargetingController();
        EnsureMoveCommandVisualController();
        EnsureMinimapController();
        SpawnPlayer();
        EnsurePlayerModuleController();
        EnsurePlayerProgressionController();
        EnsureBackgroundController();
        EnsureCombatAudioController();
        EnsureCombatCameraController();
        EnsureTimelineSpawnController();
        EnsureTargetingController();
        EnsureMoveCommandVisualController();
        EnsureMinimapController();
        SelectShip(GetInitialShipIndex());
        BuildHud();
        EnsureEncounterChoiceUi();
        EnsureNonCombatUi();
        EnsureRewardChoiceUi();
        ApplyPerformanceSettings();
        ApplyMasterVolume();
        RefreshLocalizedTexts();

        if (startDirectlyFromExternalMenu)
        {
            ShowStartMenu(false);
            StartRun();
        }
        else
        {
            ShowStartMenu(true);
            LogMessage(Localize("log_docked"));
            LogMessage(Localize("log_choose_hull"));
            UpdateHud();
        }
    }

    private void OnDestroy()
    {
        if (equipmentUiController != null)
        {
            equipmentUiController.Bind(null);
        }

        backgroundController?.Cleanup();
        minimapController?.Cleanup();
        sectorObjectiveController?.CleanupObjective();
        CombatSceneCleanupService.ClearCombatRuntime(enemies, poolService, projectileRoot, activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        ResetSectorRuntimeState();
        combatSceneReferences?.ClearTransientHud();
        combatSceneReferences?.ClearWorldRoots();
    }













    private void LateUpdate()
    {
        if (combatCameraController != null)
        {
            combatCameraController.SetTarget(player != null ? player.Transform : null);
            combatCameraController.LateTick(Time.deltaTime, player != null ? player.Velocity : Vector2.zero);
            mainCamera = combatCameraController.CurrentCamera;
        }

        minimapController?.Tick();
    }

    private string Localize(string key)
    {
        return localizationService.Localize(key, currentLanguage == LanguageOption.RU);
    }

    private void ApplyPerformanceSettings()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = fpsOptions[Mathf.Clamp(selectedFpsIndex, 0, fpsOptions.Length - 1)];
    }

    private void ApplyMasterVolume()
    {
        AudioListener.volume = Mathf.Clamp01(masterVolume);
    }

    private void LoadSettings()
    {
        masterVolume = PlayerPrefs.GetFloat(MasterVolumePrefKey, 1f);
        masterVolume = Mathf.Clamp01(masterVolume);
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetFloat(MasterVolumePrefKey, Mathf.Clamp01(masterVolume));
        PlayerPrefs.Save();
    }

    private void SetLanguage(LanguageOption language)
    {
        currentLanguage = language;
        RefreshLocalizedTexts();
    }

    private void SetLanguageByIndex(int index)
    {
        SetLanguage(index == 0 ? LanguageOption.RU : LanguageOption.ENG);
    }

    private void SetFpsIndex(int index)
    {
        selectedFpsIndex = Mathf.Clamp(index, 0, fpsOptions.Length - 1);
        ApplyPerformanceSettings();
        RefreshLocalizedTexts();
    }

    private void ChangeMasterVolumeStep(int direction)
    {
        float step = 0.05f;
        masterVolume = Mathf.Clamp01(masterVolume + Mathf.Sign(direction) * step);
        ApplyMasterVolume();
        SaveSettings();
        RefreshStartMenuPresenter();
    }



    private string GetShipRoleText(ShipDataSO ship)
    {
        return localizationService.GetShipRoleText(ship, currentLanguage == LanguageOption.RU);
    }

    private string GetShipDescriptionText(ShipDataSO ship)
    {
        return localizationService.GetShipDescriptionText(ship, currentLanguage == LanguageOption.RU);
    }

    private void OnEnemyDamageApplied(EnemyShip enemy, DamageInfo info, DamageResolutionResult result)
    {
        if (enemy == null)
        {
            return;
        }

        if (enemy.ShieldVisual != null)
        {
            enemy.ShieldVisual.PlayImpact(info.HitPoint, result.AppliedShieldDamage);
        }

        int totalDamage = Mathf.RoundToInt(Mathf.Max(0f, result.AppliedShieldDamage + result.AppliedArmorDamage + result.AppliedHullDamage));
        if (totalDamage > 0)
        {
            ReportCombatLog(enemy.Id + " " + totalDamage, "hit");
        }
    }

    internal void ReportCombatLog(string message, string kind = "info")
    {
        LogMessage(message, kind);
    }

    private void NotifyEquipmentStateChanged()
    {
        ShipEquipmentState state = CurrentEquipmentState;
        targetingController?.SetEquipmentState(state);
        EquipmentStateChanged?.Invoke(state);
        RefreshEquipmentUi();
    }

















































    private string NextEnemyId()
    {
        enemySpawnSequence++;
        return "E-" + enemySpawnSequence.ToString("0000");
    }
    private static void AttachWeaponVisual(WeaponDataSO weapon, Transform muzzleTransform)
    {
        Transform mountTransform = GetWeaponMountTransform(muzzleTransform);
        if (mountTransform == null)
        {
            return;
        }

        GameObject existingVisual = FindExistingWeaponVisual(mountTransform);
        if (existingVisual != null)
        {
            Destroy(existingVisual);
        }

        if (weapon == null || weapon.visualPrefab == null)
        {
            return;
        }

        if (weapon.projectilePrefab != null && weapon.visualPrefab == weapon.projectilePrefab)
        {
            // Prevent attaching flying projectile art as static muzzle visual.
            return;
        }

        GameObject visual = Instantiate(weapon.visualPrefab, mountTransform);
        visual.name = "WeaponVisualInstance";
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = weapon.visualPrefab.transform.localRotation;
        visual.transform.localScale = Vector3.one;
    }

    private static Transform GetWeaponMountTransform(Transform muzzleTransform)
    {
        if (muzzleTransform == null)
        {
            return null;
        }

        return muzzleTransform.parent != null ? muzzleTransform.parent : muzzleTransform;
    }

    private static GameObject FindExistingWeaponVisual(Transform mountTransform)
    {
        if (mountTransform == null)
        {
            return null;
        }

        for (int i = 0; i < mountTransform.childCount; i++)
        {
            Transform child = mountTransform.GetChild(i);
            if (string.Equals(child.name, "WeaponVisualInstance", StringComparison.OrdinalIgnoreCase))
            {
                return child.gameObject;
            }
        }

        return null;
    }

    private static Transform FindMuzzleTransform(Transform slot, int index)
    {
        if (slot == null)
        {
            return null;
        }

        string indexedMountName = "WeaponMount_" + (index + 1);
        Transform indexedMount = FindDirectChild(slot, indexedMountName);
        if (indexedMount != null)
        {
            Transform indexedMountMuzzle = FindDirectChild(indexedMount, "Muzzle");
            if (indexedMountMuzzle != null)
            {
                return indexedMountMuzzle;
            }
        }

        Transform directMuzzle = FindDirectChild(slot, "Muzzle");
        if (directMuzzle != null)
        {
            return directMuzzle;
        }

        Transform[] children = slot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            string childName = children[i].name;
            if (childName.IndexOf("muzzle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                childName.IndexOf("firepoint", StringComparison.OrdinalIgnoreCase) >= 0 ||
                childName.IndexOf("projectileorigin", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return children[i];
            }
        }

        return null;
    }

    private static Transform FindDirectChild(Transform parent, string childName)
    {
        if (parent == null || string.IsNullOrEmpty(childName))
        {
            return null;
        }

        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (string.Equals(child.name, childName, StringComparison.OrdinalIgnoreCase))
            {
                return child;
            }
        }

        return null;
    }

























#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            return;
        }

        EnsureEditorVisibleControllers();
    }

    private void Reset()
    {
        EnsureEditorVisibleControllers();
    }

    private void EnsureEditorVisibleControllers()
    {
        if (combatSceneReferences == null)
        {
            combatSceneReferences = GetComponent<CombatSceneReferences>();
            if (combatSceneReferences == null)
            {
                combatSceneReferences = gameObject.AddComponent<CombatSceneReferences>();
            }
        }

        if (targetingController == null)
        {
            targetingController = GetComponent<TargetingController>();
            if (targetingController == null)
            {
                targetingController = gameObject.AddComponent<TargetingController>();
            }
        }

        if (minimapController == null)
        {
            minimapController = GetComponent<MinimapController>();
            if (minimapController == null)
            {
                minimapController = gameObject.AddComponent<MinimapController>();
            }
        }
    }
#endif

























































































































    private void LogMessage(string message, string kind = "info")
    {
        if (combatLogPresenter != null)
        {
            combatLogPresenter.LogMessage(message, kind);
        }
    }


}
