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

    internal void ConfigureServices(
        IPlatformService newPlatformService,
        IInputService newInputService,
        IMovementService newMovementService,
        ICombatService newCombatService,
        IPoolService newPoolService,
        ILocalizationService newLocalizationService,
        ISpaceCombatUiFactory newUiFactory,
        IBackgroundParallaxService newBackgroundParallaxService)
    {
        platformService = newPlatformService;
        inputService = newInputService;
        movementService = newMovementService;
        combatService = newCombatService;
        poolService = newPoolService;
        localizationService = newLocalizationService;
        uiFactory = newUiFactory;
        backgroundParallaxService = newBackgroundParallaxService;
    }

    private void EnsureServices()
    {
        EnsureDataAssets();
        platformService ??= new RuntimePlatformService();
        inputService ??= new PlayerInputService();
        movementService ??= new PlayerMovementService();
        combatService ??= new CombatService();
        poolService ??= new PoolService();
        localizationService ??= new SpaceCombatLocalizationService();
        uiFactory ??= new SpaceCombatUiFactory();
        backgroundParallaxService ??= new BackgroundParallaxService();
    }

    private void EnsureCombatSceneReferences()
    {
        if (combatSceneReferences == null)
        {
            combatSceneReferences = GetComponent<CombatSceneReferences>();
        }

        if (combatSceneReferences == null)
        {
            combatSceneReferences = gameObject.AddComponent<CombatSceneReferences>();
        }
    }

    private void EnsureCombatAudioController()
    {
        if (combatAudioController == null)
        {
            combatAudioController = GetComponent<CombatAudioController>();
        }

        if (combatAudioController == null)
        {
            combatAudioController = FindAnyObjectByType<CombatAudioController>(FindObjectsInactive.Include);
        }

        if (combatAudioController == null)
        {
            combatAudioController = gameObject.AddComponent<CombatAudioController>();
        }

        if (player != null)
        {
            combatAudioController.SetPlayerTransform(player.Transform);
        }
    }

    private void EnsureCombatLogPresenter()
    {
        if (combatLogPresenter == null)
        {
            GameObject combatLogObject = FindSceneGameObject("CombatLog");
            if (combatLogObject != null)
            {
                combatLogPresenter = combatLogObject.GetComponent<CombatLogPresenter>();
            }
        }

        if (combatLogPresenter == null)
        {
            combatLogPresenter = GetComponent<CombatLogPresenter>();
        }

        if (combatLogPresenter == null)
        {
            combatLogPresenter = FindAnyObjectByType<CombatLogPresenter>(FindObjectsInactive.Include);
        }

        if (combatLogPresenter == null)
        {
            combatLogPresenter = gameObject.AddComponent<CombatLogPresenter>();
        }
    }

    private void EnsureCombatCameraController()
    {
        if (combatCameraController == null)
        {
            Camera sceneCamera = mainCamera != null ? mainCamera : Camera.main;
            if (sceneCamera != null)
            {
                combatCameraController = sceneCamera.GetComponent<CombatCameraController>();
            }
        }

        if (combatCameraController == null)
        {
            combatCameraController = FindAnyObjectByType<CombatCameraController>(FindObjectsInactive.Include);
        }

        if (combatCameraController == null)
        {
            Camera sceneCamera = mainCamera != null ? mainCamera : Camera.main;
            if (sceneCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                sceneCamera = cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
            }

            combatCameraController = sceneCamera.GetComponent<CombatCameraController>();
            if (combatCameraController == null)
            {
                combatCameraController = sceneCamera.gameObject.AddComponent<CombatCameraController>();
            }
        }

        combatCameraController.Initialize(mainCamera != null ? mainCamera : Camera.main);
        mainCamera = combatCameraController.CurrentCamera;
        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
        if (player != null)
        {
            combatCameraController.SetTarget(player.Transform);
        }
    }

    private void EnsureEncounterChoicePresenter()
    {
        if (encounterChoicePresenter == null)
        {
            encounterChoicePresenter = GetComponent<EncounterChoicePresenter>();
        }

        if (encounterChoicePresenter == null)
        {
            encounterChoicePresenter = FindAnyObjectByType<EncounterChoicePresenter>(FindObjectsInactive.Include);
        }

        if (encounterChoicePresenter == null)
        {
            encounterChoicePresenter = gameObject.AddComponent<EncounterChoicePresenter>();
        }
    }

    private void EnsureNonCombatEncounterPresenter()
    {
        if (nonCombatEncounterPresenter == null)
        {
            nonCombatEncounterPresenter = GetComponent<NonCombatEncounterPresenter>();
        }

        if (nonCombatEncounterPresenter == null)
        {
            nonCombatEncounterPresenter = FindAnyObjectByType<NonCombatEncounterPresenter>(FindObjectsInactive.Include);
        }

        if (nonCombatEncounterPresenter == null)
        {
            nonCombatEncounterPresenter = gameObject.AddComponent<NonCombatEncounterPresenter>();
        }
    }

    private void EnsureRewardChoicePresenter()
    {
        if (rewardChoicePresenter == null)
        {
            rewardChoicePresenter = GetComponent<RewardChoicePresenter>();
        }

        if (rewardChoicePresenter == null)
        {
            rewardChoicePresenter = FindAnyObjectByType<RewardChoicePresenter>(FindObjectsInactive.Include);
        }

        if (rewardChoicePresenter == null)
        {
            rewardChoicePresenter = gameObject.AddComponent<RewardChoicePresenter>();
        }
    }

    private void EnsureRunRewardController()
    {
        if (runRewardController == null)
        {
            runRewardController = GetComponent<RunRewardController>();
        }

        if (runRewardController == null)
        {
            runRewardController = FindAnyObjectByType<RunRewardController>(FindObjectsInactive.Include);
        }

        if (runRewardController == null)
        {
            runRewardController = gameObject.AddComponent<RunRewardController>();
        }

        RunManager manager = encounterFlowController != null ? encounterFlowController.RunManager : null;
        runRewardController.Initialize(manager, () => player, LogMessage);
    }

    private void EnsureSectorObjectiveController()
    {
        if (sectorObjectiveController == null)
        {
            sectorObjectiveController = GetComponent<SectorObjectiveController>();
        }

        if (sectorObjectiveController == null)
        {
            sectorObjectiveController = FindAnyObjectByType<SectorObjectiveController>(FindObjectsInactive.Include);
        }

        if (sectorObjectiveController == null)
        {
            sectorObjectiveController = gameObject.AddComponent<SectorObjectiveController>();
        }

        sectorObjectiveController.Initialize(worldRoot, circleSprite, AddObjectiveScrapReward, LogMessage);
    }

    private void EnsureEncounterFlowController()
    {
        if (encounterFlowController == null)
        {
            encounterFlowController = GetComponent<EncounterFlowController>();
        }

        if (encounterFlowController == null)
        {
            encounterFlowController = FindAnyObjectByType<EncounterFlowController>(FindObjectsInactive.Include);
        }

        if (encounterFlowController == null)
        {
            encounterFlowController = gameObject.AddComponent<EncounterFlowController>();
        }

        encounterFlowController.ImportFallbackEncounters(testNextEncounters);
        encounterFlowController.Initialize(
            StartSelectedCombatEncounter,
            OnSectorTravelStarted,
            GetPlayerHullPercent,
            GetPlayerShip,
            RestorePlayerHull,
            LogMessage);
        EnsureRunRewardController();
    }

    private void EnsureTimelineSpawnController()
    {
        if (timelineSpawnController == null)
        {
            timelineSpawnController = GetComponent<TimelineSpawnController>();
        }

        if (timelineSpawnController == null)
        {
            timelineSpawnController = FindAnyObjectByType<TimelineSpawnController>(FindObjectsInactive.Include);
        }

        if (timelineSpawnController == null)
        {
            timelineSpawnController = gameObject.AddComponent<TimelineSpawnController>();
        }

        timelineSpawnController.SetCamera(mainCamera != null ? mainCamera : Camera.main);
        timelineSpawnController.SetSpawnEnemyCallback(SpawnEnemyFromTimeline);
    }

    private void EnsureEnemySpawner()
    {
        if (enemySpawner == null)
        {
            enemySpawner = GetComponent<EnemySpawner>();
        }

        if (enemySpawner == null)
        {
            enemySpawner = FindAnyObjectByType<EnemySpawner>(FindObjectsInactive.Include);
        }

        if (enemySpawner == null)
        {
            enemySpawner = gameObject.AddComponent<EnemySpawner>();
        }

        enemySpawner.Initialize(poolService, enemyRoot, shieldHitMaterial, ringSprite, OnEnemyDamageApplied, AttachWeaponVisual);
    }

    private void EnsureTargetingController()
    {
        if (targetingController == null)
        {
            targetingController = GetComponent<TargetingController>();
        }

        if (targetingController == null)
        {
            targetingController = FindAnyObjectByType<TargetingController>(FindObjectsInactive.Include);
        }

        if (targetingController == null)
        {
            targetingController = gameObject.AddComponent<TargetingController>();
        }

        targetingController.Initialize(
            ResolveActivePlayer(),
            enemies,
            activeEnemyBases,
            activeAlliedBases,
            ActivePortalTransform,
            worldRoot,
            mainCamera != null ? mainCamera : Camera.main,
            LogMessage,
            Localize);
        targetingController.SetEquipmentState(CurrentEquipmentState);
    }

    private void EnsureMoveCommandVisualController()
    {
        if (moveCommandVisualController == null)
        {
            moveCommandVisualController = GetComponent<MoveCommandVisualController>();
        }

        if (moveCommandVisualController == null)
        {
            moveCommandVisualController = FindAnyObjectByType<MoveCommandVisualController>(FindObjectsInactive.Include);
        }

        if (moveCommandVisualController == null)
        {
            moveCommandVisualController = gameObject.AddComponent<MoveCommandVisualController>();
        }

        moveCommandVisualController.Initialize(ResolveActivePlayer(), worldRoot, circleSprite);
    }

    private void EnsureMinimapController()
    {
        if (minimapController == null)
        {
            minimapController = GetComponent<MinimapController>();
        }

        if (minimapController == null)
        {
            minimapController = FindAnyObjectByType<MinimapController>(FindObjectsInactive.Include);
        }

        if (minimapController == null)
        {
            minimapController = gameObject.AddComponent<MinimapController>();
        }

        minimapController.SetPlayer(ResolveActivePlayer());
    }

    private void EnsureBackgroundController()
    {
        if (backgroundController == null)
        {
            backgroundController = GetComponent<BackgroundController>();
        }

        if (backgroundController == null)
        {
            backgroundController = FindAnyObjectByType<BackgroundController>(FindObjectsInactive.Include);
        }

        if (backgroundController == null)
        {
            backgroundController = gameObject.AddComponent<BackgroundController>();
        }

        backgroundController.Initialize(worldRoot, ResolveActivePlayer(), poolService, backgroundParallaxService, circleSprite, backgroundLayers);
    }

    private void EnsurePlayerShipController()
    {
        if (playerShipController == null)
        {
            playerShipController = GetComponent<PlayerShipController>();
        }

        if (playerShipController == null)
        {
            playerShipController = FindAnyObjectByType<PlayerShipController>(FindObjectsInactive.Include);
        }

        if (playerShipController == null)
        {
            playerShipController = gameObject.AddComponent<PlayerShipController>();
        }

        playerShipController.Initialize(equipmentState, shieldHitMaterial, ringSprite, _ => NotifyEquipmentStateChanged(), LogMessage);
        player = playerShipController.Player;
        RefreshPlayerBindings(player);
    }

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

    private void EnsurePlayerModuleController()
    {
        if (playerModuleController == null)
        {
            playerModuleController = GetComponent<PlayerModuleController>();
        }

        if (playerModuleController == null)
        {
            playerModuleController = FindAnyObjectByType<PlayerModuleController>(FindObjectsInactive.Include);
        }

        if (playerModuleController == null)
        {
            playerModuleController = gameObject.AddComponent<PlayerModuleController>();
        }

        playerModuleController.Initialize(Localize, LogMessage, UpdateModuleVisual, RefreshEquipmentUi);
        playerModuleController.SetPlayer(player);
        if (modulePanelRect != null)
        {
            playerModuleController.BindModuleSlots(modulePanelRect);
        }
    }

    private void EnsureCombatHudPresenter()
    {
        if (combatHudPresenter == null)
        {
            combatHudPresenter = GetComponent<CombatHudPresenter>();
        }

        if (combatHudPresenter == null)
        {
            combatHudPresenter = FindAnyObjectByType<CombatHudPresenter>(FindObjectsInactive.Include);
        }

        if (combatHudPresenter == null)
        {
            combatHudPresenter = gameObject.AddComponent<CombatHudPresenter>();
        }

        combatHudPresenter.Initialize(
            this,
            uiFactory,
            uiFont,
            squareSprite,
            slotUiPrefab,
            healthBar,
            scoreText,
            waveText,
            equipmentUiController,
            Localize);
        equipmentUiController = combatHudPresenter.EquipmentUiController;
        statusText = combatHudPresenter.StatusText;
    }

    private void EnsurePauseMenuPresenter()
    {
        if (pauseMenuPresenter == null)
        {
            pauseMenuPresenter = GetComponent<PauseMenuPresenter>();
        }

        if (pauseMenuPresenter == null)
        {
            pauseMenuPresenter = FindAnyObjectByType<PauseMenuPresenter>(FindObjectsInactive.Include);
        }

        if (pauseMenuPresenter == null)
        {
            pauseMenuPresenter = gameObject.AddComponent<PauseMenuPresenter>();
        }

        pauseMenuPresenter.Initialize(Localize);
        pauseMenuPresenter.OnResume = ResumeRun;
        pauseMenuPresenter.OnOpenSettings = OpenPauseSettings;
        pauseMenuPresenter.OnReturnToMenuRequested = () => RequestConfirmation(ConfirmAction.ReturnToMainMenu, Localize("confirm_to_menu"));
        pauseMenuPresenter.OnExitRequested = () => RequestConfirmation(ConfirmAction.ExitGame, Localize("confirm_exit"));
    }

    private void EnsureConfirmationDialogPresenter()
    {
        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = GetComponent<ConfirmationDialogPresenter>();
        }

        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = FindAnyObjectByType<ConfirmationDialogPresenter>(FindObjectsInactive.Include);
        }

        if (confirmationDialogPresenter == null)
        {
            confirmationDialogPresenter = gameObject.AddComponent<ConfirmationDialogPresenter>();
        }

        confirmationDialogPresenter.Initialize(Localize);
    }

    private void EnsureGameOverPresenter()
    {
        if (gameOverPresenter == null)
        {
            gameOverPresenter = GetComponent<GameOverPresenter>();
        }

        if (gameOverPresenter == null)
        {
            gameOverPresenter = FindAnyObjectByType<GameOverPresenter>(FindObjectsInactive.Include);
        }

        if (gameOverPresenter == null)
        {
            gameOverPresenter = gameObject.AddComponent<GameOverPresenter>();
        }

        gameOverPresenter.Initialize(Localize);
        gameOverPresenter.OnRetry = () => StartRun();
        gameOverPresenter.OnReturnToMenuRequested = () => RequestConfirmation(ConfirmAction.ReturnToMainMenu, Localize("confirm_to_menu"));
        gameOverPresenter.OnExitRequested = () => RequestConfirmation(ConfirmAction.ExitGame, Localize("confirm_exit"));
    }

    private void EnsurePerkSelectionPresenter()
    {
        if (perkSelectionPresenter == null)
        {
            perkSelectionPresenter = GetComponent<PerkSelectionPresenter>();
        }

        if (perkSelectionPresenter == null)
        {
            perkSelectionPresenter = FindAnyObjectByType<PerkSelectionPresenter>(FindObjectsInactive.Include);
        }

        if (perkSelectionPresenter == null)
        {
            perkSelectionPresenter = gameObject.AddComponent<PerkSelectionPresenter>();
        }

        perkSelectionPresenter.Initialize(Localize);
    }

    private void EnsurePlayerProgressionController()
    {
        if (playerProgressionController == null)
        {
            playerProgressionController = GetComponent<PlayerProgressionController>();
        }

        if (playerProgressionController == null)
        {
            playerProgressionController = FindAnyObjectByType<PlayerProgressionController>(FindObjectsInactive.Include);
        }

        if (playerProgressionController == null)
        {
            playerProgressionController = gameObject.AddComponent<PlayerProgressionController>();
        }

        playerProgressionController.Initialize(perkSelectionPresenter, Localize, LogMessage);
        playerProgressionController.SetPlayer(player);
    }

    private void EnsureStartMenuPresenter()
    {
        if (startMenuPresenter == null)
        {
            startMenuPresenter = GetComponent<StartMenuPresenter>();
        }

        if (startMenuPresenter == null)
        {
            startMenuPresenter = FindAnyObjectByType<StartMenuPresenter>(FindObjectsInactive.Include);
        }

        if (startMenuPresenter == null)
        {
            startMenuPresenter = gameObject.AddComponent<StartMenuPresenter>();
        }

        startMenuPresenter.Initialize(uiFactory, uiFont, squareSprite, Localize, GetShipRoleText, GetShipDescriptionText, fpsOptions);
        startMenuPresenter.OnContinueRequested = ResumeRun;
        startMenuPresenter.OnNewGameRequested = () => startMenuPresenter.SetPage(StartMenuPage.Hangar);
        startMenuPresenter.OnSettingsRequested = () => startMenuPresenter.SetPage(StartMenuPage.Settings);
        startMenuPresenter.OnExitRequested = () => RequestConfirmation(ConfirmAction.ExitGame, Localize("confirm_exit"));
        startMenuPresenter.OnShipSelected = SelectShip;
        startMenuPresenter.OnStartRunRequested = () => StartRun();
        startMenuPresenter.OnLanguageToggleRequested = SetLanguageByIndex;
        startMenuPresenter.OnFpsToggleRequested = SetFpsIndex;
        startMenuPresenter.OnMasterVolumeStepRequested = ChangeMasterVolumeStep;
        startMenuPresenter.OnBackRequested = HandleStartMenuBackRequested;
    }

    private float GetPlayerHullPercent()
    {
        return playerShipController != null ? playerShipController.GetHullPercent() : player != null ? player.HullPercent : 0f;
    }

    private WaveTimelineSO GetActiveTimeline()
    {
        return encounterFlowController != null
            ? encounterFlowController.GetActiveTimeline(currentTimeline)
            : currentTimeline;
    }

    [ContextMenu("Автонастроить ссылки сцены")]
    private void AutoWireSceneReferences()
    {
        Camera sceneCamera = mainCamera != null ? mainCamera : Camera.main;
        if (sceneCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            sceneCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        combatCameraController = sceneCamera.GetComponent<CombatCameraController>();
        if (combatCameraController == null)
        {
            combatCameraController = sceneCamera.gameObject.AddComponent<CombatCameraController>();
        }
        encounterFlowController = GetOrAddSceneComponent<EncounterFlowController>();
        timelineSpawnController = GetOrAddSceneComponent<TimelineSpawnController>();
        enemySpawner = GetOrAddSceneComponent<EnemySpawner>();
        targetingController = GetOrAddSceneComponent<TargetingController>();
        moveCommandVisualController = GetOrAddSceneComponent<MoveCommandVisualController>();
        minimapController = GetOrAddSceneComponent<MinimapController>();
        backgroundController = GetOrAddSceneComponent<BackgroundController>();
        playerShipController = GetOrAddSceneComponent<PlayerShipController>();
        playerModuleController = GetOrAddSceneComponent<PlayerModuleController>();
        combatHudPresenter = GetOrAddSceneComponent<CombatHudPresenter>();
        pauseMenuPresenter = GetOrAddSceneComponent<PauseMenuPresenter>();
        confirmationDialogPresenter = GetOrAddSceneComponent<ConfirmationDialogPresenter>();
        gameOverPresenter = GetOrAddSceneComponent<GameOverPresenter>();
        perkSelectionPresenter = GetOrAddSceneComponent<PerkSelectionPresenter>();
        playerProgressionController = GetOrAddSceneComponent<PlayerProgressionController>();
        startMenuPresenter = GetOrAddSceneComponent<StartMenuPresenter>();
        encounterChoicePresenter = GetOrAddSceneComponent<EncounterChoicePresenter>();
        nonCombatEncounterPresenter = GetOrAddSceneComponent<NonCombatEncounterPresenter>();
        rewardChoicePresenter = GetOrAddSceneComponent<RewardChoicePresenter>();
        runRewardController = GetOrAddSceneComponent<RunRewardController>();
        sectorObjectiveController = GetOrAddSceneComponent<SectorObjectiveController>();
        combatSceneReferences = GetOrAddSceneComponent<CombatSceneReferences>();
        combatAudioController = GetOrAddSceneComponent<CombatAudioController>();

        Debug.Log("SpaceCombatSceneController: ссылки сцены автонастроены. Проверьте Inspector и сохраните сцену.", this);
    }

    private T GetOrAddSceneComponent<T>() where T : Component
    {
        T component = GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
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

    private void ValidateSerializedReferences()
    {
        TryResolveLegacyHudReferences();

        if (healthBar == null)
        {
            Debug.LogError("SpaceCombatSceneController: healthBar is not assigned.", this);
        }
        if (scoreText == null)
        {
            Debug.LogError("SpaceCombatSceneController: scoreText is not assigned.", this);
        }
        if (waveText == null)
        {
            Debug.LogError("SpaceCombatSceneController: waveText is not assigned.", this);
        }
        if (GetActiveTimeline() == null)
        {
            Debug.LogError("SpaceCombatSceneController: РЅРµ РЅР°Р·РЅР°С‡РµРЅ Р°РєС‚РёРІРЅС‹Р№ WaveTimelineSO. РЈРєР°Р¶РёС‚Рµ Current Timeline РґР»СЏ СЂСѓС‡РЅРѕРіРѕ С‚РµСЃС‚Р° РёР»Рё EncounterSO СЃ Wave Timeline С‡РµСЂРµР· RunManager.", this);
        }
    }

    private void TryResolveLegacyHudReferences()
    {
        GameObject inspectorUi = FindSceneGameObject("InspectorUI");
        if (inspectorUi == null)
        {
            return;
        }

        if (healthBar == null)
        {
            healthBar = FindComponentInChildrenByName<Slider>(inspectorUi.transform, "HealthBar");
        }
        if (scoreText == null)
        {
            scoreText = FindComponentInChildrenByName<TMP_Text>(inspectorUi.transform, "ScoreText");
        }
        if (waveText == null)
        {
            waveText = FindComponentInChildrenByName<TMP_Text>(inspectorUi.transform, "WaveText");
        }
    }

    private static T FindComponentInChildrenByName<T>(Transform root, string objectName) where T : Component
    {
        if (root == null || string.IsNullOrEmpty(objectName))
        {
            return null;
        }

        T[] components = root.GetComponentsInChildren<T>(true);
        for (int i = 0; i < components.Length; i++)
        {
            T component = components[i];
            if (component != null && component.gameObject.name == objectName)
            {
                return component;
            }
        }

        return null;
    }

    private void EnsureDataAssets()
    {
        availableShips ??= new List<ShipDataSO>();
        availableShips.RemoveAll(ship => ship == null);
        backgroundLayers ??= new List<BackgroundLayerConfig>();
        if (shieldHitMaterial == null)
        {
            shieldHitMaterial = Resources.Load<Material>("Materials/ShieldHit_SG");
        }
    }

    private void Update()
    {
        UpdateGameplayTimeScale();

        if (gamePaused)
        {
            HandlePausedInput();
            UpdateHud();
            return;
        }

        if (!gameStarted)
        {
            HandleStartMenuInput();
            UpdateHud();
            return;
        }

        if (gameOver)
        {
            HandleGameOverInput();
            UpdateHud();
            return;
        }

        if (IsRewardChoicePanelVisible())
        {
            HandleRewardChoiceInput();
            UpdateHud();
            return;
        }

        if (IsNonCombatPanelVisible())
        {
            HandleNonCombatInput();
            UpdateHud();
            return;
        }

        if (IsEncounterChoicePanelVisible())
        {
            HandleEncounterChoiceInput();
            UpdateHud();
            return;
        }

        if (IsSectorMapPanelVisible())
        {
            UpdateHud();
            return;
        }

        float deltaTime = Time.deltaTime;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            SetPaused(true);
            UpdateHud();
            return;
        }

        if (IsLevelUpPending())
        {
            UpdatePerkSelectionInput();
            UpdateHud();
            return;
        }

        if (IsSectorWarpInProgress())
        {
            backgroundController?.Tick();
            UpdateVisuals();
            UpdateHud();
            return;
        }

        HandleInput(deltaTime);
        UpdatePlayer(deltaTime);
        UpdateCombat(deltaTime);
        UpdateTimelineSpawner(deltaTime);
        sectorObjectiveController?.Tick(deltaTime);
        TryCompleteEncounter();
        backgroundController?.Tick();
        UpdateVisuals();
        UpdateHud();
    }

    private void HandleStartMenuInput()
    {
        if (HandleConfirmationInput())
        {
            return;
        }

        startMenuPresenter?.TickInput();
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

    private void CreateSprites()
    {
        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        squareSprite = CreateFilledSprite(2, 2, (x, y, size) => Color.white);
        circleSprite = CreateFilledSprite(64, 64, (x, y, size) =>
        {
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float distance = Vector2.Distance(new Vector2(x, y), center);
            float radius = size * 0.48f;
            if (distance <= radius)
            {
                float alpha = Mathf.SmoothStep(1f, 0.75f, distance / radius);
                return new Color(1f, 1f, 1f, alpha);
            }

            return Color.clear;
        });
        ringSprite = CreateFilledSprite(64, 64, (x, y, size) =>
        {
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float distance = Vector2.Distance(new Vector2(x, y), center);
            float radius = size * 0.48f;
            float innerRadius = size * 0.39f;
            return distance <= radius && distance >= innerRadius ? Color.white : Color.clear;
        });

        combatSceneReferences?.CacheSharedGraphics(uiFont, squareSprite, circleSprite, ringSprite);
    }

    private void CreateStarterShips()
    {
        if (availableShips == null)
        {
            availableShips = new List<ShipDataSO>();
        }

        if (availableShips.Count > 0)
        {
            return;
        }

        availableShips.Add(CreateRuntimeShipData(
            "Aegis",
            "Balanced Frigate",
            "Р РЋР В±Р В°Р В»Р В°Р Р…РЎРѓР С‘РЎР‚Р С•Р Р†Р В°Р Р…Р Р…РЎвЂ№Р в„– РЎвЂћРЎР‚Р ВµР С–Р В°РЎвЂљ",
            "Universal hull with reliable capacitor and solid survivability. Good first choice for learning the combat loop.",
            "Р Р€Р Р…Р С‘Р Р†Р ВµРЎР‚РЎРѓР В°Р В»РЎРЉР Р…РЎвЂ№Р в„– Р С”Р С•РЎР‚Р С—РЎС“РЎРѓ РЎРѓ Р Р…Р В°Р Т‘Р ВµР В¶Р Р…Р С•Р в„– РЎРЊР Р…Р ВµРЎР‚Р С–Р ВµРЎвЂљР С‘Р С”Р С•Р в„– Р С‘ РЎвЂ¦Р С•РЎР‚Р С•РЎв‚¬Р ВµР в„– Р В¶Р С‘Р Р†РЎС“РЎвЂЎР ВµРЎРѓРЎвЂљРЎРЉРЎР‹.",
            ShipClass.Medium,
            6.5f,
            11f,
            8.5f,
            1.6f,
            430f,
            320f,
            220f,
            1200f,
            92f,
            1.2f,
            2,
            4,
            1f,
            1f,
            new Color(0.28f, 0.6f, 0.94f, 1f),
            new Color(0.38f, 0.76f, 1f, 0.72f)));

        availableShips.Add(CreateRuntimeShipData(
            "Bulwark",
            "Heavy Cruiser",
            "Р СћРЎРЏР В¶РЎвЂР В»РЎвЂ№Р в„– Р С”РЎР‚Р ВµР в„–РЎРѓР ВµРЎР‚",
            "Slow but durable platform with the best shields and armor. Repairs are stronger and capacitor is deep enough for long fights.",
            "Р СљР ВµР Т‘Р В»Р ВµР Р…Р Р…РЎвЂ№Р в„–, Р Р…Р С• Р С•РЎвЂЎР ВµР Р…РЎРЉ Р С—РЎР‚Р С•РЎвЂЎР Р…РЎвЂ№Р в„– Р С”Р С•РЎР‚Р В°Р В±Р В»РЎРЉ РЎРѓ Р СР С•РЎвЂ°Р Р…РЎвЂ№Р СР С‘ РЎвЂ°Р С‘РЎвЂљР В°Р СР С‘ Р С‘ Р В±РЎР‚Р С•Р Р…РЎвЂР в„–.",
            ShipClass.Heavy,
            5.4f,
            8.2f,
            6.6f,
            1.95f,
            580f,
            430f,
            290f,
            1450f,
            88f,
            1.15f,
            3,
            4,
            0.94f,
            1.22f,
            new Color(0.18f, 0.78f, 0.8f, 1f),
            new Color(0.42f, 1f, 0.92f, 0.72f)));

        availableShips.Add(CreateRuntimeShipData(
            "Raptor",
            "Strike Interceptor",
            "Р Р€Р Т‘Р В°РЎР‚Р Р…РЎвЂ№Р в„– Р С—Р ВµРЎР‚Р ВµРЎвЂ¦Р Р†Р В°РЎвЂљРЎвЂЎР С‘Р С”",
            "Fast hunter with stronger volleys and snappier capacitor recovery. Lower defenses reward mobility and target focus.",
            "Р вЂРЎвЂ№РЎРѓРЎвЂљРЎР‚РЎвЂ№Р в„– Р С•РЎвЂ¦Р С•РЎвЂљР Р…Р С‘Р С” РЎРѓ Р С—Р С•Р Р†РЎвЂ№РЎв‚¬Р ВµР Р…Р Р…РЎвЂ№Р С РЎС“РЎР‚Р С•Р Р…Р С•Р С. Р СћРЎР‚Р ВµР В±РЎС“Р ВµРЎвЂљ Р СР С•Р В±Р С‘Р В»РЎРЉР Р…Р С•РЎРѓРЎвЂљР С‘ Р С‘ Р С—РЎР‚Р С‘Р С•РЎР‚Р С‘РЎвЂљР ВµРЎвЂљР В° РЎвЂ Р ВµР В»Р ВµР в„–.",
            ShipClass.Light,
            8f,
            13.4f,
            10.5f,
            1.15f,
            320f,
            210f,
            170f,
            1050f,
            72f,
            1.3f,
            2,
            3,
            1.2f,
            0.9f,
            new Color(1f, 0.58f, 0.18f, 1f),
            new Color(1f, 0.75f, 0.36f, 0.72f)));
    }

    private static ShipDataSO CreateRuntimeShipData(
        string displayName,
        string role,
        string roleRu,
        string description,
        string descriptionRu,
        ShipClass shipClass,
        float maxSpeed,
        float acceleration,
        float rotationSpeed,
        float drag,
        float maxShield,
        float maxArmor,
        float maxHull,
        float capacitor,
        float capacitorRechargeTime,
        float capacitorRechargeRate,
        int weaponSlotCount,
        int moduleSlotCount,
        float damageMultiplier,
        float repairMultiplier,
        Color accentColor,
        Color auraColor)
    {
        ShipDataSO data = ScriptableObject.CreateInstance<ShipDataSO>();
        data.displayName = displayName;
        data.role = role;
        data.roleRu = roleRu;
        data.description = description;
        data.descriptionRu = descriptionRu;
        data.shipClass = shipClass;
        data.maxSpeed = maxSpeed;
        data.acceleration = acceleration;
        data.rotationSpeed = rotationSpeed;
        data.drag = drag;
        data.maxShield = maxShield;
        data.maxArmor = maxArmor;
        data.maxHull = maxHull;
        data.capacitor = capacitor;
        data.capacitorRechargeTime = capacitorRechargeTime;
        data.capacitorRechargeRate = capacitorRechargeRate;
        data.scoreReward = 40;
        data.weaponSlotCount = weaponSlotCount;
        data.moduleSlotCount = moduleSlotCount;
        data.damageMultiplier = damageMultiplier;
        data.repairMultiplier = repairMultiplier;
        data.accentColor = accentColor;
        data.auraColor = auraColor;
        data.startingWeapons = new List<WeaponDataSO>();
        data.startingModules = new List<ModuleDataSO>();
        for (int i = 0; i < weaponSlotCount; i++)
        {
            data.startingWeapons.Add(null);
        }
        for (int i = 0; i < moduleSlotCount; i++)
        {
            data.startingModules.Add(null);
        }
        return data;
    }

    private void BuildWorld()
    {
        worldRoot = new GameObject("SpaceWorld").transform;
        baseRoot = new GameObject("Bases").transform;
        baseRoot.SetParent(worldRoot, false);
        enemyRoot = new GameObject("Enemies").transform;
        enemyRoot.SetParent(worldRoot, false);
        projectileRoot = new GameObject("Projectiles").transform;
        projectileRoot.SetParent(worldRoot, false);

        BuildGate();
        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
    }

    private void BuildGate()
    {
        gateTransform = new GameObject("WarpGate").transform;
        gateTransform.SetParent(worldRoot, false);

        SpriteRenderer ringRenderer = gateTransform.gameObject.AddComponent<SpriteRenderer>();
        ringRenderer.sprite = ringSprite;
        ringRenderer.color = new Color(0.47f, 0.86f, 1f, 0.9f);
        ringRenderer.sortingOrder = 3;
        gateTransform.localScale = new Vector3(1.2f, 1.2f, 1f);
        gateTransform.gameObject.SetActive(false);

        GameObject glow = new GameObject("Glow");
        glow.transform.SetParent(gateTransform, false);
        SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = circleSprite;
        glowRenderer.color = new Color(0.18f, 0.55f, 0.85f, 0.18f);
        glowRenderer.sortingOrder = 2;
        glow.transform.localScale = new Vector3(1.8f, 1.8f, 1f);

        GameObject countdownObject = new GameObject("CountdownWorldText");
        countdownObject.transform.SetParent(gateTransform, false);
        countdownObject.transform.localPosition = new Vector3(0f, homePortalCountdownTextHeight, 0f);
        homePortalCountdownWorldText = countdownObject.AddComponent<TextMeshPro>();
        homePortalCountdownWorldText.alignment = TextAlignmentOptions.Center;
        homePortalCountdownWorldText.enableWordWrapping = false;
        homePortalCountdownWorldText.fontSize = homePortalCountdownTextSize;
        homePortalCountdownWorldText.color = new Color(0.82f, 0.96f, 1f, 0.98f);
        homePortalCountdownWorldText.text = string.Empty;
        homePortalCountdownWorldText.gameObject.SetActive(false);
        MeshRenderer textRenderer = homePortalCountdownWorldText.GetComponent<MeshRenderer>();
        if (textRenderer != null)
        {
            textRenderer.sortingOrder = 6;
        }

        combatSceneReferences?.CacheWorldRoots(mainCamera, worldRoot, enemyRoot, projectileRoot, baseRoot, gateTransform);
    }

    private void SpawnPlayer()
    {
        EnsurePlayerShipController();
        player = CombatScenePlayerSetupService.SpawnPlayer(
            playerShipController,
            worldRoot,
            combatAudioController,
            combatCameraController,
            playerModuleController,
            playerProgressionController);
        RefreshPlayerBindings(player);
    }

    private void SelectShip(int index)
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            return;
        }

        selectedShipIndex = Mathf.Clamp(index, 0, availableShips.Count - 1);
        ApplyShipDefinition(availableShips[selectedShipIndex], false);
        RefreshStartMenuPresenter();
    }

    private int GetInitialShipIndex()
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            return 0;
        }

        for (int i = 0; i < availableShips.Count; i++)
        {
            if (availableShips[i] != null && availableShips[i].shipPrefab != null)
            {
                return i;
            }
        }

        return 0;
    }

    private void ApplyShipDefinition(ShipDataSO ship, bool resetProgress)
    {
        EnsurePlayerShipController();
        EnsurePlayerModuleController();
        EnsurePlayerProgressionController();
        player = CombatScenePlayerSetupService.ApplyShipDefinition(
            playerShipController,
            ship,
            worldRoot,
            playerModuleController,
            playerProgressionController,
            combatAudioController,
            combatCameraController,
            resetProgress);
        RefreshPlayerBindings(player);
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

    private void RefreshEquipmentUi()
    {
        if (equipmentUiController != null)
        {
            equipmentUiController.Refresh(CurrentEquipmentState);
        }
    }

    private void StartRun(bool resetRunState = true)
    {
        if (availableShips == null || availableShips.Count == 0)
        {
            Debug.LogError("SpaceCombatSceneController: no ships configured in availableShips.");
            return;
        }
        selectedShipIndex = Mathf.Clamp(selectedShipIndex, 0, availableShips.Count - 1);
        EnsureEncounterFlowController();
        if (resetRunState && encounterFlowController != null)
        {
            encounterFlowController.StartRun();
        }

        ShowStartMenu(false);
        if (encounterFlowController != null)
        {
            encounterFlowController.ResetEncounterCompletionState();
        }
        gameStarted = true;
        gameOver = false;
        gamePaused = false;
        pauseSettingsOpened = false;
        pendingConfirmAction = ConfirmAction.None;
        confirmationDialogPresenter?.Hide();
        EnsurePlayerProgressionController();
        playerProgressionController?.ResetRunState();
        wave = 1;
        enemySpawnSequence = 0;
        targetingController?.ClearTarget();
        autoApproachCommandActive = false;
        ShowGameOverPanel(false);
        if (combatLogPresenter != null)
        {
            combatLogPresenter.Clear();
        }
        CombatSceneCleanupService.ClearCombatRuntime(enemies, poolService, projectileRoot, activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        ResetSectorRuntimeState();
        sectorObjectiveController?.CleanupObjective();
        if (gateTransform != null)
        {
            gateTransform.gameObject.SetActive(false);
        }
        if (homePortalCountdownWorldText != null)
        {
            homePortalCountdownWorldText.gameObject.SetActive(false);
            homePortalCountdownWorldText.text = string.Empty;
        }
        if (gateHintText != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(false);
        }
        if (timelineSpawnController != null)
        {
            timelineSpawnController.ResetRuntime();
            wave = timelineSpawnController.CurrentWave;
        }
        if (resetRunState)
        {
            playerModuleController?.ResetModules();
        }
        if (resetRunState)
        {
            ApplyShipDefinition(availableShips[selectedShipIndex], true);
        }
        else
        {
            PreparePlayerForNextEncounter();
        }

        TrySnapPlayerToCurrentSector();
        SpawnSectorBases();
        BeginCurrentEncounterObjective();
        encounterStartHullPercent = player != null ? player.HullPercent : 1f;
        LogMessage(Localize("log_launch") + availableShips[selectedShipIndex].displayName);
        LogMessage(Localize("log_sector_scan"));
    }

    private void PreparePlayerForNextEncounter()
    {
        EnsurePlayerShipController();
        EnsurePlayerModuleController();
        EnsurePlayerProgressionController();
        player = CombatScenePlayerSetupService.PreparePlayerForNextEncounter(
            playerShipController,
            playerModuleController,
            playerProgressionController,
            combatAudioController,
            combatCameraController);
        RefreshPlayerBindings(player);
    }

    private void ResumeRun()
    {
        if (!gameStarted || gameOver)
        {
            return;
        }

        SetPaused(false);
        ShowStartMenu(false);
    }

    private void SetPaused(bool paused)
    {
        if (!gameStarted || gameOver)
        {
            paused = false;
        }

        gamePaused = paused;
        ShowPauseMenu(paused);
        if (paused)
        {
            ShowStartMenu(false);
        }

        UpdateGameplayTimeScale();
    }

    private void UpdateGameplayTimeScale()
    {
        bool freezeGameplay =
            gamePaused ||
            gameOver ||
            IsRewardChoicePanelVisible() ||
            IsNonCombatPanelVisible() ||
            IsEncounterChoicePanelVisible() ||
            IsSectorMapPanelVisible() ||
            IsLevelUpPending();

        Time.timeScale = freezeGameplay ? 0f : 1f;
    }

    private bool IsEncounterChoicePanelVisible()
    {
        return encounterFlowController != null && encounterFlowController.IsEncounterChoiceVisible;
    }

    private bool IsNonCombatPanelVisible()
    {
        return encounterFlowController != null && encounterFlowController.IsNonCombatVisible;
    }

    private bool IsSectorMapPanelVisible()
    {
        return encounterFlowController != null && encounterFlowController.IsSectorMapVisible;
    }

    private bool IsSectorWarpInProgress()
    {
        return encounterFlowController != null && encounterFlowController.IsSectorWarpInProgress;
    }

    private bool IsRewardChoicePanelVisible()
    {
        return encounterFlowController != null && encounterFlowController.IsRewardChoiceVisible;
    }

    private void HandleRewardChoiceInput()
    {
        Vector2 pointerPosition;
        if (TryGetPrimaryPointerDown(out pointerPosition) &&
            encounterFlowController != null &&
            encounterFlowController.TryHandleRewardChoicePointer(pointerPosition))
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectRewardChoiceIndex(0);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectRewardChoiceIndex(1);
        }
        else if (keyboard.digit3Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectRewardChoiceIndex(2);
        }
    }

    private void HandleNonCombatInput()
    {
        Vector2 pointerPosition;
        if (TryGetPrimaryPointerDown(out pointerPosition) &&
            encounterFlowController != null &&
            encounterFlowController.TryHandleNonCombatPointer(pointerPosition))
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
        {
            encounterFlowController?.CompleteActiveNonCombatEncounter();
        }
    }

    private void RestorePlayerHull(float percent)
    {
        EnsurePlayerShipController();
        player = CombatScenePlayerSetupService.RestorePlayerHull(playerShipController, percent);
        RefreshPlayerBindings(player);
    }

    private void AddObjectiveScrapReward(int amount)
    {
        if (amount <= 0 || encounterFlowController == null || encounterFlowController.RunManager == null)
        {
            return;
        }

        encounterFlowController.RunManager.AddScrap(amount);
    }

    private void BeginCurrentEncounterObjective()
    {
        EnsureSectorObjectiveController();
        if (sectorObjectiveController == null)
        {
            return;
        }

        EncounterSO currentEncounter = encounterFlowController != null && encounterFlowController.RunManager != null
            ? encounterFlowController.RunManager.CurrentEncounter
            : null;

        SectorObjectiveSO objective = currentEncounter != null ? currentEncounter.objective : null;
        sectorObjectiveController.BeginObjective(objective, player != null ? player.Transform : null);
    }

    private void TryCompleteEncounter()
    {
        if (gameOver || IsLevelUpPending() || encounterFlowController == null)
        {
            return;
        }

        RunManager flowRunManager = encounterFlowController.RunManager;
        EncounterSO currentEncounter = flowRunManager != null ? flowRunManager.CurrentEncounter : null;
        int aliveEnemyBaseCount = GetAliveEnemyBaseCount();

        WaveTimelineSO activeTimeline = GetActiveTimeline();
        bool hasCombatTimeline = activeTimeline != null && activeTimeline.events != null && activeTimeline.events.Count > 0;
        bool requiresBaseObjective = sectorUsesBaseObjective;
        bool requiresCombatResolution = hasCombatTimeline || requiresBaseObjective;

        bool combatCompleted = true;
        if (requiresBaseObjective)
        {
            combatCompleted = aliveEnemyBaseCount <= 0;
        }
        else if (hasCombatTimeline)
        {
            combatCompleted = timelineSpawnController != null && timelineSpawnController.IsTimelineFinished;
        }

        bool encounterHasObjective =
            currentEncounter != null &&
            currentEncounter.objective != null &&
            currentEncounter.objective.objectiveType != SectorObjectiveType.None;
        bool objectiveCompleted = !encounterHasObjective ||
                                 (sectorObjectiveController != null && sectorObjectiveController.IsObjectiveCompleted);
        bool completionReady = combatCompleted && objectiveCompleted;

        int aliveCombatObjects = requiresCombatResolution
            ? enemies.Count + (requiresBaseObjective ? aliveEnemyBaseCount : 0)
            : 0;

        LocationNodeType completedNodeType = LocationNodeType.Combat;
        if (currentEncounter != null)
        {
            completedNodeType = currentEncounter.nodeType;
        }

        float hullPercent = player != null ? player.HullPercent : 0f;
        float damageTaken = Mathf.Clamp01(encounterStartHullPercent - hullPercent);
        EncounterCompletionContext context = new EncounterCompletionContext(
            completedNodeType,
            hullPercent,
            damageTaken,
            timelineSpawnController != null ? timelineSpawnController.GameTimer : 0f,
            0, // TODO Stage 3+: expose killed enemy count from combat cleanup.
            completionReady,
            aliveCombatObjects);

        encounterFlowController.TryCompleteCombatEncounter(context);
        if (completionReady && aliveCombatObjects <= 0)
        {
            sectorObjectiveController?.CleanupObjective();
        }
    }

    private void HandleEncounterChoiceInput()
    {
        Vector2 pointerPosition;
        if (TryGetPrimaryPointerDown(out pointerPosition) &&
            encounterFlowController != null &&
            encounterFlowController.TryHandleChoicePointer(pointerPosition))
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectChoiceIndex(0);
        }
        else if (keyboard.digit2Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectChoiceIndex(1);
        }
        else if (keyboard.digit3Key.wasPressedThisFrame)
        {
            encounterFlowController?.TrySelectChoiceIndex(2);
        }
    }

    private void StartSelectedCombatEncounter(EncounterSO encounter)
    {
        StartRun(false);
    }

    private void OnSectorTravelStarted()
    {
        CombatSceneCleanupService.ClearCombatRuntime(enemies, poolService, projectileRoot, activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        ResetSectorRuntimeState();
        sectorObjectiveController?.CleanupObjective();
        if (timelineSpawnController != null)
        {
            timelineSpawnController.ResetRuntime();
            wave = timelineSpawnController.CurrentWave;
        }
    }

    private PlayerShip GetPlayerShip()
    {
        return ResolveActivePlayer();
    }

    public PlayerShip GetPlayerShipForExternalSystems()
    {
        return ResolveActivePlayer();
    }

    private void TrySnapPlayerToCurrentSector()
    {
        if (player == null || player.Transform == null || encounterFlowController == null)
        {
            return;
        }

        Vector3 sectorPosition;
        if (!encounterFlowController.TryGetCurrentSectorWorldPosition(out sectorPosition))
        {
            return;
        }

        Vector3 target = new Vector3(sectorPosition.x, sectorPosition.y, player.Transform.position.z);
        player.Transform.position = target;
        player.Velocity = Vector2.zero;
        player.MoveCommandActive = false;
    }





    private string NextEnemyId()
    {
        enemySpawnSequence++;
        return "E-" + enemySpawnSequence.ToString("0000");
    }

    private bool SpawnEnemyFromTimeline(ShipDataSO shipData, Vector3 position, float levelScale)
    {
        if (shipData == null || shipData.shipPrefab == null)
        {
            return false;
        }

        EnemyShip enemy = CreateEnemy(NextEnemyId(), shipData, position, levelScale);
        if (enemy == null)
        {
            return false;
        }

        enemies.Add(enemy);
        EnsureTargetingController();
        targetingController?.SetEquipmentState(CurrentEquipmentState);

        return true;
    }

    private void SpawnEnemyFromTimeline(ShipDataSO shipData, Vector3 position)
    {
        float levelScale = timelineSpawnController != null ? timelineSpawnController.GetLevelScale() : 1f;
        SpawnEnemyFromTimeline(shipData, position, levelScale);
    }

    public bool SpawnEnemyFromExternalShipData(ShipDataSO shipData, Vector3 position)
    {
        if (shipData == null || shipData.shipPrefab == null)
        {
            return false;
        }

        SpawnEnemyFromTimeline(shipData, position);
        return true;
    }

    public bool SpawnEnemyFromExternalPrefab(GameObject enemyPrefab, Vector3 position)
    {
        if (enemyPrefab == null || availableShips == null)
        {
            return false;
        }

        for (int i = 0; i < availableShips.Count; i++)
        {
            ShipDataSO ship = availableShips[i];
            if (ship == null || ship.shipPrefab == null)
            {
                continue;
            }

            if (ship.shipPrefab == enemyPrefab)
            {
                SpawnEnemyFromTimeline(ship, position);
                return true;
            }
        }

        return false;
    }

    public void AddExternalExperience(int amount)
    {
        playerProgressionController?.AddExternalExperience(amount);
    }

    private EnemyShip CreateEnemy(string id, ShipDataSO shipData, Vector3 position, float levelScale)
    {
        EnsureEnemySpawner();
        return enemySpawner != null
            ? enemySpawner.SpawnEnemy(id, shipData, position, levelScale, enemies.Count)
            : null;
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

    private void SpawnSectorBases()
    {
        ClearBases();
        sectorUsesBaseObjective = false;

        if (player == null || player.Transform == null || worldRoot == null)
        {
            return;
        }

        bool isHomeSector = encounterFlowController != null && encounterFlowController.IsCurrentSectorHome();
        if (isHomeSector && forceHomeSectorSafeZone)
        {
            if (spawnAlliedRepairBase || alliedRepairBasePrefab != null)
            {
                SpawnAlliedRepairBase(player.Transform.position);
            }
            SpawnHomePortal(player.Transform.position);
            return;
        }

        int minCount = Mathf.Max(1, minEnemyBasesPerSector);
        int maxCount = Mathf.Max(minCount, maxEnemyBasesPerSector);
        int enemyBaseCount = UnityEngine.Random.Range(minCount, maxCount + 1);
        sectorUsesBaseObjective = false;

        List<GameObject> basePrefabs = new List<GameObject>(2);
        if (pirateBasePrefab != null) basePrefabs.Add(pirateBasePrefab);
        if (raiderBasePrefab != null) basePrefabs.Add(raiderBasePrefab);

        if (basePrefabs.Count == 0)
        {
            Debug.LogWarning("SpaceCombatSceneController: РЅРµ РЅР°Р·РЅР°С‡РµРЅС‹ РїСЂРµС„Р°Р±С‹ РІСЂР°Р¶РµСЃРєРёС… Р±Р°Р· (pirate/raider).", this);
        }
        else
        {
            List<Vector3> usedPositions = new List<Vector3>(enemyBaseCount + 1);
            for (int i = 0; i < enemyBaseCount; i++)
            {
                Vector3 position = FindBaseSpawnPosition(player.Transform.position, usedPositions, enemyBaseSpawnRadiusMin, enemyBaseSpawnRadiusMax);
                usedPositions.Add(position);

                GameObject prefab = basePrefabs[UnityEngine.Random.Range(0, basePrefabs.Count)];
                GameObject instance = Instantiate(prefab, position, Quaternion.identity, baseRoot != null ? baseRoot : worldRoot);
                instance.name = prefab.name + "_Sector_" + (i + 1);

                EnemyBaseLair lair = instance.GetComponent<EnemyBaseLair>();
                if (lair != null)
                {
                    if (overrideEnemyBaseSpawnSettings)
                    {
                        lair.ConfigureContinuousSpawn(
                            enabled: true,
                            countPerCycle: Mathf.Max(1, enemyBaseSpawnCountPerCycle),
                            intervalSeconds: Mathf.Max(0.5f, enemyBaseSpawnCycleInterval),
                            startDelaySeconds: Mathf.Max(0f, enemyBaseSpawnStartDelay));
                    }
                    else
                    {
                        lair.EnableContinuousSpawn();
                    }
                    activeEnemyBases.Add(lair);
                }
            }

            sectorUsesBaseObjective = activeEnemyBases.Count > 0;
            LogMessage("Р‘Р°Р·С‹ СЃРµРєС‚РѕСЂР°: " + activeEnemyBases.Count);
            LogMessage("РЎРѕСЋР·РЅР°СЏ Р±Р°Р·Р°: " + (alliedRepairBaseInstance != null ? alliedRepairBaseInstance.name : "РЅРµС‚"));
            LogMessage("РџРѕСЂС‚Р°Р»: " + (ActivePortalTransform != null ? ActivePortalTransform.name : "РЅРµС‚"));
        }

        if (spawnAlliedRepairBase)
        {
            SpawnAlliedRepairBase(player.Transform.position);
        }
    }

    private void SpawnHomePortal(Vector3 center)
    {
        if (gateTransform == null)
        {
            return;
        }

        Vector2 dir = UnityEngine.Random.insideUnitCircle;
        if (dir.sqrMagnitude <= 0.0001f)
        {
            dir = Vector2.up;
        }

        Vector3 position = center + new Vector3(dir.x, dir.y, 0f).normalized * Mathf.Max(6f, homePortalSpawnRadius);
        position.z = 0f;
        gateTransform.position = position;
        gateTransform.gameObject.SetActive(true);

        if (gateHintText != null && gateHintText.transform.parent != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(true);
            gateHintText.text = "Р”РѕРјР°С€РЅРёР№ СЃРµРєС‚РѕСЂ: Р±Р°Р·Р° Рё РїРѕСЂС‚Р°Р» Р°РєС‚РёРІРЅС‹";
        }
    }

    private void SpawnAlliedRepairBase(Vector3 center)
    {
        if (alliedRepairBasePrefab == null)
        {
            return;
        }

        Vector2 dir = UnityEngine.Random.insideUnitCircle;
        if (dir.sqrMagnitude <= 0.0001f)
        {
            dir = Vector2.right;
        }

        Vector3 position = center + new Vector3(dir.x, dir.y, 0f).normalized * Mathf.Max(4f, alliedBaseSpawnRadius);
        GameObject instance = Instantiate(alliedRepairBasePrefab, position, Quaternion.identity, baseRoot != null ? baseRoot : worldRoot);
        instance.name = alliedRepairBasePrefab.name + "_Sector_Allied";
        alliedRepairBaseInstance = instance.GetComponent<AlliedRepairBase>();
        if (alliedRepairBaseInstance != null)
        {
            alliedRepairBaseInstance.ConfigureHealing(
                alliedBaseHealStrength,
                alliedBaseHealCooldown,
                radius: 3.2f);
            if (!activeAlliedBases.Contains(alliedRepairBaseInstance))
            {
                activeAlliedBases.Add(alliedRepairBaseInstance);
            }
        }
    }

    private Vector3 FindBaseSpawnPosition(Vector3 center, List<Vector3> usedPositions, float minRadius, float maxRadius)
    {
        float outOfViewRadius = GetOutOfViewSpawnRadius() + Mathf.Max(0f, enemyBaseOutOfViewPadding);
        float minR = Mathf.Max(4f, Mathf.Max(minRadius, outOfViewRadius));
        float maxR = Mathf.Max(minR + 1f, maxRadius);
        float minSeparation = Mathf.Max(6f, enemyBaseMinSeparation * Mathf.Max(1f, enemyBaseSeparationMultiplier));

        for (int attempt = 0; attempt < 24; attempt++)
        {
            Vector2 dir = UnityEngine.Random.insideUnitCircle;
            if (dir.sqrMagnitude <= 0.0001f)
            {
                continue;
            }

            float radius = UnityEngine.Random.Range(minR, maxR);
            Vector3 candidate = center + new Vector3(dir.x, dir.y, 0f).normalized * radius;
            candidate.z = 0f;

            bool overlaps = false;
            for (int i = 0; i < usedPositions.Count; i++)
            {
                if ((usedPositions[i] - candidate).sqrMagnitude < minSeparation * minSeparation)
                {
                    overlaps = true;
                    break;
                }
            }

            if (!overlaps)
            {
                return candidate;
            }
        }

        Vector3 fallback = center + new Vector3(maxR, 0f, 0f);
        fallback.z = 0f;
        return fallback;
    }

    private float GetOutOfViewSpawnRadius()
    {
        Camera camera = mainCamera != null ? mainCamera : Camera.main;
        if (camera == null || !camera.orthographic)
        {
            return 0f;
        }

        float halfH = camera.orthographicSize;
        float halfW = halfH * Mathf.Max(0.1f, camera.aspect);
        return Mathf.Sqrt(halfW * halfW + halfH * halfH);
    }

    private int GetAliveEnemyBaseCount()
    {
        int aliveCount = 0;
        for (int i = activeEnemyBases.Count - 1; i >= 0; i--)
        {
            EnemyBaseLair lair = activeEnemyBases[i];
            if (lair == null || !lair.IsAlive)
            {
                if (lair == null)
                {
                    activeEnemyBases.RemoveAt(i);
                }
                continue;
            }

            aliveCount++;
        }

        return aliveCount;
    }

    private void ClearBases()
    {
        CombatSceneCleanupService.ClearBases(activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        sectorUsesBaseObjective = false;
        homePortalCountdownTimer = -1f;
        homePortalTransitionTriggered = false;
    }

    private void ClearEnemies()
    {
        CombatSceneCleanupService.ClearEnemies(enemies, poolService);
    }

    private void ClearProjectiles()
    {
        CombatSceneCleanupService.ClearProjectiles(projectileRoot);
    }

    private void ResetSectorRuntimeState()
    {
        sectorUsesBaseObjective = false;
        homePortalCountdownTimer = -1f;
        homePortalTransitionTriggered = false;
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













































    private void ReturnToMainMenu()
    {
        if (startDirectlyFromExternalMenu && !string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName, LoadSceneMode.Single);
            return;
        }

        gameStarted = false;
        gameOver = false;
        gamePaused = false;
        EnsurePlayerProgressionController();
        playerProgressionController?.ResetRunState();
        CombatSceneCleanupService.ClearCombatRuntime(enemies, poolService, projectileRoot, activeEnemyBases, baseRoot, ref alliedRepairBaseInstance);
        activeAlliedBases.Clear();
        ResetSectorRuntimeState();
        ShowPauseMenu(false);
        ShowGameOverPanel(false);
        ShowStartMenu(true);
        startMenuPresenter?.SetPage(StartMenuPage.Main);
        UpdateHud();
    }























    private void HandleInput(float deltaTime)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        UpdateVirtualJoystick();
        if (combatCameraController != null)
        {
            combatCameraController.Tick(deltaTime);
            mainCamera = combatCameraController.CurrentCamera;
        }

        Vector2 moveInput = GetMovementVector(keyboard);
        if (moveInput.sqrMagnitude > 0.01f)
        {
            timeSinceManualMoveInput = 0f;
        }
        else
        {
            timeSinceManualMoveInput += Mathf.Max(0f, deltaTime);
        }

        if (moveInput.sqrMagnitude > 0.01f)
        {
            activePlayer.MoveCommandActive = false;
        }

        Vector2 pointerPosition;
        if (TryGetPrimaryPointerDown(out pointerPosition))
        {
            if (pauseMenuPresenter != null && pauseMenuPresenter.IsHudButtonClicked(pointerPosition))
            {
                SetPaused(true);
                return;
            }

            if (playerModuleController != null && playerModuleController.TryToggleModuleFromHud(pointerPosition))
            {
                return;
            }

            if (TrySelectTargetFromOverview(pointerPosition))
            {
                return;
            }

            if (!IsGameplayHudBlocked(pointerPosition) && TrySelectTargetFromWorld(pointerPosition))
            {
                suppressPointerMovementUntilRelease = true;
                return;
            }
        }

        playerModuleController?.HandleHotkeys(keyboard);
        if (keyboard != null && keyboard.tKey.wasPressedThisFrame && targetingController != null)
        {
            targetingController.ToggleAutoTargetEnabled();
            LogMessage(targetingController.AutoTargetEnabled ? "РђРІС‚РѕРЅР°РІРµРґРµРЅРёРµ РІРєР»СЋС‡РµРЅРѕ" : "РђРІС‚РѕРЅР°РІРµРґРµРЅРёРµ РІС‹РєР»СЋС‡РµРЅРѕ", "info");
        }

        PointerInputState pointerState = inputService.ReadPointerState();
        if (suppressPointerMovementUntilRelease && (!pointerState.HasPointer || !pointerState.PrimaryPressed))
        {
            suppressPointerMovementUntilRelease = false;
        }

        bool pointerBlocked = pointerState.HasPointer &&
                              (IsGameplayHudBlocked(pointerState.ScreenPosition) || suppressPointerMovementUntilRelease);
        Vector3 pointerWorldPosition = pointerState.HasPointer
            ? ScreenToWorldPosition(pointerState.ScreenPosition)
            : activePlayer.Transform.position;

        MovementUpdateContext movementContext = new MovementUpdateContext(
            moveInput,
            pointerBlocked,
            pointerState,
            pointerWorldPosition);
        movementService.UpdateMovement(activePlayer, movementContext, deltaTime);

        UpdatePlayerTargetAssist(deltaTime, moveInput, pointerState);

    }

    private void UpdatePlayerTargetAssist(float deltaTime, Vector2 moveInput, PointerInputState pointerState)
    {
        PlayerShip activePlayer = ResolveActivePlayer();
        if (activePlayer == null || activePlayer.Transform == null || targetingController == null)
        {
            return;
        }

        bool hasWeaponEnvelope = TryGetPrimaryWeaponEnvelope(out float weaponRange, out float weaponArcAngle);

        if (autoAcquireTargetInWeaponRange && hasWeaponEnvelope)
        {
            targetingController.TickAutoTarget(weaponRange);
        }

        if (!targetingController.TryGetCurrentTargetTransform(out Transform targetTransform) || targetTransform == null)
        {
            if (autoApproachCommandActive && activePlayer.MoveCommandActive)
            {
                activePlayer.MoveCommandActive = false;
                autoApproachCommandActive = false;
            }
            return;
        }

        Vector2 toTarget = (Vector2)(targetTransform.position - activePlayer.Transform.position);
        if (toTarget.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        float distance = toTarget.magnitude;
        bool combatTarget = targetingController.TargetEnemy != null || targetingController.TargetBase != null;
        if (combatTarget && !hasWeaponEnvelope)
        {
            return;
        }

        Vector2 forward = activePlayer.Transform.up.sqrMagnitude > 0.0001f ? (Vector2)activePlayer.Transform.up : Vector2.up;
        float angleToTarget = Vector2.Angle(forward.normalized, toTarget.normalized);
        bool inRange = distance <= weaponRange * 0.98f;
        bool inArc = weaponArcAngle >= 359.9f || angleToTarget <= weaponArcAngle * 0.5f;

        bool manualMoveNow = moveInput.sqrMagnitude > 0.01f ||
                             (pointerState.HasPointer &&
                              pointerState.PrimaryPressed &&
                              !suppressPointerMovementUntilRelease &&
                              !IsGameplayHudBlocked(pointerState.ScreenPosition));
        if (manualMoveNow)
        {
            if (autoApproachCommandActive)
            {
                autoApproachCommandActive = false;
            }

            if (targetingController.ManualAutoApproachRequested)
            {
                targetingController.ClearManualAutoApproachRequest();
            }
        }

        bool forcePursuitTurn = targetingController.ManualAutoApproachRequested || autoApproachCommandActive;
        if ((enableHullAutoAim || forcePursuitTurn) && !manualMoveNow)
        {
            Quaternion lookRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg - 90f);
            float turnSpeed = Mathf.Max(10f, playerAimTurnSpeed);
            activePlayer.Transform.rotation = Quaternion.RotateTowards(activePlayer.Transform.rotation, lookRotation, turnSpeed * deltaTime);
        }

        float targetRadius = ResolveTargetRadius(targetTransform);
        float combatStandoffMultiplier = Mathf.Clamp(autoApproachStandoffFactor, 0.9f, 0.98f);
        float combatStandoff = Mathf.Max(weaponRange * combatStandoffMultiplier, weaponRange + targetRadius * 0.45f);
        float navigationStandoff = Mathf.Max(0.75f, targetRadius + 0.6f);
        float desiredStandoff = combatTarget ? combatStandoff : navigationStandoff;
        float standoffTolerance = combatTarget ? Mathf.Max(0.5f, targetRadius * 0.12f) : 0.35f;
        bool tooFar = distance > desiredStandoff + standoffTolerance;
        bool canAutoApproachNow = timeSinceManualMoveInput >= Mathf.Max(0f, autoApproachInputGrace);

        bool shouldAutoApproachManualTarget = targetingController.ManualAutoApproachRequested;

        if (shouldAutoApproachManualTarget &&
            targetingController.HasManualTargetSelection &&
            !manualMoveNow &&
            canAutoApproachNow)
        {
            if (combatTarget)
            {
                if (tooFar)
                {
                    Vector2 dirToTarget = toTarget.normalized;
                    Vector3 standoffPoint = targetTransform.position - (Vector3)(dirToTarget * desiredStandoff);
                    standoffPoint.z = activePlayer.Transform.position.z;
                    activePlayer.MoveCommandActive = true;
                    activePlayer.MoveCommandTarget = standoffPoint;
                    autoApproachCommandActive = true;
                }
                else
                {
                    activePlayer.MoveCommandActive = false;
                    autoApproachCommandActive = false;
                    if (inRange && inArc)
                    {
                        targetingController.ClearManualAutoApproachRequest();
                    }
                }
            }
            else if (tooFar)
            {
                Vector2 dirToTarget = toTarget.normalized;
                Vector3 standoffPoint = targetTransform.position - (Vector3)(dirToTarget * desiredStandoff);
                standoffPoint.z = activePlayer.Transform.position.z;
                activePlayer.MoveCommandActive = true;
                activePlayer.MoveCommandTarget = standoffPoint;
                autoApproachCommandActive = true;
            }
            else
            {
                activePlayer.MoveCommandActive = false;
                autoApproachCommandActive = false;
                targetingController.ClearManualAutoApproachRequest();
            }
        }
        else if (autoApproachCommandActive && (!tooFar || (combatTarget && inRange && inArc)))
        {
            activePlayer.MoveCommandActive = false;
            autoApproachCommandActive = false;
            if (combatTarget ? inRange && inArc : !tooFar)
            {
                targetingController.ClearManualAutoApproachRequest();
            }
        }
    }

    private static float ResolveTargetRadius(Transform targetTransform)
    {
        if (targetTransform == null)
        {
            return 0f;
        }

        Collider2D collider = targetTransform.GetComponentInChildren<Collider2D>();
        if (collider != null)
        {
            Bounds bounds = collider.bounds;
            return Mathf.Max(bounds.extents.x, bounds.extents.y);
        }

        SpriteRenderer renderer = targetTransform.GetComponentInChildren<SpriteRenderer>();
        if (renderer != null)
        {
            Bounds bounds = renderer.bounds;
            return Mathf.Max(bounds.extents.x, bounds.extents.y);
        }

        return 0f;
    }

    private bool TryGetPrimaryWeaponEnvelope(out float maxRange, out float maxFiringAngle)
    {
        maxRange = 0f;
        maxFiringAngle = 0f;

        ShipEquipmentState state = CurrentEquipmentState;
        if (state == null || state.InstalledWeapons == null)
        {
            return false;
        }

        bool hasWeapon = false;
        for (int i = 0; i < state.InstalledWeapons.Count; i++)
        {
            WeaponDataSO weapon = state.InstalledWeapons[i];
            if (weapon == null)
            {
                continue;
            }

            float range = weapon.maxRange > 0f ? weapon.maxRange : (weapon.projectileMaxDistance > 0f ? weapon.projectileMaxDistance : 6f);
            maxRange = Mathf.Max(maxRange, range);
            maxFiringAngle = Mathf.Max(maxFiringAngle, Mathf.Clamp(weapon.firingAngle, 0f, 360f));
            hasWeapon = true;
        }

        if (!hasWeapon)
        {
            return false;
        }

        maxRange = Mathf.Max(0.1f, maxRange);
        maxFiringAngle = Mathf.Clamp(maxFiringAngle, 1f, 360f);
        return true;
    }

    private bool IsHomeSectorActive()
    {
        return encounterFlowController != null && encounterFlowController.IsCurrentSectorHome();
    }

    private void CompleteHomeSectorViaPortal()
    {
        if (encounterFlowController == null || gameOver || IsLevelUpPending())
        {
            return;
        }

        EncounterCompletionContext context = new EncounterCompletionContext(
            LocationNodeType.Combat,
            player != null ? player.HullPercent : 1f,
            0f,
            timelineSpawnController != null ? timelineSpawnController.GameTimer : 0f,
            0,
            true,
            0);
        homePortalTransitionTriggered = true;
        homePortalCountdownTimer = -1f;
        encounterFlowController.TryCompleteCombatEncounter(context);
    }

    private Vector2 GetMovementVector(Keyboard keyboard)
    {
        Vector2 moveInput = joystickVector;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed) moveInput.y += 1f;
            if (keyboard.sKey.isPressed) moveInput.y -= 1f;
            if (keyboard.aKey.isPressed) moveInput.x -= 1f;
            if (keyboard.dKey.isPressed) moveInput.x += 1f;
        }

        return moveInput.sqrMagnitude > 1f ? moveInput.normalized : moveInput;
    }

    private bool TrySelectTargetFromOverview(Vector2 screenPosition)
    {
        bool engageAutoApproach = IsOverviewDoubleClick(screenPosition);
        bool selected = combatHudPresenter != null && combatHudPresenter.TrySelectTargetFromOverview(screenPosition, targetingController, engageAutoApproach);
        if (selected)
        {
            lastOverviewClickTime = Time.unscaledTime;
            lastOverviewClickPosition = screenPosition;
        }

        return selected;
    }

    private bool IsOverviewDoubleClick(Vector2 screenPosition)
    {
        float now = Time.unscaledTime;
        if (now - lastOverviewClickTime > OverviewDoubleClickInterval)
        {
            return false;
        }

        return Vector2.Distance(lastOverviewClickPosition, screenPosition) <= OverviewDoubleClickMaxDistance;
    }

    private bool TrySelectTargetFromWorld(Vector2 screenPosition)
    {
        Vector3 worldPosition = ScreenToWorldPosition(screenPosition);
        bool engageAutoApproach = IsWorldDoubleClick(screenPosition);
        bool selected = targetingController != null && targetingController.TrySelectFromWorld(worldPosition, engageAutoApproach);
        if (selected)
        {
            lastWorldClickTime = Time.unscaledTime;
            lastWorldClickPosition = screenPosition;
        }

        return selected;
    }

    private bool IsWorldDoubleClick(Vector2 screenPosition)
    {
        float now = Time.unscaledTime;
        if (now - lastWorldClickTime > WorldDoubleClickInterval)
        {
            return false;
        }

        return Vector2.Distance(lastWorldClickPosition, screenPosition) <= WorldDoubleClickMaxDistance;
    }

    private bool IsGameplayHudBlocked(Vector2 screenPosition)
    {
        if (combatHudPresenter != null && combatHudPresenter.IsOverviewBlocked(screenPosition))
        {
            return true;
        }

        if (playerModuleController != null && playerModuleController.IsModulePanelBlocked(screenPosition))
        {
            return true;
        }

        return false;
    }

    private void UpdateVirtualJoystick()
    {
        if (!useVirtualJoystick || joystickAreaRect == null)
        {
            joystickVector = Vector2.zero;
            return;
        }

        Vector2 pointerPosition = Vector2.zero;
        bool pressed = false;

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            pressed = true;
            pointerPosition = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        else if (Pointer.current != null && Pointer.current.press.isPressed)
        {
            pressed = true;
            pointerPosition = Pointer.current.position.ReadValue();
        }

        if (!pressed)
        {
            joystickDragging = false;
            joystickVector = Vector2.zero;
            if (joystickKnobImage != null)
            {
                joystickKnobImage.rectTransform.anchoredPosition = Vector2.zero;
            }
            return;
        }

        bool insideJoystick = RectTransformUtility.RectangleContainsScreenPoint(joystickAreaRect, pointerPosition, null);
        if (!joystickDragging && !insideJoystick)
        {
            joystickVector = Vector2.zero;
            return;
        }

        joystickDragging = true;
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickAreaRect, pointerPosition, null, out localPoint);
        Vector2 halfSize = joystickAreaRect.sizeDelta * 0.5f;
        Vector2 normalized = new Vector2(localPoint.x / halfSize.x, localPoint.y / halfSize.y);
        joystickVector = Vector2.ClampMagnitude(normalized, 1f);
        if (joystickKnobImage != null)
        {
            joystickKnobImage.rectTransform.anchoredPosition = joystickVector * 42f;
        }
    }

    private bool TryGetPrimaryPointerDown(out Vector2 screenPosition)
    {
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            screenPosition = Touchscreen.current.primaryTouch.position.ReadValue();
            return true;
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            screenPosition = Mouse.current.position.ReadValue();
            return true;
        }

        screenPosition = Vector2.zero;
        return false;
    }

    private Vector3 ScreenToWorldPosition(Vector2 screenPosition)
    {
        Camera camera = mainCamera != null ? mainCamera : Camera.main;
        if (camera == null)
        {
            return Vector3.zero;
        }

        Vector3 world = camera.ScreenToWorldPoint(screenPosition);
        world.z = 0f;
        return world;
    }

    private void UpdatePlayer(float deltaTime)
    {
        player.UpdateCapacitor(deltaTime);
        player.HitFlashTimer = Mathf.Max(0f, player.HitFlashTimer - deltaTime * 3.6f);
        player.ThrusterPulse += deltaTime * (2.4f + player.Velocity.magnitude * 0.4f);
        if (!player.IsAlive())
        {
            gameOver = true;
            ShowGameOverPanel(true);
            LogMessage(Localize("log_hull_breach"), "critical");
            statusText.text = Localize("status_gameover");
        }

    }

    private void UpdateCombat(float deltaTime)
    {
        Vector3 targetPoint = Vector3.zero;
        bool hasPlayerTarget = targetingController != null && targetingController.TryGetPlayerTargetPosition(out targetPoint);
        float targetRadius = 0f;
        if (targetingController != null)
        {
            targetingController.TryGetCurrentTargetRadius(out targetRadius);
        }
        if (combatAudioController != null)
        {
            combatAudioController.SetPlayerTransform(player != null ? player.Transform : null);
        }
        Action<WeaponDataSO, Vector3, CombatFaction> playWeaponShot = combatAudioController != null
            ? combatAudioController.PlayWeaponShot
            : null;

        CombatUpdateContext context = new CombatUpdateContext
        {
            Player = player,
            Enemies = enemies,
            Modules = playerModuleController != null ? playerModuleController.Modules : null,
            EquipmentState = CurrentEquipmentState,
            TargetEnemy = targetingController != null ? targetingController.TargetEnemy : null,
            HasPlayerTarget = hasPlayerTarget,
            PlayerTargetPosition = targetPoint,
            PlayerTargetRadius = targetRadius,
            ProjectileRoot = projectileRoot,
            PoolService = poolService,
            Wave = wave,
            Localize = Localize,
            LogMessage = LogMessage,
            UpdateModuleVisual = UpdateModuleVisual,
            PlayWeaponShot = playWeaponShot,
            SpawnScrapPickup = SpawnScrapPickup
        };

        CombatUpdateResult result = combatService.UpdateFrame(context, deltaTime);
        if (targetingController != null)
        {
            targetingController.SetTargetEnemy(result.TargetEnemy);
        }

        if (result.LevelUpRequested)
        {
            playerProgressionController?.HandleLevelUpRequested();
        }
    }

    private void UpdatePerkSelectionInput()
    {
        playerProgressionController?.TickPerkSelectionInput();
    }

    private void SpawnScrapPickup(Vector3 position, EnemyShip enemy)
    {
        RunResources resources = encounterFlowController != null && encounterFlowController.RunManager != null
            ? encounterFlowController.RunManager.Resources
            : null;

        if (resources == null || worldRoot == null)
        {
            return;
        }

        int amount = enemy != null && enemy.ScrapDropAmount > 0 ? enemy.ScrapDropAmount : UnityEngine.Random.Range(1, 4);
        GameObject pickupObject = new GameObject("ScrapPickup");
        pickupObject.transform.SetParent(worldRoot, true);
        pickupObject.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = pickupObject.AddComponent<SpriteRenderer>();
        renderer.sprite = circleSprite;
        renderer.color = new Color(0.95f, 0.84f, 0.25f, 0.95f);
        renderer.sortingOrder = 18;

        ScrapPickupBehaviour pickup = pickupObject.AddComponent<ScrapPickupBehaviour>();
        pickup.Initialize(
            amount,
            resources,
            player != null ? player.Transform : null,
            (collectedAmount, total) => LogMessage("Scrap +" + collectedAmount + " (РІСЃРµРіРѕ: " + total + ")", "warning"));
    }

    private void UpdateTimelineSpawner(float deltaTime)
    {
        if (IsHomeSectorActive())
        {
            if (gateHintText != null && gateTransform != null && gateTransform.gameObject.activeSelf && player != null && player.Transform != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                float distance = Vector2.Distance(player.Transform.position, gateTransform.position);
                bool canUse = distance <= Mathf.Max(1f, homePortalInteractDistance);
                if (homePortalTransitionTriggered)
                {
                    gateHintText.text = "РџРµСЂРµС…РѕРґ...";
                    UpdateHomePortalWorldCountdown(0);
                    return;
                }

                if (!canUse)
                {
                    homePortalCountdownTimer = -1f;
                    gateHintText.text = "Р”РѕРјР°С€РЅРёР№ СЃРµРєС‚РѕСЂ: РїРѕРґР»РµС‚РёС‚Рµ Рє РїРѕСЂС‚Р°Р»Сѓ";
                    UpdateHomePortalWorldCountdown(-1);
                    return;
                }

                if (homePortalCountdownTimer < 0f)
                {
                    homePortalCountdownTimer = Mathf.Max(0.5f, homePortalCountdownDuration);
                }
                else
                {
                    homePortalCountdownTimer -= deltaTime;
                }

                int secondsLeft = Mathf.Max(0, Mathf.CeilToInt(homePortalCountdownTimer));
                gateHintText.text = "РџРµСЂРµС…РѕРґ С‡РµСЂРµР· РїРѕСЂС‚Р°Р»: " + secondsLeft;
                UpdateHomePortalWorldCountdown(secondsLeft);
                if (homePortalCountdownTimer <= 0f)
                {
                    CompleteHomeSectorViaPortal();
                }
            }
            return;
        }

        UpdateHomePortalWorldCountdown(-1);

        if (sectorUsesBaseObjective)
        {
            if (gateHintText != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                int aliveEnemyBaseCount = GetAliveEnemyBaseCount();
                gateHintText.text = aliveEnemyBaseCount > 0
                    ? "Р‘Р°Р·С‹ РїСЂРѕС‚РёРІРЅРёРєР°: " + aliveEnemyBaseCount + ". РЈРЅРёС‡С‚РѕР¶СЊС‚Рµ РІСЃРµ Р±Р°Р·С‹."
                    : "Р‘Р°Р·С‹ СѓРЅРёС‡С‚РѕР¶РµРЅС‹. Р”РѕР±РµР№С‚Рµ РѕСЃС‚Р°РІС€РёС…СЃСЏ РїСЂРѕС‚РёРІРЅРёРєРѕРІ.";
            }
            return;
        }

        WaveTimelineSO activeTimeline = GetActiveTimeline();
        if (timelineSpawnController == null)
        {
            return;
        }

        timelineSpawnController.SetCamera(mainCamera != null ? mainCamera : Camera.main);
        timelineSpawnController.Tick(
            deltaTime,
            activeTimeline,
            player != null && player.Transform != null ? player.Transform.position : Vector3.zero);
        wave = timelineSpawnController.CurrentWave;

        if (activeTimeline == null || activeTimeline.events == null || activeTimeline.events.Count == 0)
        {
            if (gateHintText != null)
            {
                gateHintText.transform.parent.gameObject.SetActive(true);
                if (sectorObjectiveController != null && sectorObjectiveController.HasActiveObjective)
                {
                    gateHintText.text = sectorObjectiveController.ProgressText;
                }
                else
                {
                    gateHintText.text = Localize("timeline_missing");
                }
            }
            return;
        }

        if (timelineSpawnController.SpawnedThisFrame > 0)
        {
            targetingController?.UpdateTargetState();
            LogMessage(Localize("log_hostiles") + enemies.Count);
        }

        if (gateHintText != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(true);
            float nextEventTime = timelineSpawnController.NextEventTime;
            if (nextEventTime < 0f)
            {
                gateHintText.text = Localize("timeline_complete");
            }
            else
            {
                float timeLeft = Mathf.Max(0f, nextEventTime - timelineSpawnController.GameTimer);
                gateHintText.text = Localize("timeline_next_event") + timeLeft.ToString("0.0") + Localize("seconds_short");
            }
        }
    }

    private void UpdateHomePortalWorldCountdown(int seconds)
    {
        if (homePortalCountdownWorldText == null)
        {
            return;
        }

        if (seconds < 0)
        {
            homePortalCountdownWorldText.text = string.Empty;
            homePortalCountdownWorldText.gameObject.SetActive(false);
            return;
        }

        homePortalCountdownWorldText.transform.localPosition = new Vector3(0f, homePortalCountdownTextHeight, 0f);
        homePortalCountdownWorldText.fontSize = homePortalCountdownTextSize;
        homePortalCountdownWorldText.text = seconds.ToString();
        homePortalCountdownWorldText.gameObject.SetActive(true);
    }

    private void UpdateVisuals()
    {
        if (player != null && player.ShieldVisual != null)
        {
            player.ShieldVisual.SetShieldState(player.ShieldPercent, player.HitFlashTimer);
        }
        else if (player != null && player.AuraRenderer != null)
        {
            ApplyShieldVisual(player.AuraRenderer, player.BaseAuraColor, player.ShieldPercent, player.HitFlashTimer, 0f);
        }

        if (player != null && player.BodyRenderer != null)
        {
            player.BodyRenderer.color = Color.Lerp(player.BaseBodyColor, new Color(1f, 0.28f, 0.28f, 1f), player.HitFlashTimer);
        }

        if (player != null && player.ThrusterRenderer != null)
        {
            float thrustAmount = Mathf.Clamp01(player.Velocity.magnitude / Mathf.Max(0.1f, player.Speed * player.SpeedMultiplier));
            float pulse = 0.7f + Mathf.Sin(player.ThrusterPulse * 7f) * 0.18f;
            Color color = new Color(1f, 0.74f, 0.3f, Mathf.Lerp(0.12f, 0.78f, thrustAmount) * pulse);
            player.ThrusterRenderer.color = color;
        }
        if (player != null && player.ThrusterEffect != null)
        {
            float thrustAmount = Mathf.Clamp01(player.Velocity.magnitude / Mathf.Max(0.1f, player.Speed * player.SpeedMultiplier));
            player.ThrusterEffect.SetIntensity(thrustAmount);
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            EnemyShip enemy = enemies[i];
            if (enemy.ShieldVisual != null)
            {
                float shieldHitFlash = Mathf.Max(enemy.HitFlashTimer, enemy.AttackFlashTimer * 0.35f);
                enemy.ShieldVisual.SetShieldState(enemy.ShieldPercent, shieldHitFlash);
            }
            else if (enemy.ShieldRenderer != null)
            {
                float shieldHitFlash = Mathf.Max(enemy.HitFlashTimer, enemy.AttackFlashTimer * 0.35f);
                ApplyShieldVisual(enemy.ShieldRenderer, enemy.BaseShieldColor, enemy.ShieldPercent, shieldHitFlash, i * 0.47f);
            }

            if (enemy.BodyRenderer != null)
            {
                float flash = Mathf.Max(enemy.HitFlashTimer, enemy.AttackFlashTimer * 0.4f);
                enemy.BodyRenderer.color = Color.Lerp(enemy.BaseBodyColor, new Color(1f, 0.25f, 0.25f, 1f), flash);
            }

            if (enemy.ThrusterRenderer != null)
            {
                float pulse = 0.4f + Mathf.Sin(Time.time * 8f + i) * 0.15f + enemy.AttackFlashTimer * 0.35f;
                enemy.ThrusterRenderer.color = new Color(1f, 0.36f, 0.22f, Mathf.Clamp01(pulse));
            }
            if (enemy.ThrusterEffect != null)
            {
                enemy.ThrusterEffect.SetIntensity(0.55f + enemy.AttackFlashTimer * 0.35f);
            }

        }

        targetingController?.TickVisuals();
        moveCommandVisualController?.Tick();
    }

    private void ApplyShieldVisual(SpriteRenderer renderer, Color baseColor, float shieldPercent, float hitFlash, float pulseOffset)
    {
        if (renderer == null)
        {
            return;
        }

        float clampedPercent = Mathf.Clamp01(shieldPercent);
        float hit = Mathf.Clamp01(hitFlash);
        float pulse = 1f + Mathf.Sin((Time.time + pulseOffset) * shieldPulseSpeed) * shieldPulseAlpha;
        float alpha = baseColor.a * clampedPercent * pulse * (1f + hit * shieldHitAlphaBoost);

        Color shieldColor = Color.Lerp(baseColor, shieldHitTint, hit * shieldHitTintStrength);
        shieldColor.a = Mathf.Clamp01(alpha);
        renderer.color = shieldColor;
        renderer.enabled = shieldColor.a > 0.001f;
    }

    private void UpdateHud()
    {
        if (combatLogPresenter != null)
        {
            combatLogPresenter.Refresh();
        }
        bool levelUpPending = IsLevelUpPending();
        pauseMenuPresenter?.SetHudButtonVisible(gameStarted && !gameOver && !gamePaused && !levelUpPending);

        string shipName = (availableShips != null && availableShips.Count > 0 && selectedShipIndex >= 0 && selectedShipIndex < availableShips.Count)
            ? availableShips[selectedShipIndex].displayName
            : "-";
        int scrapAmount = 0;
        if (encounterFlowController != null && encounterFlowController.RunManager != null && encounterFlowController.RunManager.Resources != null)
        {
            scrapAmount = encounterFlowController.RunManager.Resources.Scrap;
        }
        bool hasObjective = sectorObjectiveController != null && sectorObjectiveController.HasActiveObjective;
        string objectiveProgressText = hasObjective ? sectorObjectiveController.ProgressText : string.Empty;
        float objectiveProgress01 = hasObjective ? sectorObjectiveController.Progress01 : 0f;
        combatHudPresenter?.Tick(new CombatHudContext
        {
            Player = player,
            Enemies = enemies,
            EnemyBases = activeEnemyBases,
            AlliedBases = activeAlliedBases,
            Modules = playerModuleController != null ? playerModuleController.ReadOnlyModules : null,
            EquipmentState = CurrentEquipmentState,
            TargetingController = targetingController,
            PortalTransform = ActivePortalTransform,
            CurrentWave = wave,
            GameStarted = gameStarted,
            GameOver = gameOver,
            LevelUpPending = levelUpPending,
            UseVirtualJoystick = useVirtualJoystick,
            ShipName = shipName,
            Scrap = scrapAmount,
            HasObjective = hasObjective,
            ObjectiveProgressText = objectiveProgressText,
            ObjectiveProgress01 = objectiveProgress01
        });

        if (statusText != null && (combatHudPresenter == null || combatHudPresenter.StatusText == null))
        {
            statusText.text = !gameStarted
                ? Localize("status_menu")
                : gameOver
                    ? Localize("status_gameover")
                    : levelUpPending
                        ? Localize("status_levelup")
                        : useVirtualJoystick ? Localize("status_play_mobile") : Localize("status_play_desktop");
        }

        if (!gameStarted && gateHintText != null && gateHintText.transform.parent != null)
        {
            gateHintText.transform.parent.gameObject.SetActive(false);
        }
    }

    private bool IsLevelUpPending()
    {
        return playerProgressionController != null && playerProgressionController.LevelUpPending;
    }

    private void UpdateModuleVisual(ModuleState module)
    {
        combatHudPresenter?.UpdateModuleVisual(module);
    }

    private void LogMessage(string message, string kind = "info")
    {
        if (combatLogPresenter != null)
        {
            combatLogPresenter.LogMessage(message, kind);
        }
    }

    private Sprite CreateFilledSprite(int width, int height, Func<int, int, int, Color> generator)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[y * width + x] = generator(x, y, width);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
    {
        return uiFactory.CreateImage(objectName, parent, squareSprite, color);
    }

    private TMP_Text CreateText(string objectName, Transform parent, string content, int fontSize, FontStyle fontStyle, Color color)
    {
        return uiFactory.CreateText(objectName, parent, uiFont, content, fontSize, fontStyle, color);
    }

    private void AddOutline(GameObject target, Color color)
    {
        uiFactory.AddOutline(target, color);
    }

    private void SetAnchoredRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        uiFactory.SetAnchoredRect(rect, anchorMin, anchorMax, offsetMin, offsetMax);
    }

}
