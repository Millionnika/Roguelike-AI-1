## Исправлен сбой импорта и сборки из-за `MissileSmoke_Frame_0.png`
- Версия: v0.6.358-fix-missile-smoke-frame0-png-import
- Что сделано:
  - Из лога друга установлено: **ошибок компиляции C# нет** (`CS0618`/`CS0162`/`CS0414` — это предупреждения). Единственная реальная ошибка, ломавшая Player-билд — `Unknown error occurred while loading 'Assets/Art/Other/MissileSmokeFrames/MissileSmoke_Frame_0.png'`.
  - Файл [MissileSmoke_Frame_0.png](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Art/Other/MissileSmokeFrames/MissileSmoke_Frame_0.png) пересохранён в чистый стандартный 32-bit ARGB PNG (`200×126`) без проблемных чанков, выполнен принудительный реимпорт в Unity.
- Проверка:
  - `reimport_smoke0.cs`: `tex=200x126 | sprite=MissileSmoke_Frame_0`.
  - `unity command console status`: `compilationFailed: false`, `consoleErrors: 0`.
  - Нужно запушить правку в Git, чтобы друг подтянул чистый PNG (и при необходимости нажал `Reimport` на файле).

## Добита последняя низкополигональная текстура кольца `CombatVfx_ExplosionRing.asset` (`96×96` → `256×256`)
- Версия: v0.6.357-upgrade-explosion-ring-asset-256
- Что сделано:
  - Проверены все текстуры с `Ring` в `Assets/`: последняя текстура ниже `256×256` ([CombatVfx_ExplosionRing.asset](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Resources/Materials/CombatVfx_ExplosionRing.asset), использовалась в `Missile_Impact_Explosion*.prefab`) обновлена на месте с `96×96` до **`256×256` bilinear SDF** с сохранением GUID.
- Проверка:
  - `upgrade_vfx_ring.cs`: `UPGRADED Assets/Resources/Materials/CombatVfx_ExplosionRing.asset -> 256x256`.

## Убраны пиксельные «лесенки» на всех взрывных и ударных кольцах (`32/48/64` → `256×256` bilinear)
- Версия: v0.6.356-fix-lowres-pixelated-explosion-rings
- Что сделано:
  - Найдены все 3 оставшиеся низкополигональные текстуры ударных колец, которые давали огромные пиксельные бублики:
    - [ShipDeathExplosionVfx.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/ShipDeathExplosionVfx.cs): `TextureSize` поднят с **`32×32`** до **`256×256`**!
    - [CombatSpellAndVfxController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/VFX/CombatSpellAndVfxController.cs): `GetSoftRingSprite()` поднят с **`48×48`** до **`256×256` bilinear** (`pixelsPerUnit = 128`, более тонкий и чёткий SDF-обод).
    - [MissileExplosionVfx.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Weapons/MissileExplosionVfx.cs): `TextureSize` поднят с **`64×64`** до **`256×256`**.
  - Нулевая дополнительная нагрузка на FPS: каждая текстура создаётся один раз и кешируется.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Визуальный осмотр в бою не проводился — проверь, что все взрывные/ударные кольца (гибель кораблей, ракеты, Плазменная нова) стали полностью гладкими.

## Исправлено перекрытие «СЕРИЯ» в Выживании и смягчён баланс ранней игры
- Версия: v0.6.355-fix-survival-combo-overlap-and-early-balance
- Что сделано:
  - **UI Выживания ([KillComboTracker.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/KillComboTracker.cs), [ArcaneSurvivalDirector.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/ArcaneSurvivalDirector.cs))**:
    - Плашка `СЕРИЯ xN` в режиме Выживания опущена с `-64f` на **`-104f`** (компактный размер `188×36`) — строго под полосой заклинаний; полоса босса сдвинута на `-146..-174`, тост — на `-182..-214`.
    - Карточки заклинаний расширены (`150 → 180 px`) с `enableAutoSizing` (`8.5..11.5`, `NoWrap`), чтобы «Орбитальные спутники» не вылезали за рамку.
  - **Баланс старта (обычная игра и Выживание)**:
    - [EnemySpawner.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Spawning/EnemySpawner.cs): на 1-м секторе враги имеют **`0.55×` HP** (было `0.76×`) и **`0.36×` урона** (было `0.56×`), плавно нарастая к поздним секторам (`1.0×` / `0.95×`).
    - [CombatService.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/CombatService.cs): урон камикадзе снижен с `140+` до `55+` (`×0.55`), близкая детонация при убийстве — с `90+` до `35+` (`×0.35`).
    - [ArcaneSurvivalDirector.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/ArcaneSurvivalDirector.cs): мягкий старт орды (`targetCap: 22 → 10` и плавный рост), интервал спавна `2.0s → 2.9s`, пачки `3..8 → 2..7`, первая волна на `40 с` (`8` врагов вместо `14` на `30 с`), мини-босс на `65 с` (вместо `45 с`), `levelScale = 1 + t/125`.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Не проверялось вручную в бою (стоит пройти первые 1–2 минуты Выживания и Сектор 1 обычной игры, чтобы оценить новый баланс и отступы `СЕРИЯ xN`).

## Реалистичные клубящиеся взрывы без потери FPS (запечённая текстура FBM + тонкая волна + угольки)
- Версия: v0.6.354-realistic-fireball-cloud-explosion-vfx
- Что сделано:
  - Сгенерирована готовая PNG-текстура огненных клубов [CombatFireballCloud.png](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Resources/VFX/CombatFireballCloud.png) (`256×256` 4-октавный FBM — **0** тяжёлой шумовой математики в шейдере на каждый пиксель, стабильный FPS на мобильных устройствах).
  - В [CombatGpuVfxPool.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/VFX/CombatGpuVfxPool.cs):
    - Огненный шар (`fireballPs`) переведён на `sharedFireballMat` с `CombatFireballCloud.png` и естественным градиентом остывания («кремово-белое ядро → расплавленный оранжевый → багровый край → угли»).
    - Тёмный клубящийся дым (`smokePs`) использует ту же общую текстуру позади пламени (реальный 3D-объём).
    - Убраны мультяшные длинные иглы (`sparkPs`: `lengthScale 3.8 → 1.35`, `velocityScale 0.22 → 0.06`, мелкие золотисто-оранжевые угольки `0.07..0.15`).
    - Ударное кольцо (`shockRingPs`) сделано бритвенно тонким и полупрозрачным (`alpha = 0.24`, толщина `0.036`), чтобы главным акцентом был объёмный огненный взрыв.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Визуально в бою не проверялось — сравни новые взрывы со своим 2-м скриншотом (особенно на детонации камикадзе и гибели кораблей).

## Исправлено сохранение `ShipDock.prefab`: `SpaceLightSweeper2D` вынесен в отдельный файл
- Версия: v0.6.353-fix-shipdock-prefab-missing-script
- Что сделано:
  - Причина `Saving Failed`: в [ShipDock.prefab](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Prefabs/Bases/ShipDock.prefab) на `DockBayRim_L` и `DockBayRim_R` был `missing script`, потому что класс `SpaceLightSweeper2D` находился внутри `SpacePointLight2D.cs`, а Unity запрещает сохранять префабы с несериализуемыми/потерянными `MonoBehaviour`.
  - Класс `SpaceLightSweeper2D` вынесен в отдельный [SpaceLightSweeper2D.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/SpaceLightSweeper2D.cs) и удалён из [SpacePointLight2D.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/SpacePointLight2D.cs).
  - С `DockBayRim_L` и `DockBayRim_R` удалены оба слота `missing script`, заново прикреплён валидный `SpaceLightSweeper2D` с настройками рельса стыковочного дока, префаб пересохранён.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `errors: []`.
  - `fix_shipdock_prefab.cs`: `removed=2 | readdedSweeper=2 | saveOk=True | remainingMissing=0`.

## Исправлены «жёлтые кубики» при попадании: `HitSparks_Prefab (1).prefab` переведён на вытянутые светящиеся искры
- Версия: v0.6.352-fix-hit-sparks-prefab-additive-glow
- Что сделано:
  - Причина жёлтых квадратов найдена: [HitSparks_Prefab (1).prefab](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Prefabs/VFX/Weapon/HitSparks_Prefab%20(1).prefab) использовал материал `Sprite-Lit-Default` без текстуры (`mainTex=NONE, baseMap=NONE`).
  - Создан редактируемый материал [HitSparks_AdditiveGlow.mat](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Materials/HitSparks_AdditiveGlow.mat) на `SpaceFrontier/AdditiveGlow2D` + `DockBeaconGlow.png` (`_Intensity = 1.85`).
  - Префаб обновлён на `ParticleSystemRenderMode.Stretch` (`lengthScale = 3.6`, `velocityScale = 0.16`, `sortingOrder = 5215`) с гладким затуханием и бело-золотыми / голубыми искрами (без квадратов).
- Проверка:
  - Скан всех префабов в `Assets/Prefabs` и `Assets/Resources` на `ParticleSystemRenderer` без текстуры: `NONE_FOUND`.
  - Визуальный осмотр в бою не проводился — проверь попадания по щиту/корпусу.

## Убрана пустая рамка панели оружия, уменьшены и сглажены взрывы, увеличен маркер игрока, волны щитов по размеру урона
- Версия: v0.6.351-equip-border-blast-scale-minimap-arrow-shield-ripple-scale
- Что сделано:
  - **Панель оружия ([EquipmentUIController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/EquipmentUIController.cs))**: найдено настоящее имя дочерней рамки `MenuTheme.EnsureBorder` (`"_Border"` с подчёркиванием!) — при сворачивании она полностью скрывается. Символ `−` (`U+2212`, отсутствовал в шрифте) заменён на обычный ASCII `"-"`.
  - **Взрывы ([CombatGpuVfxPool.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/VFX/CombatGpuVfxPool.cs), [CombatService.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/CombatService.cs))**:
    - `crispRingTex` увеличена с `96×96` до **`256×256` bilinear** (убраны лесенки при увеличении).
    - Масштаб взрывного кольца уменьшен почти вдвое (`7.6 → 4.4`, `3.9 → 2.5`), вспышки (`5.4 → 3.2`) и огненных клубов (`1.3..2.45 → 0.85..1.55`), плюс детонация камикадзе `1.85 → 1.22`.
  - **Миникарта ([MinimapController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/MinimapController.cs))**: треугольник игрока увеличен с `13f` до **`19f`**.
  - **Волны щитов по силе урона ([EnergyShield2D.shader](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Shaders/EnergyShield2D.shader), [ShipShieldVisual.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/ShipShieldVisual.cs))**: `maxRad = lerp(0.18, 0.58, strength)` — слабые попадания дают компактную локальную волну в точке удара, сильные — широкую ударную дугу (0 лишних draw call'ов). `strength` масштабируется напрямую от поглощённого урона (`0.24..1.0`).
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `errors: []`, 0 ошибок компиляции (зафиксировано предупреждение о неиспользуемом поле `ShipShieldVisual.impactDamageScale`).
  - Не проверялось вручную в Play Mode (стоит глянуть свёрнутую панель оружия без рамки, размер взрывов и локальные волны на щитах).

## Исправлена кнопка сворачивания панели оружия, скрыт GateHint, сглажена миникарта и возвращены волны на щитах
- Версия: v0.6.350-fix-equip-collapse-gatehint-minimap-shield-ripple
- Что сделано:
  - **Панель оружия ([EquipmentUIController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/EquipmentUIController.cs))**: добавлен `LayoutElement.ignoreLayout = true` на `EquipCollapseBtn` (кнопка `−`/`+` больше не падает на ряд модулей через `VerticalLayoutGroup`, а стоит строго в правом верхнем углу). При сворачивании полностью скрывается рамка (`Border` + прозрачность `0`), не оставляя пустой циановой коробки.
  - **Кнопка `ЖУРНАЛ` и `GateHint` ([SpaceCombatSceneController_UI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_UI.cs), [SpaceCombatSceneController_RuntimeLoop.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs), [SpaceCombatSceneController_SectorSpawning.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_SectorSpawning.cs))**:
    - Кнопка **`ЖУРНАЛ`** перенесена вниз-влево (`(14, 14)`, а при включённом левом стике — над ним на `y = 236`).
    - Все 9 прямых вызовов `gateHintText.transform.parent.gameObject.SetActive(true)` заменены на `SetGateHintVisible(true)`, поэтому «Домашний сектор: подлетите к порталу» и остальные подсказки теперь действительно спрятаны под `ЖУРНАЛ` по умолчанию.
  - **Миникарта ([MinimapController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/MinimapController.cs))**:
    - Кольца и фон радара стали заметно прозрачнее (~2×), не перекрывают обзор.
    - Исправлен квадрат за стрелкой игрока: `playerMarkerSprite` пересобран в **`64×64` bilinear chevron** на полностью прозрачном фоне (`Color32(0,0,0,0)`).
    - Разные маркеры врагов через `enemy.IsBoss` / `enemy.IsElite`: обычные — компактный красный квадрат (`0.85×`), элита — золотистый ромб (`1.25×`), босс — крупный алый круг (`1.65×`).
  - **Волны попаданий на щитах ([EnergyShield2D.shader](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Shaders/EnergyShield2D.shader))**: возвращён объёмный концентрический эффект расходящейся ударной волны при попадании + вторичное эхо-кольцо (`ring * 1.42h + ringEcho + spot * 0.88h`) без единого дополнительного draw call.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Не проверялось вручную в Play Mode (стоит глянуть панель оружия в свёрнутом/развёрнутом виде, миникарту с новым шевроном, кнопку `ЖУРНАЛ` внизу и волну попаданий по щиту).

## Полировка станции, миникарты, щитов, карты секторов, HUD, джойстика, звуков модулей и панели оружия
- Версия: v0.6.349-polish-station-radar-shields-log-joystick-audio-weapons
- Что сделано:
  - **Станция ([AlliedRepairBase.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Spawning/AlliedRepairBase.cs))**: оборванное 260° полукольцо (`positionCount = 26, loop = false`) заменено на гладкое замкнутое 64-сегментное кольцо (`loop = true`, ширина `0.048`, мягкая прозрачность `0.24`, слой `-1` под станцией).
  - **Миникарта ([MinimapController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/MinimapController.cs))**: `RadarGridOverlay` переведён с пиксельного `128×128` на гладкий **`512×512` bilinear SDF** с тонкими концентрическими кольцами, перекрестием, делениями компаса (15°/90°) и мягкой виньеткой — лесенки убраны.
  - **Карта секторов ([SectorMapPresenter.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Presenters/SectorMapPresenter.cs))**: нижняя рамка описания сектора теперь сжимается под реальную высоту текста (`prefH + 46f`, `[70..124] px`) вместо фиксированных `126 px`.
  - **Слой щитов ([ShipShieldVisual.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/ShipShieldVisual.cs))**: `EnsureShieldSortingAboveShip()` теперь учитывает все спрайты корабля/станции (кроме теней/свечений/HP-баров) и периодически обновляет `sortingOrder = maxOrder + 3` каждые `0.6 с`, чтобы динамически установленные пушки никогда не рисовались поверх щита.
  - **Журнал боя и подсказка портала ([SpaceCombatSceneController_UI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_UI.cs))**: `CombatLog` и `GateHint` скрыты по умолчанию и вынесены под одну компактную кнопку **`ЖУРНАЛ`** рядом с `КАРТА [M]`.
  - **Сторона джойстика Лево/Право ([GameSettingsService.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/Menu/GameSettingsService.cs), [SettingsPanelView.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/Menu/SettingsPanelView.cs), [SpaceCombatSceneController_UI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_UI.cs), [SpaceCombatSceneController_Lifecycle.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Lifecycle.cs))**: добавлены кнопки `Стик: Лево` / `Стик: Право` в Настройках с мгновенным переносом стика; когда стик справа, `OverviewPanel` автоматически укорачивается снизу (`offsetMin.y = 248`), чтобы не перекрывать палец.
  - **Звуки модулей ([PickupAudioFeedback.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Audio/PickupAudioFeedback.cs), [CombatJuiceAudio.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Audio/CombatJuiceAudio.cs))**: детские синусоидальные «пикалки» (`ScrapClink_Proc`, `LevelUp_Proc`) заменены на низкочастотный механический магнитный замок (`DockLatch_Proc`) и гидравлическую фиксацию (`PowerLock_Proc`).
  - **Панель оружия ([EquipmentUIController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/EquipmentUIController.cs))**: добавлена компактная кнопка **`−` / `+`** (сворачивает/разворачивает ряды) и плавная циановая вспышка + лёгкий импульс масштаба слота при каждом выстреле оружия.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Не проверялось вручную в Play Mode и на реальном телефоне (стоит визуально проверить сглаженную миникарту, слой щитов, кнопку `ЖУРНАЛ`, сторону стика, новые звуки модулей и мигание/сворачивание панели оружия).

## Вычищены все названия сторонних игр из кода, закреплён стандарт префабов
- Версия: v0.6.348-remove-third-party-names-and-portal-prefab
- Что сделано:
  - **Переименованы файлы и классы (с сохранением `.meta` GUID через `git mv`)**:
    - `ShipBayGodOfWeaponsUI.cs` → [ShipBayUI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/ShipBayUI.cs) (`class ShipBayUI`).
    - `SpellBrigadeSurvivalDirector.cs` → [ArcaneSurvivalDirector.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/ArcaneSurvivalDirector.cs) (`class ArcaneSurvivalDirector`, HUD `ArcaneSurvivalHud`).
  - **Переименованы свойства, методы и объекты**:
    - `GameSettingsService.SpellBrigadeMode` (+ PlayerPrefs) → `ArcaneSurvivalMode`.
    - `main_spell_brigade` → `main_arcane_survival`.
    - `EnsureEvePostProcessing` / `EvePostProcessingVolume` / `EveGlobalLight2D` → `EnsureSpacePostProcessing` / `SpacePostProcessingVolume` / `SpaceGlobalLight2D`.
    - `EnsureEveAtmosphereBackdrop` → `EnsureSpaceAtmosphereBackdrop`.
  - **Очищены все комментарии** в `PickupAudioFeedback.cs`, `DamageContracts.cs`, `KillComboTracker.cs`, `ModuleSynergyService.cs`, `HullPassiveService.cs`, `ShipShieldVisual.cs`, `CombatSpellAndVfxController.cs`, `StartMenuPresenter.cs`, `MainMenuSharedStartMenuController.cs`, `ArcaneSurvivalDirector.cs`.
  - В [AGENTS.md](file:///e:/Unity/Projects/Rogulike%20AI%201/AGENTS.md) добавлены правила **11** (никаких названий сторонних игр в проекте) и **12** (всё визуальное — редактируемыми префабами).
- Проверка:
  - Grep по `Assets/Scripts/`: `0` упоминаний сторонних игр.
  - `unity recompile --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Отсек корабля: фикс залипания, быстрый обмен (Swap) и авто-открытие клеток
- Версия: v0.6.347-bay-swap-autounlock-sticky-fix
- Что сделано ([ShipBayGridModel.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Data/ShipBayGridModel.cs), [ShipBayUI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/ShipBayUI.cs)):
  - **Фикс залипания предмета снизу**: при отпускании перетаскиваемого предмета из отсека на недопустимую клетку или за пределами сетки он автоматически возвращается на своё исходное место (не застревает призраком под курсором). При удержании предмета клик по закрытой клетке больше не перехватывается одиночной покупкой.
  - **Быстрый обмен местами (Swap)**: добавлен метод `EvaluatePlacementAdvanced(...)`. Если положить предмет на место, где стоит ровно 1 другой предмет того же типа (оружие↔оружие даже при заполненном лимите, модуль↔модуль), новый предмет сразу встаёт в слот, а заменённый оказывается в руке. При отмене/`Esc`/закрытии отсека заменённый предмет гарантированно возвращается (на старое место, в отсек или в буфер переноса).
  - **Авто-открытие закрытых клеток под предмет**: при наведении на закрытые клетки с достаточным числом бесплатных жетонов/лома превью горит золотистым и показывает точную цену (`Откроет N кл. (...) и поставит!`); клик открывает все нужные клетки и сразу ставит предмет (поддерживает одновременный Swap). При нехватке лома показывает, сколько именно не хватает.
  - В `SellHeldItem()` и `OnStashSlotClicked()` добавлен сброс `holdingSwappedFromBay`, чтобы проданный/убранный в буфер предмет не восстанавливался.
  - Создан редактируемый префаб [WarpPortal_Prefab.prefab](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Resources/VFX/WarpPortal_Prefab.prefab) и материал [WarpPortal2D.mat](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Materials/WarpPortal2D.mat); `BuildGate()` загружает префаб в приоритете (легко менять размер, цвет обода, радиус линзы и скорость завихрений прямо в Unity).
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `errors: []`.

## Обновлены портал (линза-сфера), огненный взрыв, дым, щит и шлейфы дронов по референсам
- Версия: v0.6.346-reference-lens-portal-fireball-shield-drone-ribbons
- Что сделано:
  - **[WarpPortal2D.shader](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Shaders/WarpPortal2D.shader)** и **[SpaceCombatSceneController_WorldSetup.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_WorldSetup.cs)**:
    - Портал полностью переписан под **круглое тёмное «стекло» гравитационной линзы**: почти прозрачный космос внутри, тонкий бритвенный бело-циановый обод (ярче на двух противоположных серпах Френеля), шелковистые плазменные жгуты вдоль внутренней кромки, 3 скользящих блика на горизонте и мягкое синее свечение снаружи (без плоского диска).
    - Убран наклон квада (`localRotation = identity`, размер `7.8×7.8`), свечение ядра ослаблено до `0.14`, орбитальные `SpaceLightSweeper2D` пущены по кругу (`2.75`).
  - **[ExplosionSphere3D.shader](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Shaders/ExplosionSphere3D.shader)**: 3-октавная турбулентность, более контрастный переход от бело-золотого ядра (`#FFF6C2`) через насыщенный янтарно-оранжевый к тёмно-багровой кромке + короткая вспышка зажигания.
  - **[SmokeCloud3D.shader](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Shaders/SmokeCloud3D.shader)**: более глубокий угольный дым с 3-слойным силуэтом и тёплым оранжевым рассеянным свечением изнутри.
  - **[EnergyShield2D.shader](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Shaders/EnergyShield2D.shader)**: тонкая чёткая сегментированная сине-сапфировая кромка с гексагональным блеском по периметру (центр остаётся предельно прозрачным).
  - **[CompanionDrone.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Drones/CompanionDrone.cs)**: тонкий изогнутый орбитальный шлейф (`TrailRenderer`, общий `AdditiveGlow2D`, `time = 0.44s`, ширина `0.052`, отключается на `LowEnd`, очищается при возврате в ангар).
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`, `consoleErrors: 0` (проверено после фикса `GameSettingsService.IsLowEndGraphics`).
  - Не проверялось вручную в Play Mode и не пересобирались `EXE`/`APK` после `v0.6.346` (если нужно — скажи, соберу оба в 1 проход).

## Исправлены вырезанные шейдеры в билде, ошибки EventSystem/Light2D/ShieldHit_SG и сенсорное управление
- Версия: v0.6.345-fix-build-shaders-eventsystem-light2d-and-touch
- Что сделано:
  - **Шейдеры в билдах (EXE/APK)**: в `ProjectSettings/GraphicsSettings.asset` (`m_AlwaysIncludedShaders`) добавлены все 14 кастомных шейдеров (`AdditiveGlow2D`, `BlackHoleVortex2D`, `DockHoloField2D`, `EnergyShield2D`, `ExplosionSphere3D`, `GravityAnomaly2D`, `HealWave2D`, `PlasmaSphere3D`, `RescueZone2D`, `SmokeCloud3D`, `SpaceVolumetricSprite2D`, `WarpPortal2D`, `WarpTunnel2D`, `SpaceBoosterFlame2D`) + `Sprites/Default`, `URP 2D Sprite-Unlit-Default`, `URP Particles/Unlit`. В [ProjectBuildTools.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Editor/ProjectBuildTools.cs) добавлен пункт `0. Register Always-Included Shaders` (вызывается автоматически перед каждой сборкой).
  - **Ошибка 2D SRP Batcher (`ShieldHit_SG`)**: в [ShieldHit_SpriteUnlit.shadergraph](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Shaders/ShieldHit_SpriteUnlit.shadergraph) отключены `useTilingAndOffset` и `useTexelSize` у `_MainTex`.
  - **Дубль глобального `Light2D`**: в [SpaceCombatSceneController_WorldSetup.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_WorldSetup.cs) перед созданием `EveGlobalLight2D` теперь проверяется наличие любого глобального `Light2D` во всей сцене.
  - **Дубли `EventSystem`**: дедупликация во всех 4 точках ([MainMenuSceneController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/MainMenuSceneController.cs), [MainMenuSharedStartMenuController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/MainMenuSharedStartMenuController.cs), [SpaceCombatSceneController_UI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_UI.cs), [SectorMapPresenter.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Presenters/SectorMapPresenter.cs)) — всегда активен ровно 1 `EventSystem`.
  - **Сенсорное управление в отсеке корабля**: [ShipBayGodOfWeaponsUI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/ShipBayGodOfWeaponsUI.cs) переведён с `Mouse.current` на единый `TryReadActivePointer` (`Touchscreen.current.primaryTouch` → `Mouse.current` → `Pointer.current`), `UpdateHoldActionButtons()` вынесен за пределы блока мыши (кнопки `ПОВЕРНУТЬ`/`ОТМЕНА`/`ПРОДАТЬ` всегда доступны на телефоне).
  - **Виртуальный джойстик**: перерисованы текстуры кольца (`192×192` с 4 шевронами) и стика (`78×78`), центрирован `pivot = (0.5, 0.5)` и исправлен расчёт вектора в [SpaceCombatSceneController_RuntimeLoop.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs) (раньше из-за `pivot=(0,0)` стик всегда тянуло вверх-вправо). При включённом сенсорном режиме джойстик создаётся сразу при старте и `CombatLog` автоматически сдвигается выше него (`y = 248`), не перекрывая стик.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `success: true`, `errors: []`, `consoleErrors: 0`.
  - Переимпорт `ShieldHit_SpriteUnlit.shadergraph` и запись 16 шейдеров в `GraphicsSettings.asset` подтверждены.
  - Пересобран Android APK `Builds/Android/SpaceFrontier.apk` (`Succeeded`, 6 мин 13 с, файл `52.61 MB` / `55,167,471 bytes`).
  - Пересобран Windows x64 `Builds/Windows/SpaceFrontier.exe` (`Succeeded`, 52 с, папка `154.9 MB`, отчёт `162,177,896 bytes`).
  - В обеих сборках 2 неблокирующих сообщения об ошибке `MissileSmoke_Frame_0.png` (проверить отдельно при необходимости); визуальную работу всех шейдеров и сенсора на реальном телефоне нужно проверить вручную.

## Настроены PlayerSettings, иконка и инструменты сборки Windows EXE / Android APK
- Версия: v0.6.344-player-settings-icon-and-win-android-builds
- Что сделано:
  - Добавлена квадратная иконка [AppIcon_SpaceFrontier.png](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Art/UI/AppIcon_SpaceFrontier.png) (`1024×1024`) и назначена для Default, Standalone и Android (включая слоты Adaptive/Legacy/Round).
  - Создан [ProjectBuildTools.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Editor/ProjectBuildTools.cs) с меню `Space Frontier/Build/*`.
  - Заполнены `PlayerSettings`: `Space Frontier`, `Space Frontier Studio`, `com.spacefrontier.roguelite`, Landscape для Android, `FullScreenWindow` 1920×1080 для Windows, `ARM64` + `IL2CPP` + debug-подпись APK.
  - Тест [DamageServiceTests.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Tests/EditMode/DamageServiceTests.cs) обёрнут в `#if UNITY_EDITOR` (исправило падение UnityLinker из-за `nunit.framework`).
- Проверка:
  - Первые сборки: `Builds/Windows/SpaceFrontier.exe` (`Succeeded`, `154.45 MB`), `Builds/Android/SpaceFrontier.apk` (`Succeeded`, файл `52.45 MB` / отчёт Unity `1046667263 bytes` до упаковки).
  - В них не хватало `m_AlwaysIncludedShaders` и фиксов сенсора — исправлено в `v0.6.345`.

## Разделены цвета связей в отсеке корабля и добавлено живое дыхание подсветки/коннекторов
- Версия: v0.6.343-bay-distinct-synergy-palette-and-animated-links
- Что сделано ([ShipBayGodOfWeaponsUI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/ShipBayGodOfWeaponsUI.cs)):
  - **Убрано слияние пустых оружейных клеток с активными связями**:
    - Пустые клетки прицела (`WeaponZone`) стали спокойного сланцево-бирюзового цвета (`#267E94`, рамка `1.6 px`, прицел `alpha = 0.38`), а цифры закрытых клеток (`35`) приглушены до `alpha = 0.42`.
  - **3 резко различных цвета синергии** (единых для рамок предметов, бейджей `+N`, неоновых перемычек и мигающих подсказок):
    - **Реактор ↔ Оружие**: ярко-изумрудный `#2BFF70`
    - **Щит ↔ Броня**: королевский фиолетово-сапфировый `#8E68FF` (больше не путается с циановыми прицелами!)
    - **Двигатель ↔ Оружие**: тёплый солнечно-янтарный `#FF941A` (отличается от обычной золотой рамки!)
  - **Живая анимация связей**:
    - Все активные неоновые швы и цветные ромбы `LinkNode` (`9×9`) теперь непрерывно плавно дышат (`breath`, `Time.unscaledTime * 3.8f`), ромбы пульсируют по масштабу (`1.0× ↔ 1.32×`), а при создании новой связи добавляется яркая вспышка активации.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `errors: []` (`status: up_to_date`).
  - Не проверялось вручную в открытом окне отсека (нужна визуальная оценка читаемости и скорости дыхания).

## Создан единый стандарт качества `.agents/PRODUCTION_STANDARDS.md` и закреплён в `AGENTS.md`
- Версия: v0.6.342-docs-production-standards
- Что сделано:
  - Создан [PRODUCTION_STANDARDS.md](file:///e:/Unity/Projects/Rogulike%20AI%201/.agents/PRODUCTION_STANDARDS.md) — единая инструкция для всех будущих правок: цветовая палитра (включая отделение фиолетово-золотой «Цепной молнии» от циановой тесла-пушки), таблица `sortingOrder`, GPU-пул `CombatGpuVfxPool`, скользящее освещение, звук и game feel, анимации, правила префабов, оптимизация под `Слабые устр.` и предкоммитный чек-лист.
  - В [AGENTS.md](file:///e:/Unity/Projects/Rogulike%20AI%201/AGENTS.md) добавлены ссылка в карту документации, правило **10** и шаг **2** в чек-листе подключения агента.
- Проверка:
  - Только документация (код не менялся, компиляция не требуется).

## Обновлён визуал навыка «Цепная молния» (фиолетово-золотая штормовая дуга) и всех заклинаний под современный стиль
- Версия: v0.6.341-modern-storm-chain-lightning-and-spell-vfx-upgrade
- Что сделано ([CombatSpellAndVfxController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/VFX/CombatSpellAndVfxController.cs)):
  - **«Цепная молния» (навык) полностью отделена от бирюзовой тесла-пушки**:
    - Новый фирменный цвет: **королевский фиолетовый + бело-золотое ядро** (обновлён также цвет навыка в `GetSpellColor`).
    - Трёхслойная дуга: широкий аддитивный ореол `VfxStormArcHalo` (`AdditiveGlow2D`, `12` сегментов), тонкое бело-золотое ядро `VfxStormArcCore` и вторичная ветвь `VfxStormArcFork` (на `LowEnd` отключается).
    - Электрическое мерцание и плавное сужение дуги при затухании + всплеск фиолетово-золотых GPU-искр (`CombatGpuVfxPool.EmitImpact` / `EmitExplosion`) и скользящий световой импульс `SpacePointLight2D.FlashSweep`.
  - **Остальные эффекты навыков**:
    - `SpawnRing` (ударные волны **Плазменной новы** и т.п.) переведён на общий аддитивный материал `AdditiveGlow2D` (строго под кораблями, `sortingOrder = 2`).
    - **Плазменная нова**: добавлены GPU-взрыв и вспышка `SpacePointLight2D.Flash`.
    - **Метеорный удар**: телеграф-кольцо переведено на `AdditiveGlow2D` (`sortingOrder = 2`).
    - **Веерный залп**: добавлен фиолетовый GPU-выхлоп у дула (`EmitMuzzle`) и единый `GetAdditiveMaterial()`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Не проверялось вручную в живом бою: визуальный вид обновлённой дуги и всех навыков.

## Добавлены фонари на палубе, светящиеся баки, окна жилого модуля и вращающиеся прожекторы в `ShipDock.prefab`
- Версия: v0.6.340-dock-extra-lights-windows-projectors-and-warning-cleanup
- Что сделано:
  - Создан лёгкий скрипт плавного покачивания луча [SimpleOscillateAngle.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/SimpleOscillateAngle.cs) и ассеты прожекторного конуса `Assets/Art/Effects/DockProjectorBeam.png` + `Assets/Materials/DockProjectorBeam.mat`.
  - В [ShipDock.prefab](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Prefabs/Bases/ShipDock.prefab) под аккуратной группой **`DockVisualRoot/DockExtraLights`** добавлены **24 редактируемых элемента**:
    - 6 бирюзовых полос посадочной палубы (`FloorStrip_*`);
    - 2 светящихся криобака (`TankGlow_L/R`);
    - 4 жёлтых фонаря на углах фермы (`TrussAmber_*`) + 2 бирюзовых захвата (`DockingClamp_W/E`);
    - 8 дышащих светящихся окон коридора и жилого модуля (`WindowGlow_*`, тёплые и бирюзовые);
    - 2 медленно покачивающихся прожекторных луча (`DockProjector_NW`, `DockProjector_SE`).
  - Почищены предупреждения компилятора в [ShipDock.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Spawning/ShipDock.cs) (`FindFirstObjectByType → FindAnyObjectByType`) и [PlayerModuleController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Player/PlayerModuleController.cs) (`CS0414` на `autopilotCombatModulesEnabled`).
- Проверка:
  - `unity recompile`: `success: true`, `errors: []`.
  - Сохранение в `ShipDock.prefab`: `SAVED DockExtraLights count=24`.
  - Ошибки `ObjectDisposedException` и `SerializedObjectNotCreatableException` в логе владельца были разовыми от перезагрузки скриптов во время открытого Prefab Mode/Pipeline-запроса, а не от игрового кода; остальные `CS0618` / `CS0162` — предупреждения устаревших API Unity 6 (0 ошибок компиляции).

## Все лампочки, угловые огни и боковые прожекторы порта перенесены прямо в `ShipDock.prefab`
- Версия: v0.6.339-bake-all-dock-beacons-and-lights-into-shipdock-prefab
- Что сделано:
  - Созданы постоянные ассеты: `Assets/Art/Effects/DockBeaconGlow.png` (64×64 мягкое свечение) и `Assets/Materials/DockBeaconGlow.mat` (`SpaceFrontier/AdditiveGlow2D`, `_Intensity = 0.82`).
  - В [ShipDock.prefab](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Prefabs/Bases/ShipDock.prefab) под `DockVisualRoot` сохранены все 11 объектов света и маяков:
    - 5 видимых маяков: `DockBeacon_NW`, `DockBeacon_NE`, `DockBeacon_SW`, `DockBeacon_SE`, `DockBeacon_HabE` (`NavigationBeacon2D` + дочерние `Halo` и `Core`);
    - 4 угловых янтарных источника света: `DockAmberLight_NW/NE/SW/SE` (`SpacePointLight2D`);
    - 2 боковых бегущих прожектора: `DockBayRim_L/R` (`SpacePointLight2D` + `SpaceLightSweeper2D`).
  - В [NavigationBeacon2D.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/NavigationBeacon2D.cs) `Build()` теперь подхватывает уже существующие в префабе дочерние `Core` и `Halo` без создания дублей.
- Проверка:
  - `unity recompile`: `status: up_to_date`, `errors: []`.
  - Сохранение через `PrefabUtility.SaveAsPrefabAsset`: все 5 маяков, 4 лампы и 2 прожектора записаны в `ShipDock.prefab`.

## Голограмма дока `DockHoloBayField` сохранена прямо в префабе `ShipDock.prefab`
- Версия: v0.6.338-bake-dock-holo-field-into-shipdock-prefab
- Что сделано:
  - Раньше `DockHoloBayField` создавался только в рантайме (`ShipDock.cs`), поэтому в Prefab Mode его нельзя было увидеть и подогнать по размеру.
  - Созданы постоянные ассеты: `Assets/Art/Effects/DockHoloUnitQuad.png` (белый 4×4 спрайт, PPU=4 → точный квадрат `1×1`) и `Assets/Materials/DockHoloField2D_Bay.mat` (`SpaceFrontier/DockHoloField2D`).
  - В [ShipDock.prefab](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Prefabs/Bases/ShipDock.prefab) под `DockVisualRoot` добавлен редактируемый объект **`DockHoloBayField`** (`pos=(-0.006, 0.105, 0)`, `scale=(2.56, 5.55, 1)`, `sortingOrder=-15`).
  - В [ShipDock.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Spawning/ShipDock.cs) сохраняется позиция/размер/материал авторенного `DockHoloBayField`, а боковые бегущие прожекторы `DockBayRim_L/R` автоматически подстраиваются под его реальные размеры и положение.
- Проверка:
  - `unity recompile`: `status: up_to_date`, `errors: []`.
  - Сохранение через `PrefabUtility.SaveAsPrefabAsset`: `SAVED DockHoloBayField pos=(-0.01, 0.11, 0.00) scale=(2.56, 5.55, 1.00) sprite=True mat=True`.

## Исправлен конфликт `VerticalLayoutGroup`/`HorizontalLayoutGroup` и `NullReferenceException` на `EquipmentPanel`
- Версия: v0.6.337-fix-equipment-panel-layoutgroup-nre
- Что сделано:
  - В [CombatHudPresenter.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs) (`ApplyBottomEquipmentAndModulesLayout`) убрано добавление `HorizontalLayoutGroup` на `EquipmentPanel`, где уже висит `VerticalLayoutGroup` (вызывало ошибку Unity и `NullReferenceException` при входе в сцену).
  - Теперь используются уже существующий `LayoutGroup` / `HorizontalOrVerticalLayoutGroup` панели и `ContentSizeFitter`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Play Mode (`GameScene`): `EquipmentPanel` привязывается без ошибок (`layout=VerticalLayoutGroup`, `fitter=PreferredSize`, `size=(220.00, 58.00)`, `wrSize=(102.00, 50.00)`).

## Тактическая миникарта-радар, физический лут с Золотого курьера, анимации станций, круглый сенсорный стик и компактная панель экипировки
- Версия: v0.6.336-radar-minimap-courier-loot-station-anims-joystick-and-compact-hud
- Что сделано:
  - **Миникарта-радар ([MinimapController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/MinimapController.cs))**:
    - Включена и улучшена сетка `RadarGridOverlay` (3 концентрических кольца + перекрестие с засечками), добавлен плавный вращающийся луч радара `RadarSweepOverlay` (на слабых устройствах отключается), бирюзовая рамка и бейдж масштаба `RadarRangeBadge` (напр. `20m`). Частота рендера камеры оставлена `5 Гц` (`1.5 Гц` на слабых устройствах).
  - **Золотой курьер теперь реально рассыпает лут ([SpaceCombatSceneController_SectorSpawning.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_SectorSpawning.cs))**:
    - Раньше курьер начислял лом и опыт молча без объектов в космосе. Теперь при гибели вылетает фонтан из **10 физических осколков лома** (`ScrapPickupBehaviour`, по `13`), **10 сфер опыта**, золотой GPU-взрыв и баннер `ДЖЕКПОТ! +130 лома`.
  - **Визуал и анимации станций ([AlliedRepairBase.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Spawning/AlliedRepairBase.cs), [EnemyBaseLair.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Spawning/EnemyBaseLair.cs))**:
    - Союзным станциям добавлена вращающаяся голографическая радар-дуга (`StationRadarRing`, общий материал `AdditiveGlow2D`).
    - Вражеским базам добавлены: ядро `EnemyStationCoreGlow`, 2 орбитальных световых прожектора `SpaceLightSweeper2D`, 4 мигающих предупреждающих маяка `NavigationBeacon2D` и вращающееся оранжевое кольцо `EnemyRadarRing`.
  - **Визуальный круглый сенсорный стик ([SpaceCombatSceneController_UI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_UI.cs), [SpaceCombatSceneController_Lifecycle.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Lifecycle.cs))**:
    - `CreateVirtualJoystick` теперь рисует круглый полупрозрачный стик с засечками и светящийся круглый бегунок (вместо квадратного блока).
    - При переключении режима в настройках на **`Сенсор`** (`SetControlMode(2)`) стик автоматически создаётся и сразу появляется, даже если на старте был режим ПК.
  - **Компактная панель `EquipmentPanel` ([CombatHudPresenter.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs))**:
    - Добавлен `ContentSizeFitter` (`PreferredSize`) + аккуратные отступы, приглушённый фон и тонкая бирюзовая рамка — панель больше не растягивается пустым чёрным прямоугольником вокруг 2 иконок.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Play Mode (`GameScene`, стартовое меню): проверено `SetControlMode(2)` → `VirtualJoystick` создан, активен, имеет круглый спрайт (`vjFound=True active=True baseSprite=True`).
  - Не проверялось вручную в живом бою: радар миникарты, фонтан лута с курьера, анимации вражеской базы и компактная ширина `EquipmentPanel` (инициализируются при старте забега).

## Тактический сонар-скан, фикс разворота налево у домашнего портала, убраны лишние объекты взрывов/поиска и смягчён баланс старта
- Версия: v0.6.335-sonar-scan-rings-home-portal-angle-death-vfx-cleanup-and-early-balance
- Что сделано:
  - **Новый лёгкий и красивый эффект сканирования ([SectorScanPulseVfx.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/SectorScanPulseVfx.cs))**:
    - Полностью заменён большой полупрозрачный спрайт на **2 концентрических светящихся кольца `LineRenderer`** (48 сегментов, общая таблица единичной окружности, общий материал `AdditiveGlow2D`, без текстурного овердро и аллокаций; на слабых устройствах — 1 кольцо). Сохранена интеграция с `NebulaStealthZone.NotifyScanPulse`.
  - **Фикс разворота корабля налево у домашнего портала ([SpaceCombatSceneController_RuntimeLoop.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs))**:
    - В домашнем секторе, когда цель не боевая (`!combatTarget`, например портал или станция «Пилигрим» слева) и корабль уже в радиусе `8 u`, корпус больше не доворачивается принудительно на `toTarget` — сохраняется естественный курс подлёта.
  - **Устранены главные разовые спайки (просадка до 30 FPS)**:
    - [ShipDeathExplosionVfx.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/ShipDeathExplosionVfx.cs): убрано создание ~15–20 лишних `GameObject`ов на каждое убийство (`Flash`, `OuterFlare`, `ShockwaveRing` с 32× `sin`/`cos` в `Update`, `Fragment_*`, `SmokePuff_*`, `ExplosionPointLight`) — весь многослойный взрыв рисует единый `CombatGpuVfxPool` + `FlashSweep` + физические обломки корпуса (только на `Original` или эпик-смертях).
    - [SectorEffectVisualController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/SectorEffectVisualController.cs): в метеоритном потоке `FindObjectsOfType<ShipDamageReceiver>(true)` заменён на кэшированный `FindObjectsByType<ShipDamageReceiver>(FindObjectsInactive.Exclude)` (обновление раз в `0.75 с`).
  - **Сбалансировано начало игры ([EnemySpawner.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Spawning/EnemySpawner.cs), [CombatService.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/CombatService.cs))**:
    - Вместо плоского `0.82×` урона на всех уровнях введён плавный рост: **`0.56×` урона на 1-м секторе** → плавно до **`0.92×`** к поздним секторам.
    - Прочность врагов на старте: **`0.76×` на 1-м секторе** → плавно до **`1.0×`**.
    - Урон камикадзе переведён со жёсткого минимума `380` на пропорциональный старту: `Mathf.Max(enemyDamage * 3.8f, hullValue * 0.32f, 160f * levelScale)` (минимумы в `CombatService`: `140` / `90`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Play Mode (`GameScene`): проверен сонар `SectorScanPulseVfx` (`48` точек, `srEnabled=False`, `1` кольцо на активном `LowEnd`), и облегчённый `ShipDeathExplosionVfx` (`deathFxChildren=0`, `gpuPoolParticles=10` на `LowEnd`).
  - Не проверялось вручную: подлёт к домашнему порталу, визуал сонара на `Original` (2 кольца) и баланс 1-го сектора в живом бою.

## Взрыв камикадзе, фикс просадки скана (`150 → 22 u`), реальное ускорение режима «Слабые устр.» и туманности со скрытыми засадами
- Версия: v0.6.334-kamikaze-damage-scan-overdraw-lowend-cpu-and-stealth-nebulae
- Что сделано:
  - **Дроны-камикадзе теперь реально бьют игрока ([EnemySpawner.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Spawning/EnemySpawner.cs), [CombatService.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/CombatService.cs))**:
    - Радиус контакта `KamikazeImpactRadius`: `2.1 → 3.6`, урон `KamikazeImpactDamage`: `Mathf.Max(enemyDamage * 4.5f, hullValue * 0.45f, 380f)` (раньше ~60 урона терялось на щите/регене).
    - При таранном подрыве урон идёт напрямую по `context.Player.DamageReceiver` + GPU-взрыв + всплывающий текст `БУМ! -X`.
    - Если игрок сбил камикадзе вплотную (`≤ 4.2 u`), тот также детонирует (`60%` урона, минимум `190`, текст `ДЕТОНАЦИЯ! -X`).
  - **Найдена и устранена причина просадки FPS при сканировании на прилёте в сектор ([SectorScanPulseVfx.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/SectorScanPulseVfx.cs))**:
    - В `GameScene` реальный `ScanPulseRadiusRuntime` оказался равен **`150` мировым единицам** (гигантский полупрозрачный спрайт с полноэкранным овердро!). Радиус ограничен до **`22`** (`14` на слабых устройствах) — снижение овердро в ~**46×**.
  - **Реальное снижение нагрузки в режиме «Слабые устр.»** (раньше `LowEnd` менял только `mipLimit`, который и так был `1` на `Very Low`, и GPU-эффекты при CPU-узком месте):
    - [SpacePointLight2D.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/SpacePointLight2D.cs) + [GameSettingsService.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/Menu/GameSettingsService.cs): `MaxEffectiveLights = 2`, полное отключение `FlashSweep` и обновление света **раз в 3 кадра** (-66% CPU).
    - [MinimapController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/MinimapController.cs): рендер миникарты `5 Гц → 1.5 Гц` (`0.65 с`).
    - [CombatHudPresenter.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs): обновление списка Обзора `0.16 с → 0.42 с`.
    - [CombatGpuVfxPool.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/VFX/CombatGpuVfxPool.cs): полное отключение дыма (`SmokePS`) на слабых устройствах.
  - **Добавлены туманности со скрытыми кораблями-засадниками ([NebulaStealthZone.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/NebulaStealthZone.cs), [SpaceCombatSceneController_SectorSpawning.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_SectorSpawning.cs))**:
    - В ~55% боевых секторов появляются 1–2 дрейфующие туманности (5 слоёв на общей процедурной текстуре/материале) с 2–3 скрытыми кораблями внутри (`alpha = 0.14`, ждут в засаде).
    - Раскрываются при подлёте игрока (`≤ revealRadius`), получении урона **или попадании импульса сканера** (`NebulaStealthZone.NotifyScanPulse`) — вспышка, сообщение `ЗАСАДА!`, выход в бой.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Play Mode (`GameScene`): подтверждён `scanPulseRadiusRuntime = 150`, проверены `NebulaStealthZone` (`5` облаков, `revealed=False → afterScan revealed=True`), `LOW lights=2 ↔ ORIG lights=12`.
  - Не проверялось: живой бой с камикадзе, визуальный вид туманности и замер FPS до/после переключения `LowEnd` на слабом устройстве.

## Разнесены доп. точки крепления оружия (Валькирия и др.) и исправлена зелёная подсветка угловых модулей `L-3` в отсеке
- Версия: v0.6.333-fix-valkyrie-extra-hardpoints-and-multicell-bay-highlight
- Что сделано:
  - **Почему все пушки на Валькирии (и при установке доп. пушек) слипались в центре ([PlayerShipController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Player/PlayerShipController.cs))**:
    - В `GetExtraWeaponHardpointLocalPosition(int index)` отсутствовали `case 1` и `case 2`, поэтому `WeaponSlot_2` и `WeaponSlot_3` (на `Valkyrie_Prefab` задан только `WeaponSlot_1` в центре `(0,0)`) проваливались в `default:` и ставились в `(±0.16, +0.15)` прямо поверх первой пушки.
    - Добавлены симметричные точки на крыльях/вилках корпуса (`case 1..2`: `(±0.46, 0.85)`, `case 3..4`: `(±0.56, 0.15)`, `case 5..6`: `(±0.58, -0.35)`, `case 7`: `(0, 0.55)`, `case 8..9`: `(±0.34, -0.60)`). В `default:` добавлен `Mathf.Max(0, ...)` против отрицательных смещений.
  - **Почему угловой модуль `L-3` не подсвечивал открытую нижнюю угловую клетку в отсеке ([ShipBayGodOfWeaponsUI.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/ShipBayGodOfWeaponsUI.cs))**:
    - `RebuildCellPulseFlags()` раньше проверял синергию по одной клетке (`GetCellSynergyHint`), поэтому диагональная угловая клетка `(2, 5)` оставалась тускло-синей, хотя `L-3` целиком помещался в `(2,4) + (2,5) + (3,5)` и давал связь с оружием.
    - Теперь для модулей проверяются **все допустимые размещения** формы (все нужные повороты и отражения): все клетки, входящие в легальную позицию со связью, моргают цветом этой связи (зелёным/бирюзовым/золотым), а недостижимые одиночные дырки не вводят игрока в заблуждение.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Математическая проверка через `script eval`: все 10 точек крепления разнесены (`slot2=(-0.46, 0.85)`, `slot3=(0.46, 0.85)`, мин. дистанция `0.35` между 5 и 8); для `L-3` реактора при оружии `(3,3)` клетки `(2,4)`, `(2,5)`, `(3,5)` все получают флаг `4` (зелёная синергия).
  - Не проверялось: визуальная проверка в живом бою на Валькирии и при перетаскивании `L-3` в отсеке.

## Исправлен показ новых настроек (`30 FPS`, `VSync`, `Графика`, кнопки управления) и подняты слои GPU-VFX
- Версия: v0.6.332-fix-settings-panel-bind-rebuild-and-gpu-vfx-layer-order
- Что сделано:
  - **Почему не были видны `30 FPS`, `VSync`, `Графика` и вылезала подпись `Сенсор (Android)`**:
    - В [SettingsPanelView.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/UI/Menu/SettingsPanelView.cs) метод `Bind(...)` цеплялся к старой иерархии `UnifiedGameMenu.prefab` (где не было `fps_30`, `vsync_0`, `quality_0`), поэтому новые элементы из `Build(...)` не появлялись. Теперь `Bind(...)` возвращает `false`, если новых кнопок нет — и `StartMenuPresenter` / `PauseMenuPresenter` автоматически пересобирают страницу настроек со всеми новыми контролами.
    - Пересчитаны отступы в `Build(...)` под высоту окна паузы (`SettingsBox = 412 px`, раньше `quality_0/1` уходил ниже на `-460 px`!). Теперь все 5 строк (Язык, 5 кнопок FPS `30/60/90/120/144`, Громкость, VSync, Графика) помещаются с запасом `45 px` снизу.
    - В `ControlsFrame` (`413 px`) 3 кнопки режима управления (`Авто`, `ПК (мышь)`, `Сенсор`) получили ширину `118 px` + `enableAutoSizing` (`9–13 pt`, `NoWrap`, поля `6 px`). В [SpaceCombatTextCatalog.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Data/SpaceCombatTextCatalog.cs) подпись сокращена с `Сенсор (Android)` до `Сенсор` (подсказка ниже по-прежнему подробно описывает Android/сенсор).
    - В [SpaceCombatSceneController.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController.cs) убран последний захардкоженный массив `{ 60, 90, 120, 144 }` → `GameSettingsService.FpsOptions`.
  - **Почему не были заметны новые эффекты `CombatGpuVfxPool`**:
    - В [CombatGpuVfxPool.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/VFX/CombatGpuVfxPool.cs) `sortingOrder` был **`17–23`**, из-за чего частицы прятались **под** старыми вспышками `ShipDeathExplosionVfx` (`5200–5203`) и `CombatGlowUtility` (`5000`). Слои подняты до **`5190–5215`** (`SmokePS 5190`, `ShockRingPS 5195`, `FireballPS 5205`, `CoreFlashPS 5210`, `SparkPS 5215`), усилена яркость `_Intensity` (`1.65 / 1.85`), размеры огненных клубов и длина искр (`lengthScale 2.6 → 3.8`, `velocityScale 0.16 → 0.22`).
    - В [CombatService.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Combat/Services/CombatService.cs) `CombatGpuVfxPool.EmitImpact(...)` вынесен **до** раннего выхода `if (weaponData.impactVfxPrefab == null)`, чтобы **любое** попадание любого оружия давало направленные искры.
    - В [ShipDeathExplosionVfx.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/ShipDeathExplosionVfx.cs) старая плоская оранжевая подложка опущена на слои `5196 / 5198` с меньшей прозрачностью (`0.38 / 0.55`), чтобы не перекрывать многослойный GPU-взрыв.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Play Mode (`GameScene`): проверены обе страницы (`PauseMenu.PauseSettingsPage` и `StartMenu.SettingsPanel`) — присутствуют `fps_30..fps_144`, `vsync_0/1`, `quality_0/1`, `control_mode_0..2` (`'Авто'`, `'ПК (мышь)'`, `'Сенсор'`, `autoSize=True`). Все координаты внутри рамок (`quality_1 yMin=-367` при `H=412`, `fps_144 right=431` при `W=486.64`, `control_mode_2 right=386` при `W=413.36`). `CombatGpuVfxPool`: `1` пул, 5 слоёв с `order 5190..5215`, `49` частиц на эпический взрыв.
  - Не проверялось: визуальный скриншот экрана настроек и взрывов в реальном бою (нужна визуальная проверка владельца).

## GPU-пул сочных VFX (без GC/Instantiate), батчинг щитов и настройки 30 FPS / VSync / Графика
- Версия: v0.6.331-gpu-vfx-pool-shield-batching-and-fps-vsync-graphics-settings
- Что сделано:
  - **Новый `CombatGpuVfxPool.cs`** (единый GPU-пул эффектов без аллокаций и `Instantiate`/`Destroy`):
    - 5 общих `ParticleSystem` (`CoreFlashPS`, `FireballPS`, `SparkPS`, `SmokePS`, `ShockRingPS`) на 3 общих материалах (`AdditiveGlow2D` glow/ring и `Sprites/Default` smoke) + процедурные текстуры.
    - Методы `EmitExplosion`, `EmitImpact`, `EmitMuzzle` с автоматическим урезанием числа частиц в режиме `Слабые устройства`.
    - Подключено в **`CombatSpellAndVfxController.cs`** (`SpawnExplosion` → GPU-пул + 2 световых луча `FlashSweep`), **`CombatService.cs`** (`SpawnImpactVfx` → направленные искры по нормали `-direction`, исправлена ошибка `hitNormal`, и `SpawnProjectile` → вспышка дула) и **`ShipDeathExplosionVfx.cs`** (взрыв гибели кораблей).
  - **Батчинг материалов щитов (`ShipShieldVisual.cs`)**: все щиты кораблей переведены на **1 общий материал** `SpaceMMO_EnergyShield2D` + `MaterialPropertyBlock` (вместо создания индивидуального `new Material` на каждый корабль).
  - **Новые настройки производительности (`GameSettingsService.cs`, `SettingsPanelView.cs`, `SpacePointLight2D.cs`)**:
    - В лимит FPS добавлен вариант **`30`** (`30 | 60 | 90 | 120 | 144`, индекс по умолчанию `3` = `120`).
    - Добавлен переключатель **VSync** (`Выкл` / `Вкл`, управляет `QualitySettings.vSyncCount`).
    - Добавлен пресет **Графика** (`Оригинал` / `Слабые устр.`): для слабых устройств выставляет `globalTextureMipmapLimit = 1`, `SpacePointLight2D.MaxEffectiveLights = 4`, отключает `renderPostProcessing` (Bloom) на основной камере и уменьшает плотность VFX.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Play Mode (`GameScene`): проверены `CombatGpuVfxPool` (`1` пул, `5` систем, `43` частицы на взрыв), переключение `LowEnd` (`mip=1`, `lights=4`, `camPP=False`) ↔ `Original` (`mip=0`, `lights=12`, `camPP=True`), `FPS=30` (`targetFrameRate=30`), `VSync=On` (`vSyncCount=1`), и общий `SpaceMMO_EnergyShield2D` на всех `127` компонентах `ShipShieldVisual` (в памяти редактора сохранились 126 старых `HideAndDontSave` материалов `EnergyShield2D_Instance` от предыдущего запуска до правки — уйдут после перезапуска Unity; новых ссылок на `EnergyShield2D_Instance` в коде нет).
  - Нажатие кнопок VSync/Графика/30 FPS в UI панели настроек вручную не прокликивалось (проверен программный слой `GameSettingsService`).

## Исправлены ошибки консоли (`_SpaceLightPos`, `[SpacePointLightUpdater]`, 3 предупреждения врагов) и добавлено сенсорное управление / Android в настройки
- Версия: v0.6.330-fix-light-array-errors-enemy-warnings-and-touch-android-settings
- Что сделано:
  - **Ошибки `Property (_SpaceLightPos/_SpaceLightColor) exceeds previous array size (16 vs 8)` (`SpacePointLight2D.cs`, `SpaceVolumetricSprite2D.shader`)**: глобальные массивы переименованы в **`_SpaceLightPos12[12]`** и **`_SpaceLightColor12[12]`** (точно под `MaxShaderLights = 12`) — ошибка уходит мгновенно без перезапуска Unity.
  - **Предупреждение `Some objects were not cleaned up: [SpacePointLightUpdater]` (`SpacePointLight2D.cs`)**: добавлен флаг `isQuitting` + `OnApplicationQuit()` / `OnDestroy()` и `HideFlags.HideAndDontSave`, чтобы апдейтер не оставался в сцене при выходе из Play Mode.
  - **3 предупреждения `EnemySpawner` о несовместимом оружии**: на `Enemy_LaserSniper`, `Enemy_EmpInterceptor` и `MiniBoss_CorsairCaptain` (в обеих копиях: `Assets/DataSO/Ships/**` и `Assets/Resources/Enemies/**`) выставлен `allowedWeaponMode: 0` (`Any`).
  - **Сенсорное управление / Android в настройках**:
    - **`SpaceCombatTextCatalog.cs` & `SettingsPanelView.cs`**: явные подписи кнопок (`Авто` / `ПК (мышь)` / `Сенсор (Android)`), расширены кнопки (`114 → 130`), в памятке добавлено описание управления для Android/сенсора (джойстик, тап, щипок двумя пальцами для зума).
    - **`CombatCameraController.cs`**: добавлен **зум щипком двумя пальцами** (`Touchscreen.current`) для Android и сенсорных экранов.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Живое профилирование в Play Mode: кадр ускорен с `29.66 ms` (`34 FPS`) до `9.62 ms` (`~104 FPS`)
- Версия: v0.6.329-profiled-cpu-optimization-3x-faster-frame
- Что нашли и исправили по реальному Unity Profiler (без гадания):
  - **`AutoPilotController.IsBlockedByAlliedStation()` (`15 × FindObjectsOfType/кадр`, `0.67 ms`)**: теперь использует готовый список `owner.ActiveAlliedBases` вместо сканирования всей сцены на каждого врага.
  - **`MinimapController` (`3.70 ms` спайк при `Render()`)**: отключены HDR, MSAA, тени и постобработка URP Bloom на `minimapCamera`, частота снижена до `5 Гц` (`0.20 с`).
  - **`CompanionDrone` (`0.99 → 0.52 ms`), `BaseDefenseBattery` (`0.97 → 0.20 ms`), `LootCollectorDrone` (`0.57 → 0.05 ms`)**: троттлинг поиска целей/лома `~4–4.5 Гц` со смещением по индексу, кэширование `TargetingController`.
  - **`SpacePointLightUpdater` (`calls = 2 → 1`)**: исправлен дубль синглтона (переживший `DontDestroyOnLoad` при сбросе флага в `InitOnLoad`).
  - **`EnsureHullDepthShadow` (`SpaceCombatSceneController_RuntimeLoop.cs`) + `EnemyWarpArrivalVfx.cs`**: устранены `new Material()` на каждый корабль/разлом/частицы при прилёте в сектор (общие `sharedHullShadowMaterial`, `sharedRiftMaterial + MaterialPropertyBlock`, `sharedArrivalParticleMaterial` + кэш `cachedHullShadows`).
  - **`CombatService.TriggerChainLightning`**: `Physics2D.OverlapCircleAll` + `new HashSet` заменены на статические non-alloc буферы.
- Реальные замеры Unity Profiler (до → после, Play Mode, `GameScene`):
  - Кадр: **`29.66 ms` → `9.62 ms` (~104 FPS, 3.1× быстрее)**
  - `SpaceCombatSceneController.Update()`: **`11.88 ms` → `1.91 ms` (6.2× быстрее)**
  - `FindObjectsOfType` в `Update()`: **`15` → `2` вызова**
  - `Physics2D.OverlapCircleAll`: **`32` → `2` вызова**
  - `GC.Alloc`: **`498` → `82` вызова/кадр**
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `errors: []`.
  - Замер выполнен в живом Play Mode через `ProfilerDriver` + `HierarchyFrameDataView`.

## Ускорение CPU: миникарта 10 Гц (вместо двойного рендера каждый кадр), чистый HUD цели и отсечение света мелких пуль
- Версия: v0.6.328-throttle-minimap-camera-and-clean-hud-and-pellet-lights
- Найдены главные оставшиеся причины падения FPS до 47:
  1. **`MinimapController` рендерил ВСЮ сцену второй камерой (`cullingMask = ~0`) каждый кадр** + каждый кадр двигал все UI-маркеры миникарты внутри основного Canvas, удваивая culling, сортировку и draw calls.
  2. **`CombatHudPresenter.UpdateTargetPanel`, `UpdateStatus` и `SetFillWidth`** каждый кадр пересобирали тексты цели/статуса и перезаписывали `sizeDelta` даже без изменений.
  3. **`ProjectileBehaviour`** держал живой `SpacePointLight2D` на каждой мелкой обычной пуле в толпе.
- Что сделано:
  - **`MinimapController.cs`**: `minimapCamera.enabled = false` + ручной `minimapCamera.Render()` и `UpdateMarkers()` раз в **`0.10 с` (10 Гц)** вместо каждого кадра.
  - **`CombatHudPresenter.cs`**: добавлен `SetTextIfChanged` в `UpdateTargetPanel` и `UpdateStatus`, `targetDistanceText` обновляется раз в `0.12 с`, `activeSelf`-проверка перед `SetActive`, ранний выход из `SetFillWidth` при изменении ширины `< 0.35 px`.
  - **`ProjectileBehaviour.cs`**: живой `SpacePointLight2D` оставлен для ярких снарядов (ЭМИ, ракеты, плазма, зелёные), а обычные мелкие пули освещают броню вспышками выстрела и попадания (`Flash`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Устранён главный тормоз CPU (падение FPS до 30 из-за HUD Обзора) и переделан спрайт «Веерного залпа»
- Версия: v0.6.327-fix-cpu-overview-rebuild-fps-and-arcane-barrage-darts
- Причина просадки FPS (подтверждена окном Statistics: `GPU 2.7 ms`, `CPU Main Thread 91.7% / 27.3 ms`):
  - Видеокарта почти простаивала; **главный поток CPU** съедала панель **Обзора** (`CombatHudPresenter.UpdateOverviewRows`), которая **каждый кадр** для всех 15–30 врагов вызывала `string.Format` → пересборку меша TMP, `MenuTheme.EnsureBorder`, `MenuTheme.ApplyTextStyle`, `SetFillWidth` и `SetActive`, перестраивая весь Canvas.
- Что сделано:
  - **HUD Обзора (`CombatHudPresenter.cs`)**:
    - Обновление `UpdateOverviewRows` переведено на троттлинг **`0.16 с` (~6 Гц)** с мгновенным обновлением при смене цели, числа врагов или фильтра.
    - Добавлен `SetTextIfChanged` для `levelText`, `experienceText`, `scoreText`, `waveText`, `overviewEventsBodyText` и `RootText` — TMP больше не перестраивается при неизменном тексте.
    - `MenuTheme.EnsureBorder` и `MenuTheme.ApplyTextStyle` вызываются только при реальной смене стиля/выбора/замка строки (`overviewRowVisualKey`), а `SetActive` — только при смене состояния.
  - **Кэш `CombatSpellAndVfxController` (`SpaceCombatSceneController_RuntimeLoop.cs`)**: убран повторный `GetComponent<CombatSpellAndVfxController>()` в каждом кадре через `EnsureSpellController()`.
  - **«Веерный залп» (`CombatSpellAndVfxController.cs`)**: вместо размытой растянутой точки `GetSoftSparkSprite()` добавлен процедурный **64×24 спрайт светящейся плазменной стрелы (`GetArcaneBoltSprite()`)** — острый бело-лавандовый сердечник, фиолетовый плазменный ореол, сужающийся хвост + аддитивный материал `SpaceFrontier/AdditiveGlow2D`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Иконки оружия Призрака/Плазмы, строгие рамки ячеек отсека и выравнивание баланса кораблей
- Версия: v0.6.326-ghost-weapon-icons-strict-bay-frames-and-ship-balance
- Что сделано:
  - **Иконки оружия (`Weapon_EmpBlaster.asset`, `PlazmaV1_WeaponData.asset`)**: у обоих было `icon: {fileID: 0}` (из-за чего слоты `1x2` у Призрака выглядели пустыми). Назначены реальные sub-sprite через Unity `AssetDatabase`: `Icon_ChainLightning_0` и `Icon_PlasmaCutter_0`.
  - **Строгие рамки отсека корабля (`ShipBayGridModel.cs`, `ShipBayGodOfWeaponsUI.cs`)**:
    - В `CanPlace(...)` оружие теперь обязано **целиком** помещаться в бирюзовые орудийные ячейки с прицелом (`!allInWeaponZone` → запрет), а обычные модули — **только** в тёмные ячейки (`touchesWeaponZone` → запрет).
    - В `RebuildCellPulseFlags()` при перетаскивании модуля больше не подсвечиваются бирюзовые орудийные клетки (`!bay.WeaponZone[idx]`).
  - **Выровнен баланс стартовых кораблей без перекосов (`Weapon_*.asset`, `Ship_Ghost.asset`, `EnemySpawner.cs`)**:
    - `Weapon_EmpBlaster` (Призрак ×2): `58 / 0.78` → **`84 / 0.62`** (`148 → 270 DPS`), броня Призрака `4200 → 5100`.
    - `Weapon_LaserBlue` (Эксия ×2): `56 / 0.62` → **`76 / 0.56`** (`180 → 272 DPS`).
    - `Missile` (Эгида ×3): `88 / 0.58` → **`66 / 0.66`** (`456 → 300 DPS`, убран 3-кратный перекос над остальными лёгкими).
    - `Weapon_LaserGreen` (Центурион ×2): `48 / 0.56` → **`82 / 0.50`** (`172 → 328 DPS`).
    - `EnemyDamageCurveMultiplier`: `0.88 → 0.82` для ровного темпа в 1–2 секторах.
- Проверка:
  - В Unity подтверждены реальные иконки: `EMP_SET=Icon_ChainLightning_0`, `PL_SET=Icon_PlasmaCutter_0`.
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `errors: []`.

## Объединены папки `Assets/Sprites` и `Assets/Art` с сохранением всех GUID
- Версия: v0.6.325-merge-sprites-into-art-preserve-guids
- Что сделано:
  - Через `AssetDatabase.MoveAsset` внутри Unity все файлы перенесены в единую структуру **`Assets/Art/`** без потери `.meta`/GUID:
    - `Assets/Art/Ships/` (16 файлов: `Art/Ship/` включая `Boss/` + `Sprites/Ships/`)
    - `Assets/Art/Weapons/` (14 файлов: `Art/Weapons/` + `Sprites/Weapons/` + `Weapons.png`)
    - `Assets/Art/Bullets/` (2 файла)
    - `Assets/Art/UI/` (5 файлов)
    - `Assets/Art/Generated/` (7 файлов)
    - `Assets/Art/Bases/` (`SpaceStation.png` добавлен к существующим базам, итого 5 файлов)
    - `Assets/Art/Other/` (`shield.png` добавлен, итого 17 файлов)
  - Удалены пустые `Assets/Sprites/` (включая `Creatures/`) и `Assets/Art/Ship/`.
  - Обновлена константа `ShieldSpritePath` в `EnemyBasePrefabBuilder.cs` (`Assets/Sprites/Shield.png` → `Assets/Art/Other/shield.png`).
- Проверка:
  - `AssetDatabase.MoveAsset`: `ERRORS=0`; удалены 6 временных пустых папок.
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `errors: 0`, `warnings: 0`.

## Исправлена «Защита станции» (автопилот + захват + понятный статус) и сбалансирована живучесть на старте
- Версия: v0.6.324-fix-station-defense-capture-autopilot-and-starter-balance
- Что сделано:
  - **Почему не шёл захват на живом/уничтоженном событии (`SectorObjectiveController.cs`, `AlliedRepairBase.cs`)**:
    - Если враги успевали уничтожить союзную станцию (`IsAlive == false`), `defensePlayerInside` тихо оставался `false`, а экран и HUD бесконечно показывали `0% | ВОЙДИТЕ В ЗОНУ ОБОРОНЫ | осталось 30,0 сек`. Теперь при гибели станции событие корректно завершается (`alliedDefenseFailed = true`, `IsObjectiveCompleted = true`, зона гаснет, понятный статус «станция уничтожена»).
    - В `Tick(deltaTime, livePlayerTransform)` передаётся живой `player.Transform` (защита от устаревшей ссылки).
    - `EnsureDefenseEventTuning()` делает зону видимой на экране (`defenseZoneRadius 18 → 9.5`), чуть динамичнее (`crewRescueDuration 30 → 20 сек`) и укрепляет саму станцию события (минимум `1800 / 1400 / 2400`), чтобы её не сносили до прилёта игрока.
    - В статусе HUD добавлена дистанция до зелёной зоны (`войдите в зелёную зону (X м)` / `эвакуация идёт`).
  - **Автопилот при замочке на «Защиту станции» (`SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - В `ActiveEventTargetTransform` добавлена цель `sectorObjectiveController.ActiveObjectiveTransform` (раньше учитывались только конвой и спецсобытия).
    - При активной замочке на `AlliedDefense` автопилот летит прямо к станции, кружит внутри её зелёной зоны (`~0.56 × radius`) и одновременно отстреливает врагов.
  - **Баланс регенерации и урона врагов на старте (`PlayerStats.cs`, `EnemySpawner.cs`)**:
    - Пассивный реген возвращён с «бессмертных» значений к ощутимому, но честному уровню:
      - Щит: `26/с + 0.65%/с` → **`11/с + 0.16%/с`**
      - Броня: `24/с + 0.22%/с` → **`5.5/с + 0.05%/с`**
      - Корпус: `6.5/с + 0.08%/с` → **`1.2/с`** (без процентного пола — корпус остаётся последним рубежом).
    - Множитель урона врагов `EnemyDamageCurveMultiplier`: `0.7 → 0.88`, чтобы начальные локации давали живое напряжение без ваншотов.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Исправлен слой оружия под корпусом кораблей + максимально плавная камера при автонаведении в орде
- Версия: v0.6.323-fix-weapon-sorting-above-hull-and-smooth-camera-assist
- Что сделано:
  - **Слои оружия и двигателей врагов (`EnemySpawner.cs`)**: вместо слепого сдвига `+= boost` (из-за которого префабы оружия с `sortingOrder = 0` поднимались до `6` и оказывались ПОД корпусом `11`) введена строгая раскладка по ролям: станции `<= 4` < двигатели/тень `6` < корпус `7` < тень оружия `8` < оружие/турели `9` < щит/аура `10` < снаряды `14`.
  - **Слой прикрепляемого оружия (`SpaceCombatSceneController_VisualHelpers.cs`)**: при установке `WeaponVisualInstance` порядок отрисовки всегда принудительно выставляется минимум на `bodyOrder + 2` (а `WeaponShadow` — на `bodyOrder + 1`).
  - **Слои игрока (`PlayerShipController.cs`)**: оружие поднято `11 → 12`, щит/аура `12 → 13`, чтобы `WeaponShadow` (`11`) не спорил по глубине с корпусом (`10`).
  - **Плавность камеры при ассисте цели (`CombatCameraController.cs`)**:
    - Вектор сдвига к цели `smoothedCombatLookAhead` теперь сглаживается отдельно через **`Vector3.SmoothDamp`** (`smoothTime ≈ 0.63 с`, лимит скорости `≈ 3.1 ед/с`) вместо мгновенного скачка при переключении между врагами.
    - Враги вплотную к кораблю (`<= 2.0` ед., например рой камикадзе-дронов) игнорируются в смещении камеры, влияние плавно нарастает до `6.5` ед. через `SmoothStep`.
    - Убран резкий рывок общей скорости камеры при появлении цели; смещение сбрасывается в `SnapToTarget()` и `ResetCamera()`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Оптимизация динамического света в бою (убраны `pow`/`sqrt`/`[unroll]` из цикла шейдера + раннее отсечение)
- Версия: v0.6.322-optimize-dynamic-lighting-shader-and-culling
- Что сделано:
  - **Шейдер (`SpaceVolumetricSprite2D.shader`)**:
    - Заменён `[unroll] for (li < 16)` на динамический `[loop] for (li < lightCount)` — не тратит время на пустые итерации.
    - Упакованы `.z = 1/radius`, `.w = radius²` на CPU: ранний `if (distSq >= radSq) continue;` отсекает дальние огни до `sqrt`.
    - Из цикла полностью убраны дорогие `pow()`, `length()` и `smoothstep()` — заменены на быстрые умножения (`u * u * (0.4 + 0.6 * u)`, `lNdotL * lNdotL`, `s^16` через 4 умножения, `saturate(dist * 0.74)`).
  - **Пул света (`SpacePointLight2D.cs`)**: активный лимит источников снижен `16 → 12` (массив в шейдере оставлен `[16]` для совместимости), добавлено кэширование `Camera.main` и ранний `distSq`-фильтр без `Mathf.Sqrt` для далёких снарядов.
  - **Взрывы (`ShipDeathExplosionVfx.cs`, `CombatSpellAndVfxController.cs`)**: при массовых убийствах орды взрыв теперь запускает **2 встречных диагональных `FlashSweep`** вместо 4 (и убран лишний дублирующий `Flash` в центре заклинания).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `errors: []`, `warnings: []`.

## Единый принцип «скользящего» света (как в варпе) для всех объектов, снарядов, лучей и взрывов
- Версия: v0.6.321-warp-style-sweeping-glint-lighting-worldwide
- Что сделано:
  - **Система света (`SpacePointLight2D.cs`)**:
    - Добавлен zero-allocation метод **`FlashSweep(startPos, endPos, ...)`** в общем пуле из 24 вспышек — свет пробегает от `start` к `end` с острой колоколообразной огибающей (`sin²(π·t)`), без единого выделения памяти.
    - Добавлена опциональная мерцающая модуляция (`pulseSpeed`, `pulseAmount`, `pulsePhase`) прямо при загрузке в шейдер.
    - Добавлен компонент **`SpaceLightSweeper2D`** (режимы `Orbit` и `LinearRail`) — превращает статичные огни порталов, станций и доков в движущиеся скользящие блики.
  - **Шейдер объёма (`SpaceVolumetricSprite2D.shader`)**: динамический свет переведён под характер варп-бликов — более острый скользящий угол (`z = max(0.45, radius * 0.065)`), сильнее контраст освещённой/теневой стороны (`pow(lNdotL, 2.15)`), выразительнее блик по граням брони (`lSpec * 1.45`, `dynSpec * 0.68`) и чуть меньше плоская заливка (`dynDiffuse * 0.78`), при сохранённом `centerDamp`.
  - **Станция (`AlliedRepairBase.cs`)**: гигантское статичное зелёное пятно (`1.05`, радиус `26`) заменено на **2 орбитальных скользящих изумрудных луча** по периметру (`r = 3.9`, `1.15/0.92`, радиус `10.5/9.5`).
  - **Док (`ShipDock.cs`)**: боковые огни бухты стали **скользящими рельсовыми прожекторами** вдоль стен (`DockBayRim_L/R`, `0.88`, радиус `8.2`), а 4 угловых янтарных маяка получили асинхронную волновую пульсацию (`0.68`, `pulseDepth 0.72`).
  - **Портал / червоточина (`SpaceCombatSceneController_WorldSetup.cs`)**: заменены на **2 орбитальных блика** по внешнему кольцу врат (`r = 3.25`, `0.92/0.78`, радиус `8.5/8.0`).
  - **Лучи, молнии, выстрелы и попадания (`CombatService.cs`)**: лучи и тесла-молнии теперь запускают **пробегающий `FlashSweep`** от дула до цели + чёткую вспышку попадания; заострены вспышки выстрела (`1.25`, радиус `4.8`) и попаданий (`1.35`, радиус `5.6`).
  - **Снаряды (`ProjectileBehaviour.cs`)**: усилены скользящие блики летящих снарядов (`ЭМИ 1.35`, `ракеты 1.30`, `плазма 1.35`, `зелёные 1.08`, `обычные 0.95`) + живое мерцание и более резкий финал попадания (`1.85 / 1.18`).
  - **Взрывы и волна ремонта (`ShipDeathExplosionVfx.cs`, `CombatSpellAndVfxController.cs`, `SpaceCombatSceneController_ShipAbilities.cs`)**: взрывы теперь выпускают **радиальные `FlashSweep`-волны** наружу по броне соседних кораблей (вместо широкого статичного пятна), волна лечения бежит двумя встречными световыми всплесками по кольцу.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Убрано белое пятно по центру корабля над порталом и доком (боковая подсветка)
- Версия: v0.6.320-portal-dock-rim-lights-no-center-hotspot
- Что сделано:
  - **Док (`ShipDock.cs`)**: убран центральный источник света `DockCorePointLight` (`0.85`, радиус `14`) под днищем корабля, который бил прямо вверх через крышу; вместо него поставлены две мягкие боковые лампы по стенкам бухты (`DockBayRim_L` / `DockBayRim_R`, `0.34`, радиус `7.5`). Ослаблены угловые янтарные маяки `DockAmberLight_NW..SE` (`0.65 / 10 → 0.42 / 8.5`).
  - **Портал (`SpaceCombatSceneController_WorldSetup.cs`)**: центральный `PortalCorePointLight` (`0.45`, радиус `9`) заменён на два боковых источника по внешнему кольцу врат (`PortalRimLight_L` / `PortalRimLight_R` на `±3.1, 0`, `0.30`, радиус `7.5`), приглушён `PortalCoreGlow` (`alpha 0.42 → 0.24`, диаметр `5.8 → 5.4`). `ApplyGateVisualStyle` теперь перекрашивает все дочерние `SpacePointLight2D` (для фиолетовых червоточин).
  - **Шейдер рельефа (`SpaceVolumetricSprite2D.shader`)**: добавлено затухание ложного «зенитного» блика `centerDamp = lerp(0.16, 1.0, smoothstep(0.0, 1.35, dist))` для источников прямо под центром корпуса (`dxy ≈ 0`): спекуляр умножается на `centerDamp`, диффуз — на `lerp(0.35, 1.0, centerDamp)`, при этом боковые переливы по бортам остались чёткими.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Рестарт после смерти в домашний сектор, усиленная регенерация и больше разнообразных врагов / камикадзе
- Версия: v0.6.319-retry-home-sector-regen-boost-enemy-archetypes-kamikaze
- Что сделано:
  - **Кнопка «Заново / Продолжить» после смерти всегда стартует с домашнего сектора (`SectorMapController.cs`, `EncounterFlowController.cs`)**: в `Initialize` добавлен параметр `forceRegenerate` (при `StartRun()` передаётся `true`), чтобы карта заново генерировалась и сбрасывала игрока в `isHome`, а не возрождала в том же боевом секторе.
  - **Повышена выживаемость в начале забега (`PlayerStats.cs`)**: базовый реген увеличен (`Щит 12→26/с`, `Броня 14→24/с`, `Корпус 3.5→6.5/с`) + добавлен процентный пол (`0.65%/с` щита, `0.22%/с` брони, `0.08%/с` корпуса), чтобы крупные корабли тоже ощутимо восстанавливались.
  - **Больше разных врагов и камикадзе (`EnemySpawner.cs`, `SpaceCombatSceneController_SectorSpawning.cs`)**:
    - Шанс камикадзе-дронов поднят `0.35 → 0.58`, и лёгкие рейдеры теперь тоже могут спавниться камикадзе (`28%`).
    - Для обычных врагов добавлены **3 тактических архетипа**: *Агрессивный фланкер* (быстрая тесная орбита + стрейфы), *Снайпер-артиллерия* (держит дальний край, тяжёлые залпы), *Подавитель* (частый огонь).
    - В `ResolveSectorPatrolShipData` доля разнообразных врагов из `Resources/Enemies` увеличена с `50%` до `~67%` со случайным выбором.
    - Шанс элитных врагов поднят `0.12 → 0.16`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Динамическое освещение кораблей (16 источников) от всех снарядов, залпов, лучей и попаданий
- Версия: v0.6.318-dynamic-16-lights-projectiles-beams-muzzles-impacts
- Что сделано:
  - **Расширен лимит динамических источников света `8 → 16`** (`SpaceVolumetricSprite2D.shader`, `SpacePointLight2D.cs`), чтобы снаряды, залпы, лучи, взрывы, станции и порталы одновременно подсвечивали рельеф брони всех кораблей.
  - **Zero-allocation пул вспышек `SpacePointLight2D.Flash(...)`** (24 слота без `new GameObject`/`Destroy`, плавное квадратичное затухание).
  - **Подсветка от летящих снарядов (`ProjectileBehaviour.cs`)**: каждый снаряд/ракета несёт свой цветной `SpacePointLight2D` (переиспользуется через пул) — ракеты/торпеды оранжево-золотой, плазма бирюзовый, ЭМИ фиолетово-синий, зелёные лазеры/снаряды зелёный, вражеские кинетические красно-оранжевый; при попадании/взрыве срабатывает вспышка.
  - **Вспышки залпов, попаданий и лучей (`CombatService.cs`)**: добавлены цветные `SpacePointLight2D.Flash(...)` в точках выстрела (освещает броню стреляющего корабля), попаданиях `SpawnImpactVfx` и на обоих концах лучей/молний.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Устранён краш Unity (tessTesselate / OutputPolymesh в PolygonCollider2D) + утечки Material/Mesh
- Версия: v0.6.317-fix-unity-tesstesselate-crash-delaunay-and-leaks
- Что сделано:
  - **Найдена точная причина краша по стеку `Crash_2026-12-26_152923302`**: `Access Violation (0xC0000005)` внутри Unity `Unity.dll` → `PhysicsManager2D::SyncTransforms` → `Collider2D::RecreateCollider` → `PolygonCollider2D::PreparePolygonShapes` → **`tessTesselate` → `OutputPolymesh`**.
  - **Фикс во всех 17 префабах кораблей (`Assets/Prefabs/Ships/**/*.prefab`)**: у всех кораблей (включая `Boss_Prefab` со 192 вершинами, `Titan_Prefab` со 101, `Aegis_Prefab` с 89 и др.) был включён **`m_UseDelaunayMesh: 1`**, запускавший багованный C++ триангулятор `tessTesselate`. Переключено на **`m_UseDelaunayMesh: 0`** — форма хитбоксов сохранена полностью, краш-ветка отключена.
  - **`RingPulseVfx2D` (`SpaceCombatSceneController_ShipAbilities.cs`)**: общий кэшируемый `cachedDiscMesh` и `cachedDefaultShader` (вместо создания нового `Mesh` на каждую сферу опыта) + `OnDestroy()` для освобождения `mat`/`fillMat`.
  - **`SectorSpecialEventController.cs`**: закэшированы `cachedVaultMat`, `cachedZoneRingMat`, `cachedHackArcMat` (раньше на каждый тайник утекали 3 материала `HideAndDontSave`).
  - **`FloatingTextService.cs`**: добавлен `OnDestroy()` для очистки `sharedOutlineMaterial` и сброса `instance`.
  - **`SpaceCombatSceneController_RuntimeLoop.cs`**: добавлен лимит `lvSafety < 10` в цикл `while (player.Experience >= player.ExperienceToNext ...)`.
- Проверка:
  - Подтверждено отсутствие `m_UseDelaunayMesh: 1` во всех префабах `Assets/Prefabs`.
  - Unity Editor перезапускался после краша (`EDITOR_NOT_RUNNING`), финальный `unity recompile` выполнится сразу после запуска редактора.

## Сферы опыта в стиле полупрозрачных светящихся желешек
- Версия: v0.6.316-xp-orbs-translucent-jelly-spheres
- Что сделано:
  - **Сферы-желешки (`XpOrbPickupBehaviour.cs`)**: переработана процедурная 64×64 текстура 3D-шара — полупрозрачное тело (`alpha ~ 0.56`), более яркий светящийся желейный ободок по Френелю, яркая внутренняя «жемчужина», нижний каустический блик и чёткий мокрый глянцевый отблеск + лёгкое упругое желе-покачивание (`squish`) по X/Y в `Update()`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Пробегающие блики звёзд на корпусе при варпе и стрельба автопилота в сопровождении конвоя
- Версия: v0.6.315-warp-sweeping-star-glints-convoy-escort-fire
- Что сделано:
  - **Живые пролетающие блики звёзд при варпе (`SectorWarpController.cs`)**:
    - Статичное светлое пятно `WarpTunnelHullLight` в центре корабля заменено на **3 динамических источника `SpacePointLight2D`** (ледяной циан, сапфировый синий, тёплый бело-золотой), пролетающих вдоль корпуса с носа к корме со случайными боковыми смещениями и скоростями — каждый даёт короткий скользящий блик по нормалям брони и исчезает.
  - **Стрельба автопилота во время сопровождения конвоя (`SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - Убран ранний `return;` до выбора вражеской цели при орбитировании конвоя: теперь вызывается `autoPilotController?.UpdateTarget(activePlayer)`, и если цель в зоне поражения (`<= weaponRange * 1.05`), корпус не разворачивается принудительно по траектории, позволяя турелям и курсовому оружию свободно вести огонь.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Автопилот больше не зацикливается на далёких целях вне радиуса стрельбы
- Версия: v0.6.314-autopilot-prefer-in-range-targets
- Что сделано:
  - **Приоритет целей в радиусе огня (`AutoPilotController.cs`, `TargetingController.cs`)**:
    - Открыт `internal bool IsTargetInsideWeaponEnvelope(Transform)`.
    - Если текущая цель **вне радиуса оружия**, а рядом есть враг **в зоне поражения** — автопилот переключается почти сразу (cooldown `0.35с` вместо ожидания `1.6с` и строгого порога `< 55%` дистанции).
    - Внутри `TrySelectNearestHostile` цели в зоне огня получают бонус `×0.80` к эффективной `distanceSqr`.
    - Снижен штраф за союзную станцию на линии (`4.5× → 1.45×` по `distanceSqr`), чтобы автопилот не игнорировал ближнего врага и не улетал за далёким.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Жёсткий snap камеры при варпе (фикс смещения) и случайная кротовая нора с космической червоточиной
- Версия: v0.6.313-warp-camera-snap-sync-random-wormhole-vortex
- Что сделано:
  - **Исправлены камера и смещение корабля после варпа (`CombatCameraController.cs`, `SectorWarpController.cs`, `EncounterFlowController.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - В `CombatCameraController` добавлены `ForceWarpCameraLock` и `SnapToTarget()`: во время всего перелёта (независимо от скорости) камера намертво центрируется на корабле без `lookAhead`/тряски/лага.
    - В `SectorWarpController` синхронизируется `Rigidbody2D.position` вместе с `Transform.position`, а после прибытия и завершения callback (`StartRun(false)` / док / нора) вызывается `SnapToTarget()`.
    - В `EncounterFlowController.OnSectorNodeSelected` исправлен баг с устаревшим `node`: после входа в нору перелёт теперь идёт к фактическому `sectorMapController.CurrentNode`, а не к старой точке входа.
    - В `TrySnapPlayerToCurrentSector()` сбрасываются `Rigidbody2D`, `movementService.ResetState()` и камера мгновенно привязывается к центру корабля.
  - **Случайная кротовая нора и визуальная червоточина (`SectorMapController.cs`, `EncounterFlowController.cs`, `SectorMapPresenter.cs`, `SpaceCombatSceneController_WorldSetup.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - Нора теперь переносит в **случайный** непосещённый сектор (предпочитая узлы впереди по карте).
    - В секторе-норе на фоне крутится большая **фиолетово-розовая спиральная червоточина** (`WormholeBackdropVortex`, `sortingOrder = -2`), а после зачистки выходной портал перекрашивается в **яркий пурпурный** (`1.26×`) с подсказкой *«Кротовая нора открыта! Подлетите для случайного прыжка.»*.
    - Вход в зачищенный портал норы сразу запускает случайный прыжок (`TryJumpRandomWormhole()`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Размытая тёмная подложка + плотная обводка шрифта на полосках HUD и цифрах урона
- Версия: v0.6.312-hud-bar-soft-backdrop-outline-damage-number-outline
- Что сделано:
  - **Мягкая размытая тёмная подложка + обводка и тень на всех полосках (`CombatHudPresenter.cs`)**:
    - В `ApplyBarValueReadability` добавлен процедурный мягкий полупрозрачный пилл `ValueSoftBg` строго позади цифр (на полосках Щита, Брони, Корпуса, Опыта и полосках цели).
    - Для Брони усилены контраст подложки (`alpha = 0.58`), обводка (`0.30`) и тень (`0.96`).
  - **Чёткая обводка всплывающих цифр урона (`FloatingTextService.cs`)**:
    - Все пуловые `TextMeshPro`-цифры урона используют общий материал с SDF-обводкой (`outlineWidth = 0.24`, тёмный фон `(0.02, 0.03, 0.06, 0.98)`), чтобы не сливаться со вспышками и щитами.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Читаемый текст на полоске брони и по-настоящему бирюзовые 3D-шары опыта разного размера
- Версия: v0.6.311-armor-bar-contrast-alpha-3d-turquoise-xp-orbs-sized
- Что сделано:
  - **Читаемость цифр на полоске брони (`CombatHudPresenter.cs`)**:
    - Цвет полоски брони чуть углублён в насыщенный янтарно-золотой `(0.84, 0.56, 0.08)` (у игрока, цели и строк обзора).
    - Добавлен `ApplyArmorBarValueReadability` для `playerArmorValueText` и `targetArmorValueText`: плотная тёмная обводка (`outlineWidth = 0.30`) + чёткая тень `Shadow`. Цифры отлично читаются и на полной, и на пустой полоске.
  - **По-настоящему бирюзовые/голубые 3D-сферы опыта разного размера (`XpOrbPickupBehaviour.cs`)**:
    - Причина белизны устранена окончательно: аддитивный шейдер `PlasmaSphere3D` в сумме с фиолетово-синим фоном и ореолом выбивал каналы выше `1.0` и обесцвечивался в белый через ACES. Заменено на **обычный alpha-blended (`Sprites/Default`) процедурный 64×64 3D-шар с расчётом освещения по нормалям сферы** (глубокий тёмно-бирюзовый край, насыщенное голубое тело, чёткий блик и слабый чисто-циановый ореол без красного канала).
    - Размеры теперь заметно различаются по редкости врага и количеству опыта: `SmallXp = 0.30`, `MediumXp = 0.46`, `EliteXp = 0.68` (+ надбавка от `xp` до `+0.20`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Ровные снаряды, компактные бирюзовые 3D-шары опыта с анимацией, пробитие брони и цвет цифр, охрана тайников, больше патруля, обзор карты [M]
- Версия: v0.6.310-proj-orientation-cyan-xp-orbs-armor-pen-cache-guards-map-m
- Что сделано:
  - **Исправлены снаряды, летящие боком (16 `WeaponDataSO` в `Assets/DataSO/Weapons` и `Assets/Resources/Weapons`)**: у всех вертикальных спрайтов (`HeavyTorpedo_0 16×50`, `SwarmMissile_0 10×34`, `PulseNeedle_0 16×48`, `PlasmaBolt_0 32×64`, `RailSlug_0 16×64`) стоял ошибочный `projectileRotationOffset = 90`, поворачивавший их набок. Исправлено на `0`.
  - **Сферы опыта уменьшены, стали бирюзово-голубыми и получили приятную анимацию (`XpOrbPickupBehaviour.cs`)**:
    - Убран пересвет (`PlasmaSphere3D` `_Intensity 1.88..2.30 → 0.84..1.02`, ореол `alpha 0.28..0.38`), уменьшен размер (`scale 0.28..0.44`, ореол `1.55..1.85`) — вместо огромных белых пятен теперь аккуратные голубые/бирюзовые 3D-шары.
    - Анимация появления (дуга + пружинистый масштаб), плавный спиральный магнитный притяг, при подборе — короткая вспышка, сжатие и расходящееся кольцо `RingPulseVfx2D`.
  - **Пробитие брони по профилю оружия + цвет цифр и полоски брони (`DamageContracts.cs`, `SpaceCombatSceneController_Lifecycle.cs`, `ShipDamageReceiver.cs`, `PlayerShipController.cs`, `CombatHudPresenter.cs`)**:
    - Оружия теперь реально используют `damageProfile` (`AntiShield` → `+18%` по щитам и ~12% утечки; `Railgun`/`Missile`/`AntiHull` → `+18%` по броне и до `42%` пробития в броню сквозь активный щит). Корпус по-прежнему защищён до обнуления щита и брони.
    - Цифры урона окрашены по слою: **Щит — голубые**, **Броня — жёлто-янтарные**, **Корпус — красные** (при одновременном ударе по щиту и броне выводятся две смещённые цифры!). Криты тоже красятся по основному слою.
    - Полоски брони (игрока, цели и строк обзора) перекрашены из серого в **жёлто-янтарный** `(0.96, 0.76, 0.18)` в тон цифрам урона по броне.
  - **Больше патруля и роевых атак (`SpaceCombatSceneController_SectorSpawning.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - `InitialSectorPatrolEnemies: 26 → 38`, `MaxSectorPatrolEnemies: 46 → 64`.
    - `TickHiveMindRaiders`: интервал `13..18с → 10..15с`, порог `12 → 20` живых врагов, отряд `3..4`.
  - **Охрана тайников с вызовом подкрепления (`SectorSpecialEventController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`)**:
    - У каждого тайника сразу появляется патрульная охрана (3–4 корабля, 1 элитный).
    - Когда охранник теряет `≥28%` суммарного HP или погибает, выжившие вызывают варп-подкрепление (до 3 волн, перезарядка `14с`).
  - **Обзор карты секторов на `[M]` и кнопкой HUD (`SectorMapPresenter.cs`, `EncounterFlowController.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`, `SpaceCombatSceneController_UI.cs`)**:
    - Добавлен режим просмотра `ShowReadOnly` (без перелёта, с предпросмотром маршрутов при наведении; закрывается на `[M]`, `Esc` или кнопку «ЗАКРЫТЬ»).
    - Добавлена кнопка **`КАРТА [M]`** под кнопкой `МЕНЮ` в левом верхнем углу.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Реальный цвет и прозрачность рамок (UIRectBorder), очевидный замок с ценой и ростом экономики, голубые 3D-шары опыта
- Версия: v0.6.309-uirectborder-color-fix-padlock-economy-3d-cyan-xp-orbs
- Что сделано:
  - **Найдена и исправлена корневая причина белых рамок во всём UI (`UIRectBorder.cs`)**: в `OnPopulateMesh` вершины были жёстко зашиты в `new Color32(255, 255, 255, 255)`, из-за чего `Graphic.color` (и его альфа!) игнорировался — даже закрытые клетки отсека и бирюзовые прицелы рисовали ярко-белую рамку. Возвращено `Color32 c = color;`.
  - **Успокоены рамки закрытых клеток (`ShipBayGodOfWeaponsUI.cs`)**: закрытые клетки теперь действительно едва заметны (`alpha 0.14` для дальних, `0.22` для граничных, тонкая линия `0.8..0.9px`), а активная зона с оружием снова чётко светится бирюзовым.
  - **Очевидная кнопка «Замок» + экономика от редкости и сектора (`ShipBayGodOfWeaponsUI.cs`)**:
    - Вместо непонятной `☆/★` нарисована чёткая процедурная иконка **замочка** (открытый серый / закрытый золотой) с видимой **ценой в ломе** под ним (`ОК` при активной заморозке) и подробной подсказкой при наведении (окно расширено до `1126×674`).
    - Цены **покупки, замка, обновления (`ОБНОВИТЬ`) и открытия клеток** теперь растут вместе с прогрессом (`+14%` за каждый пройденный сектор) и **редкостью предмета** (`Common ×1.0`, `Uncommon ×1.22`, `Rare ×1.45`, `Epic ×1.95`, `Prototype ×2.55`; для модулей — сглаженный коэффициент; цена замка ≈ `28%` от стоимости предмета).
    - В карточках магазина и в шапке добавлены редкость и номер текущего сектора; цена на кнопке `ОБНОВИТЬ` и граничных клетках обновляется динамически.
  - **Анимированные голубые 3D-шары опыта (`XpOrbPickupBehaviour.cs`)**: плоский фиолетовый ромб заменён на светящуюся 3D-сферу с шейдером `SpaceFrontier/PlasmaSphere3D` (небесно-голубое ядро, яркий циановый ореол `CombatGlowUtility.AddGlow`, внутреннее 3D-вращение плазмы и мягкая пульсация; `MagnetSurge` — фиолетовая, `NanoRepair` — изумрудная). Материалы кэшируются статически без утечек.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Защита строго Щит→Броня→Корпус, живые пушки из отсека на корабле, заморозка предложения и буфер переноса, агрессивные враги и рой, прочнее станции, хил дронов
- Версия: v0.6.308-eve-shield-armor-hull-live-weapons-offer-lock-buffer-hive-mind
- Что сделано:
  - **Строгий порядок защиты как в EVE (`DamageContracts.cs`)**: весь входящий урон теперь сначала полностью поглощается **Щитом**, избыток уходит в **Броню**, и только после обнуления обоих — в **Корпус**. Корпус больше не пробивается при почти полных щите и броне.
  - **Оружие из отсека сразу появляется на корабле и стреляет (`PlayerShipController.cs`, `ShipBayGodOfWeaponsUI.cs`)**: добавлен `SyncWeaponsFromBay()`, который расширяет точки крепления, пересобирает `RuntimeWeapons`, вызывает `RefreshWeaponVisuals` и `RefreshInstalledModuleBonuses()`.
  - **Отсек: сверхспокойные закрытые клетки, авто-обновление магазина, замок и буфер переноса (`ShipBayGodOfWeaponsUI.cs`)**:
    - Закрытые клетки и их рамки сделаны значительно прозрачнее (`fill alpha 0.20..0.34`, `border alpha 0.12..0.22`, `+` `0.06..0.09`).
    - Магазин автоматически обновляется при влёте в новый сектор.
    - Добавлена кнопка **`☆/★` (10 лома)** на карточках предложений — сохраняет 1 выбранный предмет при обновлении и перелётах.
    - Окно увеличено до `1100×674`, снизу под сеткой добавлен **4-слотовый `БУФЕР ПЕРЕНОСА`** для временной парковки и поворота предметов.
  - **Лечащая аура для дронов (`SpaceCombatSceneController_ShipAbilities.cs`)**: лечение дронов увеличено (`min 28%` щита, `24%` брони, `20%` корпуса за импульс).
  - **Прочнее вражеские станции (`EnemyBaseLair.cs`)**: щит, броня и корпус станций увеличены в **`2.4×`**.
  - **Динамика боя и рой (`SpaceCombatSceneController_SectorSpawning.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`, `EnemySpawner.cs`)**:
    - `SectorPatrolAggroRadius: 28 → 999` (по 1 охраннику остаётся у каждой базы с радиусом `26`, остальные сразу охотятся на игрока).
    - Добавлен периодический спавн `TickHiveMindRaiders`: каждые `13..18с` (если врагов `< 12` и есть живые базы) рядом с игроком (`15..20м`) телепортируются 2–3 агрессивных рейдера.
    - Скорость врагов повышена на **`+18%`**, пауза между залпами снижена на **`10%`**.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Фикс скачков тональности звука Ремонта, ускорение кораблей игрока (особенно лёгких и средних), новый дрон-сборщик с лучом и уходом в ангар
- Версия: v0.6.307-repair-sfx-isolated-player-speeds-collector-drone-beam-hangar
- Что сделано:
  - **Причина скачков высоты звука Ремонта устранена (`CombatJuiceAudio.cs`)**: все звуки (попадания, криты, взрывы, навыки) использовали один общий `AudioSource`, и каждый `PlayHit`/`PlayCrit`/`PlayExplosion` менял `pitch` прямо во время звучания длинного звука навыка. Выделен отдельный `skillSource` с фиксированным `pitch = 1.0` для навыков и повышения уровня.
  - **Повышена скорость и разгон всех кораблей игрока (`Assets/DataSO/Ships/**`)**:
    - Лёгкие (`Aegis`, `AeXia`, `Ghost`): `+24..28%` к скорости, `+26..32%` к ускорению (`Ghost`: `12.75→15.81`, `Aegis`: `8.5→10.88`, `AeXia`: `11.5→14.49`).
    - Средние (`Centurion`, `Valkyrie/Summoner`): `+28%` к скорости, `+30%` к ускорению (`Valkyrie`: `8.25→10.56`, `Centurion`: `7.62→9.75`).
    - Эсминцы/тяжёлые/дредноуты (`Archon`, `Titan`, `Tempest`, `Leviathan`): `+12..18%` к скорости, `+16..22%` к ускорению.
  - **Дрон-сборщик (`LootCollectorDrone.cs`, `SectorWarpController.cs`)**:
    - Убрано дёрганье: движение переведено на `Vector3.SmoothDamp` + плавный `RotateTowards`.
    - Добавлен `RecallToHangar(bool)` — во время варпа между секторами сборщик уходит в ангар наравне с боевыми дронами.
    - Новый процедурный визуал `64×64` (тёмный корпус с янтарной отделкой, две передние магнитные клешни, бирюзовое ядро и дюза).
    - Добавлен анимированный **магнитный луч захвата** (`TractorBeam`), притягивающий лом.
- Проверка:
  - `unity command script run` (`BoostPlayerShipSpeeds.Run`): `diagnostics: []`, все 9 кораблей обновлены (подтверждено через `git diff`).
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Варп по центру без дёрганий, спокойнее дроны, аура +10%, корабли+пушки над станциями, лимит оружия по ячейкам, тайник с лутом и засадой
- Версия: v0.6.306-warp-center-calm-drones-heal-10-station-sort-bay-wep-cap-cache-loot
- Что сделано:
  - **Варп-прыжок строго по центру без подёргиваний (`CombatCameraController.cs`)**: во время варп-перелёта камера фиксируется прямо на центре корабля (убрано отставание `exp(-8.5*dt)`, из-за которого корабль уезжал вправо и дёргался).
  - **Более плавные и спокойные дроны (`CompanionDrone.cs`)**: снижена угловая скорость орбит вокруг игрока и врагов, ограничена скорость поворота (`<= 240°/с`), усилено сглаживание `SmoothDamp` (`0.32..0.48с`).
  - **Лечащая аура ещё `+10%`**: множитель радиуса в `ResolveRepairAuraRadius` увеличен с `1.15f` до `1.265f` (потолок `17.5f`).
  - **Корабли вместе со своим оружием строго над станциями (`EnemyBaseLair.cs`, `EnemySpawner.cs`)**:
    - Станции сдвинуты в `sortingOrder <= 4` с сохранением порядка корпус→турель.
    - Вражеские корабли при спавне поднимаются так, чтобы минимальный `sortingOrder` корпуса (и всех пушек) был **`>= 6`**.
  - **Лимит оружия в отсеке по реальному количеству бирюзовых ячеек (`ShipBayGridModel.cs`, `ShipBayGodOfWeaponsUI.cs`)**: `MaxWeaponCount = Clamp(weaponCellCount / 2, shipSlots, 8)` (у «Валькирии» теперь можно ставить до **4** орудий, у «Эгиды» — до **6**), `ApplyBayToShip()` сохраняет все установленные пушки.
  - **Тайник (сундук) с фонтаном наград и засадами во время захвата (`SectorSpecialEventController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`)**:
    - При удержании золотого кольца на `22%` и `65%` прогресса телепортируются волны врагов, мешая захвату.
    - После вскрытия тайник выбрасывает вокруг **8 сфер опыта + 5 кусков лома** вместо тихого начисления чисел.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Отсек: живые дельты ▲/▼ при перетаскивании, спокойные серые клетки; клиренс и атомный бой дронов; конвой, ЭМИ, VFX под кораблями, карточки, аура +15%, камера варпа
- Версия: v0.6.305-live-bay-deltas-drone-clearance-emp-bolt-vfx-layers-convoy-warp-cards
- Что сделано:
  - **Живое изменение цифр характеристик до установки (`ShipBayGodOfWeaponsUI.cs`)**: при наведении/перетаскивании предмета в панели `ХАРАКТЕРИСТИКИ` в реальном времени считаются проекция связей и дельты с зелёными `▲` и красными `▼` стрелками (скорость, ускорение, щит, броня, корпус, энергия, реген, расход энергии, скорострельность, связи).
  - **Более спокойные закрытые клетки (`ShipBayGodOfWeaponsUI.cs`)**: серые неоткрытые клетки сделаны темнее/мягче, а прозрачность крестиков `+` снижена (`0.09..0.13`), чтобы не пестрили.
  - **Клиренс дронов и реальный атомный бой вокруг врагов (`CompanionDrone.cs`, `CompanionDrone_Default.prefab`)**:
    - В префабе `CompanionDrone_Default` увеличена дистанция вступления в бой `combatEngageDistance: 7 → 18` (и минимум `18f` в рантайме), чтобы дроны реально долетали до врагов и облетали их по наклонённым эллиптическим орбитам (как электрон вокруг ядра).
    - Добавлен расчёт радиуса игрока и цели (`EstimateShipRadius` + `PushOutsideRadius`), чтобы дроны не проходили сквозь края спрайтов кораблей.
  - **Замок миссии сопровождения (`SpaceCombatSceneController_RuntimeLoop.cs`)**: при активном замке на конвое автопилот держится ближе (`<= 8.5м`) и отвлекается только на врагов, угрожающих самому конвою (`<= 9.5м`), а не гоняется за далёкими дредноутами.
  - **Прыжок конвоя в портал (`ConvoyEscortEventController.cs`)**: вместо простого уменьшения добавлена двухфазная анимация — вспышка зарядки, вытягивание корпуса по курсу, влёт в расширяющийся портал и плавное закрытие врат.
  - **Электрифицированный снаряд ЭМИ (`ProjectileBehaviour.cs`)**: старый жёлто-зелёный шар заменён процедурным голубовато-фиолетовым энергокольцом с дугами молний, вращением, мерцанием и подходящим трейлом.
  - **Эффекты навыков строго под кораблями**: `RingPulseVfx2D` (`sortingOrder 17 → 2`, заливка `3 → 1`), `VfxShockwave` (`16 → 2`), `VfxDebris` (`15 → 4`).
  - **Лечащая аура +15%**: радиус в `ResolveRepairAuraRadius` умножен на `1.15f` (потолок поднят до `15.5f`).
  - **Камера при варпе (`CombatCameraController.cs`)**: убрано упреждение перед носом во время варп-прыжка, чтобы при полёте влево не создавалась иллюзия смещения/прилёта вправо.
  - **Обновлённые карточки уровня (`PlayerProgressionController.cs`, `SpaceCombatTextCatalog.cs`, `PerkSelectionPresenter.cs`)**: компактнее высота (`430px`), зелёные `▲` / красные `▼` стрелки бонусов и штрафов, актуальный список навыков (`Рем. аура, Телепорт, ЭМИ, Стазис, Таран`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Отсек: закрытые клетки серые с полупрозрачным крестиком `+`
- Версия: v0.6.304-bay-locked-cells-grey-plus-cross
- Что сделано:
  - `ShipBayGodOfWeaponsUI.cs`: добавлен кэшированный процедурный спрайт крестика `GetPlusCrossSprite()`.
  - Все неоткрытые клетки теперь **серые** (`0.16, 0.19, 0.24` пограничные и `0.11, 0.13, 0.17` дальние) с **полупрозрачным крестиком `+`**:
    - при наличии бесплатных жетонов пограничные `[+]` ярко мигают зелёным с зелёным крестиком;
    - без жетонов — серые с полупрозрачным `+` и золотой ценой `35`;
    - дальние закрытые клетки — серые с мягким полупрозрачным `+` (сразу понятно, что их предстоит открыть).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `errors: []` (`up_to_date`).

## Отсек: фикс перепрыгивания 2×2, чистая подсветка связей по граням и рамкам, плавные атомные орбиты дронов вокруг врагов
- Версия: v0.6.303-bay-continuous-anchor-seam-links-rim-glow-smooth-atomic-drones
- Что сделано:
  - **Правило предложения идей (`AGENTS.md`)**: добавлен пункт 8 — предлагать более простые и эффективные альтернативы/улучшения по ходу работы.
  - **Устранено перепрыгивание `2×2` на нечётных строках/колонках (`ShipBayGodOfWeaponsUI.cs`)**: добавлен `TryScreenPointToGridFrac()` с непрерывными дробными координатами вместо `Mathf.RoundToInt(gc - 0.5f)` (раньше банковское округление `2.5→2` и `3.5→4` полностью пропускало нечётную строку `3` и мешало вернуть `2×2` обратно).
  - **Связи больше не перекрывают `+1` и `1×1` (`ShipBayGodOfWeaponsUI.cs`)**:
    - Связанные предметы получили яркую внешнюю **светящуюся рамку-ореол** в цвет связи (зелёный — реактор↔оружие, голубой — щит↔броня, золотой — двигатель↔оружие).
    - Шина связи заменена на аккуратную неоновую полосу с маленьким ромбом **строго вдоль общего шва** между клетками (не заходит внутрь иконки и не закрывает бейдж `+1`).
  - **Плавные дроны с более широким радиусом и атомным облётом врагов (`CompanionDrone.cs`)**:
    - Враги теперь облетаются по тем же наклонённым эллиптическим орбитам (сверху и снизу, как электрон вокруг ядра) и с плавным переключением 3 этажей высоты.
    - Увеличена дистанция манёвров (орбита вокруг игрока `×1.18`, вокруг врага `enemyRadius * 1.75 + 1.55`), снижена угловая резкость и увеличено сглаживание `SmoothDamp`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Отсек: тултип больше не перехватывает клики, не перекрывает карточки, расширен и с переносом строк
- Версия: v0.6.302-bay-tooltip-no-raycast-smart-side-wrap-ru-names
- Что сделано:
  - **Причина срыва кликов устранена (`ShipBayGodOfWeaponsUI.cs`)**: на `tooltipRect` добавлен `CanvasGroup` (`blocksRaycasts = false`, `interactable = false`) и отключён `raycastTarget` на всех его дочерних графиках (включая рамку `_Border` от `MenuTheme.EnsureBorder`), а также на дочерних рамках карточек предложений `Offer_i`. Теперь тултип физически не может перехватить клик или сорвать выбор модуля.
  - **Умное позиционирование тултипа**: для карточек магазина и правой части сетки тултип открывается **слева** от объекта, для левой части — **справа**, всегда оставаясь под перетаскиваемым предметом (`cursorGhostOverlay`).
  - **Читаемость тултипа**: фон сделан полностью непрозрачным (`alpha = 1.0`), размер увеличен до `304×206`, включён перенос строк `TextWrappingModes.Normal` (текст про связи больше не обрезается).
  - **Русские названия**: добавлены читаемые переводы `Missile` → «Ракетная установка», `Missile_Green` → «Зелёные ракеты», `Shield Matrix` → «Матрица щита», `Reactor Core` → «Реакторное ядро», `Hull Plating` → «Бронеплита», `Thruster Booster` → «Ускоритель тяги».
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Правило простого UX с первого раза, компактное ядро отсека по центру, мигающие подсказки клеток и мини-схемы фигур в магазине
- Версия: v0.6.301-ux-rule-centered-bay-core-pulsing-hints-offer-shape-previews
- Что сделано:
  - **Постоянное правило UX (`AGENTS.md`)**: добавлен пункт 7 — проектировать все механики и UI так, чтобы их с первой секунды понял даже ребёнок или новичок (визуальное мигание/подсветка допустимых и выгодных мест, предпросмотр формы предмета до покупки, короткие пошаговые подсказки простым языком).
  - **Компактное стартовое ядро строго по центру (`ShipBayGridModel.cs`, `ShipBayGodOfWeaponsUI.cs`)**:
    - Оружие перенесено в точный вертикальный и горизонтальный центр (`r = 3..4`, у «Эгиды» — `(2,3)`, `(4,3)`, `(6,3)`, сверху и снизу ровно по 2 закрытых ряда и по 2 закрытых столбца по бокам).
    - Количество открытых со старта клеток сокращено с ~60% до компактного ядра: **16/80** (до 2 пушек), **24/80** (3 пушки — «Эгида»), **28/80** (4 пушки), **32/80** (5+ пушек) — большую часть отсека игрок теперь реально открывает сам.
  - **Мигающие визуальные подсказки (`UpdateCellGuidancePulse`, `RebuildCellPulseFlags`, `ShowDefaultGuidanceHint`)**:
    - При взятии **оружия** — ярко мигают бирюзовые орудийные клетки с прицелом (или предупреждающим красным, если достигнут лимит).
    - При взятии **модуля** — мягко подсвечиваются свободные клетки, а **выгодные места связей** ярко мигают зелёным (реактор↔оружие), голубым (щит↔броня) или золотым (двигатель↔оружие).
    - При наличии **бесплатных жетонов расширения** — пограничные клетки `[+]` мигают зелёным с понятной пошаговой подсказкой («Шаг 1: нажмите на мигающие зелёные [+]...»).
  - **Мини-схема формы прямо в карточках магазина (`DrawMiniShapePreview`, `GetSimplePlacementTip`)**:
    - В каждой из 5 карточек предложений справа рисуется точная мини-сетка фигуры (`1×1`, `1×2`, `2×1`, `2×2`, `2×3`, `L-3`) и короткая строка простым языком (`→ рядом с оружием (-10% эн.)`, `→ в прицел` и т.п.).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Дроны на 3 этажах с атомными орбитами и тенью, отсек 10×8 (5 предложений, плавный drag, контуры и анимации), ракеты 2×2 / 2×3
- Версия: v0.6.300-drones-3floor-atomic-bay-10x8-smooth-drag-silhouettes-missiles-2x2-2x3
- Что сделано:
  - **Дроны-компаньоны — 3 этажа высоты + атомные орбиты + тень (`CompanionDrone.cs`)**:
    - Вокруг игрока дроны теперь летают по наклонённым эллиптическим «электронным орбитам» (разные углы наклона, эксцентриситет, чередующиеся направления).
    - Введены 3 этажа высоты (`-1` нижний, `0` средний по умолчанию, `+1` верхний при манёврах и разворотах) с чётким масштабированием (`0.74× / 1.0× / 1.30×`), разделением `sortingOrder` и лёгкой яркостью.
    - Добавлена мягкая мировая тень (`DroneDropShadow`), которая смещается вниз-вправо от дрона и усиливается на верхнем этаже, создавая объём.
  - **Размеры ракетного оружия (`WeaponDataSO.cs`, `DataSO` + `Resources`)**:
    - Максимальная высота оружия увеличена с `2` до **`3`** (`SlotHeight` и `OnValidate`).
    - Обычные и роевые ракеты (`Missile`, `Missile_Green`, `Weapon_SwarmMissile`) переведены на **`2×2` (`slotSize: 4`)**, тяжёлая торпеда (`Weapon_HeavyTorpedo`) — на **`2×3` (`slotSize: 6`)**.
  - **Отсек корабля 10×8, 5 предложений и оптимизация UI (`ShipBayGridModel.cs`, `ShipBayGodOfWeaponsUI.cs`)**:
    - Сетка расширена с `9×7 (63)` до **`10×8 (80 клеток)`** (`CellSize = 46`, `CellGap = 2`), окно увеличено до **`1100×600`** с ровной симметричной компоновкой без наложений.
    - Центральная бирюзовая зона оружия рассчитана под симметричное размещение 3 ракетных установок `2×2` у «Эгиды» (`(2,2)`, `(4,2)`, `(6,2)`) и модулей вокруг них для мгновенных связей.
    - Кнопки **`ОБНОВИТЬ (15 лома)`** и **`В ПОРТАЛ`** вынесены в **одну нижнюю строку**, а в освободившееся место добавлена **5-я карточка предложения**.
    - **Плавное перетаскивание**: удерживаемый предмет плавно скользит за курсором даже внутри сетки (экспоненциальное сглаживание по `Time.unscaledDeltaTime` + лёгкий наклон по скорости + тень), а снизу мягко подсвечивается целевой слот и будущие связи.
    - **Анимации**: отклик масштабом при захвате предмета, мягкая посадка при размещении и яркая пульсация энерго-шин при образовании новых связей.
    - **Чёткие внешние контуры предметов (`DrawSilhouetteOutline`)**: для многоклеточных предметов (`1×2`, `2×2`, `2×3`, `L-3`) рисуется единая внешняя рамка по периметру без внутренних разделительных полос.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - `unity command script run` (`UpdateMissileSizes.Run`): все 6 ассетов ракет/торпед обновлены без диагностических ошибок (`diagnostics: []`); изменения подтверждены через `git diff`.

## Отсек 9×7 (63 клетки), подсветка пограничных `[+]`, сияющие энерго-шины связей и живые цифры усилений в статах и тултипах
- Версия: v0.6.299-bay-9x7-frontier-cells-glow-links-live-stat-deltas
- Что сделано:
  - **Расширена сетка (`ShipBayGridModel.cs`, `ShipBayGodOfWeaponsUI.cs`)**: `8×6 (48)` → **`9×7 (63 клетки)`** (`CellSize = 44`, `CellGap = 2`), стартовая открытая зона расширена до `5×5` (`7×5` для тяжёлых кораблей).
  - **Подсветка пограничных `[+]` клеток (`IsFrontierLockedCell`)**: клетки, соседствующие с открытой зоной, ярко выделены светло-зелёной (при наличии жетонов) или золотой рамкой, а дальние закрытые клетки приглушены.
  - **Выразительный визуал связей (`DrawLinkBeam`, `PreviewLinksAt`)**: двухслойные светящиеся энерго-шины (внешний ореол + яркий сердечник + белые узловые точки на обоих концах), **превью будущих связей** при перетаскивании предмета и **бейдж активных связей (`+N`)** прямо в углу каждого связанного предмета.
  - **Живые цифры усилений от связей (`ShowItemTooltip`, `RefreshShipCardAndStats`)**:
    - В панели **`ХАРАКТЕРИСТИКИ`** отображаются `+12%*` к щиту/броне/корпусу, `-N%` к расходу энергии, `+N%` к скорострельности и число активных связей.
    - В **тултипе оружия и модуля** отображается переход `база → усиленное значение` с указанием бонуса от связи (`+9%`, `-10%`, `+12%`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Отсек: курсор по центру фигуры, иконки вместо кубиков, отмена на ПКМ + ПРОДАТЬ, индикация лимита оружия и проверка врагов перед открытием
- Версия: v0.6.298-bay-center-cursor-icons-rmb-cancel-sell-clear-guard
- Что сделано:
  - **Курсор ровно по центру предмета (`ShipBayGodOfWeaponsUI.cs`)**: добавлен `ComputeCenterAnchor()` — и призрак под курсором, и подсветка клеток на сетке держатся строго за центр фигуры (`1×2`, `2×1`, `2×2`, `L-3`).
  - **Иконки вместо простых кубиков (`ShipBayGodOfWeaponsUI.cs`)**: одна цельная иконка, центрированная на габаритах фигуры и повёрнутая на `-rotSteps * 90°`, рисуется в `DrawPlacedItems()`, `RefreshPreview()` и `UpdateCursorGhost()`.
  - **Отмена на ПКМ + сенсорные кнопки `ОТМЕНА (ПКМ)` и `ПРОДАТЬ` (`ShipBayGodOfWeaponsUI.cs`)**: ПКМ теперь отменяет выбранный предмет; рядом с `ПОВЕРНУТЬ (R)` появляются кнопки `ОТМЕНА (ПКМ)` (удобно для сенсорных экранов) и `ПРОДАТЬ (+50% лома)` (позволяет продать текущее оружие при лимите `1/1`, чтобы купить новое).
  - **Понятная индикация лимита оружия (`ShipBayGodOfWeaponsUI.cs`)**: `RefreshPreview()` сразу выводит причину отказа (`Лимит оружия: 1/1` и др.) в строку статуса, а карточки оружия в магазине при достигнутом лимите подсвечиваются красной рамкой с пометкой `(ЛИМИТ)`.
  - **Отсек не открывается, пока в секторе есть живые враги (`SpaceCombatSceneController_RuntimeLoop.cs`)**: добавлены `HasAnyAliveEnemyInSector()` и отложенный флаг `pendingBayOpenAfterClear`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Настоящий Drag & Drop внутри сетки отсека (напрямую по координатам, не блокируется рамками)
- Версия: v0.6.297-bay-legend-fit-fix => v0.6.297-bay-direct-drag-and-drop-click-to-move
- Что сделано:
  - `ShipBayGodOfWeaponsUI.cs`: добавлен прямой обработчик `PointerDown` / `PointerUp` и наведения прямо в `Update()` через `TryScreenPointToGridCell()` (с корректной `ResolveUiCamera()`). Работают оба варианта: **зажать ЛКМ и перетащить** на другую клетку **и** привычный **клик → навести → клик**, с поворотом `[R]` / ПКМ на лету.
  - Отключён `raycastTarget` на всех дочерних элементах превью (`previewOverlay`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Аккуратная легенда отсека, разблокировка кликов/перетаскивания базовых модулей и живой орбитальный эскорт конвоя
- Версия: v0.6.296-bay-legend-fit-installed-drag-raycast-convoy-drone-escort
- Что сделано:
  - **Легенда отсека без наездов (`ShipBayGodOfWeaponsUI.cs`)**: перенесена в 2 компактные строки строго под сеткой (`x=368, w=290`, кнопка `ПОВЕРНУТЬ (R)` `w=132`), без пересечения с кнопками `ОБНОВИТЬ (15 лома)` и `В ПОРТАЛ`.
  - **Перетаскивание уже установленных (базовых) модулей (`ShipBayGodOfWeaponsUI.cs`)**: отключён `raycastTarget` на **всех** дочерних `Graphic` внутри `tile` (включая полоски `_Border` от `MenuTheme.EnsureBorder`), `linksOverlay` и дочерних элементов клеток, чтобы клики гарантированно попадали в `Button` ячейки и поднимали установленный модуль или оружие для перетаскивания.
  - **Живой эскорт конвоя как у дронов (`SpaceCombatSceneController_RuntimeLoop.cs`)**: при залоченном событии `ConvoyEscort` автопилот больше не висит тупо в хвосте (`evDist > 3.8f`), а патрулирует **динамичной орбитой** вокруг транспорта (`r ≈ 4.1..6.7`, носом по вектору движения) и при появлении налётчиков рядом (`<=13.5м`) перехватывает их в бою, не улетая дальше `9.5м` от конвоя.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Тултип карты, плавная камера варпа, убраны контейнеры и дроп модулей, блок кликов отсека, оружие в центре от 1×2
- Версия: v0.6.295-map-tooltip-warp-cam-no-containers-no-drops-min-1x2-weapons
- Что сделано:
  - **Тултип карты секторов (`SectorMapPresenter.cs`)**: увеличен блок `SectorEffectTooltip` (`580×80 → 700×126`, шрифт `16 → 15`, внутренние отступы), чтобы длинное описание `КРОТОВАЯ НОРА` и событий не вылезало за рамку.
  - **Камера при варпе (`CombatCameraController.cs`)**: при высокой скорости варпа (`>23 u/s`) ограничивается `lookAhead`, отключается `combatLookAhead` и тряска, а сглаживание переведено на безусловно стабильную экспоненту `1 - exp(-rate * dt)` — камера больше не скачет.
  - **Убраны старые контейнеры `Container_1..4` (`SectorObjectiveController.cs`)**: цель `CollectContainers` больше не спавнит старые оранжевые объекты и тихо помечается выполненной.
  - **Отключён дроп модулей/оружия с врагов (`SpaceCombatSceneController_RuntimeLoop.cs`)**: убран вызов `TrySpawnGuaranteedModulePickup` — с врагов падают только лом и сферы опыта.
  - **Блокировка кликов движения при открытом отсеке (`SpaceCombatSceneController_RuntimeLoop.cs`)**: добавлен ранний выход `if (IsEquipmentMenuOpen())` в `HandleInput()` со сбросом `MoveCommandActive` и `Velocity`.
  - **Оружие минимум `1×2` и строго в центре (`WeaponDataSO.cs`, `ShipBayGridModel.cs`, `ShipBayGodOfWeaponsUI.cs`)**:
    - `WeaponDataSO.SlotHeight`: любое оружие (кроме `L-3`) занимает минимум **`1×2`** (исключает перегрузку сетки мелкими `1×1` пушками).
    - Орудийные ячейки с прицелом перенесены в самый **центр** сетки (`col 3..4`), стартовое оружие ставится в центр, модули — вокруг него.
    - Убран отсутствующий глиф `\u25C8` из легенды (`EVE_Sans SDF`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Блокировка движения корабля за мышкой при открытом окне «ОТСЕК КОРАБЛЯ»
- Версия: v0.6.294-block-ship-movement-while-bay-open
- Что сделано:
  - `SpaceCombatSceneController_Loadout.cs`: `IsEquipmentMenuOpen()` теперь учитывает `ShipBayGodOfWeaponsUI.IsOpen`; `SetEquipmentMenuOpenState(open)` ставит `suppressPointerMovementUntilRelease = true` и при открытии сбрасывает `player.MoveCommandActive = false` и `player.Velocity = Vector2.zero`.
  - `ShipBayGodOfWeaponsUI.cs`: `SetOpen(open)` уведомляет `sceneController.SetEquipmentMenuOpenState(open)`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Исправленная вёрстка отсека, прицелы на ячейках оружия, тултипы, единый поворот, металлические осколки лома и быстрые орбитальные дроны
- Версия: v0.6.293-bay-layout-reticles-tooltip-rotation-fix-scrap-shards-drone-orbit
- Что сделано:
  - **Полная переделка вёрстки и удобства `ОТСЕК КОРАБЛЯ` (`ShipBayGodOfWeaponsUI.cs`)**:
    - Убрана зависимость вложенных панелей от `MenuTheme.CreateFrame` — строгая привязка `PinTopLeft` (`ShipCard`, `StatsCard`, `BayGridBoard`, `OffersList` не съезжают и не вылезают за рамки).
    - Исправлено расхождение «красного и синего» при повороте: убрана скрытая `AutoOrientForSymmetry` из `RefreshPreview()`/`OnCellClicked()`; теперь `holdRotSteps` — единственный источник правды, а голубой призрак скрывается над сеткой, чтобы отображалась только идеально совпадающая привязанная подсветка клеток.
    - Стартовое оружие ставится **строго по центру / симметрично**.
    - На **каждой свободной орудийной ячейке** нарисован чёткий процедурный **спрайт ПРИЦЕЛА** + яркая бирюзовая обводка `2.3px` + легенда под сеткой.
    - Добавлено **контекстное всплывающее меню (тултип)** при наведении на любой предмет в сетке и в списке предложений (DPS, урон, КД, дальность, сектор, энергия или все бонусы модуля + подсказка по связи).
    - Читаемые русские названия оружия вместо имён файлов (`Барабанная автопушка`, `Двойная плазма`, `Осадный луч` и т.д.).
  - **Убраны остаточные жёлтые шарики (`ScrapPickupBehaviour.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`, `SpaceCombatSceneController_SectorSpawning.cs`)**:
    - Убран жёлтый `circleSprite` при спавне `ScrapPickup`; добавлен гранёный металлический осколок `GetFallbackShardSprite()` на случай отсутствия спрайта в конфиге.
  - **Быстрые орбитальные псевдо-3D дроны (`CompanionDrone.cs`)**:
    - Учитывается реальный радиус врага (`CircleCollider2D` / `SpriteRenderer.bounds`) — дроны больше **не заныривают внутрь корпуса**.
    - Постоянная высокая угловая скорость (`3.25–4.35 rad/s`), укороченный `SmoothDamp` (`0.08..0.16s`) и более динамичные пролёты **над/под** краем врага с масштабом `0.70×..1.38×` и переключением `sortingOrder`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## Плотная сетка отсека 8×6 от центра, перетаскивание и поворот на лету, скрытый старый инвентарь, ровный звук ремонта, фикс Валькирии и псевдо-3D дроны
- Версия: v0.6.292-dense-8x6-bay-live-drag-rotate-legacy-toggle-repair-sfx-bee-drones
- Что сделано:
  - **Плотная сетка отсека 8×6 (`ShipBayGridModel.cs`, `ShipBayGodOfWeaponsUI.cs`)**:
    - Убраны названия чужих игр из UI и комментариев (остаются только в `.agents/*.md`).
    - Увеличена сетка до **8×6 (48 клеток)** с плотным шагом (`CellSize = 52`, `CellGap = 2`), открытие стартует **от центра** (`4×4` / `6×4`), заблокированные клетки открываются за жетоны/лом (`35`).
    - Ярко выделены и обведены **бирюзовые орудийные ячейки** (`2.2px` светящаяся рамка + `◈`).
    - Слева добавлены **карточка корабля** и живая панель **`ХАРАКТЕРИСТИКИ`**, пересчитываемая на лету от установленных модулей и связей.
    - Убраны лишние кнопки (`ЗЕРКАЛО (F)`, `СИММЕТРИЯ: ВКЛ`, `РПГ-ИНВЕНТАРЬ [I]`); авто-симметрия Г-образных предметов работает автоматически.
    - Реализовано **перетаскивание с полупрозрачным силуэтом под курсором** и **вращение `[R]` / ПКМ в реальном времени**.
    - Исправлен шрифтовой глиф связи (`↔` → `+`).
  - **Старый инвентарь скрыт галочкой в инспекторе (`SpaceCombatSceneController.cs`, `SpaceCombatSceneController_Loadout.cs`)**:
    - Добавлено `[SerializeField] private bool enableLegacyRpgInventory = false;`. По умолчанию `[I]` и кнопка `СНАРЯЖЕНИЕ` открывают новый `ОТСЕК КОРАБЛЯ`, а старая панель полностью скрыта.
  - **Ровный sci-fi звук ремонта (`Assets/Resources/Audio/SFX/sfx_skill_repair.wav`)**:
    - Полностью перегенерирован без вибрато и скачков тональности — чистый, спокойный, тёплый аккорд нано-ремонта.
  - **Фикс дистанции Валькирии и курса автопилота (`SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - Исправлена формула `combatStandoff` (раньше была `weaponRange + targetRadius * 0.45f`, из-за чего Валькирия останавливалась снаружи зоны поражения!) → `Mathf.Max(2.2f, weaponRange * 0.78f)`.
    - Во время сближения/отхода/патруля корабль поворачивается **носом по вектору движения** (не летит боком), а на дистанции боя доворачивается на цель.
  - **Псевдо-3D манёвры дронов «как пчёлки» (`CompanionDrone.cs`)**:
    - В бою дроны летают живыми петлями/восьмёрками вокруг врага с плавной высотой `pseudoHeight`: при пролёте **над** врагом увеличиваются до `1.38×`, поднимаются по `sortingOrder` и светлеют; при нырке **под** врага уменьшаются до `0.70×`, уходят под слой корабля и слегка затемняются.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Новый `sfx_skill_repair.wav` прослушан напрямую — чистый и ровный, без скачков тональности.

## Отсек корабля в стиле God of Weapons (`[G]`), Г-образные фигуры с авто-симметрией и взрослые sci-fi звуки
- Версия: v0.6.291-god-of-weapons-bay-l-shape-symmetry-adult-sfx
- Что сделано:
  - **Новые плотные, взрослые sci-fi звуки вместо «комичных» пищалок (`Assets/Resources/Audio/SFX/`, `CombatJuiceAudio.cs`, `PickupAudioFeedback.cs`)**:
    - Сгенерированы 10 многослойных 44.1 kHz `.wav` (суб-бас, фильтрованный шум, транзиенты, лёгкий реверб, без голых пищащих синусов): `sfx_heavy_torpedo`, `sfx_swarm_missile`, `sfx_hit_impact`, `sfx_hit_crit`, `sfx_explosion_small`, `sfx_explosion_big`, `sfx_level_up`, `sfx_pickup_xp`, `sfx_pickup_scrap`, `sfx_autocannon_shot`.
    - Переведены `CombatJuiceAudio.cs` (удары, криты, взрывы, level up) и `PickupAudioFeedback.cs` (опыт, лом — мягкий шаг питча без визга) на эти `.wav`.
    - Перепривязаны `Weapon_HeavyTorpedo.asset` и `Weapon_SwarmMissile.asset` (в `Assets/DataSO/Weapons/Missile/` и `Assets/Resources/Weapons/`) со старых синтезаторных клипов на новые.
  - **Единый отсек в стиле God of Weapons (`ShipBayGridModel.cs`, `ShipBayGodOfWeaponsUI.cs`)**:
    - **Цветная симметричная сетка `6×5`**: бирюзовые орудийные зоны слева/справа + жёсткий лимит `ОРУЖИЕ: X / MAX` (невозможно набрать лишние пушки сверх лимита корпуса).
    - **Расширение сетки**: `+2` бесплатных жетона за каждый зачищенный сектор (или открытие клетки за `35` лома).
    - **Г-образные 3-клеточные фигуры (`isLShaped`)** в `ModuleDataSO.cs` и `WeaponDataSO.cs`: поддержка поворота **`[R]`**, зеркального отражения **`[F]`** и **авто-симметрии** (слева/справа барабан/уголок зеркалится автоматически наружу!).
    - **Живые неоновые линии-связи** между физически соседними клетками (`Реактор ↔ Оружие: -10% эн.`, `Щит ↔ Броня: +12% защ.`, `Двигатель ↔ Оружие: +9% скор.`). Реальная защита применяется в `PlayerShipController.ApplyModuleBonuses()`.
    - **Лоток предложений / магазин** с кнопкой обновления (`15` лома), кнопкой `В ПОРТАЛ` и переключением на сохранённый РПГ-инвентарь.
    - **Открывается автоматически после зачистки обычного сектора** и по клавише **`[G]`** (`SpaceCombatSceneController_RuntimeLoop.cs`).
  - **Новые Г-образные ассеты (`Assets/DataSO/` + `Assets/Resources/`)**:
    - `Weapon_DrumAutocannon_L.asset` — штурмовая автопушка с боковым барабаном (`L-3`, Rare, анти-корпус, новый звук `sfx_autocannon_shot.wav`).
    - `Module_CornerReactor_L.asset` — угловой реактор (`L-3`, Rare, `+580` эн., `+1.05` реген, `+260` броня, `+180` корпус).
  - **Старая RPG-схема инвентаря (`[I]`) полностью сохранена**: `ModuleInventoryPanelController.cs` не удалён, подписан как `ИНВЕНТАРЬ [РПГ-РЕЖИМ]` и получил кнопку `ОТСЕК [G]` для быстрого переключения между режимами.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - `CreateLShapeItemsAndBindAudio.Run`: `diagnostics: []`.
  - Аудиофайлы `sfx_heavy_torpedo.wav`, `sfx_level_up.wav`, `sfx_autocannon_shot.wav` прослушаны напрямую (плотные, без детских пищалок).

## Чистый однослойный варп, точная ориентация конвоя/курьера, единая 2D-сетка 1×1/1×2/2×1/2×2 для модулей и оружия
- Версия: v0.6.290-warp-single-sparse-convoy-body-rot-unified-multislot-grid
- Что сделано:
  - **Варп без двоения и ряби (`WarpStreakOverlay.cs`, `WarpTunnel2D.shader`, `SectorWarpController.cs`)**:
    - Полностью убран второй перекрывающий слой `WarpForegroundStreaks` (`foregroundObject`), добавлена защита синглтона `WarpStreakOverlay` и сброс старого VFX при повторном `StartWarp`.
    - В `WarpTunnel2D.shader` нормализован масштаб по `_Aspect`, чтобы плотность полос не раздувалась при вертикальном полёте; оставлены **2 очень чистых, редких однонаправленных слоя** (~8–14 полос на весь экран вместо ~240).
  - **Конвой и Золотой курьер больше не летят боком (`ConvoyEscortEventController.cs`, `SectorSpecialEventController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`)**:
    - Причина: у префабов `Centurion`/`Valkyrie` дочерний `Body` имеет `localRotation.z = +90°`, а события брали голый спрайт без его локального поворота и в `Tick()` жёстко задавали `-90°`.
    - Теперь `ResolveFriendlyHullVisual(out Quaternion bodyLocalRotation)` возвращает родной поворот `Body`, который применяется к дочернему `Body` внутри `AlliedConvoyShip` и `GoldenCourierShip` (нос строго по `+Y`, двигатель строго позади кормы).
  - **Единая 2D-сетка `1×1 / 1×2 / 2×1 / 2×2` для модулей и оружия (`ModuleDataSO.cs`, `WeaponDataSO.cs`, `ModuleSynergyService.cs`, `PlayerShipController.cs`, `SpaceCombatSceneController_Loadout.cs`, `ModuleInventoryPanelController.cs`)**:
    - В `ModuleDataSO` добавлены `slotWidth`, `slotHeight`, `TotalSlotCount`.
    - `WeaponGridLayout` объединён для **обоих** типов предметов: `BuildModuleSlotOccupancyMap`, `CanPlaceModuleAt`, `FindFirstFreeModuleSlot`, `CanPlaceModuleInInventory`, `FindFirstFreeModuleInventorySpot`, честная общая карта занятости `BuildCombinedInventoryOccupancyMap`.
    - `SpaceCombatSceneController_Loadout.cs` переведён на многослотовую установку, снятие, перенос и своп модулей без наложений.
    - `ModuleInventoryPanelController.cs`: отсек `МОДУЛИ` работает в 2 строки при `capacity >= 4`, рисуются цельные многослотовые карточки с бейджем `1x2 / 2x1 / 2x2` и в отсеке модулей, и в общем инвентаре; в тултипе модуля выводится `Размер: WxH` и пометка двойной синергии для `2×2`.
    - `ModuleSynergyService` реально подключён в `PlayerShipController.ApplyModuleBonuses()`: связи `Щит ↔ Броня` усиливают щиты, броню и корпус, а модули `2×2` дают двойной вес связи.
  - **Новые разноразмерные модули и оружия (`Assets/Resources/**`, `Assets/DataSO/**`)**:
    - Обновлены 4 существующих модуля в `Resources/Modules/`: `Module_NovaThruster` (`2×1`), `Module_OverchargedShield` (`1×2`), `Module_ReactiveArmor` (`1×2`), `Module_QuantumCore` (`2×2`).
    - Созданы 4 новых модуля (`Resources/Modules/` + `DataSO/Modules/`): `Module_TwinCapacitor_2x1`, `Module_BulkheadPlate_1x2`, `Module_AegisCore_2x2`, `Module_OverdriveThruster_2x1`.
    - Созданы 2 новых крупных оружия (`Resources/Weapons/` + `DataSO/Weapons/`): `Weapon_TwinPlasma_2x1` (`2×1`, Rare, анти-корпус), `Weapon_SiegeBeam_2x2` (`2×2`, Epic, анти-щит).
    - В `SpaceCombatSceneController_PlayerSetupPart.cs` добавлен стартовый комплект разноразмерных предметов в инвентарь на старте забега (`2×1` реактор, `1×2` бронепереборка, `2×2` ядро Эгиды, `2×1` двойная плазма).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - `unity command script run ... CreateMultiSlotItemsAndWeapons.Run`: `diagnostics: []` (созданы и обновлены все ассеты).

## Постоянный RPG-ранг корабля, кнопка «ОБЪЕДИНИТЬ x2», сводка синергий и пауза перед порталом
- Версия: v0.6.289-rpg-rank-merge-button-synergy-hud-sector-pause
- Что сделано:
  - **Постоянный RPG-ранг экипировки (`ItemRpgProgressionService.cs`)**: сохраняется в `PlayerPrefs` (`rpg_ship_xp_<ship>`) для каждого корпуса между всеми забегами (до Ур.10, `120 XP/ранг`, `+4%` к урону, щитам, броне и корпусу за ранг). Применяется на старте забега (`SpaceCombatSceneController_PlayerSetupPart.cs`).
  - **Награда за зачистку сектора и пауза перед переходом (`SpaceCombatSceneController_RuntimeLoop.cs`)**: начисляется `+45` RPG XP текущему кораблю при открытии портала (с сообщением о повышении ранга), подсказка у портала напоминает про `[I] Снаряжение / Объединение модулей`.
  - **Кнопка «ОБЪЕДИНИТЬ x2» и живая сводка (`ModuleInventoryPanelController.cs`)**: добавлена кнопка `InventoryFrame/MergeModulesButton` (`ОБЪЕДИНИТЬ x2` / `MERGE x2`) с вызовом `ModuleSynergyService.TryMergeDuplicateModules` и звуковым сигналом `CombatJuiceAudio.PlayLevelUp()`, а в нижней строке (`hintText`) выводятся активные соседние синергии модулей и текущий RPG-ранг корабля. Исправлены 2 ошибки компиляции (`bv.Rect.GetComponent<Button>()` вместо `bv.Button`, убран вызов несуществующего `RefreshEquipmentFromUi()`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.

## 3D-анимация тайника + маркер на миникарте, чистый звук, профили урона (щит/броня/корпус) и усиление станций
- Версия: v0.6.288-vault-3d-anim-minimap-event-marker-crisp-audio-damage-profiles-stations
- Что сделано:
  - **Тайник (`SectorSpecialEventController.cs`)**: вместо белого круга — вращающийся золотой объёмный 3D-контейнер (`PlasmaSphere3D`) + вращающееся внешнее кольцо + дуга прогресса взлома (`CacheHackArc`).
  - **Миникарта (`MinimapController.cs`)**: добавлен пульсирующий золотой маркер `EventMarker` для активных событий (Тайник / Конвой / Золотой курьер).
  - **Возвращена яркость и объём звука (`CombatAudioController.cs`, `CombatJuiceAudio.cs`)**: фильтр высоких частот поднят `4600/5200 → 11500/12500 Hz`, громкость оружия `0.78× → 0.88×`.
  - **Профили урона по слоям + оружие станций (`Assets/DataSO/Combat/*`, все `WeaponDataSO`, `Assets/DataSO/Bases/Weapons/*`)**:
    - `RailgunProfile` (анти-броня): `20/70/10 → 25/50/25` (броня перестаёт испаряться мгновенно).
    - `MissileProfile` (универсальный): `40/40/20 → 35/35/30`.
    - Создан `AntiShieldProfile` (`65/20/15`) — назначен на лазеры, теслу и ЭМИ.
    - Создан `AntiHullProfile` (`20/30/50`) — назначен на плазму и тяжёлые торпеды.
    - Усилено оружие станций (`Base_Allied_Railgun_360`, `Base_Pirate_Missile_360`, `Base_Raider_Railgun_360`).
- Проверка:
  - `unity recompile` + `TuneProfilesAndStations.Run`: `errors: []`.

## Дрон-сборщик, связи модулей/Merge, 3-точечный маршрут конвоя, реальный прыжок норы, редкие полосы варпа и баланс энергии
- Версия: v0.6.287-wormhole-jump-loot-drone-synergies-convoy-waypoints-warp-energy
- Что сделано:
  - **Дрон-сборщик лома (`LootCollectorDrone.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**: автономный золотисто-бирюзовый дрон, летающий только за ломом (опыт намеренно оставляет игроку!).
  - **Связи модулей и Merge (`ModuleSynergyService.cs`)**: реализован расчёт соседних связей (`Реактор↔Оружие: -12% эн.`, `Щит↔Броня: +10% защ.`, `Двиг.↔Оружие: +10% скор.`) и 2-в-1 слияние дубликатов модулей в инвентаре (`TryMergeDuplicateModules`).
  - **Конвой и курьер (`ConvoyEscortEventController.cs`, `SectorSpecialEventController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`)**:
    - Убран белый прямоугольник двигателя — заменён на мягкий радиальный бирюзовый glow.
    - Выбирается корпус `Centurion`/`Valkyrie` с правильной ориентацией носом вперёд (`-90°`), добавлен **3-точечный извилистый маршрут** (`p0 → p1 → p2 → портал`, ~74 ед.) с плавным поворотом по каждому отрезку.
  - **Кротовая нора (`SectorMapController.cs`)**: вход в узел `НОРА` теперь реально перебрасывает игрока на целевой узел `+2..3` ряда ближе к боссу!
  - **Полоски варпа (`WarpTunnel2D.shader`)**: заметно сокращено количество (нет ряби), увеличено разнообразие толщин (мелкие дальние + редкие крупные ближние).
  - **Замок задания (`SpaceCombatSceneController_RuntimeLoop.cs`)**: порог подлёта к залоченному событию уменьшен до `3.8` для плотного сопровождения.
  - **Баланс энергии (`BalanceCenturionEnergy.cs`)**: снижен расход `LaserGreen 5→2.6`, `LaserBlue 6.5→3.4`, `LaserRed 8→4.2`, `EmpBlaster 7.5→3.8` с лёгким усилением урона; увеличена батарея и реген `Ship_Centurion` (`1650`, `2.0`).
- Проверка:
  - `unity recompile` + `BalanceCenturionEnergy.Run`: `errors: []`.

## Мягкое вариативное звучание и быстрое завершение сектора
- Версия: v0.6.286-soft-varied-audio-and-fast-sector-completion
- Что сделано:
  - **Мягкий, не режущий уши звук (`CombatAudioController.cs`, `CombatJuiceAudio.cs`)**:
    - Ограничитель одновременного наложения одинаковых выстрелов (`0.085с`), расширенный разброс тона (`±0.12`) и громкости (`0.78×` база).
    - Добавлен `AudioLowPassFilter` (`4600 Hz` на оружии, `5200 Hz` на навыках/взрывах), чтобы убрать резкие высокие частоты.
  - **Быстрое и надёжное завершение сектора (`SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - Задержка открытия портала после зачистки ограничена `0.5..1.5с`; снят потенциальный дедлок при `timelineSpawnController == null`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: []`.

## Фикс конвоя/курьера, приоритет замка, слои варпа, круглая 3D-плазма, баланс и возврат после босса
- Версия: v0.6.285-convoy-facing-lock-priority-warp-layers-plasma-square-balance
- Что сделано:
  - **Конвой и курьер (`ConvoyEscortEventController.cs`, `SectorSpecialEventController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`)**: исправлен разворот носом вперёд (`+90°`), добавлено свечение двигателя конвоя, увеличен маршрут (`34 → 52`, скорость `1.45`).
  - **Замок приоритета задания (`SpaceCombatSceneController_RuntimeLoop.cs`)**: при включённом замке на событии автопилот летит напрямую к цели и не перебивается боем с ближайшими врагами.
  - **Старый круглый лом (`ScrapPickupBehaviour.cs`)**: вызов `ApplyScrapSpriteAndGlow()` в `Initialize()` — никаких плоских жёлтых кружков.
  - **Варп между секторами (`WarpTunnel2D.shader`, `WarpStreakOverlay.cs`)**: утолщены полосы и добавлен редкий ближний слой перед кораблём (`sortingOrder = 22`) для ощущения 3D-глубины.
  - **3D-плазма / ЭМИ (`Plasma_Projectile.prefab`)**: исправлен вытянутый спрайт (`0.32×0.64`) компенсацией масштаба под идеальный круг + компактный шлейф (`0.13с`).
  - **Баланс оружия и Стеклянной пушки (`PlayerProgressionController.cs` + 4 `WeaponDataSO`)**: снижена скорострельность и расход энергии у `LaserGreen` (`dmg 44, cd 0.56, cap 5`), `LaserBlue` (`dmg 52, cd 0.62, cap 6.5`), `LaserRed` (`dmg 68, cd 0.78, cap 8`), `EmpBlaster` (`dmg 54, cd 0.78, cap 7.5`); «Стеклянная пушка» ослаблена (`+40% → +25%`, щит `-18% → -22%`).
  - **Возврат домой после босса (`EncounterFlowController.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**: мгновенный возврат без затянутого варпа + автоотключение автопилота.
  - **Пассивка корпуса в ангаре (`StartMenuPresenter.cs`)**: выводится прямо в левом окне характеристик корабля.
- Проверка:
  - `unity recompile` + `FixPlasmaAndBalance.Run` + `FixPlasmaSphereSquare.Run`: `errors: []`.

## Фикс дублей оружия в Resources/Weapons (Валькирия 140° + все звуки SFX) + 3D-взрыв и 3D-дым
- Версия: v0.6.284-all-weapon-copies-sfx-arcs-and-3d-explosion-smoke
- Что сделано:
  - **Найдена причина старой дуги 30° и старого звука на Валькирии**: `Ship_Summoner` ссылался на копию `Assets/Resources/Weapons/Weapon_ChainLightning.asset`, а не на `Assets/DataSO/Weapons/...`.
  - Сгенерированы 5 новых многослойных `.wav` (44.1 kHz, 16-bit PCM) в `Assets/Resources/Audio/SFX/`: `sfx_laser_shot.wav`, `sfx_plasma_shot.wav`, `sfx_railgun_shot.wav`, `sfx_pulse_shot.wav`, `sfx_emp_shot.wav`.
  - Обновлены **все 18 копий `WeaponDataSO`** (включая `Assets/Resources/Weapons/`):
    - `Weapon_ChainLightning` (обе копии): `140°`, `turn=145`, `sfx_tesla_arc.wav`.
    - `Weapon_Laser*` / `l_Laser*`: `110° / 95°`, `sfx_laser_shot.wav`.
    - `Weapon_PulseStorm` / `Minigan505*` (все копии): `80°`, `sfx_pulse_shot.wav`.
    - `Weapon_HeavyRail` / `Рельсотрончик` (все копии): `140°`, `sfx_railgun_shot.wav`.
    - `Weapon_PlasmaCutter` / `PlazmaV1` (все копии): `360°`, `sfx_plasma_shot.wav`.
    - `Weapon_EmpBlaster`: `360°`, `sfx_emp_shot.wav`.
    - **Ракеты не тронуты** (сохранены ваши звуки).
  - **3D-взрыв и 3D-дым (`ExplosionSphere3D.shader`, `SmokeCloud3D.shader`, `ShipDeathExplosionVfx.cs`)**: объёмный вращающийся огненный шар с трещинами магмы/Френелем + клубящийся 3D-освещённый дым с оранжевой подсветкой изнутри.
- Проверка:
  - `UpdateAllWeaponCopies.Run` + `unity recompile`: `errors: []`.

## Многослойные WAV-звуки (тесла и все 5 навыков) + 3D-плазменный снаряд со шлейфом
- Версия: v0.6.283-layered-wav-sfx-tesla-skills-and-3d-plasma-sphere
- Что сделано:
  - Сгенерированы 6 многослойных `.wav` (44.1 kHz, 16-bit PCM, biquad-фильтры, FM, импульсный треск дуги, мягкая сатурация и реверберация) в `Assets/Resources/Audio/SFX/`:
    - `sfx_tesla_arc.wav` (назначен на `Weapon_ChainLightning.asset` → `fireSound`)
    - `sfx_skill_emp.wav`, `sfx_skill_stasis.wav`, `sfx_skill_teleport.wav`, `sfx_skill_ram.wav`, `sfx_skill_repair.wav` (подключены через `CombatJuiceAudio.PlaySkill(...)` в `PlayerModuleController.cs`).
  - Создан объёмный 3D-шейдер `Assets/Shaders/PlasmaSphere3D.shader` (сферические нормали, вращающийся 3D-шум турбулентности, Френель-корона и блик), материалы `PlasmaSphere3D_Mat.mat` и `PlasmaTrail_Additive.mat`.
  - Обновлён `Assets/Prefabs/Weapons/PlazmaV1/Plasma_Projectile.prefab` (3D-сфера + аддитивный шлейф `TrailRenderer`) и масштаб `PlazmaV1_WeaponData`, `Weapon_PlasmaCutter`, `Weapon_EmpBlaster` (`0.65`).
- Проверка:
  - `WireSfxAndPlasma3D.Run` + `unity recompile`: `errors: []`.

## Этап 4: Пассивки корпусов + фикс элитного Осадного Крейсера, портал конвоя, замок задания и углы пушек (Тесла 140°)
- Версия: v0.6.282-phase4-hull-passives-siege-fix-convoy-portal-event-lock-arcs
- Что сделано:
  - **Фикс не стреляющих элиток «Осадный Крейсер»**: у `Enemy_Heavy_Artillery` (в `Resources/Enemies` и `DataSO/Ships/Enemies`) оба слота оружия были `null` → выданы `Weapon_HeavyRail` и `Weapon_HeavyTorpedo`. У `Enemy_LaserSniper` второй слот был `null` → выданы 2× `Weapon_LaserRed`.
  - **Углы поворота и плавное наведение (`CombatService.cs` + 11 `WeaponDataSO`)**:
    - `Weapon_ChainLightning` (Тесла-пушка): `90° → 140°` (`smoothTurn = 145`).
    - Лазеры `Weapon_LaserBlue/Red/Green`: `75° → 110°`; `l_Laser*`: `65° → 95°`; `Minigan505*`/`PulseStorm`: `60° → 80°`; рельсотроны: `140°`.
    - Наведение переведено на плавный `Quaternion.Slerp` с ограничением скорости.
  - **Конвой уходит в портал + правильная ориентация (`ConvoyEscortEventController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`)**:
    - Добавлен настоящий портал `SpaceFrontier/WarpPortal2D`, исправлена ориентация корабля по курсу (`forwardOffsetDeg = -90°`).
    - При прибытии корабль плавно исчезает в портале вместе с порталом и сбрасывает 5 кучек лома и 4 сферы опыта.
  - **Задания в Обзоре: замок приоритета + автоскрытие выполненных (`CombatHudPresenter.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`, `AutoPilotController.cs`)**:
    - Выполненные события пропадают из Обзора (`IsActive`).
    - В блок `OverviewEventsBox` добавлена кнопка замка приоритета — автопилот летит к залоченному событию (конвой/тайник/курьер).
  - **Этап 4 — Уникальные пассивки корпусов (`HullPassiveService.cs`, `SpaceCombatSceneController_PlayerSetupPart.cs`, `StartMenuPresenter.cs`)**:
    - Пассивные бонусы у всех 9 игровых корпусов, применяются один раз при `resetProgress`, отображаются в тултипе ангара.
- Проверка:
  - `FixSiegeWeaponsAndArcs.Run` + `unity recompile`: выполнены (см. ответ).

## Этап 3: Живые события секторов (Заброшенный тайник + Золотой курьер) + ещё плавнее камера телепорта
- Версия: v0.6.281-phase3-sector-events-derelict-cache-golden-courier-cam-smooth
- Что сделано:
  - Ещё плавнее камера при телепорте (`cameraMovementSmoothing 2.4 → 1.7`, `GlideDuration 0.36 → 0.44`).
  - Добавлены 2 новых события (`SectorSpecialEventController.cs`, `SectorEffectType.cs`, `SectorMapController.cs`, `SectorMapPresenter.cs`):
    - **Заброшенный тайник (`DerelictCache` / `ТАЙНИК`)**: золотое кольцо, удержание `4с` → джекпот `+110` лома, `+220` XP и короткая засада из 2 врагов.
    - **Золотой курьер (`GoldenCourier` / `КУРЬЕР`)**: быстрый золотой транспорт пересекает сектор (`22с`); перехват → `+130` лома, `+240` XP и взрыв с hit-stop.
  - Оба события отображаются в выделенном блоке **СОБЫТИЯ СЕКТОРА** панели Обзора.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: []`.

## Этап 2: Синергии и перки-компромиссы + фикс телепорта и критов
- Версия: v0.6.280-phase2-synergies-tradeoffs-teleport-polish-big-crits
- Что сделано:
  - **Телепорт (вместо «Варп»)**: переименован навык (`ShipSkillLoadoutService.cs`), дистанция сокращена на 40% (`×3.0 → ×1.8`), плавнее glide (`0.28с → 0.36с`) и мягче камера (`cameraMovementSmoothing 3.5 → 2.4`).
  - **Криты ×3 и читаемость цифр урона (`FloatingTextService.cs`, `ShipDamageReceiver.cs`)**: снят потолок `1.8`, криты теперь `2.95×` ярко-золотые с `!` на `sortingOrder = 60`, веерное распределение по золотому углу чтобы цифры попаданий не наслаивались; кэширован `cachedSceneCtrl`.
  - **Этап 2 — Синергии и компромиссы (`PlayerStats.cs`, `PlayerProgressionController.cs`, `ShipDamageReceiver.cs`)**:
    - Добавлены статы `BonusCritChance`, `BonusCritMultiplier`, `SynergyStasisAmplify`, `SynergyEmpShieldSiphon`.
    - Добавлены 5 новых карточек: **«ПЕРЕХВАТ КРИТА ★»**, **«ОСКОЛКИ СТАЗИСА ★»**, **«СТЕКЛЯННАЯ ПУШКА»**, **«ПЕРЕГРУЗКА РЕАКТОРА»**, **«БРОНЕКРЕЙСЕР»**.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: []`.

## Этап 1: Сочный бой (криты, процедурные звуки, hit-stop и вспышка уровня)
- Версия: v0.6.279-phase1-game-feel-crits-audio-hitstop-levelup
- Что сделано:
  - Добавлен `CombatJuiceAudio.cs` (процедурные звуки попадания, крита, малого/большого взрыва, активации навыка и фанфар `LEVEL UP` + безопасный `TriggerHitStop`).
  - В `ShipDamageReceiver.cs` добавлены криты игрока (`12% × 1.8`, крупные золотые цифры с `!` + звук крита) и звук обычного попадания.
  - В `CombatService.cs` добавлены звук взрыва, hit-stop (`0.042с` элитка / `0.085с` босс) и отдача камеры на убийствах элиток/боссов.
  - В `PlayerProgressionController.cs` добавлены звук и всплывающий `LEVEL UP!`.
  - В `PlayerModuleController.cs` добавлен звук активации активного навыка корабля.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: []`.

## Фикс конвоя (корпус вместо пушки), яркие сферы XP со звуком, радиус ауры ремонта, углы пушек (Тесла 90°) и пул новых врагов
- Версия: v0.6.278-convoy-hull-xp-orbs-audio-heal-radius-weapon-arcs-enemy-pool
- Что сделано:
  - **Конвой — реальный корпус корабля вместо турели (`SpaceCombatSceneController_SectorSpawning.cs`)**:
    - Ранее `GetComponentInChildren<SpriteRenderer>()` хватал первый попавшийся рендерер на станции — пушку. Теперь берётся строго дочерний объект `Body` корабля (fallback — `Body` станции).
  - **Явно различимые сферы XP и процедурные звуки подбора (`PickupAudioFeedback.cs`, `XpOrbPickupBehaviour.cs`, `ScrapPickupBehaviour.cs`)**:
    - Сферы опыта теперь **ярко-маджентовые/фиолетовые/неоново-бирюзовые вращающиеся кристаллы** с ярким аддитивным ореолом `XpHalo` (невозможно перепутать с тёмно-янтарным ломом!).
    - Добавлены процедурные звуки подбора (без внешних файлов):
      - Для XP — хрустальный перезвон с растущей пентатонической высотой тона при серии подборов (*Vampire Survivors* / *Brotato*).
      - Для лома — короткий металлический щелчок.
  - **Тактический радиус ауры ремонта (`SpaceCombatSceneController_ShipAbilities.cs` + 6 `ShipDataSO`)**:
    - На всех кораблях исправлено старое значение `repairAuraRadius: 30 → 7.5`.
    - В `ResolveRepairAuraRadius` добавлено ограничение `5.5..9.5` (до `13.5` с перками).
  - **Расширенные углы поворота пушек (9 `WeaponDataSO`)**:
    - `Weapon_ChainLightning` (Тесла-пушка): `30° → 90°` (`aimTurnSpeed 320`).
    - `Weapon_LaserBlue`, `Weapon_LaserRed`, `Weapon_LaserGreen`: `30° → 75°` (`aimTurnSpeed 280`).
    - `l_Laser_WeaponData`, `l_Laser_Green_WeaponData`: `30° → 65°` (`aimTurnSpeed 260`).
    - `Weapon_PulseStorm`, `Minigan505_WeaponData`, `Minigan505_Green_WeaponData`: `30° → 60°` (`aimTurnSpeed 260`).
  - **Новые враги в реальном пуле спавна**:
    - Скопированы `Enemy_LaserSniper.asset` и `Enemy_EmpInterceptor.asset` в `Assets/Resources/Enemies/`, чтобы `SpawnSurvivalPackEnemy` и налёты на конвой спавнили их в бою.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - `TuneArcsAuraAndEnemyPool.Run`: обновлены 9 оружий, 6 кораблей (`repairAuraRadius 30 → 7.5`), скопированы 2 новых врага в `Assets/Resources/Enemies/`.
  - Визуальную проверку в Play Mode и звук подбора стоит подтвердить в редакторе.

## Контент-пак и удержание: гибридный XP, вакуум при зачистке, серия убийств, фикс скролла кораблей, автопилот и новое оружие/враги
- Версия: v0.6.277-content-pack-combo-xp-vacuum-ship-scroll-fix
- Что сделано:
  - **Фикс меню выбора кораблей (`StartMenuPresenter.cs`)**:
    - Выяснена причина переполнения и отсутствия ползунка на скриншоте: в живой сцене вызывался `BindHangarPanel()`, а `EnsureShipsScrollView()` был только в `BuildHangarPanel()`.
    - Вынесен общий `EnsureShipsScrollView(shipsFrame, cardsRect)` и подключён к **обоим** путям: жёсткое обрезание через `Mask`, постоянно видимый бирюзовый вертикальный `Scrollbar` (`Permanent`, `scrollSensitivity = 38f`), показ ~2.45 рядов с выглядывающим краем 3-го ряда как подсказкой прокрутки.
  - **Автопилот (`SpaceCombatSceneController_RuntimeLoop.cs`, `AutoPilotController.cs`)**:
    - Добавлен `DeflectAroundStations(...)`: если на пути к точке манёвра/сближения стоит союзная или вражеская база (не являющаяся целью), курс плавно огибает её по касательной дуге.
    - В `TrySelectNearestHostile` добавлен штраф `×4.5` для врагов за союзной станцией (`IsBlockedByAlliedStation`).
    - `BuildAutopilotManeuverPoint` переведён на непрерывное плавное движение по дуге вместо резкого переключения стороны.
  - **Гибридные орбы опыта + Авто-вакуум при зачистке (`CombatService.cs`, `ScrapPickupBehaviour.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - В обычном режиме: **30% XP сразу + 70% сферами опыта** (переиспользован существующий `XpOrbPickupBehaviour.Spawn` с магнитом и размерами под обычных/элиток).
    - При открытии портала после зачистки сектора (`postCombatPortalOpen = true`) запускается `VacuumAllPickupsToPlayer()` — весь лом и сферы опыта автоматически ускоряются и притягиваются к игроку.
  - **Система серии убийств / комбо (`KillComboTracker.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - Цепочка убийств в окне `5.0с` растит `СЕРИЯ x2..xN` и бонус к XP и лому (`+5%` за уровень серии, до `+50%`), с анимированным значком и полоской таймера наверху экрана.
  - **Контент-пак: экипировка нового оружия + 2 новых врага**:
    - Новое оружие выдано в логичные стартовые сборки: `AeXia_ShipData` → 2× `Weapon_LaserBlue`, `Ship_Ghost` → 2× `Weapon_EmpBlaster`, `Ship_Centurion` → 2× `Weapon_LaserGreen`.
    - Созданы 2 новых архетипа врагов: `Enemy_LaserSniper.asset` («Лазерный снайпер» с `Weapon_LaserRed`) и `Enemy_EmpInterceptor.asset` («ЭМИ-перехватчик» с `Weapon_EmpBlaster`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - `ContentPackVarietySetup.Run`: `EQUIPPED` 3 корабля + `CREATED_ENEMY` 2 новых врага.
  - Финальный `unity recompile` и `git push` выполнены (см. ответ). Визуальную проверку в Play Mode нужно подтвердить в редакторе.

## Кротовые норы, сканер секторов, событие «Конвой», скроллы UI, перки навыков и яркие взрывы
- Версия: v0.6.276-wormholes-scanner-convoy-scrolls-skill-perks-bright-explosions
- Что сделано:
  - **Карта секторов (`SectorMapController.cs`, `SectorMapNode.cs`, `SectorEffectType.cs`, `SectorMapPresenter.cs`)**:
    - Добавлены редкие **кротовые норы** (`isWormhole`, `НОРА`, переход на +2..3 ряда вперёд и смену ветки, фиолетовый узел и подсказка).
    - **Событие в каждом промежуточном секторе**: убраны пустые сектора (`ConvoyEscort`, `AlliedDefense`, `MeteorStorm`, `GravityWell`, `BlackHole`).
    - **Подсказки и тайные сектора (`?`) + сканер корабля**: ~32% дальних узлов скрыты до приближения в радиус сканера (`2` ряда / `3` колонки). На раскрытых узлах показаны короткие бейджи (`КОНВОЙ`, `ЗАЩИТА`, `МЕТЕОР`, `ГРАВ.`, `Ч.ДЫРА`, `НОРА`, `БОСС`).
  - **Новое событие «Сопровождение конвоя» (`ConvoyEscortEventController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - Союзный транспорт движется к маяку прыжка, в кольце эскорта ускоряется и восстанавливается, периодически прилетают варп-рейдеры; награда `+95` лома и `+опыт`.
  - **Прокрутка кораблей (`StartMenuPresenter.cs`)**:
    - Сетка корпусов флота обёрнута в `ScrollRect` + `RectMask2D` + `ContentSizeFitter` + тонкий вертикальный скроллбар; карточки сохраняют комфортную высоту при любом количестве кораблей.
  - **Панель Обзора (`CombatHudPresenter.cs`, `CombatCameraController.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - Исправлен баг `overviewScrollRect.scrollSensitivity = 0f` → `34f`, добавлен `RectMask2D`, скролл не зумит камеру при наведении на панель Обзора.
    - Добавлен выделенный блок **СОБЫТИЯ СЕКТОРА** в самом верху панели Обзора (над списком врагов/станций) с янтарной рамкой при активном событии (без спама `EnsureBorder` каждый кадр).
  - **Дроны в ангаре (`CompanionDrone.cs`)**:
    - `SetCombatVisualActive(false)` теперь выключает `Thruster`, `ShipThrusterEffect`, все дочерние `SpriteRenderer` (кроме HP-бара) и `ParticleSystem` — пламя больше не светится внутри корабля игрока.
  - **Зум во время варпа (`SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - В ветке `IsSectorWarpInProgress()` добавлен `combatCameraController?.Tick(deltaTime)`.
  - **Плавный варп-прыжок, Стазис-поле и перки на все навыки (`SpaceCombatSceneController_ShipAbilities.cs`, `ShipSkillLoadoutService.cs`, `PlayerStats.cs`, `PlayerModuleController.cs`, `PlayerProgressionController.cs`)**:
    - `ShipTeleportAnimator` заменён на плавный кубический `glide` (`0.28s`) с растяжением по курсу, чтобы камера не дёргалась резко.
    - `StasisField`: дальность активации `14f → 26f`, радиус `8.5f → 11.5f`, перезарядка `9.5с → 6.5с`.
    - Добавлены статы `BonusSkillCooldownReduction`, `BonusSkillPowerMultiplier`, `BonusSkillRadiusMultiplier` и 3 новые карточки улучшения при повышении уровня («Ускорение навыков», «Мощь навыков», «Радиус навыков»), влияющие на все навыки корабля.
  - **Яркие взрывы (`ShipDeathExplosionVfx.cs`)**:
    - Усилено золотисто-белое аддитивное ядро, огненный ореол, добавлено расширяющееся кольцо ударной волны `LineRenderer` (`ShockwaveRing`) и более мощный локальный свет взрыва.
  - **Новое оружие (`Assets/DataSO/Weapons/...`, `ModuleInventoryPanelController.cs`, `SpaceCombatTextCatalog.cs`)**:
    - Созданы 4 новых `WeaponDataSO`: `Weapon_LaserBlue` («Синий лазер»), `Weapon_LaserRed` («Красный лазер»), `Weapon_LaserGreen` («Зелёный лазер»), `Weapon_EmpBlaster` («ЭМИ-бластер»).
- Проверка:
  - `CreateNewWeaponsPack.Run`: созданы все 4 ассета оружия.
  - Финальный `unity recompile` выполняется перед коммитом (см. ответ).
  - Визуальную проверку в Play Mode нужно подтвердить в редакторе.

## Портал под кораблём, мини-дуги тесла-пушки, анимации телепорта и тарана, ЭМИ ×2, редкие станции и трастеры дронов
- Версия: v0.6.275-portal-layer-tesla-arcs-teleport-ram-and-drone-thrusters
- Что сделано:
  - **Портал больше не просвечивает сквозь корабль (`SpaceCombatSceneController_WorldSetup.cs`)**:
    - Понижены `sortingOrder`: `PortalVortex` и fallback-кольцо `3 → 1`, `PortalCoreGlow` `2 → 0`, `GateVortexParticles` `5 → 2`.
    - Снижена засветка центрального света портала `PortalCorePointLight` (`intensity 0.85 → 0.45`, `radius 14 → 9`).
  - **Портал после зачистки и защита от залипания флага (`SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - При `postCombatPortalOpen == true` неактивный `gateTransform` принудительно активируется рядом с кораблём игрока (`+8` по Y).
    - Добавлен сброс зависшего `homePortalTransitionTriggered`, если `!postCombatPortalOpen && !hasPendingPortalUi && !IsHomeSectorActive()`.
  - **Тесла-пушка (`TeslaCoilSparkVfx.cs`)**:
    - Крохотные крестообразные блики заменены на 3 ломаные аддитивные мини-дуги `LineRenderer` (`TeslaMiniArc_0..2`, `sortingOrder = 14`, `_Intensity = 1.55`).
  - **ЭМИ, Телепорт и Таран (`SpaceCombatSceneController_ShipAbilities.cs`)**:
    - Радиус ЭМИ увеличен вдвое (`9.5f → 19.0f`).
    - Телепорт анимирован через `ShipTeleportAnimator` (`0.16s` сжатие/вытяжение при исчезновении → перенос и поворот → `0.20s` появление).
    - Тяжёлый таран переведён на `HeavyRamAnimator`: плавный рывок носом вперёд (`0.22s`, `SuppressMovementRotation = true`, форсаж `1.5f`, взрыв/отбрасывание/стан при контакте).
  - **Редкость станций (`SpaceCombatSceneController_SectorSpawning.cs`)**:
    - Случайный шанс появления союзной станции в обычных секторах снижен `0.22f → 0.10f`.
  - **Трастеры дронов (`CompanionDrone_Default.prefab`, `CompanionDrone.cs`)**:
    - Убран старый ракетный префаб (`engineVfxPrefab = null`, `enableParticleVfx = false`, `useFallbackWhenPrefabMissing = false`).
    - На якоря `Engine_Fire_L` и `Engine_Fire_R` установлены современные шейдерные сопла `BoosterFlame_DockTeal` (`SpaceFrontier/SpaceBoosterFlame2D`, материал `SpaceThruster_DockTeal_Ion`, `sortingOrder = 44` при корпусе `45`, масштаб `(0.39, 1.00, 1.00)`).
    - В `CompanionDrone.cs` подключён `ShipThrusterEffect.SetIntensity(...)` от реальной скорости движения дрона.
- Проверка:
  - `unity command script run UpgradeCompanionDroneThrusters.Run`: `OK: attached=2, bodySpriteSize=(1.41, 1.93, 0.20), bodySort=45, flameSort=44, flameScale=(0.39, 1.00, 1.00)`.
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `success: true`, `failed: false`, `errors: []`.
  - Визуальную проверку в Play Mode нужно подтвердить в редакторе.

## 2D варп по курсу корабля, точный центр дока, мягкий свет станций, фикс выживания и искры тесла-пушки
- Версия: v0.6.274-2d-heading-warp-dock-bay-exact-survival-fixes-and-tesla-sparks
- Что сделано:
  - **Точный центр голограммы порта (`ShipDock.cs`)**:
    - Пересчитаны координаты отверстия `Space dock_1_0` с учётом `sprite.rect = (1, 5, 978, 1019)` внутри текстуры `1024×1024`: `center = (-0.006, 0.105)`, `size = (2.520, 5.628)`.
    - Установлены `holoBayOffset = (-0.006, 0.105)` и `holoBaySize = (2.56, 5.55)` — и вынесены в **Inspector** (`ShipDock`), чтобы при желании можно было сдвинуть за секунду.
  - **Станция и док без «перевдавленного» рельефа (`SpaceVolumetricMaterialUtility.cs`)**:
    - Для `Station` и `Dock` снижены `_BumpStrength` (`3.45 → 1.35 / 1.45`), `_DetailSharpen` (`0.38 → 0.05 / 0.06`), `_EdgeBevel` (`0.94 → 0.42 / 0.46`) и `_SpecularStrength` (`0.74 → 0.28 / 0.30`).
  - **Точечный 3D-свет портала с тенью на задней части корабля (`SpaceVolumetricSprite2D.shader`, `SpaceCombatSceneController_WorldSetup.cs`)**:
    - Усилена разница между освещённой и теневой стороной (`pow(dot(N, L) * 0.94 + 0.06, 1.85)`, `z = max(0.55, r * 0.09)`), портал `PortalCorePointLight` ограничен (`intensity 1.35 → 0.85`, `radius 28 → 14`).
  - **2D варп по курсу корабля (`WarpTunnel2D.shader`, `WarpStreakOverlay.cs`)**:
    - Переделан из радиального луча «в экран» в **2D гиперпространственный поток** по вектору полёта (`_Heading`), летящий прямо в нос корабля (3 разреженных слоя параллакса: синий/бирюзовый/белый/золотой/фиолетовый + лёгкий отблеск спереди).
  - **Молния и лазер дрона (`CombatService.cs`) + искорки тесла-пушки (`TeslaCoilSparkVfx.cs`, `PlayerShipController.cs`)**:
    - Центральная линия молнии тоньше на ~30% (`0.22/0.14 → 0.15/0.10`), ореол `LightningHalo` без изменений.
    - Лазер дрона одинаково яркий от основания до цели (`startColor/endColor` `0.96/0.95`).
    - Добавлен компонент `TeslaCoilSparkVfx` с мелкими мерцающими искорками на стволах Tesla/Lightning/Shock.
  - **Карта секторов (`SectorMapController.cs`)**:
    - Старт и босс случайно появляются слева/по центру/справа, расширен шаг переходов (`±2`), благодаря чему пути иногда пересекаются.
  - **Портал и редкость станций (`SpaceCombatSceneController_SectorSpawning.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`)**:
    - Союзные станции больше не спавнятся в каждом секторе: гарантированно в `Home`/`Repair`/`AlliedDefense`, в остальных боевых секторах — ~22%.
    - Если игрок улетел дальше `42` единиц от открытого портала в зачищенном секторе, портал стабилизируется рядом (`+10` по Y), чтобы не пропадал.
  - **Режим выживания (`SpellBrigadeSurvivalDirector.cs`)**:
    - Исправлена постоянно полная синяя верхняя полоска XP (а также полоски босса и кулдауна): назначен белый `Sprite`, без которого `Image.Type.Filled` игнорирует `fillAmount`.
    - Исправлена причина вылета/фризов: убран ежекадровый вызов `MenuTheme.EnsureBorder` и `onClick.RemoveAllListeners/AddListener` на всех чипах умений (теперь только при смене `BoundId`).
    - Добавлены мини-боссы с эскортом каждые 45 сек.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: []`, `failed: false`.
  - `VerifyRound2.Run`: `VolumetricSprite2D:True(0) WarpTunnel2D:True(0) HealWave2D:True(0) DockHoloField2D:True(0) AdditiveGlow2D:True(0) | planetIgnoresLight=True`.
  - Визуальную проверку в Play Mode нужно подтвердить в редакторе.

## Рельеф как в Laigter, планеты без вспышек, светящаяся тесла, огненные взрывы, зелёный ремонт, 2D варп и физика поворота
- Версия: v0.6.273-laigter-relief-tesla-glow-fire-explosions-green-heal-and-physics
- Что сделано:
  - **Рельеф и контраст теней как в Laigter + исключение планет из локального света (`SpaceVolumetricSprite2D.shader`, `SpaceVolumetricMaterialUtility.cs`, 4 ship `.mat`)**:
    - Усилен контраст ключевого направленного света и теневой стороны (`_BumpStrength 3.45`, `_KeyColor 1.28/1.24/1.16`, `_AmbientColor 0.28/0.33/0.44`, `_TopLightColor 0.42/0.48/0.60`, `_SpecularPower 26`, `_SpecularStrength 0.72`).
    - Планеты на фоне (`_SphereMode > 0.5`) теперь **полностью игнорируют** `SpacePointLight2D` — вспышки молний и взрывов их не засвечивают.
    - Затухание локального света сделано более точечным и скульптурным (`pow(1 - d/R, 2.15)`), без светомузыки на весь сектор.
  - **Светящаяся тесла-пушка и локальный свет (`CombatService.cs`)**:
    - Молнии и лазеры переведены на аддитивный `SpaceFrontier/AdditiveGlow2D` (`_Intensity = 1.28`), у молнии добавлен внешний светящийся ореол (`LightningHalo`).
    - Радиус вспышки молнии сокращён **`22 → 6.5`**, лазера **`18 → 5.5`**, без засвета всего сектора.
  - **Огненные взрывы вместо «белых шариков с мукой» (`ShipDeathExplosionVfx.cs`, `CombatSpellAndVfxController.cs`)**:
    - Компактное золотисто-оранжевое ядро + насыщенный красно-оранжевый внешний фронт + тёмный угольный дым для контраста + оранжевые осколки. Интенсивность аддитива снижена `1.65 → 0.88`, радиус света ограничен `5.5..11`.
  - **2D варп-туннель (~на 80% меньше полосок) (`WarpTunnel2D.shader`, `SectorWarpController.cs`)**:
    - 2 разреженных чистых радиальных слоя (`step(0.80/0.86)`), мягкий приглушённый центр (`coreFlash 0.34`), `WarpTunnelHullLight` снижен `1.35 → 0.72` (радиус `18`).
  - **Зелёный ремонт под кораблями и реальное лечение дронов Валькирии (`HealWave2D.shader`, `SpaceCombatSceneController_ShipAbilities.cs`)**:
    - Перенесён на самый нижний слой (`sortingOrder = -2` — под кораблями и снарядами).
    - Насыщенный зелёный цвет, тонкая нежная линия волны и плавающие зелёные плюсики `+`.
    - Усилен хил союзных дронов (`Mathf.Max(0.14, 5×)` щит, `0.10` броня, `0.08` корпус) и станций, чтобы ремонт был заметным.
  - **Точный центр голограммы порта (`ShipDock.cs`)**:
    - По реальным пиксельным замерам внутреннего проёма (`InnerHole center=(-0.353, 0), size=(2.353, 6.241)`) голограмма выровнена: `localPosition = (-0.353, 0, 0)`, `localScale = (2.34, 4.95, 1)`.
  - **Карта секторов (`SectorMapPresenter.cs`)**:
    - При наведении на сектор скрывается движущийся пунктир **только этого сектора** (`d.TargetNode != hoveredNode`), все остальные остаются активными.
  - **Уворот и поворот корабля (`ShipDamageReceiver.cs`, `ShipDataSO.cs`, `PlayerShipController.cs`, `PlayerMovementService.cs`)**:
    - Эффективный шанс уворота игрока снижен (`×0.42`, дефолт `0.06` — теперь ~2–9% в зависимости от корпуса).
    - Нос корабля теперь поворачивается **сразу к заданному направлению** (а не к запаздывающей скорости), удвоена отзывчивость поворота (`×24`, мин. `55`), добавлено подавление бокового скольжения («без эффекта льда»).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: []`, `failed: false`.
  - `VerifyRound2.Run`: `VolumetricSprite2D:True(0) WarpTunnel2D:True(0) HealWave2D:True(0) DockHoloField2D:True(0) AdditiveGlow2D:True(0) | planetIgnoresLight=True (RGBA(0.604, 0.627, 0.678, 1.000) vs RGBA(0.604, 0.627, 0.678, 1.000))`.
  - Визуальную проверку в Play Mode нужно подтвердить в редакторе.

## Голограмма порта, волна лечения, 2D варп-туннель (NMS), яркие взрывы, дальнобойный свет и карта секторов
- Версия: v0.6.272-dock-holo-bay-heal-wave-warp-tunnel-and-map-polish
- Что сделано:
  - **Порт (`ShipDock.cs` + `Assets/Shaders/DockHoloField2D.shader`)**:
    - Убран «белый крестик» из центра отсека (`DockCoreLight` + `DockBeacon_BayL/R/T/B` + `DockBayGlow_*`).
    - Вместо него добавлено единое прозрачное анимированное бирюзовое голографическое поле `DockHoloBayField` на весь синий проём порта (`scanlines`, мягкая сетка, светящаяся кромка).
    - Угловые янтарные маячки уменьшены и приглушены (`core 0.14`, `halo 0.48`, `NavigationBeacon2D`: `_Intensity = 0.82`, примесь белого `0.06`), чтобы не уходили в белый.
  - **Яркие взрывы (`ShipDeathExplosionVfx.cs`, `CombatSpellAndVfxController.cs`)**:
    - Взрыв корабля переведён на аддитивный `SpaceFrontier/AdditiveGlow2D` (`_Intensity = 1.65`) с двойной вспышкой (`Flash` + `OuterFlare`), яркими оранжево-жёлтыми осколками и дальнобойным `SpacePointLight2D`.
    - В `CombatSpellAndVfxController.SpawnExplosion` добавлена аддитивная огненная вспышка (кэшированный материал) + свет, вместо одних колец.
  - **Навык лечения и лишние двойные круги (`SpaceCombatSceneController_ShipAbilities.cs`, `Assets/Shaders/HealWave2D.shader`, `CompanionDrone.cs`, `AlliedRepairBase.cs`)**:
    - Волна ремонта переделана в плоскую расширяющуюся гекс-волну в стиле щитов (`HealWave2D`, прозрачный центр, светящийся край).
    - Волна теперь **реально лечит** союзных дронов (`CompanionDrone.HealFraction`) и союзные станции (`AlliedRepairBase.HealFraction`) в радиусе действия.
    - Убраны дублирующиеся вторые круги (`SpawnSkillPulse`) у ЭМИ и Стазис-поля.
  - **Эффект варпа 2D в стиле No Man's Sky / SpaceCraft (`Assets/Shaders/WarpTunnel2D.shader`, `WarpStreakOverlay.cs`, `SectorWarpController.cs`)**:
    - Создан радиальный перспективный гиперпространственный туннель (синий/бирюзовый/белый/золотой/фиолетовый), расходящийся из точки схода впереди корабля, с плавным fade-in/out и дальнобойным `WarpTunnelHullLight` (`radius = 28`).
  - **Карта секторов (`SectorMapPresenter.cs`)**:
    - Движущиеся фоновые пунктиры (`NextHopGuideLines`) автоматически скрываются при наведении на доступный сектор и возвращаются при уводе курсора — линии не наслаиваются.
    - Маркер игрока («ВЫ» + стрелка) вынесен в отдельный верхний слой `PlayerHereOverlay` поверх всех узлов, увеличен (`28x22`, шрифт `13` в рамке), анимирован (покачивание + пульсация масштаба) и автоматически переворачивается вниз, если над текущей точкой есть другой сектор.
  - **Увеличенная дистанция освещения (`SpaceVolumetricSprite2D.shader`, `ShipDock.cs`, `AlliedRepairBase.cs`, `SpaceCombatSceneController_WorldSetup.cs`, `CombatService.cs`)**:
    - Более плавное дальнобойное затухание (`pow(1 - d/R, 1.35)`) с мягкой компрессией без пересвета.
    - Увеличены радиусы света: док (`22` / углы `16`), станция (`26`), портал (`28`), взрывы (`16+`), добавлен дальнобойный свет на лазеры и молнии (`18` / `22`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: []`, `failed: false`.
  - `VerifyPolishShaders.Run`: `DockHoloField2D: ok=True msgs=0`, `HealWave2D: ok=True msgs=0`, `WarpTunnel2D: ok=True msgs=0`, `VolumetricSprite2D: ok=True msgs=0`, `AdditiveGlow2D: ok=True msgs=0`.
  - Визуальную проверку в Play Mode нужно подтвердить в редакторе.

## Цветные огни порта (фикс белого шейдера), точные координаты и динамический свет в `VolumetricSprite2D`
- Версия: v0.6.271-colored-additive-glow-and-shader-point-lights
- Что сделано:
  - **Исправлен белый/серый цвет всех огней (`Assets/Shaders/AdditiveGlow2D.shader`)**:
    - Без тегов `"LightMode" = "Universal2D"` / `"UniversalForward"` и `"DisableBatching" = "True"` URP 2D игнорировал `SpriteRenderer.color`, из-за чего и бирюзовые, и янтарные маячки рендерились серым `RGBA(0.737, 0.737, 0.737)`.
    - Добавлены проходы `Universal2D` и `UniversalForward`, `DisableBatching = "True"` и `float3 positionOS`. В `NavigationBeacon2D.cs` уменьшена примесь белого (`0.45 → 0.18`) и `_Intensity` (`1.35 → 1.05`). В `CombatGlowUtility.cs` `_Intensity = 0.95`.
  - **Точные координаты огней на порту (`ShipDock.cs`)**:
    - Проверены реальные границы непрозрачных пикселей спрайта `Space dock_1_0` (`localX = [-6.18..5.58], localY = [-4.35..4.07]`) и кластеры нарисованных оранжевых и синих ламп.
    - Все маяки перемещены прямо на реальные лампы порта: янтарные углы ферм `(-2.82, 3.41)`, `(2.16, 3.41)`, `(-2.82, -3.44)`, `(2.17, -3.47)`, боковой маяк жилого модуля `(5.16, 0.03)` и бирюзовые огни внутренней рамки отсека `(-1.65, 0)`, `(0.95, 0)`, `(-0.35, ±2.35)`. Убраны лишние вылетающие за корпус огни и уменьшен центральный ореол.
  - **Реальный цветной свет на кораблях БЕЗ пересвета (`SpacePointLight2D.cs` + `SpaceVolumetricSprite2D.shader`)**:
    - В `SpaceVolumetricSprite2D.shader` добавлен массив до 8 динамических цветных точечных источников (`_SpaceLightCount`, `_SpaceLightPos[8]`, `_SpaceLightColor[8]`), освещающих **реальную карту нормалей** (`diffuse` + `specular`) с мягкой Reinhard-компрессией и потолком `1.22` — пересвет в белый невозможен.
    - Создан лёгкий менеджер `Assets/Scripts/Visuals/SpacePointLight2D.cs` (авто-обновление в `LateUpdate`, без GC-аллокаций).
    - Источники подключены на: ядро и 4 янтарных угла `ShipDock`, зелёное ядро `AlliedRepairBase`, сине-голубое ядро портала `SpaceCombatSceneController_WorldSetup`, затухающую оранжевую вспышку взрывов `ShipDeathExplosionVfx`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: []`, `failed: false`.
  - `DiagnoseWhiteGlow2.Run`: `Cyan_srColor=RGBA(0.145, 0.737, 0.737, 1.000) | Amber_srColor=RGBA(0.737, 0.569, 0.133, 1.000) | msgs=0` (было `RGBA(0.737, 0.737, 0.737)`).
  - `VerifyRealLightAndGlow.Run`: `volMsgs=0 addMsgs=0 | hullUnlit=RGBA(0.627, 0.651, 0.710, 1.000) | hullNearCyan=RGBA(0.694, 0.910, 0.953, 1.000) | hullNearAmber=RGBA(0.902, 0.871, 0.757, 1.000)`.
  - Визуальную проверку в Play Mode нужно подтвердить в редакторе (Aegis рядом с бирюзовым отсеком и янтарными углами порта).

## Вариант B: чистый VolumetricSprite2D без пересвета Light2D и собственные лампы порта
- Версия: v0.6.270-option-b-clean-volumetric-and-dock-lamps
- Что сделано:
  - **Устранён белый пересвет Aegis (портал, варп, полёт)**:
    - `Assets/Prefabs/Ships/Light/Aegis_Prefab.prefab` (`Body`): возвращён с тестового `NativeLit_Test.mat` (`Sprite-Lit-Default`) на `AegisVolumetricNormalMat.mat` (`SpaceFrontier/VolumetricSprite2D`, `_UseBumpMap = 1`).
    - Убрано стекание аддитивных `Point Light 2D` в `CombatGlowUtility.cs`, `ShipThrusterEffect.cs`, `SectorWarpController.cs`, `ShipDeathExplosionVfx.cs`, `CombatService.cs`, `AlliedRepairBase.cs`, `SpaceCombatSceneController_WorldSetup.cs` и префабе `Assets/Prefabs/Effects/GlowStripLight.prefab`. Аддитивные glow-спрайты и яркие вспышки взрывов сохранены.
  - **Найдена и исправлена причина отсутствия света и ламп у порта (`ShipDock`)**:
    - В `ShipDock.prefab` было `showDockTitle: 0`, из-за чего `ShipDock.EnsureDockVisual()` делал ранний `return` **до** вызова `SpaceVolumetricMaterialUtility.ApplyToHierarchy(..., VolumetricSpritePreset.Dock)` и `EnsureDockBeaconsAndHoloGlow(visualRoot)`.
    - Ранний выход убран — теперь порт всегда получает объёмное освещение и собственные огни: мягкое ядро отсека (`DockHoloGlow`, `DockCoreLight`), 4 янтарных габаритных маяка на фермах (`DockBeacon_NW/NE/SW/SE`), бирюзовые огни на арках и грузовой площадке (`ArchN/S`, `PadNW/SW`), малые янтарные огни жилого модуля (`HabN/S`) и ореолы вдоль рамки отсека (`DockBayGlow_L/R/T/B`) на слоях `-16..-12` (выше платформы `-21`, ниже кораблей `5`).
    - `NavigationBeacon2D.cs`: материал маяков переведён с `Sprites/Default` на `SpaceFrontier/AdditiveGlow2D` (`_Intensity = 1.35`).
  - **Выровнено освещение кораблей, станции и порта**:
    - `SpaceVolumetricMaterialUtility.cs` (`Ship`, `Station`, `Dock`) и 4 материала (`AegisVolumetricNormalMat.mat`, `ValkyrieVolumetricNormalMat.mat`, `ShipsVolumetricNormalMat.mat`, `ShipVolumetricNormalMat.mat`) приведены к единому чистому светлому балансу (`_BrightnessBoost 1.22..1.26`, симметричный `Key/Top/Fill`).
    - `SpaceCombatSceneController_WorldSetup.cs`: `EveGlobalLight2D = 1.0`, Bloom `threshold = 0.90 / intensity = 0.30 / scatter = 0.56`, `postExposure = 0.10`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `warnings: 0`, `status: "up_to_date"`.
  - `VerifyOptionB.Run`: `AegisBodyMat=AegisVolumetricNormalMat | Shader=SpaceFrontier/VolumetricSprite2D | UseBump=1 | StripHasLight2D=False | DockOk=True`.
  - Визуальную проверку в Play Mode нужно подтвердить в редакторе (Aegis в портале/варпе и огни порта `ShipDock`).

## Баланс интенсивности света (без пересвета) и общий префаб `GlowStripLight`
- Версия: v0.6.269-balanced-light-and-glow-strip-prefab
- Что сделано:
  - Снижен пересвет от `Additive` `Light2D`:
    - `ShipThrusterEffect.cs`: свет двигателей `0.45..3.2 → 0.14..0.92`, радиус `3.4 → 2.2`, `normalDistance 2.2 → 1.6`.
    - `ShipDock.cs`: `DockCoreLight` `2.8 → 1.25`, радиус `2.6 → 2.2`.
    - `CombatGlowUtility.cs`: `_Intensity` аддитивного glow `1.55 → 1.0`.
    - `SpaceCombatSceneController_WorldSetup.cs`: Bloom `threshold 0.85 → 0.92`, `intensity 0.38 → 0.28`, `scatter 0.62 → 0.56`.
  - Создан единый переиспользуемый префаб **`Assets/Prefabs/Effects/GlowStripLight.prefab`** (текстура `GlowStrip_Tex.png` + материал `AdditiveGlow2D_Strip.mat` + `Light2D` Additive/Accurate) — можно свободно ставить на синие полосы станции, жёлтые огни и в центр порта, меняя цвет и размер прямо в Inspector.
- Проверка:
  - `CreateGlowStripPrefab.Run`: `Created Assets/Prefabs/Effects/GlowStripLight.prefab`.
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: ожидается 0 ошибок.

## Настоящий URP 2D Additive Light2D + Normal Map Accurate + AdditiveGlow2D шейдер
- Версия: v0.6.268-real-additive-light2d-and-normal-relief
- Что сделано:
  - Найдены и устранены 4 корневые причины отсутствия света и перелива нормалей:
    1. **Сломанный аддитивный материал в `CombatGlowUtility.cs`**: `Sprites/Default` не имеет свойств `_SrcBlend`/`_DstBlend` (они игнорировались). Создан настоящий аддитивный URP-шейдер `Assets/Shaders/AdditiveGlow2D.shader` (`Blend SrcAlpha One`, HDR `_Intensity = 1.55`).
    2. **Неверный режим смешивания и выключенные нормали у всех `Light2D`**: в `Renderer2D.asset` индекс `0 = Multiply`, `1 = Additive`, а `m_NormalMapQuality` по умолчанию `Disabled`. Добавлен `CombatGlowUtility.ConfigurePointLight(...)` (`blendStyleIndex = 1`, `overlapOperation = Additive`, `m_NormalMapQuality = Accurate`, `m_NormalMapDistance = 2.8`, `falloffIntensity = 0.55`). Применён на портале, доке, станции, взрывах (`ShipDeathExplosionVfx.cs`), варпе (`SectorWarpController.cs`) и двигателях (`ShipThrusterEffect.cs`).
    3. **Погашенные огни двигателей**: в `ShipThrusterEffect.cs` `EnsureEngineLights` и `UpdateEngineLights` вынесены **до** раннего выхода при `hasShaderFlame == true`, чтобы двигатели с новым шейдерным пламенем снова светили на корпус.
    4. **Почти выключенный Bloom**: в `SpaceCombatSceneController_WorldSetup.cs` Bloom обновлён (`threshold 1.18 → 0.85`, `intensity 0.14 → 0.38`, `scatter 0.48 → 0.62`, `postExposure 0.08 → 0.14`).
  - В `SpaceVolumetricMaterialUtility.cs` пресеты `Ship`, `Station`, `Dock` выровнены к светлому чистому уровню (без провала яркости у порта и кораблей).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.
  - `VerifyLight2DFields.Run`: `m_NormalMapQuality=Accurate, m_NormalMapDistance=2.8, blendStyleIndex=1, overlap=Additive, publicQuality=Accurate, publicDist=2.8, additiveShader=True`.

## Видимое свечение центра порта и тень под каждым новым орудием
- Версия: v0.6.264-dock-glow-order-and-weapon-shadow-fix
- Что сделано:
  - `Assets/Scripts/Combat/Spawning/ShipDock.cs`: свечение `DockHoloGlow` и `DockCoreLight` поднято со слоя `-18/-17` (было спрятано под полом дока) на слой **`-2/-1`** (прямо над платформой и под кораблями на слое `5`), усилена яркость/альфа и радиус свечения центра.
  - `Assets/Scripts/Player/PlayerShipController.cs`: добавлен вызов `WeaponDropShadow2D.EnsureOn(visual)` сразу после создания нового `WeaponVisualInstance` в `AttachWeaponVisual()` (раньше тень вешалась только на старый `firstExisting`, который тут же удалялся).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: ожидается 0 ошибок.

## Упрощённое окно настройки света и нормалей (`Tools → Space Frontier → Свет и нормали`)
- Версия: v0.6.263-simple-light-and-normal-tool
- Что сделано:
  - Переработан `Assets/Scripts/Editor/ShipNormalMapTool.cs` (открывается через `Tools → Space Frontier → Свет и нормали`, оставлен алиас `Tools → Ship → Normal Map Tool`):
    - **Простой режим:** 3 пресета света в 1 клик (**«Яркий дневной»**, **«Красочный космос»**, **«Мрачный»**), которые сразу обновляют `ShipsVolumetricNormalMat`, `ValkyrieVolumetricNormalMat` и `AegisVolumetricNormalMat`, плюс 3 понятных ползунка (*Рельеф нормалей*, *Яркость*, *Сила блика*) и кнопка открытия материала в Inspector.
    - **Полный режим** (раскрываемый список): направление солнца, цвета ключа/верха/заполнения/ambient, резкость блика, контурный свет (Rim) и фаска краёв.
    - Упрощённый блок назначения карты нормалей на любой префаб корабля (полностью на русском).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: ожидается 0 ошибок.

## Свечение (additive glow) и локальные Point Light 2D для источников света
- Версия: v0.6.262-glow-and-light2d-sources
- Что сделано:
  - Завершена проверка и фиксация правок освещения (внесены в предыдущем коммите `d52fbf2`):
    - Создан хелпер `CombatGlowUtility.cs` (аддитивный glow-спрайт + локальный `Point Light 2D`).
    - Портал/врата (`SpaceCombatSceneController_WorldSetup.cs`): свечение центра + `Point Light 2D`.
    - Док/порт (`ShipDock.cs`) и союзная станция (`AlliedRepairBase.cs`): свечение + `Point Light 2D`.
    - Взрывы (`ShipDeathExplosionVfx.cs`) и попадания (`CombatService.cs`): вспышка-свет с затуханием.
    - Варп-полосы (`WarpStreakOverlay.cs`, `SectorWarpController.cs`): аддитивный материал и свет, следующий за кораблём.
    - Двигатели (`ShipThrusterEffect.cs`): `Point Light 2D` на якорях выхлопа с модуляцией по тяге (исправлен вызов `gameObject.AddComponent`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `status: up_to_date`, `errors: 0`, `warnings: 0`, `failed: false`.

## Карта нормалей для всех кораблей из атласа `1 ships.png`
- Версия: v0.6.261-ships-normal-map-all
- Что сделано:
  - **Перенос нормали:** новая карта нормалей из Laigter (`E:\Загрузки\Laigter\тест\1 ships_n.png`) скопирована в `Assets/Sprites/Ships/1 ships_n.png`. Старая версия сохранена как `1 ships_n_v1.png` (по решению владельца). Примечание: MD5 новой и старой карты идентичны — это тот же файл; главная ценность изменения — распространение нормалей на все корабли, а не на только Valkyrie/Aegis.
  - **Импорт текстуры:** `1 ships_n.png` → `TextureImporterType.NormalMap`, `sRGB off` (линейное пространство), `mipmap off`, `compression Uncompressed` (иначе артефакты на нормалях). Размеры 1008×1040 совпадают с diffuse-атласом `1 ships.png` — UV под-спрайтов совпадают, рельеф ляжет ровно на корпуса.
  - **Общий материал:** создан `Assets/Materials/ShipsVolumetricNormalMat.mat` (шейдер `SpaceFrontier/VolumetricSprite2D`, пресет `Ship` из `SpaceVolumetricMaterialUtility`, `_BumpMap = 1 ships_n`, `_UseBumpMap = 1`). Rантайм-защита `ShouldSkipRenderer` (material с `_UseBumpMap > 0.5` не перезаписывается) не даёт `ApplyToHierarchy` затереть материал при спавне.
  - **Назначение на корпуса:** материал назначен на рендерер `Body` у всех префабов, использующих атлас `1 ships.png`: **AeXia, Ghost** (Light), **Centurion** (Medium), **Archon, Titan** (Destroyer), **Leviathan** (Dreadnought), а также враги **E1, Elite_E1, AxeMini, Tonna**. Valkyrie и Aegis оставлены на своих отдельных материалах (`ValkyrieVolumetricNormalMat`/`AegisVolumetricNormalMat`, ссылаются на `1 ships_n_v1`).
  - **Не затронуты:** Tempest, Boss, Test_Nor (используют другие спрайты, не `1 ships.png` — нормаль из этого атласа на них не ляжет); дроны Dron_L1/Elite_Dron_L1 (атлас `Ships drone.png`).
  - Бекап затронутых префабов: `_CodexBackups/20261225-ships-normal-map/`.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: `errors: 0`, `warnings: 0`, `failed: false`.
  - `unity command script eval` (verify): все 10 префабов → `mat=ShipsVolumetricNormalMat useBump=1 bump=1 ships_n`.
  - Визуальный осмотр объёма кораблей в play mode — на стороне пользователя.

## Восстановление Sprite-Lit-Default после правки в инспекторе + нормал-материал Aegis
- Версия: v0.6.260-aegis-normal-map-restore
- Что сделано:
  - **Инцидент:** в инспекторе общий пакетный материал `Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat` был изменён (шейдер на `2D/RenderAs2D-Flattening` + `_NormalMap = Gemini_..._n`) — все спрайты проекта на этом материале пропали. Материал восстановлен через `git checkout` (проверено: `shader=Sprite-Lit-Default`, `_NormalMap=NULL`).
  - **Aegis по правильному пути:** создан отдельный `Assets/Materials/AegisVolumetricNormalMat.mat` (`SpaceFrontier/VolumetricSprite2D`, `_BumpMap = 1 ships_n`, `_UseBumpMap = 1`); `Assets/Prefabs/Ships/Light/Aegis_Prefab.prefab`: Body переключён с общего `Sprite-Lit-Default` на новый материал. Проверено: слоты `1 ships_11` и `1 ships_n_11` совпадают (rect 351,258,318×174).
  - Бекап: `_CodexBackups/20261224-valkyrie-normal-map/Aegis_Prefab.prefab.before-aegis-fix`.
- Проверка:
  - `unity command script eval`: `aegisBody=AegisVolumetricNormalMat bump=1 ships_n | defaultShader=Sprite-Lit-Default defaultNormal=NULL`.
  - Спрайты в сцене должны быть видимы снова; визуальный осмотр — на стороне пользователя.

## Инструмент Normal Map Tool + настоящая карта нормалей для Валькирии
- Версия: v0.6.259-normal-map-tool
- Что сделано:
  - `Assets/Sprites/Ships/1 ships_n.png.meta`: атлас нормалей переведён в **`Normal Map`** (sRGB off). Проверено: слот `1 ships_n_14` (rect 384,11,289×154) **точно совпадает** со спрайтом `1 ships_14` (Валькирия) в оригинальном атласе `1 ships.png`, размеры обоих атласов одинаковы (1008×1040) — UV совпадают, рельеф ляжет ровно на корпус.
  - `Assets/Materials/ValkyrieVolumetricNormalMat.mat`: `_BumpMap` переключён с временной карты Gemini на `1 ships_n`.
  - Создан редакторский инструмент `Assets/Scripts/Editor/ShipNormalMapTool.cs` (**меню `Tools/Ship/Normal Map Tool`**): выбираешь префаб корабля + текстуру нормалей → кнопка **Apply** сама исправляет импорт текстуры (Normal Map/sRGB off), создаёт или обновляет материал `<Ship>VolumetricNormalMat` (шейдер `SpaceFrontier/VolumetricSprite2D`, пресет Ship), настраивает `_BumpMap`/`_UseBumpMap`/`_BumpStrength` и назначает материал рендереру корпуса (`Body`) внутри префаба. Есть кнопка **Check import** для быстрой диагностики.
  - Бекап: `_CodexBackups/20261224-valkyrie-normal-map/`.
- Проверка:
  - `unity recompile`: `errors: 0`, `failed: false`.
  - `unity command script eval`: `1 ships_n.png` → `texType=NormalMap sRGB=False`; `Valkyrie_Prefab/Body` → `ValkyrieVolumetricNormalMat`, bump=`1 ships_n 1008x1040`.
  - Визуальный осмотр объёма Валькирии — на стороне пользователя.

## Валькирия: объёмный корпус с картой нормалей по образцу Test_Nor
- Версия: v0.6.258-valkyrie-normal-map
- Что сделано:
  - Создан материал `Assets/Materials/ValkyrieVolumetricNormalMat.mat` (шейдер `SpaceFrontier/VolumetricSprite2D`, пресет `Ship`, `_UseBumpMap = 1`) — отдельный от `ShipVolumetricNormalMat`, чтобы настройки рельефа Валькирии не влияли на Test_Nor.
  - `Assets/Prefabs/Ships/Medium/Valkyrie_Prefab.prefab`: у рендерера `Body` материал заменён с `Sprite-Lit-Default` на `ValkyrieVolumetricNormalMat`.
  - В `_BumpMap` временно указана карта `Gemini_Generated_Image_572b1bb5c35699f0_n` — собственной карты нормалей для спрайта Валькирии (`1 ships.png`) в проекте пока нет; при появленииdedicated `_n`-текстуры достаточно подставить её в `_BumpMap` материала.
  - Рантайм-защита из v0.6.257 (`ShouldSkipRenderer` в `SpaceVolumetricMaterialUtility.cs`) не даёт `ApplyToHierarchy` затереть этот материал при спавне корабля.
  - Бекап: `_CodexBackups/20261224-valkyrie-normal-map/`.
- Проверка:
  - `unity command script eval` (после `AssetDatabase.Refresh`): `Valkyrie_Prefab/Body` → `bodyMat=ValkyrieVolumetricNormalMat|shader=SpaceFrontier/VolumetricSprite2D|useBump=1|bump=Gemini_Generated_Image_572b1bb5c35699f0_n`.
  - Компиляция не затронута (правил только ассеты), визуальный осмотр — на стороне пользователя.

## Префаб Test_Nor с внешней картой нормалей для объёмного корпуса
- Версия: v0.6.257-test-nor-normal-map
- Что сделано:
  - `Assets/Art/Ship/Gemini_Generated_Image_572b1bb5c35699f0_n.png.meta`: карта нормалей переведена из `Sprite` в **`Normal Map`** (`textureType: 1`), sRGB отключён (линейное пространство — иначе `UnpackNormal` декодирует нормали неверно), помечена как внешняя (`externalNormalMap: 1`).
  - Создан материал-пример `Assets/Materials/ShipVolumetricNormalMat.mat` на шейдере `SpaceFrontier/VolumetricSprite2D` с параметрами пресета `Ship` из `SpaceVolumetricMaterialUtility` + `_BumpMap = Gemini_Generated_Image_572b1bb5c35699f0_n` и `_UseBumpMap = 1`. Шейдер уже поддерживал внешние нормали (`_UseBumpMap`/`_BumpMap`) — новый шейдер не потребовался.
  - `Assets/Prefabs/Ships/Test_Nor.prefab`: у рендерера `Body` материал заменён с `Sprite-Lit-Default` на `ShipVolumetricNormalMat` (спрайт `Gemini_Generated_Image_572b1bb5c35699f0` уже был назначен).
  - `Assets/Scripts/Visuals/SpaceVolumetricMaterialUtility.cs`: в `ShouldSkipRenderer` добавлено правило — материалы с явно включённым `_UseBumpMap > 0.5` **не перезаписываются** общим пресет-материалом при `ApplyToHierarchy`/`ApplyToRenderer` (иначе `PlayerShipController`/`EnemySpawner` в play mode теряли бы авторскую карту нормалей).
  - Бекап затронутых файлов: `_CodexBackups/20261224-test-nor-normal-map/`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false` (58 warnings — все предсуществующие CS0618/CS0162, не связанные с правкой).
  - `unity command script eval`: материал импортирован (`shader=SpaceFrontier/VolumetricSprite2D`, `useBump=1`, `bump=Gemini_Generated_Image_572b1bb5c35699f0_n`); текстура `texType=NormalMap, sRGB=False`; на `Test_Nor/Body` материал `ShipVolumetricNormalMat`.
  - Play-mode визуальный осмотр объёма/рельефа по карте нормалей — на стороне пользователя (префаб-пример для ручной проверки).

## Отключение молний при выкл. оружии, VFX стазиса/ЭМИ, ×3 телепорт и ×4 урон босса
- Версия: v0.6.256-idle-off-vfx-emp-stasis-tp3x-boss4x
- Что сделано:
  - **Молнии не бьют при выключенном оружии:** в `CombatSpellAndVfxController.cs` добавлена проверка `anyWeaponEnabled` — если все слоты оружия переключены в `OFF`, автоматические молнии/нова/умения перестают срабатывать.
  - **Визуал ЭМИ и Стазиса:** в `SpaceCombatSceneController_ShipAbilities.cs` добавлен компонент `RingPulseVfx2D` — **ЭМИ** выпускает яркое расширяющееся голубое кольцо ударной волны, а **Стазис** оставляет пульсирующее фиолетово-синее поле на все `4.5` сек действия замедления.
  - **Дистанция Телепорта ×3:** `desiredDistance` в `TryActivateTeleportBehindTarget` умножена на `3f`.
  - **Урон навыков босса ×4:** в `BossAbilityController.cs` урон тарана увеличен `950 → 3800`, урон медленных ракет `460 → 1840`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: ожидается 0 ошибок.

## Уменьшение зоны спасения в префабе, рабочий выбор навыка и описания всех умений
- Версия: v0.6.255-rescue-zone-18-and-skill-tooltips
- Что сделано:
  - `Assets/Prefabs/Bases/AlliedRepairBase/AlliedRepairBase_Prefab.prefab` и `AlliedRepairBase.cs`: `defenseZoneRadius` снижен с **`48`** (было зашито в префабе!) до **`18`** — зона спасения теперь компактная и аккуратно помещается на экране.
  - `Assets/Scripts/Combat/UI/ModuleInventoryPanelController.cs`:
    - Ячейка бортового навыка (`КОРП` / `[6]`) теперь читает выбранный игроком навык через `ShipSkillLoadoutService.ResolveSkillStats(...)` (раньше жёстко брала `ship.shipAbility` и отображала все навыки кроме рем. ауры как «Телепорт»).
    - По клику ЛКМ на ячейку `КОРП` навык можно переключать прямо из меню снаряжения.
    - В тултипы бортового навыка и всех 5 боевых умений (`Цепная молния`, `Плазменная нова`, `Орбитальные спутники`, `Метеорный удар`, `Энергетический залп`) добавлены полноценные русские/английские описания.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Фикс 4 дронов у Эгиды, навыков, дистанции автопилота, слоёв снарядов/босса и анимации карты
- Версия: v0.6.254-escort-fix-skill-range-map-boss
- Что сделано:
  - **4 дрона у Эгиды:** в `SpaceCombatSceneController_SectorSpawning.cs` (`SpawnAlliedEscortShipsIfNeeded`) отключён скрытый автоспавн 3 копий дрона игрока в секторах со словом «Союз» — количество дронов теперь строго равно ангару корабля (у Эгиды = 1).
  - **Выбранные навыки корабля:** в `ShipSkillLoadoutService.cs` нормализован ключ `PlayerPrefs` (убран суффикс `(Clone)`/пробелы), чтобы выбор из главного меню гарантированно совпадал со спавном в бою.
  - **Дистанция автопилота:** в `SpaceCombatSceneController_RuntimeLoop.cs` (`TryGetPrimaryWeaponEnvelope`) автопилот теперь ориентируется не на самую дальнюю пушку, а на смесь минимальной и средней дистанции (`Mathf.Lerp(minRange, avgRange, 0.45f)`), чтобы работало всё вооружение.
  - **Слои снарядов и эффектов:** в `CombatService.cs` `sortingOrder` снарядов поднят с `6` до **`14`**, а трейлов — с `5` до **`13`** (над корпусами и оружием).
  - **Босс и его телеграфы:** в `BossAbilityController.cs` все предупредительные зоны опущены под корабли (`sortingOrder 1/2/3` вместо `14/15/16`), убран первый круг залпа перед запуском ракет, а скорость ракет `BossSlowRocket` увеличена (`4.2f → 6.4f`).
  - **Анимация полосок на карте секторов:** в `SectorMapPresenter.cs` штрихи первых направляющих линий (`BuildNextHopGuideLines`) теперь плавно бегут от текущего сектора к доступным целям; скорость зависит от дистанции (`26..68 px/s`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: ожидается 0 ошибок.

## Спрайты лома из `m_v2.png` с подсветкой и иконкой в HUD
- Версия: v0.6.253-scrap-mv2-sprites-glow-and-icon
- Что сделано:
  - `Assets/Scripts/Combat/Pickups/ScrapVisualConfig.cs` + `Assets/Resources/ScrapVisualConfig.asset`: отобраны **30 вариантов металлических обломков** из `Assets/Art/Other/m_v2.png` (иконка: `m_v2_3`).
  - `Assets/Scripts/Combat/Pickups/ScrapPickupBehaviour.cs`: вместо жёлтой монетки лом теперь получает случайный спрайт из `ScrapVisualConfig`, нормализованный размер `0.50`, плавное вращение в невесомости и пульсирующую золотисто-янтарную подсветку (`ScrapGlow` на общем материале).
  - `Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs`: в плашку `ScrapBadge` слева добавлена иконка лома (`ScrapIcon`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.
  - `CreateScrapVisualConfig.Run`: `Created Assets/Resources/ScrapVisualConfig.asset with 30 scrap sprites (icon: m_v2_3).`

## Туманности скрытности, эффект варп-прилёта врагов и фикс лимита дронов Эгиды
- Версия: v0.6.252-stealth-nebula-warpin-and-aegis-drone-cap
- Что сделано:
  - `Assets/Scripts/Visuals/StealthNebulaZone2D.cs`: создан компонент процедурной дрейфующей туманности — враги внутри маскируются (`alpha = 0.08`), пока игрок не подлетит ближе `revealDistance`.
  - `Assets/Scripts/Visuals/EnemyWarpInEffect2D.cs` + `Assets/Scripts/Combat/Spawning/EnemySpawner.cs`: при появлении каждого врага/эскадрильи (и босса) проигрывается эффект гиперпространственного прилёта (вспышка + схлопывающийся луч + плавное увеличение корпуса; бирюзовый для обычных, янтарный для боссов).
  - `Assets/Scripts/Combat/Drones/CompanionDroneService.cs`: исправлен порядок сброса `bonusDroneSlots = 0` — проверка `lastShipData != shipData` перенесена **до** присваивания `lastShipData = shipData;` (раньше всегда была `false`).
  - `Assets/DataSO/Ships/Light/Aegis_ShipData.asset`: `maxDroneSlots` выставлен в `1` (строго под ангар Эгиды на 1 дрона).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Облёт бортом на автопилоте, фикс FPS/дронов Эгиды и плавные трастеры врагов
- Версия: v0.6.251-broadside-autopilot-fps-and-enemy-thrusters
- Что сделано:
  - **Автопилот бортом (как парусные корабли):** `SpaceCombatSceneController_RuntimeLoop.cs` — при `weaponArcAngle >= 300°` и `weaponRange >= 9` корабль в бою переходит в режим `broadsideOrbitMode`: плавно облетает цель по касательной окружности, не зацикливаясь носом в противника, пока 360°-установки ведут огонь.
  - **Оптимизация FPS (батчинг материалов):** `WeaponDropShadow2D` (`PrefabWeaponVisualPose.cs`) и `NavigationBeacon2D.cs` переведены на единые `static` общие материалы (`sharedMaterial`) вместо создания нового `Material` на каждый объект.
  - **Фикс лишних дронов у Эгиды:** `CompanionDroneService.cs` — сброс `bonusDroneSlots = 0` при смене корабля (`lastShipData != shipData`), чтобы бонусные дроны не перетекали с другого корпуса.
  - **Убран двойной эффект двигателя у врагов/дронов:** префабы врагов (`AxeMini_Prefab`, `Dron_L1_Prefab`, `E1_Prefab`, `Elite_Dron_L1_Prefab`, `Tonna_Prefab`) переведены со старого оранжевого `BoosterFlameMaterialRed` на новый `SpaceThruster_Amber_Smooth.mat`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Сглаживание полёта дрона «Москит» и честная инерция поворота по статам корабля
- Версия: v0.6.250-mosquito-smooth-and-ship-turn-inertia
- Что сделано:
  - `Assets/DataSO/Ships/Enemies/Dron_L1_ShipData.asset`, `Enemy_Swarm_Flanker.asset`: уменьшено дрожание (`enemyStrafeJitterAmplitude: 0.26 → 0.1`, `enemyStrafeJitterFrequency: 1.7 → 0.65`), расширен допуск дистанции (`enemyDistanceTolerance: 0.18 → 0.45`), снижена `rotationSpeed` (`7.13 → 5.4`), чтобы «Москит» перестал дёргаться.
  - `Assets/Scripts/Player/PlayerMovementService.cs`: нижний предел скорости поворота снижен с `28f` до `12f` — скорость разворота на автопилоте и вручную теперь строго отражает собственный `rotationSpeed` корабля (тяжёлые корабли поворачиваются медленнее лёгких).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## +50% ХП всем, ×3 ХП боссам и заполняемые телеграфы навыков босса
- Версия: v0.6.249-hp-boost-and-boss-telegraph-rework
- Что сделано:
  - Во всех 19 `ShipDataSO` увеличены `maxShield`, `maxArmor`, `maxHull`: **×1.5 (+50%)** для обычных кораблей/врагов/мини-боссов и **×3** для боссов (`Boss_Leviathan`, `Boss_ShipData`).
  - `Assets/Scripts/Combat/Spawning/BossAbilityController.cs`:
    - **Таран/рывок:** дистанция увеличена (`19f → 30f`, `RamDashDuration 0.78 → 1.05с`), исправлена локальная рамка контура (раньше туда передавались мировые координаты), добавлена красная полоса заполнения `BossRamFillBar`, которая растёт от `0` до `RamDistance` перед рывком.
    - **Ракета с областью:** у каждой `BossSlowRocket` теперь свой телеграф-круг `BossRocketImpactTelegraph` (не пропадает при запуске!), внутри которого красный диск плавно расширяется от `0` до `BlastRadius` по мере подлёта ракеты и исчезает строго в момент взрыва.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Плавное переключение целей и повороты автопилота
- Версия: v0.6.248-autopilot-smooth-retarget-and-turn
- Что сделано:
  - `Assets/Scripts/Runtime/Bootstrap/AutoPilotController.cs`: добавлен кулдаун/гистерезис удержания цели (`MinTargetHoldSeconds = 1.6s`, `NewTargetCommitSeconds = 0.9s`), порог переключения на более близкого врага ужесточён с `0.55f` до `0.30f` по квадрату дистанции — автопилот больше не мечется между целями.
  - `Assets/Scripts/Player/PlayerMovementService.cs`: множитель скорости поворота корпуса снижен с `17f` до `12.5f` (минимум `34 → 28°/с`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: ожидается `errors: 0`.

## Плавные повороты кораблей, врагов, автопилота и турелей
- Версия: v0.6.247-smooth-rotation-and-turret-aim
- Что сделано:
  - Проверены скорости поворота: `Time.timeScale` уже был в норме (`1.0f`), а резкость давали завышенные значения `rotationSpeed` (до `14.8`) и `aimTurnSpeed` (`720°/с` на всех 14 пушках).
  - Во всех 19 `ShipDataSO` (`Assets/DataSO/Ships/**/*.asset`) `rotationSpeed` снижена на 38% (`* 0.62`) для плавного космического разворота у игрока, автопилота, врагов и боссов.
  - Во всех 14 `WeaponDataSO` (`Assets/DataSO/Weapons/**/*.asset`) `aimTurnSpeed` снижена с `720°/с` до `220°/с` — турели теперь доводятся плавно, без мгновенного дёрганья.
- Проверка:
  - Данные `.asset` обновлены напрямую, скрипты C# не менялись.

## Снижение скорострельности ракет Эгиды, `ShipDataLink` и защита от смещения дочерних трастеров
- Версия: v0.6.245-aegis-firerate-shipdatalink-thruster-lock
- Что сделано:
  - `Assets/DataSO/Weapons/Missile/Missile.asset`: уменьшена скорострельность ракет (используются на `Aegis_Prefab` и его дронах): `cooldown` `0.42 → 0.58`, `fireRate` `2.6 → 1.75`.
  - `Assets/Scripts/Data/ShipDataLink.cs`: создан компонент-ссылка на `ShipDataSO` для префабов кораблей с кнопкой «Открыть ShipDataSO» в инспекторе.
  - `Assets/Scripts/Visuals/ShipThrusterEffect.cs`: жёстко запрещено масштабирование любого `Engine_Fire_*`, если у него есть дочерние объекты (`childCount > 0`), и добавлена проверка `hasSpaceBoosterChild` в `RebuildParticleEffects()`, чтобы на кораблях/дронах с шейдерным пламенем никогда не появлялся второй `ParticleSystem`-выхлоп.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Откат `Time.timeScale` к `1.0` и +25% именно к скорости передвижения (`maxSpeed`)
- Версия: v0.6.244-revert-timescale-boost-maxspeed
- Что сделано:
  - `Assets/Scripts/Combat/UI/ModuleInventoryPanelController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs`: возвращён нормальный `Time.timeScale = 1f` (вместо `1.25f`).
  - Во всех 19 `ShipDataSO` (`Assets/DataSO/Ships/**/*.asset`) параметр `maxSpeed` увеличен на +25% (игроки, враги, мини-боссы и боссы).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: ожидается 0 ошибок.

## Симметрия оружия у Призрака, сигнальные огни и свечение центра порта
- Версия: v0.6.243-ghost-symmetry-and-dock-beacons
- Что сделано:
  - `Assets/DataSO/Ships/Light/Ship_Ghost.asset`: исправлен асимметричный порядок `startingWeapons` (раньше оружие стояло в слотах `0, 2, 4` — всё слева/сзади, а правое крыло `1` было пустым). Теперь `febecf76` стоят симметрично слева и справа (`WeaponSlot_1` и `WeaponSlot_2`), а `e594034b` по центру сзади (`WeaponSlot_3`).
  - `Assets/Scripts/Visuals/NavigationBeacon2D.cs`: создан лёгкий компонент мигающих сигнальных огней с мягким ореолом (работает на `unscaledTime`).
  - `Assets/Scripts/Combat/Spawning/ShipDock.cs`: добавлены 4 угловых сигнальных огня (`DockBeacon_NW/NE/SW/SE`) и светящийся пульсирующий голографический центр (`DockHoloGlow` + `HoloCorePulse`).
  - `Assets/Scripts/Combat/Spawning/AlliedRepairBase.cs`: добавлены 4 периметральных сигнальных огня (`StationBeacon_N/S/E/W`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Перевод всех кораблей на новый ионный трастер и точный перенос смещения оружия
- Версия: v0.6.242-all-ships-new-thrusters-and-weapon-offset
- Что сделано:
  - Все 8 оставшихся префабов кораблей (`Boss_Prefab`, `Titan_Prefab`, `Leviathan_Prefab`, `Tempest_Prefab`, `Aegis_Prefab`, `AeXia_Prefab`, `Ghost_Prefab`, `Centurion_Prefab`) переведены со старого `BoosterFlameMaterialRed` (`7a81aa41...`) на новый `SpaceThruster_DockTeal_Ion.mat` (`4892ec80...`). `ShipThrusterEffect` автоматически отключает старый `BoosterFlameController` и не создаёт дублирующийся `ParticleSystem`-выхлоп.
  - `Assets/Scripts/Combat/Weapons/PrefabWeaponVisualPose.cs`: при переносе смещения `WeaponVisualInstance` на `WeaponMount` теперь учитываются `mountTransform.localRotation` и `mountTransform.localScale`, чтобы оружие не уезжало в сторону на повёрнутых/отмасштабированных точках крепления (как у `Ghost_Prefab`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Мягкая тень под оружием для чёткого отделения от корпуса
- Версия: v0.6.239-weapon-drop-shadow
- Что сделано:
  - `Assets/Scripts/Combat/Weapons/PrefabWeaponVisualPose.cs`: добавлен компонент `WeaponDropShadow2D` с настройками в инспекторе (`worldOffset`, `shadowAlpha`, `scaleMultiplier`), который автоматически создаёт тень (`WeaponShadow`) под спрайтом оружия на слое `sortingOrder - 1` со смещением вниз-вправо `(0.06, -0.08)` в мировых координатах (в направлении общего света) и повторяет поворот/спрайт турели.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Неоновый UI, +25% к общей скорости и устранение двойного эффекта двигателя
- Версия: v0.6.238-neon-ui-speed-and-single-thruster
- Что сделано:
  - `Assets/Scripts/Combat/UI/Menu/MenuTheme.cs`: палитра UI переведена в глубокий тёмно-синий фон с бирюзово-неоновыми рамками (в цвет порта/ионного двигателя) без пересвета.
  - `Assets/Scripts/Combat/UI/ModuleInventoryPanelController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs`: базовый `Time.timeScale` в игре увеличен с `1.0f` до `1.25f` (+25% к скорости кораблей, врагов, дронов и снарядов).
  - `Assets/Scripts/Visuals/ShipThrusterEffect.cs`: в `RebuildParticleEffects()` добавлена проверка `hasShaderFlame` — если у корабля/дрона уже есть шейдерный эффект `SpaceBoosterFlame`, дублирующий `ParticleSystem`-выхлоп поверх него не создаётся.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Видимый лазерный трассер для hitscan-выстрелов дронов
- Версия: v0.6.237-drone-hitscan-tracer
- Что сделано:
  - Найдена истинная причина невидимых выстрелов у дронов Валькирии: в `CompanionDrone.FireWeapon()` ветка hitscan-fallback (когда `projectilePrefab == null` или `poolService == null`) наносила урон напрямую без создания какого-либо визуала.
  - `Assets/Scripts/Combat/Drones/CompanionDrone.cs`: добавлен метод `SpawnHitscanTracer(start, end)` — создаёт яркий голубовато-белый `LineRenderer` трассер (`sortingOrder = 15`, время жизни `0.12с`) от дула дрона до цели.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Видимость снарядов дронов (в т.ч. у Валькирии)
- Версия: v0.6.236-drone-projectile-visibility
- Что сделано:
  - `Assets/Scripts/Combat/Drones/CompanionDrone.cs`: в `SpawnProjectile()` поднято `sortingOrder` с `6` до `14` для всех `SpriteRenderer` (и `13` для `TrailRenderer`) на корне и дочерних объектах снаряда, принудительно включён `enabled = true` и восстановлена прозрачность (`alpha = 1`), если у спрайта была `< 0.2`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Лимит слотов модулей и динамические слоты ангара дронов
- Версия: v0.6.235-module-cap-and-drone-hangar-slots
- Что сделано:
  - `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Loadout.cs`: исправлена установка модулей — раньше при отсутствии пустого слота `TryEquipOwnedModule()` подставлял `state.InstalledModules.Count` и через `EnsureModuleSlotCapacity()` бесконечно расширял список. Теперь в обеих перегрузках жёстко проверяется лимит `ship.moduleSlotCount`.
  - `Assets/Scripts/Combat/UI/ModuleInventoryPanelController.cs`: убран хардкод `for (int i = 0; i < 4; i++)` в `DroneSlotsRow` — теперь ангар дронов динамически создаёт слоты до `ship.maxDroneSlots` (например, 6 дронов) и подгоняет размер/отступ (`38px`, `spacing 6`) под ширину рамки.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Уменьшение зоны спасения на 30% и анимация исчезновения после захвата
- Версия: v0.6.234-rescue-zone-smaller-fadeout
- Что сделано:
  - `Assets/Scripts/Combat/Spawning/AlliedRepairBase.cs`: `defenseZoneRadius` уменьшен на 30% (`48f` → `33.6f`), параметр и время эвакуации (`crewRescueDuration`) редактируются в инспекторе станции в разделе «Защита станции».
  - `Assets/Scripts/Encounters/AlliedDefenseZoneVisual.cs`: добавлены настройки в инспекторе («Анимация исчезновения после захвата»: `fadeOutDuration`, `fadeOutScaleMultiplier`) и плавная анимация растворения кольца/заливки/текста с последующим выключением объекта после завершения эвакуации.
  - `Assets/Scripts/Encounters/SectorObjectiveController.cs`: в `CompleteAlliedDefense()` добавлен вызов `activeDefenseVisual?.SetProgress(1f, 0f, defensePlayerInside, true)`, чтобы анимация исчезновения запускалась сразу по завершении захвата.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Фикс «схождения/расхождения» огней у Валькирии (заморозка scale родителя `Engine_Fire_L/R`)
- Версия: v0.6.233-thruster-parent-scale-lock
- Что сделано:
  - Найдена настоящая причина, почему огни у `Ship_Summoner_Prefab.prefab` физически съезжались и разъезжались: `Engine_Fire_L` и `Engine_Fire_R` имеют старый `SpriteRenderer` (не `SpaceBoosterFlame2D`), поэтому `ShipThrusterEffect.UpdateSpriteThrusters()` умножал их `localScale` на `scaleMultiplier` (`0.75–1.45x`), из-за чего смещение дочерних `BoosterFlame_red` (`pos.x = -5.4` и `+5.7`) масштабировалось вместе с родителем и двигало огни друг к другу и обратно.
  - `Assets/Scripts/Visuals/ShipThrusterEffect.cs`: добавлен флаг `hasSpaceBoosterChild[]` — если у `Engine_Fire_*` внутри есть дочерний `SpaceBoosterFlame`, масштаб родителя жёстко фиксируется на `baseScales[i]`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: ожидается подтверждение ниже.

## Русская локализация тултипов, названий и описаний во вкладке «Редактор»
- Версия: v0.6.232-content-studio-ru-tooltips
- Что сделано:
  - `Assets/Scripts/Editor/SpaceFrontierContentStudioWindow.cs`:
    - Переведены на русский выпадающие списки `Класс` (`Лёгкий`, `Средний`, `Эсминец`, `Тяжёлый`, `Дредноут`) и `Навык [6]` (`Нет`, `Варп-прыжок`, `Рем. аура`, `ЭМИ-импульс`, `Стазис-поле`, `Форсаж-таран`).
    - Переведены кнопки пресетов эффекта двигателя: `Янтарный (плавный)`, `Ионный (как порт)`, `Бирюзовая плазма`.
    - Добавлены русские `GUIContent` тултипы на основные поля вкладки «Редактор» и блок описания выбранного навыка через `ShipSkillLoadoutService.GetSkillDescription(..., true)`.
  - Причина визуального «схождения/расхождения» огней у Валькирии (`Ship_Summoner_Prefab.prefab`): двигатели не двигаются сами по себе — во время поворота применяется 3D-наклон корпуса (`BankRollDeg`), а сами `BoosterFlame_red` смещены далеко в стороны (`pos = -5.40 / +5.70`) внутри вложенных неравномерно отмасштабированных родителей, из-за чего перспектива наклона визуально сближает/раздвигает струи (плюс есть небольшая асимметрия `-5.40` vs `+5.70`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `warnings: 0`, `failed: false`.

## Вкладка «Редактор» для каждого корабля и быстрый выбор эффекта двигателя
- Версия: v0.6.231-ship-editor-tab-and-thruster-picker
- Что сделано:
  - `SpaceFrontierContentStudioWindow.cs`:
    - В `Tools -> Space Frontier -> Конструктор контента` добавлена первая вкладка **«Редактор»**: выбор любого существующего `ShipDataSO` из выпадающего списка, кнопки «Открыть префаб в редакторе» и «Выделить ShipDataSO», редактирование статов/слотов/навыка `[6]`/`hullVisualScale`.
    - Добавлен блок **«Эффект двигателя»** с отображением текущего материала и кнопками применения в 1 клик (`Amber Smooth`, `DockTeal Ion`, `Aqua Plasma` или любой свой `Material`) прямо в префаб корабля — автоматически отключает старый `BoosterFlameController` и выставляет `sortingOrder = 6`.
  - Продиагностирован `Ship_Summoner_Prefab.prefab`: его `BoosterFlame_red` всё ещё использовал старый `BoosterFlameMaterialRed` (`Shader Graphs/BoosterFlameShader`) с включённым `BoosterFlameController`, поэтому `ShipThrusterEffect` масштабировал его вокруг центрального pivot `(0.5, 0.5)` и смещал огонь от сопла.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Полное удаление покачивания («зажигалки») и возврат аккуратной ширины двигателя в варпе
- Версия: v0.6.230-thruster-zero-wobble-warp-width
- Что сделано:
  - `Assets/VFX/SpaceThrusters/SpaceBoosterFlame2D.shader`:
    - Полностью убран `bendOffset` и `flicker` (`u = IN.uv.x - 0.5`, `flicker = 1.0`), чтобы струя всегда била идеально ровно и прямо без эффекта зажигалки.
    - Возвращена аккуратная ширина в варпе/ускорении: `exitWidth = _NozzleWidth * lerp(0.48, 0.78, thrust01)` (без дополнительного раздувания в варпе).
  - `Assets/Scripts/Visuals/ShipThrusterEffect.cs`:
    - `_Bend` жёстко зафиксирован в `0f`.
- Проверка:
  - Компиляция и коммит в Git (`Fix-Boss`).

## Центрирование оси вращения оружия и мёртвая зона изгиба двигателя в покое
- Версия: v0.6.229-weapon-pivot-center-and-thruster-deadzone
- Что сделано:
  - `PrefabWeaponVisualPose.cs`:
    - Смещение префабного `WeaponVisualInstance` теперь переносится на сам **`WeaponMount`**, а `WeaponVisualInstance` остаётся в `(0, 0, 0)` внутри него — благодаря этому орудия поворачиваются строго вокруг собственного центра, а не «летают» по дуге радиусом `1.79` и не дёргаются в стороны при наведении.
  - `ShipThrusterEffect.cs`, `SpaceBoosterFlame2D.shader`:
    - Добавлена жёсткая мёртвая зона на изгиб двигателя в покое и при малом вращении (`smoothedThrust < 0.15f || Mathf.Abs(angularVel) < 12f` → `_Bend = 0`), чтобы сопловая струя не покачивалась когда корабль стоит.
    - В движении ширина струи увеличена (`lerp(0.48, 0.96, thrust01) * (1.0 + boost01 * 0.12)`), ближе к сочному виду в варп-прыжке.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Подгонка ширины, исчезновение в покое и удаление покачивания пламени
- Версия: v0.6.228-thruster-width-idle-stability
- Что сделано:
  - `Assets/VFX/SpaceThrusters/SpaceBoosterFlame2D.shader`:
    - **Ширина на ускорении:** убрано раздувание `bellSwell`, сужены `exitWidth` (`lerp(0.50, 0.78, thrust01) * (1 + boost01 * 0.08)`) и внешний ореол `rHalo`, чтобы струя не выходила за ширину сопел и не задевала крылья.
    - **В покое практически пропадает:** уменьшены `plumeLength` в простое (`0.20 -> 0.09`), `energy` (`0.42 -> 0.14`) и добавлено плавное `idleFade = smoothstep(0.02, 0.35, thrust01)` (альфа `0.08` в покое).
    - **Убрано покачивание:** удалены `whip` и `edgeJitter`, ослаблен `flicker` (`0.98 + 0.04*sin`), а инерционный изгиб `bendOffset` перенесён только на дальний хвост (`pow(tNorm, 2.5)`), чтобы основание всегда стояло неподвижно на сопле.
- Проверка:
  - Проверен шейдер в `Assets/VFX/SpaceThrusters/SpaceBoosterFlame2D.shader` и коммит в Git (визуальный re-check в Unity доступен сразу после импорта шейдера).

## Мощный HDR-выхлоп с реальной реакцией на скорость, форсаж и виражи
- Версия: v0.6.227-hdr-super-thrust-space-engines
- Что сделано:
  - Найдена корневая причина отсутствия реакции на скорость в старом `BoosterFlameController` / `Velocity.cs`: позиция вычиталась **без деления на `Time.deltaTime`** (на 50 FPS скорость `8.4` превращалась в `0.168`, т.е. `2%` тяги!), а `Vector2.Angle` (градусы) передавался в `Mathf.Cos` (радианы).
  - `ShipThrusterEffect.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`:
    - Для `SpaceFrontier/SpaceBoosterFlame2D` автоматически отключается устаревший `BoosterFlameController`, а `_Thrust` (`0.0` простой → `1.0` крейсерская скорость → `1.55` форсаж/сверхтяга) и `_Bend` (инерционный изгиб на поворотах от реальной угловой скорости) передаются напрямую через `MaterialPropertyBlock` без масштабирования/прыжков спрайта.
    - В `SpaceCombatSceneController_RuntimeLoop.cs` тяга теперь считается от базовой скорости корабля (`player.Velocity.magnitude / player.Speed`), чтобы при включении ускорителя/форсажа пламя вытягивалось в сверхтягу.
  - `Assets/VFX/SpaceThrusters/SpaceBoosterFlame2D.shader`, `Assets/VFX/SpaceThrusters/Materials/*`, `Assets/VFX/SpaceThrusters/Prefabs/*`, `Assets/Prefabs/Ships/Destroyer/Ship_Archon_Prefab.prefab`:
    - Шейдер переведён на HDR-аддитивное свечение (`Blend SrcAlpha One`) с 5 слоями: мягкий внешний ореол, турбулентное тело струи, горячее внутреннее ядро, стоячие скачки уплотнения (Mach diamonds) и обод на срезе сопла (`_NozzleAnchorV`).
    - Увеличена длина квада пламени в `Ship_Archon_Prefab` (`localScale = (10.5, 15.0, 10.0)`, `localPos.y = -2.12`) и в 3 префабах `SpaceBooster_*`, чтобы при сверхтяге факел свободно вытягивался почти на всю длину корпуса без обрезки.
    - Перенастроены HDR-цвета `SpaceThruster_Amber_Smooth`, `SpaceThruster_DockTeal_Ion` (в цвет порта `DockPad`) и `SpaceThruster_AquaPulse_Plasma`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.
  - Play Mode (`VerifySuperThrustV2`, 3x кропы камеры на всех 5 состояниях): подтверждены компактное свечение в простое (`thrust=0`), яркий длинный HDR-выхлоп на полной скорости (`thrust=1.0`), мощная сверхтяга почти в длину корпуса (`thrust=1.45–1.48`) для `Amber_Smooth`, `DockTeal_Ion` и `AquaPulse_Plasma` без зазора и квадратных краёв.

## Фикс «подпрыгивания» пламени, привязка к соплам и футуристический реактивный выхлоп
- Версия: v0.6.226-futuristic-anchored-space-thrusters
- Что сделано:
  - `ShipThrusterEffect.cs`:
    - Убрано масштабирование `transform.localScale` для спрайтов с шейдером `SpaceFrontier/SpaceBoosterFlame2D` — именно масштабирование вокруг центрального pivot `(0.5, 0.5)` отрывало пламя от сопла и заставляло его «подниматься и опускаться».
  - `Assets/VFX/SpaceThrusters/SpaceBoosterFlame2D.shader`:
    - Переписана геометрия и физика струи:
      - Убран разрыв у сопла (`nozzleFade`/`top edgeGuard`), добавлен яркий светящийся контур выхлопа прямо на срезе сопла (`nozzleCollar`).
      - Исправлена инвертированная реакция на `BoosterFlameController._squash` (уменьшение `_squash` при разгоне теперь **вытягивает** струю, как в оригинальном шейдере, а не сжимает её!).
      - Введены стоячие скачки уплотнения (Mach diamonds), тонкое ионное ядро, полупрозрачная внешняя оболочка и плавный изгиб на поворотах (`_bend`, закреплённый у сопла).
  - `Assets/VFX/SpaceThrusters/Materials/*` и `Assets/Prefabs/Ships/Destroyer/Ship_Archon_Prefab.prefab`:
    - Подтянуты и откалиброваны материалы `SpaceThruster_Amber_Smooth`, `SpaceThruster_DockTeal_Ion`, `SpaceThruster_AquaPulse_Plasma`; в `Ship_Archon_Prefab` `BoosterFlame_red` посажен вплотную к соплам (`localPos.y = 3.05`, `scale = (7.6, 5.2)`), а `BoosterFlameController.maxVelocity` настроен на реальную скорость корабля (`8.4`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.
  - Play Mode + 3x кропы камеры (`crop_1_amber_idle.png`, `crop_3_teal_flight.png`): в простое сопла чистые без висячих факелов, в полёте футуристическая полупрозрачная струя плотно сидит на срезе сопла без зазора, скачков и квадратного края.

## Космический шейдер двигателей без квадратного среза и 3 готовых стиля (включая бирюзово-голубой под порт)
- Версия: v0.6.225-space-thruster-shader-and-variants
- Что сделано:
  - `Assets/VFX/SpaceThrusters/SpaceBoosterFlame2D.shader`:
    - На базе `BoosterFlameShader` создан новый URP 2D шейдер `SpaceFrontier/SpaceBoosterFlame2D` с полной совместимостью с `BoosterFlameController` (`_bend`, `_squash`, `_intensity`, `_Color`, `_flameSpeed`), но без прямоугольной/ракетной обрезки на краях: коническая заострённая форма струи (`_TipSharpness`), мягкое 4-стороннее затухание (`edgeGuard` / `nozzleFade` / `tailFade`), плазменные потоки, кольца Маха (`_RingCount`/`_RingStrength`) и полупрозрачность (`_Alpha`).
  - `Assets/VFX/SpaceThrusters/Materials/*` и `Assets/VFX/SpaceThrusters/Prefabs/*`:
    - Созданы 3 материала и 3 готовых префаба-эффекта:
      1. `SpaceThruster_Amber_Smooth` (`SpaceBooster_Amber.prefab`) — скопированный и исправленный оранжево-золотой космический выхлоп с плавным хвостом (подключён в `Ship_Archon_Prefab.prefab`).
      2. `SpaceThruster_DockTeal_Ion` (`SpaceBooster_DockTeal.prefab`) — новый полупрозрачный голубовато-бирюзовый ионный выхлоп в палитре середины порта (`DockPad`).
      3. `SpaceThruster_AquaPulse_Plasma` (`SpaceBooster_AquaPlasma.prefab`) — новый полупрозрачный аквамариново-бирюзовый плазменный выхлоп с выраженными кольцами Маха.
- Проверка:
  - Play Mode на движущемся `Ship_Archon` (`VerifySpaceThrustersPlayMode.TestAmber` и `TestTeal` + `capture game_view --source camera`): подтверждены плавный заострённый космический хвост без квадратного среза и полупрозрачная голубовато-бирюзовая стилистика в тон порта.

## Чёткость и сглаживание текстур оружия при уменьшении
- Версия: v0.6.224-weapon-textures-mipmap-trilinear
- Что сделано:
  - `Assets/Sprites/Bullets/Weapon and ammo (2).png`, `Assets/Sprites/Bullets/Bullets.png`, `Assets/Sprites/Weapons.png`, `Assets/Sprites/Weapons/*.png`:
    - Всем 14 текстурам оружия выставлены: `mipmapEnabled = true`, `filterMode = FilterMode.Trilinear`, `mipMapBias = -0.35f`, `anisoLevel = 4`, `textureCompression = TextureImporterCompression.Uncompressed`, чтобы при уменьшении турелей (`0.4x`) и повороте корабля не было «лесенок», ряби и DXT-артефактов.
- Проверка:
  - Play Mode на `Ship_Archon` (`capture game_view --source camera`): визуально подтверждена ровная и чёткая отрисовка лазерных турелей и ракетного модуля без ребристости.

## Сохранение точных позиций WeaponVisualInstance из префабов кораблей
- Версия: v0.6.223-preserve-prefab-weapon-visual-pose
- Что сделано:
  - `PrefabWeaponVisualPose.cs`, `PlayerShipController.cs`, `SpaceCombatSceneController_VisualHelpers.cs`:
    - Найден и исправлен корень проблемы: при запуске `AttachWeaponVisual` удалял настроенный в префабе объект `WeaponVisualInstance` и создавал новый с жёстко заданными `localPosition = Vector3.zero` и `localScale = Vector3.one`.
    - Добавлен компонент `PrefabWeaponVisualPose`, который один раз запоминает на `WeaponMount` авторские `localPosition` и `localScale` префабного `WeaponVisualInstance`, применяет их ко всем подставляемым орудиям (в том числе при смене/снятии оружия) и один раз сдвигает `Muzzle` на тот же оффсет, чтобы выстрелы выходили из стволов.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.
  - Play Mode (`VerifyArchonWeaponPositions` + `capture game_view --source camera`): подтверждено на `Ship_Archon` (`WeaponVisualInstance` сохранили `(-0.20, -1.79, 0.00)` и `(0.20, -1.79, 0.00)`, `Muzzle` сдвинуты в `(-0.20, -1.59, 0.00)` и `(0.20, -1.59, 0.00)`, `WeaponSlot_3` на `(0.00, 0.00, 0.00)`), визуально обе лазерные турели сидят точно на крыльях за носовыми шипами; `consoleErrors: 0`.

## Сохранение точных позиций оружия из префабов кораблей
- Версия: v0.6.222-respect-prefab-weapon-positions
- Что сделано:
  - `PlayerShipController.cs`:
    - Убран вызов `WeaponMountPoseUtility.ApplySharedPose(...)` при установке визуала орудия игрока — теперь пушки встают строго в те координаты и масштаб (`WeaponSlot_1..N` / `WeaponMount_i`), которые настроены вручную в префабе конкретного корабля.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `failed: false`.

## Структура папок кораблей по классам и новый единый конструктор в Tools
- Версия: v0.6.221-class-folders-and-content-studio
- Что сделано:
  - `Assets/DataSO/Ships/**`, `Assets/Prefabs/Ships/**`, `ShipPrefabSplitterUtility.cs`:
    - Все `ShipDataSO` и префабы кораблей перенесены через `AssetDatabase.MoveAsset` с сохранением всех ссылок в логичные папки по классам и ролям: `Light` (`Эгида`, `Эксия`, `Призрак`), `Medium` (`Валькирия`, `Центурион`), `Destroyer` (`Архонт`, `Титан`), `Heavy` (`Шторм`), `Dreadnought` (`Левиафан`), `Enemies`, `MiniBosses`, `Bosses`; удалены 15 старых пустых папок (`Aegis`, `AeXia`, `AxeMini`, `Tonna`, `E1`, `Dron_L1`, `Elite`, `Boss`).
  - `SpaceFrontierContentStudioWindow.cs`, `EquipmentUiSceneBuilder.cs`, `ShipDockPrefabBuilder.cs` (удалён `RoguelikeContentCreatorWindow.cs`):
    - Очищены старые разрозненные пункты `Tools/Roguelike/...` и с нуля собран единый конструктор `Tools/Space Frontier/Конструктор контента` со вкладками «Корабли» (автосоздание `ShipDataSO` + отдельного префаба в папке класса + добавление в `availableShips`), «Оружие» (`WeaponDataSO`) и «Утилиты».
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `errors: 0`, `warnings: 0`, `failed: false`.
  - `InspectAvailableShipsInScene.Run`: подтверждены все 9 игровых кораблей с актуальными классовыми путями `ShipDataSO` и уникальных префабов (`hullOverride=NONE`).

## 9 отдельных префабов кораблей и выбор активного навыка [6] для каждого корабля
- Версия: v0.6.220-dedicated-ship-prefabs-and-skill-selector
- Что сделано:
  - `ShipPrefabSplitterUtility.cs`, `ShipDataSOEditor.cs`, `Assets/Prefabs/Ships/**`, `Assets/DataSO/Ships/**`:
    - Разделены общие шаблоны `Aegis_Prefab` и `AeXia_Prefab` на **9 самостоятельных префабов** — по одному на каждый игровой корабль (`Aegis_Prefab`, `AeXia_Prefab`, `Ship_Ghost_Prefab`, `Ship_Summoner_Prefab`, `Ship_Centurion_Prefab`, `Ship_Tempest_Prefab`, `Ship_Titan_Prefab`, `Ship_Archon_Prefab`, `Ship_Leviathan_Prefab`).
    - В каждый префаб перенесён его спрайт корпуса `Body`, перестроен `PolygonCollider2D`, синхронизированы слоты орудий `WeaponSlot_1..WeaponSlot_N` с `WeaponMount`/`Muzzle` по числу `weaponSlotCount` корабля, а `hullSpriteOverride` в `ShipDataSO` очищен.
    - В `ShipDataSOEditor` добавлены поля `hullSpriteOverride`, `hullVisualScale` и кнопка «Создать / Обновить отдельный префаб корабля» для будущих кораблей.
  - `ShipSkillLoadoutService.cs`, `PlayerModuleController.cs`, `ShipLoadoutSummaryView.cs`, `StartMenuPresenter.cs`, `MainMenuSharedStartMenuController.cs`, `SpaceCombatSceneController_PlayerSetupPart.cs`, `SpaceCombatSceneController_EnsureSetup.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`:
    - Добавлен сервис `ShipSkillLoadoutService`, позволяющий выбрать любой из 5 активных навыков (`RepairAura`, `TeleportBehindTarget`, `EmpPulse`, `StasisField`, `HeavyRam`) индивидуально для каждого корабля (с сохранением в `PlayerPrefs` и корректными параметрами КД/энергии).
    - В окне выбора корабля (`StartMenuPresenter` → `HangarPanel`) добавлен блок `НАВЫК [6]` с 5 кнопками переключения, описанием, КД и расходом энергии; на станции «Пилигрим» в `ShipFrame` добавлена панель переключения навыка `<` `>` с мгновенным обновлением слота `[6]` в бою (`RefreshShipAbilityModule`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`, `"failed": false`.
  - `InspectAvailableShipsInScene.Run`: подтверждены 9 отдельных префабов и `hullOverride=NONE` для всех 9 кораблей.
  - Play Mode (`VerifyPrefabsAndSkillSelectorPlayMode` + `capture game_view --source camera`): проверены вёрстка и выбор навыка в `HangarPanel` (5 кнопок, КД/энергия/описание без перекрытия статов), загрузка `Ship_Titan_Prefab` (`Body sprite=1 ships_8`), смена навыка на `EmpPulse` и переключение на лету на `StasisField` (`After base switch slot[6]: ability=StasisField`), `consoleErrors: 0`, `consoleWarnings: 0`.

## Баланс освещения UI/кораблей/оружия/дронов, новая панель модулей с КД и подсказками, спутники, навыки, зона спасения и переработка ИИ
- Версия: v0.6.219-ui-lighting-modules-orbs-skills-zone-ai
- Что сделано:
  - `SpaceVolumetricSprite2D.shader`, `SpaceVolumetricMaterialUtility.cs`, `SpaceCombatSceneController_WorldSetup.cs`:
    - Вынесена `float4 _MainTex_TexelSize;` за пределы `CBUFFER_START(UnityPerMaterial)`, полностью убрав предупреждение URP 2D SRP Batcher; смягчён `EvePostProcessingVolume` (`bloom.threshold = 1.18f`, `bloom.intensity = 0.14f`, `postExposure = 0.08f`) и `EveGlobalLight2D` (`intensity = 1.18f`), чтобы UI сохранял мягкую реакцию на свет без пересвета.
    - Поднята Z-компонента направлений света (`(-0.46, 0.56, 0.68)` и `(0.46, 0.56, 0.68)`), увеличен ambient `(0.48, 0.54, 0.64)` и снижено `selfEmissive` (`0.14h`), убрав резкий контраст центра корпуса при вращении.
  - `PlayerShipController.cs`, `SpaceCombatSceneController_VisualHelpers.cs`, `CompanionDrone.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`, `Ships drone.png`:
    - Объёмный шейдер `SpaceVolumetricSprite2D` (`VolumetricSpritePreset.Ship`) подключён к визуалам установленных орудий (`AttachWeaponVisual`) и к дронам (`CompanionDrone` в `BindToPlayer`/`Respawn`, текстура `Ships drone.png` переведена в `Uncompressed`).
    - Пламя двигателей (`Booster`/`Flame`/`Thruster`/`Engine`) принудительно переведено на `sortingOrder = 6` ниже корпуса (`order = 10`), убрав голубую полосу по центру корпуса при движении; `HullDepthShadow` сделана деликатнее (`alpha = 0.17f`, смещение `(0.11, -0.11)`, `Sprites/Default`, `order = Max(0, body.order - 5)` строго под корпусом, двигателями и щитом).
  - `CombatHudPresenter.cs`, `PlayerModuleController.cs`, `ModuleSlotHoverLabel.cs`:
    - Слоты панели модулей переделаны под вертикальное заполнение перезарядки снизу вверх (`Image.FillMethod.Vertical`, `OriginVertical.Bottom`) с плавным переходом от тускло-серого на КД к яркому состоянию готовности; при наведении открывается контекстная подсказка `ModuleHudContextTooltip` над панелями с названием и параметрами модуля.
  - `CombatSpellAndVfxController.cs`:
    - Навык `OrbitBlades` («Орбитальные спутники») отодвинут на безопасную орбиту дальше щитов и дронов (`Max(5.8f, hullClearance + 3.4f) + (rank - 1) * 0.45f`), а зелёные сферы заменены на космические орбитальные спутники-турели с радиаторными крыльями и светящимся ядром под объёмным светом.
  - `ShipDataSO.cs`, `SpaceCombatModels.cs`, `SpaceCombatSceneController_ShipAbilities.cs`, `ShipDamageReceiver.cs`, `Assets/DataSO/Ships/*.asset`:
    - Добавлены активные навыки кораблей: `EmpPulse` (ЭМИ-импульс, оглушение и урон по щитам — `Tempest`, `Archon`), `StasisField` (Стазис-поле, сильное замедление и урон — `Centurion`, `Leviathan`) и `HeavyRam` (Форсаж-таран, рывок и отбрасывание с оглушением — `Titan`), при сохранении телепорта (`AeXia`, `Ghost`) и ремонтной ауры (`Aegis`, `Summoner`).
    - Снижен базовый шанс физического уворота игрока и врагов (до ~`0.05..0.22` по классу корабля, дефолт `0.15f`).
  - `RescueZone2D.shader`, `AlliedDefenseZoneVisual.cs`:
    - Зона спасения экипажа переведена на процедурный шейдер `SpaceFrontier/RescueZone2D` с чётким тактическим периметром, сегментированными метками и кольцом прогресса захвата на 360° (`_Progress`), а подписи переведены в масштаб 1:1 к миру.
  - `CombatService.cs`:
    - Повышены инициатива и агрессия ИИ врагов (дальность агра `24f`, темп `EnemyPaceScale = 0.94f`, более быстрое преследование `1.32x` и развороты `110..245°/с`), а отступление на низком HP переделано в короткий форсажный рывок (`1.35 с` на `2.25x` скорости), за которым следует перегрев двигателей (`3.2 с` замедления до `0.22x` скорости).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`, `"failed": false`.
  - Play Mode (`VerifyAllChangesPlayMode.cs`, `Ship_Titan` + префаб `VFX/Objective/AlliedDefenseZone`, `capture game_view --source camera`): проверены `WeaponVolumetric=6/6`, `CompanionDrone` на `SpaceFrontier/VolumetricSprite2D`, `HullDepthShadow` (`order=5`, `alpha=0.17`), `BoosterFlame_red` (`order=6`), `OrbitBlades` спутники, КД-бар и контекстная подсказка `ModuleSlot_3` над панелью дронов, `RescueZone2D` (`worldScale=1.000`, `progress=0.62`), запуск `HeavyRam`, обновление `ShipDataSO` ассетов и отсутствие ошибок/предупреждений SRP Batcher в консоли (`consoleErrors: 0`, `consoleWarnings: 0`).

## Чёткость станций, зеркальный верхний свет, щиты как у станций, новая аномалия/порталы и варп-прилёт врагов
- Версия: v0.6.218-clarity-mirror-light-shields-portals-warp-in
- Что сделано:
  - `SpaceVolumetricSprite2D.shader`, `SpaceVolumetricMaterialUtility.cs`, `SpaceStation.png`, `1 ships.png`:
    - Снят DXT5-сжатый импорт со спрайтов станций и кораблей (`Uncompressed`), убравший мыльность и «грязные» артефакты; в шейдер добавлен безопасный по маске непрозрачности фильтр чёткости `_DetailSharpen`.
    - Добавлен второй зеркальный верхний источник света `_TopLightDir = (0.56, 0.68, 0.52)` / `_TopLightColor` с отдельным металлическим бликом и верхним контурным свечением при сохранении нижней тени, а также повышены контраст и яркость корпусов станций и кораблей без засвета планет.
  - `ShipShieldVisual.cs`, `PlayerShipController.cs`, `EnemySpawner.cs`:
    - Все щиты кораблей переведены на стиль станций (`centerAlpha = 0.02`, чёткий контур `rimPower = 3.35`, сетка `hexScale = 6.2`), сделанный ярче по внешнему контуру (`idleAlpha = 0.42`); исправлено отображение щитов на экранированных вражеских дронах (`shieldValue > 0.01f`).
  - `BlackHoleVortex2D.shader`, `GravityAnomaly2D.shader`, `WarpPortal2D.shader`, `SectorEffectVisualController.cs`, `SpaceCombatSceneController_WorldSetup.cs`, `SpaceCombatSceneController_SectorSpawning.cs`:
    - Убран `BlackHoleRotation` с корня чёрной дыры — чёрная дыра стоит неподвижно с наклоном `-18°`, а внутри шейдера плавно вращаются орбитальные плазменные кольца с эффектом Доплера.
    - Полностью переделана гравитационная аномалия на процедурный шейдер `GravityAnomaly2D` (искажённое гравитационное ядро, сходящиеся волновые фронты, приливные дуги, частицы притяжения `GravityInfallParticles`).
    - Переделаны порталы (`WarpGate`, `BossTestPortal_TEMP`) на процедурный шейдер `WarpPortal2D` по тому же принципу: неподвижная наклонная апертура гиперпространства с внутренним звёздным вихрем и вращающимися энергетическими кольцами (голубые врата сектора и красно-янтарный портал теста босса).
  - `EnemyWarpArrivalVfx.cs`, `EnemySpawner.cs`, `SpaceCombatSceneController_SectorSpawning.cs`:
    - Добавлено 4 варианта появления врагов в секторе: `WarpStreak` (гиперпрыжок со шлейфом торможения), `SpatialRift` (мини-портал разлома), `QuantumFlash` (квантовая звёздная вспышка + двойное кольцо) и `BeaconDrop` (сходящийся маяк десанта + вспышка), с восстановлением масштаба при возврате в пул.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`, `"failed": false`.
  - Play Mode (`VerifyVisualOverhaul.cs` + `capture game_view --source camera`): проверены чёткость и объёмный свет `Пилигрима` и `ShipDock`, неподвижность чёрной дыры `rot=(0.00, 0.00, 342.00)` при вращении внутренних колец, новая аномалия `GravityWell`, порталы `WarpGate` / `BossTestPortal_TEMP`, щиты кораблей и 4 варианта варп-появления врагов; `consoleErrors: 0`.

## Нативный URP 2D HLSL шейдер без батчинга атласов, мировая тень справа-снизу и красный AUTO OFF
- Версия: v0.6.217-urp-shader-batching-shadow-red-auto
- Что сделано:
  - `SpaceVolumetricSprite2D.shader`, `SpaceVolumetricMaterialUtility.cs`:
    - Шейдер переписан в нативный URP 2D HLSL (`UniversalPipeline`, `Universal2D`/`UniversalForward`, `CBUFFER_START(UnityPerMaterial)`) с `"DisableBatching" = "True"`, чтобы `SpriteRenderer` разных кораблей, баз и турелей больше никогда не подхватывали текстуру соседа из батча (исправлены «сломанные» спрайты и чужие фрагменты атласа на `Tonna_Prefab`, `AxeMini_Prefab`, `E1_Prefab` и др.).
    - В `SpaceVolumetricMaterialUtility.ShouldSkipRenderer` добавлены `EliteOutline` и `Kamikaze`; направление света синхронизировано на верх-лево `(-0.64, 0.62, 0.46)`.
  - `EnemySpawner.cs`:
    - При получении врага из пула (`PoolService.Get`) `bodyRenderer.transform.localRotation` и `bodyRenderer.color` сбрасываются к эталонным значениям из `enemyPrefab` до записи `BaseBodyLocalRotation`/`BaseBodyColor`.
  - `SpaceCombatSceneController_RuntimeLoop.cs`:
    - `EnsureHullDepthShadow` каждый кадр обновляет мировую позицию тени строго справа-снизу (`body.transform.position + (0.16f, -0.16f, 0f)`), независимо от текущего угла разворота корабля.
  - `AutoPilotController.cs`:
    - В состоянии `AUTO OFF` кнопка автопилота окрашивается красным (`DangerButtonBg`, красная рамка `(0.95f, 0.26f, 0.26f)` и красновато-белый текст).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`, `"failed": false`.
  - Рендер-тест всех 11 префабов (`RenderPrefabsSheet.CaptureGrid` -> `prefabs_grid_fixed.png`): все 11 кораблей и баз рендерятся корректно с картой нормалей без искажения текстур.
  - Play Mode (`VerifyShadowAndAuto.cs`) + `capture game_view` (`verify_final_hud_shadow.png`): подтверждена фиксация мировой тени `worldDelta=(0.160, -0.160)` при углах `135°` и `-45°`, целый рендер `Осадный Дредноут` и эскорта, `consoleErrors: 0`.

## Зум-инвариантное освещение, масштабные планеты с глубиной, новая чёрная дыра, баланс XP, дальний спавн и UI
- Версия: v0.6.216-zoom-lighting-blackhole-xp-shield-ui
- Что сделано:
  - `SpaceVolumetricSprite2D.shader`, `SpaceVolumetricMaterialUtility.cs`, `SpaceCombatSceneController_WorldSetup.cs`, `BackgroundController.cs`:
    - Выборка карты нормалей переведена на фиксированный MIP 0 (`tex2Dlod(..., 0)`), чтобы рельеф и освещение кораблей/планет не скакали при зуме камеры; добавлено равномерное глобальное поднятие теней (`_AmbientColor` до `0.62..0.64`) и увеличена яркость сцены (`EveGlobalLight2D.intensity = 1.38`, `postExposure = 0.28`).
    - Масштаб `EveSpaceAtmosphere` синхронизирован с текущим `orthographicSize` камеры (`zoomScale`), убирая перепады цвета фона и планет на ближнем и дальнем зуме.
    - Далёкие планеты увеличены до пропорционального космического масштаба (`14.0..23.0`), добавлены мягкость дальнего плана (`_TexLodBias = 1.35`), воздушная космическая дымка (`_DistanceHaze = 0.26`) и атмосферный ореол `PlanetAtmosphereGlow`.
  - `BlackHoleVortex2D.shader`, `SectorEffectVisualController.cs`:
    - Полностью переделана Чёрная дыра: процедурный шейдер `SpaceFrontier/BlackHoleVortex2D` с горизонтом событий, фотонной сферой, гравитационным линзированием, эффектом Доплера и спиральным аккреционным диском (золото-янтарно-фиолетовый спектр) + спиральные частицы `BlackHoleInfallParticles`.
  - `EnergyShield2D.shader`, `ShipShieldVisual.cs`, `EnemySpawner.cs`:
    - Убрано сплошное засвечивание центра щита («яйцо»): `centerAlpha = 0.16f`, ослаблен сплошной залив `breakBoost`, добавлена защита `firstStateApplied` и синхронизация `SetShieldState(enemy.ShieldPercent, 0f)` при повторном спавне из пула.
  - `PlayerProgressionController.cs`, `CombatService.cs`:
    - Плавная кривая опыта (`baseExperienceToNext = 120`, `growth = 1.24`, `+40/ур.`).
    - Награда XP за врагов масштабируется пропорционально соотношению боевой мощи врага и игрока (`ComputeEnemyPowerScore / ComputePlayerPowerScore`), а внешний опыт баз сглажен по уровню и живучести игрока.
  - `TimelineSpawnController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`, `SpellBrigadeSurvivalDirector.cs`:
    - Враги и базы спавнятся гарантированно за пределами максимально отдалённой камеры (`Mathf.Max(42f, halfDiag + 14f)`, `offscreenViewportMargin = 0.26f`, `GetOutOfViewSpawnRadius` `+ 16f`).
  - `SectorMapPresenter.cs`, `UIRectBorder.cs`, `AutoPilotController.cs`:
    - Удалена подпись «Выход» на финальном узле карты секторов.
    - В `UIRectBorder` убрано запекание старого цвета вершин в `OnPopulateMesh`; кнопка автопилота в состоянии `AUTO OFF` корректно красится нейтральным стально-синим контуром `MenuTheme.ButtonOutline` с `SetAllDirty()`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`, `"failed": false`.
  - Play Mode (`VerifyFinalPass.cs`) + скриншоты `game_view` (ближний, средний и `orthoSize = 24.0`): подтверждены `GlobalLight2D.intensity = 1.38`, `AutoPilotButton` рамка `(0.220, 0.480, 0.660)`, отсутствие надписи «Выход» на карте, `maxScale = 22.0` и `halos = 4` у планет, новая чёрная дыра, `consoleErrors: 0`.

## Процедурные карты нормалей, светлее космос (Global Light2D) и «человеческий» пилотаж ИИ
- Версия: v0.6.215-volumetric-normals-lighting-human-ai
- Что сделано:
  - `SpaceVolumetricSprite2D.shader`, `SpaceVolumetricMaterialUtility.cs`:
    - Написан шейдер с вычислением карты нормалей в реальном времени (фильтр Собеля по рельефу спрайта и альфе, поворот нормалей в мировые координаты, 3-точечное освещение от звезды + туманности, металлический Blinn-Phong блик, контурный rim и сферический 3D-терминатор для планет, мягкое ограничение HDR без пересвета белых деталей).
    - Материал применён к кораблям игрока (`PlayerShipController`), врагам (`EnemySpawner`), дронам (`CompanionDrone`), станциям (`AlliedRepairBase`, `EnemyBaseLair`), доку (`ShipDock`), планетам, обломкам и астероидам (`BackgroundController`).
  - `SpaceCombatSceneController_WorldSetup.cs`, `BackgroundController.cs`, `CombatCameraController.cs`:
    - Добавлен `Global Light 2D` (`EveGlobalLight2D`, `intensity = 1.05`) для освещения спрайтов на `Sprite-Lit-Default` (звёзды, туманности, турели, пикапы, снаряды).
    - Настроена мягкая экспозиция (`postExposure = 0.18f`), понижена виньетка (`0.12f`), порог `Bloom` удержан на `1.08f` (нет белых засветов на двигателях), осветлён фон камеры (`#080E1A`), а `EveSpaceAtmosphere` жёстко синхронизируется с позицией камеры во всех секторах.
  - `SpaceCombatModels.cs`, `CombatService.cs`:
    - Убраны маятниковые колебания влево-вправо по касательной (`Sin * Cos`) и привязка носа к игроку (`aimBlend = 0.40 -> 0.05..0.24`).
    - Добавлен `ManeuverTurnCooldown` (`5.5..10.5s`) и курсовые фазы: бортовые широкие орбиты (`Broadside`) для турельных кораблей и дуговые заходы (`Attack Pass -> Sweep Turn`) для курсовых истребителей (`HasForwardArcWeapon`) с ориентацией корпуса по реальному вектору полёта.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`, `"failed": false`.
  - Play Mode (`VerifyVolumetricAndAI.cs`, `VerifyDiag.cs`) + скриншоты `game_view`:
    - В домашнем секторе: `VolumetricSprite2D` активен (`31` рендерер), объёмные планеты со сферическим терминатором, рельефные док, станция и корабль без пересветов;
    - В перелёте/боевом секторе: `EveSpaceAtmosphere` следует за камерой (`(640, 80)`), нет белых пятен от двигателей;
    - Замер пилотажа ИИ: `mean angle(nose, vel) = 1.5°`, `mean angle(nose, player) = 75.6°`, `consoleErrors: 0`.

## Комплексная полировка: щиты, темп боя, освещение EVE, ИИ-манёвры, 3D-крен, фон, карта и метеориты
- Версия: v0.6.214-eve-polish-ai-shields-lighting-meteors
- Бекап-чекпоинт Git: ветка `backup-v0.6.213` и тег `v0.6.213-checkpoint` отправлены в `origin`; копии затронутых файлов сохранены в `_CodexBackups/20261222-eve-polish/`.
- Что сделано:
  - `EnergyShield2D.shader`, `ShipShieldVisual.cs`, `AlliedRepairBase.cs`, `EnemyBaseLair.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`:
    - Снижена яркость суммирования множественных попаданий по щиту (`maxI + (sum - maxI)*0.22h`), добавлен rate-limit (`0.045s`) и clamp силы в `PlayImpact` (`0.42..0.95`), чтобы корабли не засвечивались в белое пятно под плотным огнём.
    - Гарантирован `sortingOrder` щита поверх корпуса и турелей (`maxOrder + 2` и fallback `>= 8`).
    - Щиты станций (`AlliedRepairBase`, `EnemyBaseLair`) переведены на `SpaceMMO/EnergyShield2D` с ультра-прозрачным центром (`_CenterAlpha = 0.02`), чтобы станция оставалась чётко видна внутри купола.
  - `PlayerMovementService.cs`, `CombatService.cs`, `ProjectileBehaviour.cs`:
    - Замедлен темп игры (`0.76f` движение игрока, `0.74f` движение врагов, `0.80f` скорость снарядов).
    - В `CombatService.cs` добавлены плавный поворот по вектору скорости, восьмёркообразные манёвры (`figure-8`) и разделение врагов (`separation`) вместо утыкания носом и слипания в одну точку.
  - `PlayerShip.cs`, `SpaceCombatModels.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`:
    - Добавлен псевдо-3D объём: динамический крен (`BankRollDeg`) при поворотах, лёгкий тангаж и подложка `HullDepthShadow`.
  - `SpaceCombatSceneController_WorldSetup.cs`, `BackgroundController.cs`, `RoguelikeContentCreatorWindow.cs`:
    - Добавлен URP Global Volume (`EvePostProcessingVolume`: ACES Tonemapping, мягкий Bloom, Vignette) и атмосферная подсветка (`EveSpaceAtmosphere`).
    - Стабилизированы границы параллакса `BackgroundController` (`FixedWrapHalfWidth = 70f`, `FixedWrapHalfHeight = 48f`) против пропадания объектов при зуме камеры, увеличены далёкие планеты (`4.2..7.6`).
    - В `RoguelikeContentCreatorWindow.cs` добавлены шаблоны пропорций для кораблей по классам и вкладка «Окружение».
  - `SectorMapPresenter.cs`, `SectorEffectVisualController.cs`:
    - На карте секторов добавлены тонкие полупрозрачные пунктирные линии-путеуказатели (`BuildNextHopGuideLines`) только на 1 ход от текущей ноды к доступным целям.
    - Метеоритам добавлены разные направления (`0..360°`), искривлённые дугообразные/волновые траектории (`MeteorMotionState`) и разброс скоростей (`0.58x..1.55x`).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`, `"failed": false`.
  - Play Mode (`VerifyPolish.cs`, `VerifyDeep.cs`, `VerifyCombat.cs`) + скриншоты `game_view`:
    - `EvePostProcessingVolume` (`weight=1`), `EveSpaceAtmosphere` активны;
    - Щит игрока (`order=13 > siblingMaxOrder=11`, `hullShadow=True`) и станции `Пилигрим` (`order=12`, `_CenterAlpha=0.020`) используют `SpaceMMO/EnergyShield2D`;
    - Фон (`BG spaceObjects=25`, `deltaOnZoom=0.00` при зуме `6 -> 24`), крупные планеты на скриншоте боя;
    - Карта секторов с 1-шаговыми линиями и `MeteorStorm` (`count=96`, `quadrants=4/4`, `distRange=[1.52..2.73]`) проверены; `Active enemies=16`, `BankRollDeg` активен (`10.79°`), `consoleErrors: 0`.

## Исправление залипания портала и повторного показа карты секторов
- Версия: v0.6.213-portal-reentry-and-duplicate-fix
- Что сделано:
  - `EncounterFlowController.cs`:
    - Добавлены `HasPendingPortalUi` и `ReopenPendingEncounterSelection()`. При повторной активации портала в уже завершённом секторе (`encounterCompleted == true`) награды/статистика не дублируются, а карта секторов (или ожидающий выбор награды) открывается заново вместо тихого выхода.
  - `SpaceCombatSceneController_RuntimeLoop.cs`, `SpaceCombatSceneController_SectorSpawning.cs`:
    - `CompleteHomeSectorViaPortal()` больше не сбрасывает `postCombatPortalOpen = false` до начала фактического варпа (`ResetSectorRuntimeState()`), и `CheckPostCombatCompletion()` не создаёт дублирующиеся порталы, пока активны `postCombatPortalOpen`, `homePortalTransitionTriggered` или `HasPendingPortalUi`.
    - В `UpdateTimelineSpawner()` при выходе игрока из портала после закрытия карты/отмены (`!hasPortalUi && !canUse`) флаг `homePortalTransitionTriggered` сбрасывается и портал готов к повторному отсчёту (`Выйдите и снова войдите в портал для прыжка`, если игрок ещё внутри зоны).
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`.
  - Play Mode (`VerifyPortalReentry.cs`): проверены выход за `0.15s` до конца (`timerAfterExit=-1`, `triggered=False`), закрытие карты и повторный заход в домашнем секторе (`mapOpen1=True`, `mapOpen2=True`), удержание `postCombatPortalOpen` и повторный показ карты в боевом секторе (`mapOpen3=True`, `mapOpen4=True`), `consoleErrors: 0`.

## Анимация доступных секторов на карте («радар-пинг» и вращающиеся метки)
- Версия: v0.6.212-sector-map-selectable-pulse
- Что сделано:
  - `SectorMapPresenter.cs`:
    - Для каждого доступного для перелёта узла (`isReachableNode`) добавлены 4 слоя подсветки (`ReachableNodeGlow`, `ReachableNodeOutline`, расходящийся сонар-импульс `ReachablePulseRing`, вращающаяся прицельная разметка `ReachableNodeTicks` через процедурный спрайт `GetTargetTicksSprite`).
    - В `Update()` (по `Time.unscaledTime`) анимируются расширяющийся радар-импульс (`0.95x -> 1.82x`), дыхание ореола/контура, плавное вращение прицельных засечек (ускорение и яркая подсветка при наведении) и вертикальное покачивание стрелки `ВЫ`.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: `"errors": []`.
  - Play Mode + `TryShowSectorMap` + `capture game_view`: подтверждены 2 анимируемых узла (`reachableAnimCount=2`), изменение масштаба импульса и угла вращения засечек между кадрами, визуально проверен скриншот карты секторов, `consoleErrors: 0`.

## Порт энергетических щитов из SpaceMMO (2D URP шейдер с гексами и волнами попаданий)
- Версия: v0.6.211-spacemmo-energy-shield-2d
- Что сделано:
  - Создан шейдер [EnergyShield2D.shader](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Shaders/EnergyShield2D.shader) и материал [SpaceMMO_EnergyShield2D.mat](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Resources/Materials/SpaceMMO_EnergyShield2D.mat) — порт `SpaceMMO/EnergyShield` под 2D URP (`Universal2D` + `UniversalForward`):
    - Реконструкция полусферы по UV (`p -> dirOS`) даёт объёмный френелевский контур, проекцию гексагональной сетки (`TriHex`), мягкую волну покоя, затухание от `_ShieldFraction`, вспышку пробития `_BreakFlash` и 3 одновременных направленных волны попаданий (`EvalImpact`).
  - Обновлён [ShipShieldVisual.cs](file:///e:/Unity/Projects/Rogulike%20AI%201/Assets/Scripts/Visuals/ShipShieldVisual.cs):
    - Использует 1×1 полнотекстурный спрайт, автоматически подгоняет размер и ориентацию купола под габариты корпуса `Body` (компенсируя масштаб промежуточного узла `Aura`), обновляет параметры шейдера на экземпляре материала (`runtimeMaterial`) и ограничивает шаг `dt` (`<= 0.05s`) во избежание мгновенного затухания волны при просадках.
- Проверка:
  - `unity recompile --project-path "E:\Unity\Projects\Rogulike AI 1" --json --no-banner --quiet`: без ошибок.
  - Play Mode + `capture game_view`: проверены пропорциональная посадка щита вокруг корпуса (`Shield_0`, `ord=12`, `3.69 x 2.18` на `Эгиде`), отрисовка гексов и направленных волн попадания (`hd0=(0.16, 1.60)`), `consoleErrors: 0`.

## Исправление повторного использования ракет и эффектов попадания
- Версия: v0.6.210-projectile-pool-shield-fix
- Что сделано:
  - Исправлено скопление ракет у щитов: очищается список уже задетых коллайдеров при каждом новом запуске pooled-снаряда.
  - Сбрасываются настройки пробивания/рикошета и позиция кинематического Rigidbody синхронизируется с точкой нового запуска.
  - Эффект попадания по щиту игрока не пропускается при полном уклонении от урона.
  - Вспышка и расходящиеся кольца ракетного взрыва стали крупнее и заметнее.
  - В `.agents/KNOWN_ISSUES.md` записана подтверждённая причина и текущий статус runtime-проверки.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок компиляции 0; Unity сообщила существующие предупреждения API/полей и unreachable-code, относящиеся к текущим debug-константам.
  - Повторная проверка попаданий, щитов и взрывов в Play Mode ещё не выполнена.

## Многослойный фон из космических объектов
- Версия: v0.6.209-layered-space-object-background
- Что сделано:
  - В `BackgroundController` добавлены три мягких декоративных слоя из субспрайтов `Assets/Art/Other/Space Objects.png`: дальние планеты, обломки/спутники среднего плана и астероиды переднего плана.
  - Планеты неподвижны в собственном слое и смещаются с очень слабым параллаксом; обломки движутся медленнее игрового мира; астероиды плавно дрейфуют и вращаются. Все объекты оборачиваются по границам текущего поля камеры.
  - Слои размещены ниже кораблей и с низкой непрозрачностью, чтобы фон не закрывал бой. Старый круглый asteroid fallback выключен, когда назначены реальные спрайты.
  - В `GameScene.unity` сохранены ссылки на импортированные срезы Sprite Objects; `.agents/PROJECT_TREE.md` обновлён.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок компиляции 0; Unity выдала предупреждения существующих API/полей.
  - Play Mode: создано 18 фоновых объектов (3 планеты, 5 объектов среднего плана, 10 астероидов). Play Mode остановлен после проверки.
  - Полное визуальное прохождение игры и разные масштабы камеры не проверялись.

