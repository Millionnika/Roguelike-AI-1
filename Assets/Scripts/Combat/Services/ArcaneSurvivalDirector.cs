using System;
using System.Collections.Generic;
using SpaceFrontier.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ArcaneSurvivalDirector : MonoBehaviour
{
    private float elapsedTime;
    private float spawnCooldown;
    private float nextSurgeTime = 30f;
    private float nextMiniBossTime = 45f;
    private int lastEliteMinute;
    private bool boss3MinSpawned;
    private int killCount;
    private int waveTier = 1;
    private float toastTimer;
    private static Sprite cachedWhiteFillSprite;

    private static Sprite GetWhiteFillSprite()
    {
        if (cachedWhiteFillSprite != null) return cachedWhiteFillSprite;
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
        tex.SetPixels32(new[] { new Color32(255,255,255,255), new Color32(255,255,255,255), new Color32(255,255,255,255), new Color32(255,255,255,255) });
        tex.Apply(false, true);
        cachedWhiteFillSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        cachedWhiteFillSprite.hideFlags = HideFlags.HideAndDontSave;
        return cachedWhiteFillSprite;
    }

    private EnemyShip activeBoss;

    private RectTransform hudRoot;
    private Image xpFillImage;
    private TMP_Text levelText;
    private TMP_Text xpValueText;
    private TMP_Text statsBannerText;
    private GameObject bossBarRoot;
    private Image bossHpFill;
    private TMP_Text bossTitleText;
    private TMP_Text toastText;
    private RectTransform spellsStripRoot;
    private readonly List<SpellChipView> spellChips = new List<SpellChipView>();
    private readonly List<CombatSpellAndVfxController.SpellUiSnapshot> spellSnapshots = new List<CombatSpellAndVfxController.SpellUiSnapshot>();

    private struct SpellChipView
    {
        public GameObject Root;
        public Image FillBg;
        public Image CooldownFill;
        public TMP_Text TitleText;
        public TMP_Text RankText;
        public CombatSpellAndVfxController.SpellId BoundId;
        public bool Initialized;
    }

    public int KillCount => killCount;
    public float ElapsedTime => elapsedTime;
    public int WaveTier => waveTier;

    public void ResetForRun(bool active, Transform hudCanvasRoot)
    {
        elapsedTime = 0f;
        spawnCooldown = 0.25f;
        nextSurgeTime = 40f;
        nextMiniBossTime = 65f;
        lastEliteMinute = 0;
        boss3MinSpawned = false;
        killCount = 0;
        waveTier = 1;
        toastTimer = 0f;
        activeBoss = null;

        XpOrbPickupBehaviour.ClearAllActiveOrbs();

        if (!active)
        {
            if (hudRoot != null) hudRoot.gameObject.SetActive(false);
            Transform pauseBtn = hudCanvasRoot != null ? hudCanvasRoot.Find("UnifiedGameMenu/PauseButton") : null;
            if (pauseBtn is RectTransform pRt)
            {
                pRt.anchoredPosition = new Vector2(pRt.anchoredPosition.x, -30f);
            }
            return;
        }

        EnsureHud(hudCanvasRoot);
        if (hudRoot != null)
        {
            hudRoot.gameObject.SetActive(true);
            Transform pauseBtn = hudCanvasRoot != null ? hudCanvasRoot.Find("UnifiedGameMenu/PauseButton") : null;
            if (pauseBtn is RectTransform pRt)
            {
                pRt.anchoredPosition = new Vector2(pRt.anchoredPosition.x, -46f);
            }
        }

        bool isRu = GameSettingsService.IsRussian;
        ShowToast(isRu
            ? "РЕЖИМ ВЫЖИВАНИЯ: ОРДЫ ПРИБЫВАЮТ!"
            : "SURVIVAL MODE: HORDES INCOMING!", 3.2f);
    }

    internal void RegisterEnemyKill(Vector3 position, EnemyShip enemy, int xpAmount, PlayerShip player, Transform worldRoot, Action<int> grantXpCallback)
    {
        if (!GameSettingsService.ArcaneSurvivalMode)
        {
            return;
        }

        killCount++;
        bool isElite = enemy != null && (enemy.IsElite || enemy == activeBoss);
        XpOrbPickupBehaviour.OrbKind kind = isElite
            ? XpOrbPickupBehaviour.OrbKind.EliteXp
            : (xpAmount >= 25 ? XpOrbPickupBehaviour.OrbKind.MediumXp : XpOrbPickupBehaviour.OrbKind.SmallXp);

        XpOrbPickupBehaviour.Spawn(
            worldRoot,
            position,
            kind,
            Mathf.Max(8, xpAmount),
            player,
            grantXpCallback,
            null);

        if (isElite)
        {
            XpOrbPickupBehaviour.Spawn(
                worldRoot,
                position + new Vector3(0.6f, 0.3f, 0f),
                XpOrbPickupBehaviour.OrbKind.MagnetSurge,
                1,
                player,
                grantXpCallback,
                () =>
                {
                    bool isRu = GameSettingsService.IsRussian;
                    ShowToast(isRu ? "МАГНИТНЫЙ ИМПУЛЬС: СБОР ВСЕЙ ЭССЕНЦИИ!" : "MAGNET SURGE: PULLING ALL ESSENCE!", 2.2f);
                });

            if (enemy == activeBoss)
            {
                activeBoss = null;
                bool isRu = GameSettingsService.IsRussian;
                ShowToast(isRu ? "БОСС ПОВЕРЖЕН! БЕСКОНЕЧНАЯ ОРДА УСИЛИВАЕТСЯ!" : "BOSS DEFEATED! ENDLESS SWARM INTENSIFIES!", 3.4f);
            }
        }
        else if (killCount % 32 == 0)
        {
            XpOrbPickupBehaviour.Spawn(
                worldRoot,
                position,
                XpOrbPickupBehaviour.OrbKind.MagnetSurge,
                1,
                player,
                grantXpCallback,
                () =>
                {
                    bool isRu = GameSettingsService.IsRussian;
                    ShowToast(isRu ? "МАГНИТНЫЙ ИМПУЛЬС!" : "MAGNET SURGE!", 2.0f);
                });
        }
        else if (killCount % 45 == 0)
        {
            XpOrbPickupBehaviour.Spawn(
                worldRoot,
                position,
                XpOrbPickupBehaviour.OrbKind.NanoRepair,
                1,
                player,
                grantXpCallback,
                null);
        }
    }

    internal void Tick(
        SpaceCombatSceneController sceneCtrl,
        PlayerShip player,
        IReadOnlyList<EnemyShip> enemies,
        CombatSpellAndVfxController spells,
        Transform hudCanvasRoot,
        float deltaTime)
    {
        if (!GameSettingsService.ArcaneSurvivalMode)
        {
            if (hudRoot != null && hudRoot.gameObject.activeSelf)
            {
                hudRoot.gameObject.SetActive(false);
            }
            return;
        }

        EnsureHud(hudCanvasRoot);
        if (hudRoot != null && !hudRoot.gameObject.activeSelf)
        {
            hudRoot.gameObject.SetActive(true);
        }

        elapsedTime += deltaTime;
        waveTier = 1 + Mathf.FloorToInt(elapsedTime / 30f);

        UpdateHordeSpawning(sceneCtrl, player, enemies, deltaTime);
        UpdateHudVisuals(player, spells, deltaTime);
    }

    private void UpdateHordeSpawning(
        SpaceCombatSceneController sceneCtrl,
        PlayerShip player,
        IReadOnlyList<EnemyShip> enemies,
        float deltaTime)
    {
        if (sceneCtrl == null || player == null || player.Transform == null || !player.IsAlive())
        {
            return;
        }

        Vector3 playerPos = player.Transform.position;
        int aliveCount = enemies != null ? enemies.Count : 0;
        // Fair bullet-heaven ramp: gentle first 40s so starter hulls build momentum & grab first upgrades!
        float levelScale = 1f + elapsedTime / 125f;
        int targetCap = Mathf.Clamp(10 + Mathf.FloorToInt(elapsedTime / 8f) * 2, 10, 62);

        float camHalfDiag = 22f;
        Camera mainCam = Camera.main;
        if (mainCam != null && mainCam.orthographic)
        {
            float halfH = mainCam.orthographicSize;
            float halfW = halfH * Mathf.Max(1f, mainCam.aspect);
            camHalfDiag = Mathf.Sqrt(halfW * halfW + halfH * halfH);
        }
        float spawnMinR = Mathf.Max(42f, camHalfDiag + 14f);
        float spawnMaxR = spawnMinR + 10f;

        if (elapsedTime >= nextSurgeTime)
        {
            nextSurgeTime += 35f;
            int surgeCount = Mathf.Clamp(8 + waveTier, 8, 16);
            SpawnRingPack(sceneCtrl, playerPos, surgeCount, spawnMinR, spawnMaxR, levelScale * 1.02f, false);
            bool isRu = GameSettingsService.IsRussian;
            ShowToast(isRu ? $"ВОЛНА ОРДЫ #{waveTier}!" : $"SWARM SURGE #{waveTier}!", 2.6f);
        }

        // Mini-boss ambush every 65s for fair survival pacing
        if (elapsedTime >= nextMiniBossTime)
        {
            nextMiniBossTime += 65f;
            float mbAng = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 mbPos = playerPos + new Vector3(Mathf.Cos(mbAng), Mathf.Sin(mbAng), 0f) * (spawnMinR + 1.5f);
            EnemyShip miniBoss = sceneCtrl.SpawnSurvivalPackEnemy(mbPos, levelScale * 1.22f, true, false);
            if (miniBoss != null && activeBoss == null) activeBoss = miniBoss;
            SpawnRingPack(sceneCtrl, mbPos, 3, 2f, 4.5f, levelScale, false);
            bool isRu = GameSettingsService.IsRussian;
            ShowToast(isRu ? "МИНИ-БОСС И ЭСКОРТ ПРИБЫЛИ!" : "MINI-BOSS & ESCORT ARRIVED!", 2.8f);
        }

        int currentMinute = Mathf.FloorToInt(elapsedTime / 60f);
        if (currentMinute > lastEliteMinute && currentMinute > 0)
        {
            lastEliteMinute = currentMinute;
            bool spawnOverlord = !boss3MinSpawned && currentMinute >= 3;
            if (spawnOverlord) boss3MinSpawned = true;
            float angle = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 bossPos = playerPos + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * (spawnMinR + 2f);
            EnemyShip boss = sceneCtrl.SpawnSurvivalPackEnemy(bossPos, levelScale * (spawnOverlord ? 1.85f : 1.35f), true, spawnOverlord);
            if (boss != null)
            {
                activeBoss = boss;
            }
            bool isRu = GameSettingsService.IsRussian;
            ShowToast(spawnOverlord
                ? (isRu ? "ТРЕВОГА: ПОВЕЛИТЕЛЬ БРИГАДЫ!" : "WARNING: BRIGADE OVERLORD!")
                : (isRu ? "ПРИБЫЛ ЭЛИТНЫЙ КОРСАР!" : "ELITE CORSAIR INCOMING!"), 3.2f);
        }

        spawnCooldown -= deltaTime;
        if (spawnCooldown <= 0f)
        {
            float cadence = Mathf.Max(0.85f, 2.9f - elapsedTime * 0.010f);
            spawnCooldown = cadence;

            if (aliveCount < targetCap)
            {
                int packSize = Mathf.Clamp(2 + waveTier / 2, 2, 7);
                int toSpawn = Mathf.Min(packSize, targetCap - aliveCount);
                SpawnRingPack(sceneCtrl, playerPos, toSpawn, spawnMinR, spawnMaxR, levelScale, false);
            }
        }
    }

    private static void SpawnRingPack(
        SpaceCombatSceneController sceneCtrl,
        Vector3 center,
        int count,
        float minRadius,
        float maxRadius,
        float levelScale,
        bool elite)
    {
        float baseAngle = UnityEngine.Random.Range(0f, 360f);
        for (int i = 0; i < count; i++)
        {
            float ang = (baseAngle + i * (360f / Mathf.Max(1, count)) + UnityEngine.Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
            float radius = UnityEngine.Random.Range(minRadius, maxRadius);
            Vector3 pos = center + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * radius;
            pos.z = 0f;
            sceneCtrl.SpawnSurvivalPackEnemy(pos, levelScale, elite, false);
        }
    }

    private void ShowToast(string message, float duration)
    {
        if (toastText == null) return;
        toastText.text = message;
        toastText.gameObject.SetActive(true);
        toastTimer = duration;
    }

    private void UpdateHudVisuals(PlayerShip player, CombatSpellAndVfxController spells, float dt)
    {
        if (hudRoot == null) return;
        bool isRu = GameSettingsService.IsRussian;

        if (player != null)
        {
            float xpRatio = player.ExperienceToNext > 0 ? Mathf.Clamp01((float)player.Experience / player.ExperienceToNext) : 0f;
            if (xpFillImage != null)
            {
                xpFillImage.fillAmount = Mathf.Lerp(xpFillImage.fillAmount, xpRatio, Mathf.Clamp01(dt * 12f));
            }
            if (levelText != null)
            {
                levelText.text = isRu ? $"УР. {player.Level}" : $"LV. {player.Level}";
            }
            if (xpValueText != null)
            {
                xpValueText.text = $"{player.Experience} / {player.ExperienceToNext} XP";
            }
        }

        if (statsBannerText != null)
        {
            int totalSec = Mathf.FloorToInt(elapsedTime);
            int mins = totalSec / 60;
            int secs = totalSec % 60;
            statsBannerText.text = isRu
                ? $"{mins:00}:{secs:00}   |   УБИТО: {killCount}   |   ВОЛНА {waveTier}"
                : $"{mins:00}:{secs:00}   |   KILLS: {killCount}   |   WAVE {waveTier}";
        }

        if (bossBarRoot != null)
        {
            bool bossAlive = activeBoss != null && activeBoss.IsAlive();
            bossBarRoot.SetActive(bossAlive);
            if (bossAlive && bossHpFill != null)
            {
                float maxHp = Mathf.Max(1f, activeBoss.MaxHull + activeBoss.MaxShield + activeBoss.MaxArmor);
                float curHp = Mathf.Max(0f, activeBoss.Hull + activeBoss.Shield + activeBoss.Armor);
                bossHpFill.fillAmount = Mathf.Clamp01(curHp / maxHp);
                if (bossTitleText != null)
                {
                    bossTitleText.text = $"{activeBoss.Id}   ({Mathf.CeilToInt(curHp)} / {Mathf.CeilToInt(maxHp)})";
                }
            }
        }

        if (toastText != null && toastText.gameObject.activeSelf)
        {
            toastTimer -= dt;
            if (toastTimer <= 0f)
            {
                toastText.gameObject.SetActive(false);
            }
        }

        if (spells != null && spellsStripRoot != null)
        {
            spells.CollectSpellUiSnapshots(spellSnapshots, isRu);
            EnsureSpellChipCount(spellSnapshots.Count);
            for (int i = 0; i < spellChips.Count; i++)
            {
                bool vis = i < spellSnapshots.Count;
                spellChips[i].Root.SetActive(vis);
                if (!vis) continue;
                var snap = spellSnapshots[i];
                bool changed = !spellChips[i].Initialized || spellChips[i].BoundId != snap.Id;
                if (changed)
                {
                    var chip = spellChips[i];
                    chip.BoundId = snap.Id;
                    chip.Initialized = true;
                    spellChips[i] = chip;
                    spellChips[i].TitleText.text = snap.Name;
                    spellChips[i].RankText.color = snap.Accent;
                    MenuTheme.EnsureBorder(spellChips[i].Root, snap.Accent, 1.3f);

                    Button chipBtn = spellChips[i].Root.GetComponent<Button>();
                    if (chipBtn != null)
                    {
                        var capturedId = snap.Id;
                        var capturedName = snap.Name;
                        chipBtn.onClick.RemoveAllListeners();
                        chipBtn.onClick.AddListener(() =>
                        {
                            spells.RemoveSpell(capturedId);
                            ShowToast(isRu ? $"Умение «{capturedName}» удалено" : $"Ability «{capturedName}» removed", 1.8f);
                        });
                    }
                }
                spellChips[i].RankText.text = ToRoman(snap.Rank);
                spellChips[i].CooldownFill.fillAmount = snap.Cooldown01;
            }
        }
    }

    private void EnsureSpellChipCount(int count)
    {
        if (spellsStripRoot == null) return;
        while (spellChips.Count < count)
        {
            GameObject chip = new GameObject($"SpellChip_{spellChips.Count + 1}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            chip.transform.SetParent(spellsStripRoot, false);
            RectTransform chipRt = chip.GetComponent<RectTransform>();
            chipRt.sizeDelta = new Vector2(180f, 28f);
            LayoutElement le = chip.GetComponent<LayoutElement>();
            le.preferredWidth = 180f;
            le.preferredHeight = 28f;
            le.minWidth = 180f;
            le.minHeight = 28f;

            Image bg = chip.GetComponent<Image>();
            bg.color = new Color(0.04f, 0.08f, 0.14f, 0.94f);
            bg.raycastTarget = false;

            GameObject cdGo = new GameObject("Cooldown", typeof(RectTransform), typeof(Image));
            cdGo.transform.SetParent(chip.transform, false);
            RectTransform cdRt = cdGo.GetComponent<RectTransform>();
            cdRt.anchorMin = Vector2.zero;
            cdRt.anchorMax = Vector2.one;
            cdRt.offsetMin = Vector2.zero;
            cdRt.offsetMax = Vector2.zero;
            Image cdImg = cdGo.GetComponent<Image>();
            cdImg.sprite = GetWhiteFillSprite();
            cdImg.color = new Color(0f, 0f, 0f, 0.45f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Horizontal;
            cdImg.fillAmount = 0f;
            cdImg.raycastTarget = false;

            TMP_Text title = MenuTheme.CreateText("Name", chip.transform, string.Empty, 11, FontStyles.Bold, Color.white);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.enableAutoSizing = true;
            title.fontSizeMin = 8.5f;
            title.fontSizeMax = 11.5f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            MenuTheme.SetAnchoredRect(title.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-28f, -2f));

            TMP_Text rank = MenuTheme.CreateText("Rank", chip.transform, "I", 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
            rank.alignment = TextAlignmentOptions.MidlineRight;
            MenuTheme.SetAnchoredRect(rank.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f));

            spellChips.Add(new SpellChipView
            {
                Root = chip,
                FillBg = bg,
                CooldownFill = cdImg,
                TitleText = title,
                RankText = rank
            });
        }
    }

    private static string ToRoman(int rank)
    {
        switch (rank)
        {
            case 1: return "I";
            case 2: return "II";
            case 3: return "III";
            case 4: return "IV";
            default: return "V";
        }
    }

    private void EnsureHud(Transform canvasRoot)
    {
        if (hudRoot != null || canvasRoot == null) return;

        Transform existing = canvasRoot.Find("ArcaneSurvivalHud");
        if (existing != null) Destroy(existing.gameObject);

        GameObject rootGo = new GameObject("ArcaneSurvivalHud", typeof(RectTransform));
        rootGo.transform.SetParent(canvasRoot, false);
        hudRoot = rootGo.GetComponent<RectTransform>();
        hudRoot.anchorMin = Vector2.zero;
        hudRoot.anchorMax = Vector2.one;
        hudRoot.offsetMin = Vector2.zero;
        hudRoot.offsetMax = Vector2.zero;

        // Top full-width XP Bar
        GameObject xpBarBg = new GameObject("XpBar", typeof(RectTransform), typeof(Image));
        xpBarBg.transform.SetParent(hudRoot, false);
        RectTransform xpRect = xpBarBg.GetComponent<RectTransform>();
        xpRect.anchorMin = new Vector2(0f, 1f);
        xpRect.anchorMax = new Vector2(1f, 1f);
        xpRect.pivot = new Vector2(0.5f, 1f);
        xpRect.anchoredPosition = Vector2.zero;
        xpRect.sizeDelta = new Vector2(0f, 20f);
        Image xpBgImg = xpBarBg.GetComponent<Image>();
        xpBgImg.color = new Color(0.03f, 0.06f, 0.10f, 0.94f);
        xpBgImg.raycastTarget = false;
        MenuTheme.EnsureBorder(xpBarBg, MenuTheme.AccentFrameOutline, 1.2f);

        GameObject xpFillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        xpFillGo.transform.SetParent(xpRect, false);
        RectTransform fillRt = xpFillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);
        xpFillImage = xpFillGo.GetComponent<Image>();
        xpFillImage.sprite = GetWhiteFillSprite();
        xpFillImage.color = new Color(0.18f, 0.78f, 1f, 0.92f);
        xpFillImage.type = Image.Type.Filled;
        xpFillImage.fillMethod = Image.FillMethod.Horizontal;
        xpFillImage.fillAmount = 0f;
        xpFillImage.raycastTarget = false;

        levelText = MenuTheme.CreateText("Level", xpRect, "УР. 1", 12, FontStyles.Bold, MenuTheme.GoldAccentColor);
        levelText.alignment = TextAlignmentOptions.MidlineLeft;
        MenuTheme.SetAnchoredRect(levelText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));

        xpValueText = MenuTheme.CreateText("XpVal", xpRect, "0 / 35 XP", 11, FontStyles.Bold, Color.white);
        xpValueText.alignment = TextAlignmentOptions.MidlineRight;
        MenuTheme.SetAnchoredRect(xpValueText.rectTransform, Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-12f, 0f));

        // Top Center Timer / Kills / Wave Pill
        RectTransform bannerRect = MenuTheme.CreateFrame(hudRoot, "StatsBanner", new Color(0.04f, 0.08f, 0.14f, 0.94f), MenuTheme.AccentFrameOutline);
        MenuTheme.SetAnchoredRect(bannerRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-190f, -58f), new Vector2(190f, -26f));
        statsBannerText = MenuTheme.CreateText("StatsText", bannerRect, "00:00   |   УБИТО: 0   |   ВОЛНА 1", 13, FontStyles.Bold, Color.white);
        statsBannerText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(statsBannerText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f));

        // Active Spells Strip
        GameObject stripGo = new GameObject("SpellsStrip", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        stripGo.transform.SetParent(hudRoot, false);
        spellsStripRoot = stripGo.GetComponent<RectTransform>();
        spellsStripRoot.anchorMin = new Vector2(0.5f, 1f);
        spellsStripRoot.anchorMax = new Vector2(0.5f, 1f);
        spellsStripRoot.pivot = new Vector2(0.5f, 1f);
        spellsStripRoot.anchoredPosition = new Vector2(0f, -66f);
        spellsStripRoot.sizeDelta = new Vector2(820f, 30f);
        HorizontalLayoutGroup hlg = stripGo.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        // Boss HP Bar (sits cleanly below SpellsStrip + KillComboBadge)
        RectTransform bossRect = MenuTheme.CreateFrame(hudRoot, "BossBar", new Color(0.18f, 0.04f, 0.05f, 0.94f), MenuTheme.DangerFrameOutline);
        MenuTheme.SetAnchoredRect(bossRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-230f, -174f), new Vector2(230f, -146f));
        bossBarRoot = bossRect.gameObject;

        GameObject bFillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        bFillGo.transform.SetParent(bossRect, false);
        RectTransform bFillRt = bFillGo.GetComponent<RectTransform>();
        bFillRt.anchorMin = Vector2.zero;
        bFillRt.anchorMax = Vector2.one;
        bFillRt.offsetMin = new Vector2(2f, 2f);
        bFillRt.offsetMax = new Vector2(-2f, -2f);
        bossHpFill = bFillGo.GetComponent<Image>();
        bossHpFill.sprite = GetWhiteFillSprite();
        bossHpFill.color = new Color(0.95f, 0.24f, 0.20f, 0.85f);
        bossHpFill.type = Image.Type.Filled;
        bossHpFill.fillMethod = Image.FillMethod.Horizontal;
        bossHpFill.fillAmount = 1f;
        bossHpFill.raycastTarget = false;

        bossTitleText = MenuTheme.CreateText("BossName", bossRect, "BOSS", 13, FontStyles.Bold, Color.white);
        bossTitleText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(bossTitleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f));
        bossBarRoot.SetActive(false);

        // Center Toast Alert
        toastText = MenuTheme.CreateText("SurvivalToast", hudRoot, string.Empty, 18, FontStyles.Bold, MenuTheme.GoldAccentColor);
        toastText.alignment = TextAlignmentOptions.Center;
        MenuTheme.SetAnchoredRect(toastText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-340f, -214f), new Vector2(340f, -182f));
        toastText.gameObject.SetActive(false);
    }
}
