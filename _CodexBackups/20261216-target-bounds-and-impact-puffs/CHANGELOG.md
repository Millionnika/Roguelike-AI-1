# Project Changelog
## Локальная рябь щита без общей вспышки
- Версия: v0.6.205-localized-shield-impact
- Что сделано:
  - Убран общий яркий импульс всей поверхности щита при попадании.
  - Щит остаётся едва заметным и слегка пульсирует; короткая расширяющаяся рябь отображается только в точке попадания.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок и предупреждений 0 (статус `up_to_date`). Play Mode не запускался.

## Компактная рамка цели и чистое попадание в щит
- Версия: v0.6.204-target-frame-shield-impact-cleanup
- Что сделано:
  - `TargetingController` строит рамку по спрайту корпуса (`Body`/`Hull`), не включая оружейные крепления, двигатели и коллайдер щита. Для крупных целей рамка стала компактнее; отступ уменьшен.
  - `ProjectileBehaviour` при попадании в `Shield_*`/`Aura` очищает дымовой след снаряда, сохраняя точечный эффект оружия и рябь поглощения щита.
  - `GameScene.unity`: сохранены компактные значения рамки цели в компоненте сцены.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок компиляции 0. Unity сообщает предупреждения об устаревших API/неиспользуемых полях. Play Mode не запускался.

## Физический щит на дочернем слое Aura
- Версия: v0.6.203-aura-child-physical-shield
- Что сделано:
  - `ShipShieldVisual` теперь находит или создаёт `CircleCollider2D` на объекте визуального щита `Shield_*`/`Aura`; он обрабатывает попадания снарядов через существующий `ShipDamageReceiver`.
  - Коллайдер включён, пока у корабля есть прочность щита, и выключается при её истощении, чтобы следующие попадания достигали корпуса. Его размер следует спрайту и масштабированию дочернего объекта.
  - Нейтральный Transform родителя `Aura` остаётся точкой сборки; визуальный дочерний щит можно отдельно позиционировать и масштабировать.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок компиляции 0. Остались предупреждения об устаревших API/неиспользуемых полях. Play Mode не запускался.

## Особые атаки босса: ракетный залп и таран
- Версия: v0.6.202-boss-telegraphed-skills
- Что сделано:
  - Добавлена отдельная настройка `isBoss` для `ShipDataSO`; она включена только у `Boss_ShipData`.
  - `BossAbilityController` запускает медленный залп из трёх ракет по заранее отмеченной общей зоне. Ракеты движутся к зафиксированным точкам и наносят урон при взрыве рядом с игроком.
  - Перед тараном показывается полупрозрачный коридор движения; после предупреждения босс быстро проходит по нему и наносит однократный урон при пересечении с игроком.
  - Атаки чередуются с паузами и используют существующие системы урона, взрыва, встряски камеры и боевого журнала.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок компиляции 0. Unity сообщает существующие предупреждения об устаревших API и неиспользуемых полях в других скриптах. Play Mode не запускался.

## Тестовый портал к боссу и исправление появления босса
- Версия: v0.6.201-boss-test-portal-and-spawn-fix
- Что сделано:
  - `BossWaveTimeline.asset`: шаблон появления босса заменён с `Continuous` без длительности (который не создавал врагов) на `PlayerProximity`.
  - `TimelineSpawnController.cs` и `WaveTimelineSO.cs`: добавлен паттерн появления рядом с игроком, в пределах экрана камеры, чтобы босс не оказывался далеко от корабля.
  - `Boss_Prefab.prefab` и `Boss_ShipData.asset`: применён очищенный спрайт корпуса без подписи; настроено 18 оружейных слотов по квадратным площадкам; якоря двух огней двигателя привязаны к локальным координатам задних форсунок и дочерние корпусу, чтобы следовать его повороту.
  - `SpaceCombatSceneController_SectorSpawning.cs`: в домашнем секторе добавляется временный подписанный портал «ТЕСТ БОССА»; переход использует финальную босс-ноду. Флаг `Enable Boss Test Portal` позволяет отключить его.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок 0, предупреждений 0.
  - Play Mode: событие `PlayerProximity` создало босса в 5.85 единицах от игрока; созданы все 18 экземпляров оружия. Через 8 секунд в сцене было 38 снарядов. Game View проверен после привязки двигателей к корпусу; положение орудий оставлено для ручной корректировки владельцем.

## Сохранение прогресса забега и босс Leviathan в финальном секторе
- Версия: v0.6.200-run-progress-final-boss
- Что сделано:
  - `SpaceCombatSceneController_RuntimeLoop.cs`: сброс перков/состояния спеллов и Survival-систем теперь выполняется только при старте нового забега (`resetRunState=true`), не при открытии очередной локации. Порог опыта Spell Brigade также задаётся только один раз на новый забег.
  - `Boss_Prefab.prefab`: корпус заменён на `Boss_Ship1_0` (Leviathan) из `Boss_Ship1.png`; две активные точки оружия перенесены на верхние квадратные крепления корпуса, третья оставлена на центральном креплении. `Boss_Leviathan` и `Boss_ShipData` уже ссылались на этот префаб.
  - `ShipDestructionParts.cs` + `ShipDeathExplosionVfx.cs`: добавлена поддержка авторских частей разрушения. У босса четыре обломка (`Boss_Ship1_Destroy_24/30/33/34`) разлетаются при гибели; у прочих кораблей остаётся прежний эффект.
  - Финальная нода уже была назначена на `Encounter_Boss` в пуле карты, а его `BossWaveTimeline` — на `Boss_ShipData`; связи проверены и используют обновлённый префаб.
- Проверка через Unity CLI:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок 0, предупреждений 0.
  - Play Mode: подтверждены финальная нода Boss, создание врага со спрайтом `Boss_Ship1_0`, все четыре спрайта обломков, сохранение ранга Plasma Nova (3), уровня (6), опыта (29/245) после `StartRun(false)`. Play Mode остановлен после проверки.
## Линии скорости варпа подстраиваются под область камеры
- Версия: v0.6.199-warp-speedlines-viewport-fix
- Что сделано:
  - `BackgroundController.cs`: поле `FlightSpeedLinesVFX` больше не ограничено фиксированной областью 60×36. Позиции линий хранятся в нормализованных координатах, масштабируются по текущей ортографической камере и зацикливаются по её краям с запасом на длину полосы. При отдалении и изменении aspect ratio линии распределяются по всей видимой области.
- Проверка:
  - `unity recompile --json --no-banner --quiet`: успешно, ошибок 0, предупреждений 0. Play Mode не запускался.
## Исправлена ошибка компиляции варп-полос
- Версия: v0.6.198-warp-streak-shape-fix
- Что сделано:
  - `WarpStreakOverlay.cs`: свойство `ParticleSystem.shape` сохраняется в локальную переменную перед изменением `scale`, поскольку модуль возвращается как структура. Это устраняет CS1612 и сохраняет подгонку области эмиссии под камеру.
- Проверка через Unity CLI:
  - `unity recompile --json --no-banner --quiet`: Unity CLI вернул `COMMAND_FAILED` (`Invalid response format from Pipeline server`); результат компиляции не получен.

Живая память изменений проекта. Полная история унаследована из архива `.cursor/rules/project.txt` (старая папка Cursor/Codex сохранена как архив, не удаляется).
Новые записи добавляются СВЕРХУ, сразу после этой шапки.

## Варп-полосы (звёздочки прыжка) растягиваются на весь экран камеры
- Версия: v0.6.197-warp-vfx-camera-fit
- Что сделано:
  - `SectorWarpController.cs`: процедурные варп-полосы больше не ограничены фиксированным боксом 56×36 — при отдалении камеры была видна граница эмиссии. Добавлен `FitStreaksToCamera()`: бокс эмиссии масштабируется под видимую область `Camera.main` (по диагонали вьюпорта с запасом 1.3×); размер, скорость, время жизни частиц и частота эмиссии (по площади бокса) растут пропорционально `orthographicSize`, чтобы полосы всегда пересекали экран. `maxParticles` поднят 280 → 4000 под возросшую плотность. Вызов при спавне VFX и каждый кадр варпа (камера может зумиться во время прыжка).
  - Промежуточная версия первой итерации (уменьшавшая размер/скорость при зуме) дала обратный эффект — зоны эффекта становились меньше; исправлено в этой же версии.
- Проверка через Unity CLI:
  - `unity recompile`: `errors: 0`.
  - Play mode не проверялся (ждёт тестирования владельцем).

## Полный визуал дока внутри префаба ShipDock.prefab (ручное редактирование в Unity)
- Версия: v0.6.196-dock-prefab-full-visuals
- Что сделано:
  - Новый editor-скрипт `Assets/Scripts/Editor/ShipDockPrefabBuilder.cs` (меню `Tools > Roguelike > Rebuild ShipDock Prefab Visuals`): один раз собирает полную иерархию визуала ВНУТРИ `Assets/Prefabs/Bases/ShipDock.prefab` — `DockVisualRoot` с детьми `DockPlatformSprite` (SpriteRenderer, спрайт из поля `dockPlatformSprite` компонента), `DockPad` (зapeчённый спрайт-градиент `Assets/Generated/DockPadGlow.png`), `OuterRing`/`InnerOctagon` (LineRenderer), 4 × `DockMarker_N/S/E/W`, `DockTitle`/`DockHint` (TextMeshPro, hint выключен).
  - Префаб пересобран и сохранён: теперь все части видны и редактируются прямо в префабе (позиция, масштаб, цвет, спрайт — всё в инспекторе). Runtime `ShipDock.EnsureDockVisual()` использует авторенные объекты как есть и достраивает только отсутствующие.
- Проверка через Unity CLI:
  - `unity recompile`: `success: true`, ошибок нет.
  - `script eval ShipDockPrefabBuilder.Rebuild()`: выполнено; в префабе присутствуют все 8 имён узлов визуала (grep), `DockPadGlow.png` создан и импортирован как Sprite.
  - Play mode не проверялся (ждёт тестирования владельцем).

## Визуал дока редактируемый в префабе + настраиваемое смещение дока
- Версия: v0.6.195-dock-prefab-visuals
- Что сделано:
  - `ShipDock.cs`: `EnsureDockVisual()` больше не делает ранний выход при наличии `DockVisualRoot` — код теперь ищет каждую часть визуала по имени (`DockPlatformSprite`, `DockPad`, `OuterRing`, `InnerOctagon`, `DockMarker`, `DockTitle`, `DockHint`) и создаёт только отсутствующие, а на существующие (авторенные в префабе `Assets/Prefabs/Bases/ShipDock.prefab`) подхватывает ссылки. Владелец может вручную добавить в префаб свой спрайт дока (например `Art/Space dock/Space dock_1`) как дочерний `DockPlatformSprite` со `SpriteRenderer` и свободно двигать/масштабировать визуал.
  - `SpaceCombatSceneController.cs` + `_SectorSpawning.cs`: хардкод `basePosition + (0, -11.5, 0)` заменён на сериализованное поле `shipDockSpawnOffset` (tooltip в инспекторе), значение по умолчанию прежнее — позицию спавна дока относительно домашней станции можно менять в инспекторе `SpaceCombatSceneController` в сцене `GameScene`.
  - `ShipDock.cs`: добавлены переключатели визуала в инспекторе — `Show Holo Pad` (голубая платформа), `Show Rings And Markers` (кольца + маячки), `Show Dock Title` (текст «ДОК» и подсказка). Выключенное скрывает и авторские объекты с теми же именами в префабе.
- Проверка через Unity CLI:
  - `unity recompile --json --no-banner --quiet`: `errors: 0` (58 предупреждений — унаследованные CS0618/CS0162/CS0414, не связаны с правкой).
  - Runtime в play mode не проверялся (ждёт тестирования владельцем).

## Возврат нормального режима (домашний сектор + карта) и проверка слотов «Призрака»
- Версия: v0.6.194-normal-mode-restore
- Что сделано:
  - `StartMenuPresenter.cs`:
    - Добавлен `RequestNewGame()` — сбрасывает `GameSettingsService.SpellBrigadeMode = false` и только потом вызывает `OnNewGameRequested`.
    - На него переведены все ветки обычного забега: `main_new_game`, `main_select_ship` (и authored-кнопка, и fallback), карточка активного корабля (`ActiveShipFrame`) и карточки кораблей в ангаре.
  - `MainMenuSharedStartMenuController.cs`:
    - `OnNewGameRequested` теперь явно сбрасывает `SpellBrigadeMode = false` перед переходом на страницу ангара.
  - Причина бага: режим выживания хранится в `PlayerPrefs["SpellBrigadeMode"]` и после одного нажатия «ВЫЖИВАНИЕ» оставался `1` навсегда. Кнопки обычного забега в главном меню его не сбрасывали, поэтому `SpaceCombatSceneController.Awake()` → `StartRun()` каждый раз запускал Spell Brigade.
  - Также сброшен «залипший» `PlayerPrefs["SpellBrigadeMode"]` (был `1` → стал `0`), поэтому нормальный режим вернулся сразу, без переустановки.
- Проверка через Unity CLI:
  - `unity recompile`: `errors: 0` (58 предупреждений CS0618/CS0162 — унаследованные, не связаны с правкой).
  - Play Mode: `SpellBrigadeMode=False`, `IsCurrentSectorHome=True`, `SectorMapPresenter visible=True`, `survivalHud=none` — забег стартует в домашнем секторе с картой секторов.
  - PlayerPrefs после проверки: `SpellBrigadeMode=0`.
- Побочно проверено (задача предыдущего агента, код не менялся):
  - `Ship_Ghost.asset` уже имеет `weaponSlotCount: 6`, раскладка `[Плазма 1x1 @0, null, Шторм 1x2 @2, null, Шторм 1x2 @4, null]`.
  - UI снаряжения «Призрака»: 6 ячеек, сетка `3×2` (`startAxis=Vertical`, `FixedRowCount=2`), спаны `36x78`; экипировка/снятие работает для всех целей дропа.
  - Энергия «Призрака» (замер через реальный `UpdateCapacitor` + `PlayerModuleController.TickCooldowns`): регенерация модуль-реактор `133.2/с` + импульсный реактор `26.8/с` ≈ `160/с`; расход оружием `114.3/с` + модули `≈50/с` + уклонения `до 66/с`. Баланс энергии НЕ правился — отложен по решению владельца.

## Видимые турели на всех кораблях и перенос 2x2-оружия на правые ячейки
- Версия: v0.6.193-turret-vis-and-right-drop
- Что сделано:
  - `PlayerShipController.cs`:
    - Исправлен `sortingOrder` турелей (`AttachWeaponVisual` выставляет `>= 11` поверх корпуса `Body = 10`, щит `Aura = 12`), из-за чего пушки больше не прятались под спрайтом корпуса на новых кораблях.
    - В `RebuildWeaponSlots` для кораблей с `> 3` слотами (`Центурион`, `Шторм`, `Титан`, `Левиафан`) теперь корректно создаются недостающие узлы `WeaponSlot_4..N` (`GetExtraWeaponHardpointLocalPosition`) с собственным `WeaponMount/Muzzle` вместо ошибочного возврата родительского `WeaponSlots` в центре корабля.
  - `WeaponDataSO.cs` (`PlazmaV1_WeaponData`, `Weapon_PlasmaCutter`): назначен `visualPrefab` (`l_Laser_WeaponVisual`), чтобы плазменные резаки отображались на бортах.
  - `WeaponDataSO.cs`, `PlayerShipController.cs`, `ModuleInventoryPanelController.cs`:
    - `WeaponGridLayout.NormalizeDropRootIndex(hoveredIndex, weapon, capacity)` при переносе широких (`2x2`) орудий из инвентаря или внутри блока `ОРУЖИЕ` на крайние правые ячейки привязывает корень к `totalCols - SlotWidth`, а `NormalizeInventoryDropRootIndex` аналогично выравнивает перенос у краёв инвентаря `10×5`.
    - `IsWeaponSlotBlockedByOtherMultiSlot` не блокирует сдвиг уже экипированного `2x2` оружия в пределах смежных ячеек.
- Проверка через Unity CLI:
  - `unity recompile --json --no-banner --quiet`: `"success": true`, `"errors": []`.
  - Play Mode (`script eval` + `capture game_view`): на `Титан` подтверждены все 4 турели (`WeaponSlot_1,3,7,9`, `ord=11 > bodyOrd=10`) и визуально проверены на скриншоте; на `Центурион` подтверждён перенос `Weapon_HeavyTorpedo` (`2x2`) из инвентаря в правые ячейки `4` и `5` (корень `2`, слоты `2..5`) и выравнивание в инвентаре `49 -> 38`; `consoleErrors: 0`.

## Тактическое меню снаряжения, 2D-оружие в инвентаре, отсек «Умения», кнопка «МЕНЮ» и уникальный облик/управление кораблей
- Версия: v0.6.192-tactical-ui-2d-inv-abilities-ship-identity
- Что сделано:
  - `ModuleInventoryPanelController.cs`:
    - Убраны мёртвые заблокированные ячейки `—` из блоков `ОРУЖИЕ` и `МОДУЛИ` (отображаются только реальные активные слоты корабля с цветовой кодировкой категорий оружия: зелёный / бирюзовый / янтарный / фиолетовый).
    - Исправлена сетка `ИНВЕНТАРЬ` на точные `10x5` ячеек (`InventoryColumns = ShipEquipmentState.InventoryColumns`, `cellSize = 41x41, spacing = 6`) и добавлена полноценная визуализация 2D-оружия (`2x2`, `1x2`) в инвентаре (`InvWeaponSpanOverlay` + перетаскивание, перемещение внутри инвентаря, экипировка обратно и удаление в мусор).
    - Добавлен отсек `УМЕНИЯ` под ангаром дронов: бортовой навык корпуса + до 4 боевых умений с тултипами, заменой по `ЛКМ` и удалением по `ПКМ`.
  - `SpaceCombatModels.cs`, `WeaponDataSO.cs`, `PlayerShipController.cs`, `SpaceCombatSceneController_Loadout.cs`:
    - Добавлены `OwnedWeapons` и методы `TryUnequipWeaponToInventory`, `TryEquipOwnedWeapon`, `TryMoveOwnedWeapon`, `TryDestroyOwnedWeapon`, а также объединённая 2D-проверка занятости `BuildCombinedInventoryOccupancyMap` с модулями.
  - `SpellBrigadeSurvivalDirector.cs`: исправлено положение `UnifiedGameMenu/PauseButton` (`y = -30f` в обычном режиме вместо обрезанного `-12f`, `y = -46f` в режиме выживания).
  - `ShipDataSO.cs`, `PlayerMovementService.cs`, `PlayerShipController.cs` и все 9 ассетов кораблей (`Assets/DataSO/Ships/**`):
    - Каждому из 9 кораблей назначен свой уникальный спрайт корпуса из `Assets/Sprites/Ships/1 ships.png` (`hullSpriteOverride`, `shipIcon`), свой масштаб `hullVisualScale` (`0.90..1.40`) и индивидуальная физика/манёвренность (`maxSpeed 4.6..10.2`, `acceleration 5.0..21.5`, `rotationSpeed 4.1..14.8`, `drag 0.92..2.65`, расширенный `smoothTime` до `0.04..0.45`).
- Проверка через Unity CLI:
  - `unity recompile --json --no-banner --quiet`: `"success": true`, `"compilationFailed": false`, `"errors": []`.
  - Play Mode + `script eval` + `capture game_view`: подтверждены `PauseButton (272, -30)`, 10x5 инвентарь, 2x2-оружие `Weapon_HeavyTorpedo` в ячейке инвентаря `12`, отсек `УМЕНИЯ`, смена спрайтов/масштабов и параметров управляемости всех 9 кораблей, `consoleErrors: 0`.

## Оптимизация выживания, спавн за экраном, скролл Обзора, средняя дальность и ячейки Умений
- Версия: v0.6.191-survival-perf-range-scroll-abilities
- Что сделано:
  - `SpellBrigadeSurvivalDirector.cs`:
    - Спавн орд и боссов перенесён за пределы видимой области камеры (`camHalfDiag + 4f..11f`), чтобы враги не появлялись перед носом игрока.
    - Кнопка `МЕНЮ` (`PauseButton`) опущена на `-42f` ниже верхней полосы XP.
    - Убрана ежекадровая перестройка `_Border` в `UpdateHudVisuals` (устранены лишние перестроения UI).
    - Ячейки панели умений (`SpellChip`) сделаны интерактивными (`Button`) — клик удаляет умение с уведомлением.
  - `CombatSpellAndVfxController.cs` и `ProjectileBehaviour.cs`:
    - Добавлены лимиты активных VFX-частиц/колец/обломков (`activeRings < 24`, `activeSparks < 55`, `activeDebris < 24`) для устранения просадок FPS и крашей в режиме выживания.
    - В `ProjectileBehaviour.cs`: заменено `CircleCastAll` на non-alloc `CircleCastNonAlloc`, а рикошет отключён для ракет (`!isMissile`).
  - `CombatHudPresenter.cs`: включён скроллинг списка целей в панели «Обзор» (`overviewScrollRect.scrollSensitivity = 28f`).
  - `TargetingController.cs`: дальность авто-атаки и дуги прицеливания теперь усредняется по всем установленным орудиям, а не берётся по максимуму.
  - `CombatService.cs`: в режиме спасения экипажа (`EnemyTargetTransform`) враги переключаются на игрока, когда он находится в зоне у станции (`<= 14u`).
  - `PlayerProgressionController.cs`: слово «заклинание» заменено на «Умение».
- Проверка через Unity CLI:
  - `unity recompile --json --no-banner --quiet`: `"success": true`, `"status": "up_to_date"`, `"errors": []`.

## Настоящая 2D-сетка оружия (квадраты 2x2 и вертикальные пушки 1x2)
- Версия: v0.6.190-2d-weapon-grid-2x2-1x2
- Что сделано:
  - `WeaponDataSO.cs`:
    - Добавлены поля `slotWidth` и `slotHeight` (`SlotWidth`, `SlotHeight`, `TotalSlotCount`), а также общий 2D-хелпер `WeaponGridLayout` (индексация `col * 2 + row` по 2 строкам x 6 колонкам, сбор занятых ячеек `CollectOccupiedIndices`, карта занятости `BuildSlotOccupancyMap`, проверка свободного прямоугольника `CanPlaceWeaponAt` и привязка `NormalizeDropRootIndex`).
  - Ассеты оружия (`Assets/Resources/Weapons/` и зеркала в `Assets/DataSO/Weapons/`):
    - `Weapon_HeavyTorpedo`: размер **2x2** (`slotWidth=2, slotHeight=2, slotSize=4` — квадрат 2x2).
    - `Weapon_HeavyRail` и `Weapon_PulseStorm`: размер **1x2** (`slotWidth=1, slotHeight=2, slotSize=2` — вертикальная пушка на 2 ячейки в высоту).
  - Ассеты кораблей (`Ship_Centurion`, `Ship_Tempest`, `Ship_Titan`, `Ship_Leviathan`):
    - Выкладка `startingWeapons` переведена на 2D-координаты `col * 2 + row` (`Centurion` 6 слотов 3x2 = `Плазма(1x1) + Молния(1x1) + Торпеда(2x2)`, `Tempest` 8 слотов 4x2 = `Торпеда(2x2) + Рельсотрон(1x2) + Шторм(1x2)`, `Titan` 10 слотов 5x2 = `Рельсотрон(1x2) + Торпеда(2x2) + Рельсотрон(1x2) + Шторм(1x2)`, `Leviathan` 8 слотов 4x2).
  - `ModuleInventoryPanelController.cs`, `EquipmentUIController.cs`, `PlayerShipController.cs`:
    - Сетка `ОРУЖИЕ` переведена на `GridLayoutGroup.Axis.Vertical` / `FixedRowCount = 2`, объединяющий оверлей `MultiSlotSpansOverlay` строит реальные прямоугольники (`78x78` для `2x2` и `36x78` для `1x2`) с плашкой `2x2`/`1x2`, нижний HUD использует `WeaponGridLayout`, перетаскивание и удаление корректно работают с любой ячейкой 2D-блока.
- Проверка через Unity CLI (`unity command`):
  - `script recompile_status`: `completed`, `failed: false`, `errors: []`.
  - Play Mode `Centurion` (`shot_2d_centurion.png`): `axis=Vertical, FixedRowCount:2`, `MultiSpan_2_2x2 size=(78, 78)`.
  - Play Mode `Titan` (`shot_2d_titan.png`): `MultiSpan_0_1x2 (36, 78)`, `MultiSpan_2_2x2 (78, 78)`, `MultiSpan_6_1x2 (36, 78)`, `MultiSpan_8_1x2 (36, 78)`, `consoleErrors=0`.

## Фикс нижней панели HUD, визуал 4-слотовой торпеды, swept-детонация ракет и полноценный режим Выживания (The Spell Brigade)
- Версия: v0.6.189-hud-fit-4slot-span-missile-sweep-spell-brigade
- Что сделано:
  - `EquipmentUIController.cs` и `CombatHudPresenter.cs`:
    - Скрыты пустые continuation-слоты многослотового оружия в боевой HUD-панели (`CollectVisibleWeaponSlotIndices`), настроена динамическая ширина `WeaponsRow` и `EquipmentPanel` (`FitContainerAndPanelBorders`) с обновлением рамки и сортировкой слотов по индексу.
  - `ModuleInventoryPanelController.cs` и `PlayerShipController.cs`:
    - Унифицирована сетка слотов (`6x2`, без зазора от `WeaponsReserveContent`/`ModulesReserveContent`), слоты сверх `ship.weaponSlotCount`/`moduleSlotCount` помечены как недоступные (`BindLockedSlot`).
    - Исправлена отрисовка 4-слотового оружия (`BindMultiSlotContinuation` + объединённая рамка `MultiSlotSpansOverlay` с единой иконкой и плашкой `4 СЛ.`, удаление старых span-объектов без `DestroyImmediate`), а `DestroyInstalledWeapon`/`SwapInstalledWeapons` учитывают корневой слот и проверку границ.
  - `ProjectileBehaviour.cs`:
    - Убрана фильтрация попаданий исключительно по исходной залоченной цели (`targetTeamMember != ResolveLockedMissileTarget()`); ракеты перенацеливаются при гибели цели и проверяют swept `Physics2D.CircleCastAll` в `FixedUpdate` + детонацию при достижении предельной дистанции рядом с врагами.
  - Полноценный режим «Выживание (The Spell Brigade)» (`SpellBrigadeSurvivalDirector.cs`, `XpOrbPickupBehaviour.cs`, `CombatSpellAndVfxController.cs`, `PlayerProgressionController.cs`, `CombatService.cs`, `SpaceCombatSceneController_*`):
    - Открытая арена без союзной/вражеских баз, порталов, миникарты и миссий сектора (`SetSurvivalModeHud`).
    - Непрерывные возрастающие орды врагов вокруг игрока, волны-всплески каждые 30 сек., элитные мини-боссы каждые 60 сек. и Повелитель Бригады на 3:00.
    - Выпадение и притягивание магнитом кристаллов XP (`XpOrbPickupBehaviour`, сферы Магнитного импульса и Нано-ремонта) с верхней полосой опыта, таймером, счётчиком убийств и полосой босса.
    - 5 авто-кастующихся заклинаний (`Цепная молния`, `Плазменная нова`, `Орбитальные сферы`, `Метеорный удар`, `Веерный залп`) с улучшениями через карточки при повышении уровня.
- Проверка через Unity CLI (`unity command`):
  - `script recompile_status`: `completed`, `failed: false`, `errors: []`.
  - Play Mode UI & Inventory (`shot_hud_only.png`, `shot_eqmenu_fixed.png`): `EqPanel size=(220, 58)` без вылезания за рамку; в окне снаряжения `MultiSlotSpansOverlay` отрисовывает единый блок `MultiSpan_1_1 size=(162, 36)` на 4 ячейки.
  - Play Mode Survival & Torpedo (`shot_survival_clean.png`, `shot_survival_torpedo.png`): `SpellBrigadeMode=True`, `enemies=10 -> 14`, `enemyBases=0`, `survivalHudActive=True`, `overviewActive=False`, активны 3 стартовых заклинания, подбор XP-орбов повысил уровень (`playerLv=2`), карточки выбора включают новые заклинания, запущенная `Weapon_HeavyTorpedo` взорвалась при контакте с врагом (`MissileExplosionVfxCount=1`), `consoleErrors=0`.

## Фикс взрыва тяжёлой ракеты, 4-слотовые ячейки, режим Выживание в MainMenuScene и очистка дронов
- Версия: v0.6.188-explosion-4slot-mainmenu-survival-drones
- Что сделано:
  - `ProjectileBehaviour.cs`: убрана блокировка `if (impactVfxPrefab != null) return;` в `SpawnMissileExplosionVfx`, из-за которой у ракет/торпед со стандартным `impactVfxPrefab` вообще не вызывался `MissileExplosionVfx.Spawn` (теперь видна яркая бело-золотая вспышка радиусом взрыва).
  - `ModuleInventoryPanelController.cs` и `Ship_Centurion` / `Ship_Tempest` / `Ship_Titan`:
    - Увеличено число слотов под 4-слотовую «Тяжёлую торпеду» (`Центурион`: 6 слотов — `[Плазма, Торпеда(4x), null, null, null, Молния]`, `Шторм`: 7, `Титан`: 8).
    - В UI инвентаря/оружия 3 следующие ячейки за 4-слотовым оружием блокируются (`IsWeaponSlotBlockedByMultiSlot`), показывая значок и рамку оружия с пометкой `4x`.
  - `StartMenuPresenter.cs` и `MainMenuScene.unity`:
    - Исправлена причина сырых ключей (`stat_shield`, `loadout_weapons`) в главном меню: в `MainMenuScene.availableShips` заполнены все 9 кораблей (устранена `null`-ссылка на слоте 4), добавлен fallback в `UpdateVisuals` и `Localize`.
    - Подтверждено наличие кнопки `ВЫЖИВАНИЕ` (`main_spell_brigade`) на `(0, -302)` в `MainMenuScene` и `GameScene`.
  - `CompanionDroneService.cs`: в `DestroyCurrent()` все прежние `CompanionDrone` на сцене сразу деактивируются и уничтожаются при смене корабля, чтобы старые дроны не оставались в космосе.
- Проверка через Unity CLI (`unity command`):
  - `script recompile_status`: `completed`, `errors: []`.
  - Play Mode в `MainMenuScene`: `brigadeActive=True`, `label=ВЫЖИВАНИЕ`, `ships=9/9`, `stats=Щит: 6200 Броня: 5000...`.
  - Play Mode в `GameScene`: `weapons(6)=[Плазма(s1), HeavyTorpedo(s4), NULL, NULL, NULL, ChainLightning(s1)]`, `vfxScale=4.62`, `vfxMat=Sprites/Default`, `consoleErrors=0`, `consoleWarnings=0`.

## Вылет дронов после варпа, кнопка взлёта/посадки дронов, баланс дальности Титана и перевод Обзора
- Версия: v0.6.187-drone-warp-deploy-titan-balance-overview-i18n
- Что сделано:
  - `SectorWarpController.cs` и `CompanionDrone.cs`:
    - Исправлен баг, из-за которого дроны не возвращались из ангара после прыжка: в `CompleteWarp()` добавлен вызов `RecallAllDrones(false)`, а в `RecallToHangar(false)` дрон вылетает прямо из позиции корабля.
  - `EquipmentUIController.cs`:
    - `DroneSlot` в строке оружия теперь кликабельный — нажатие переключает взлёт/возврат всех дронов в ангар (`ToggleAllDronesHangar`).
  - `Weapon_PulseStorm.asset` и `Weapon_SwarmMissile.asset`:
    - Сбалансирована дальность (`maxRange >= 18`), чтобы все 4 слота Титана работали в согласованной боевой дистанции.
  - `CombatHudPresenter.cs` и `SpaceCombatTextCatalog.cs`:
    - Переведены типы и названия в панели «ОБЗОР»: `ALLY -> СОЮЗ`, `ENEMY -> ВРАГ`, `BASE -> БАЗА`, `PORTAL -> ПОРТАЛ`, `ELITE -> ЭЛИТА`, `WarpGate -> Варп-врата`.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` + `read_console` (error + warning): 0 записей.

## Новые карточки прокачки с зелёным превью, режим «Бригада», залёт дронов в ангар, фикс взрыва и мёртвых дронов
- Версия: v0.6.186-perks-brigade-drones-explosion-vfx
- Что сделано:
  - `PlayerProgressionController.cs`, `PlayerStats.cs`, `PlayerShip.cs`, `ProjectileBehaviour.cs`, `CombatService.cs`:
    - Добавлены 4 новых перка прокачки: **Пробитие насквозь (`+1`)**, **Рикошет (`+1`)**, **Цепная молния (`+1 цель`)** и **Скорость атаки (`+12%`)**.
    - На карточках (включая радиус взрыва ракет) добавлено зелёное превью прироста характеристик (`<color=#4CFF7A>...</color>`).
    - Дальность поражения переведена на процентный бонус (`+12%` вместо плоских `+4`).
  - `MissileExplosionVfx.cs`: усилен и удлинён визуал взрыва ракет/торпед (яркая оранжево-золотая вспышка и чёткая область поражения).
  - `CompanionDrone.cs` и `SectorWarpController.cs`:
    - Добавлена защита `if (isDead) return;` в `UpdateCombat` и `FireWeapon`, чтобы убитый дрон больше не стрелял.
    - Перед варпом дроны теперь плавно залетают в ангар корабля (`RecallToHangar(true)`).
  - `StartMenuPresenter.cs` и `GameSettingsService.cs`: добавлена кнопка режима **«БРИГАДА (ОРДЫ)»** / **«SPELL BRIGADE MODE»** в главном меню.
  - `ModuleInventoryPanelController.cs` и `SpaceCombatTextCatalog.cs`: исправлен перевод `Weapon_HeavyTorpedo` -> «Тяжёлая торпеда» / «Heavy Torpedo».
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` + `read_console` (error + warning): 0 записей.

## Уникальный визуал снарядов для каждого оружия и масштаб/оттенок кораблей по классам
- Версия: v0.6.185-distinct-projectiles-and-class-scales
- Что сделано:
  - `Assets/Sprites/Weapons/` и `Assets/Prefabs/Weapons/`:
    - Созданы 3 новых уникальных префаба снарядов со своими спрайтами и светящимися шлейфами `TrailRenderer`:
      - `PulseStorm_Projectile.prefab` (`PulseNeedle.png` — фиолетово-пурпурные энергетические иглы) -> `Weapon_PulseStorm`.
      - `HeavyRail_Projectile.prefab` (`RailSlug.png` — длинные золотисто-белые гиперскоростные рельсовые снаряды) -> `Weapon_HeavyRail`.
      - `SwarmMissile_Projectile.prefab` (`SwarmMissile.png` — оранжевые микро-ракеты с огненным следом) -> `Weapon_SwarmMissile`.
    - В сочетании с ранее созданными `Plasma_Projectile.prefab` (голубая плазма), `HeavyTorpedo_Projectile.prefab` (крупная AoE-торпеда) и ломаными молниями `LightningArcVFX` (`Weapon_ChainLightning`) каждое оружие теперь имеет свой чёткий, читаемый визуал в духе bullet-heaven.
  - `PlayerShipController.cs`:
    - Добавлен `GetShipClassVisualScale(ShipClass)`: визуал корпуса масштабируется в зависимости от класса корабля (`Light = 0.88`, `Medium = 1.06`, `Destroyer = 1.18`, `Heavy = 1.32`, `Dreadnought = 1.52`) и получает оттенок `ship.accentColor`, чтобы разные классы и корабли чётко отличались по размеру и виду.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`idx=0 scale=0.88`, `idx=4 scale=1.06`, `idx=5 scale=1.18`, `idx=6 scale=1.32`, `idx=8 scale=1.52`) + `read_console` (error + warning): 0 записей.

## Электропушка с цепными молниями, плазменные снаряды и тяжёлая AoE-торпеда
- Версия: v0.6.184-lightning-arc-plasma-bolt-heavy-torpedo
- Что сделано:
  - `CombatService.cs`:
    - Добавлена визуализация молний и лучей для `FireMode.Beam` (`SpawnBeamOrLightningVfx` с ломаным `LineRenderer` из 10 сегментов и быстрым затуханием).
    - Реализована реальная механика цепной молнии (`TriggerChainLightning`) для `Weapon_ChainLightning` («Дуговой излучатель»): разряд перескакивает до 2 соседних врагов в радиусе `6.0` с уроном `65%` и отдельной дугой.
  - `Assets/Sprites/Weapons/PlasmaBolt.png` и `Assets/Prefabs/Weapons/PlazmaV1/Plasma_Projectile.prefab`:
    - Создан светящийся голубой плазменный снаряд со шлейфом `TrailRenderer` и назначен на `Weapon_PlasmaCutter` (в `Resources/Weapons/` и `DataSO/Weapons/PlazmaV1/`) и `PlazmaV1_WeaponData`.
  - `Assets/Resources/Weapons/Weapon_HeavyTorpedo.asset` (`Тяжёлая торпеда`) и `HeavyTorpedo_Projectile.prefab`:
    - Создано новое осадное оружие: медленная тяжёлая торпеда (`speed = 7.5`, `cooldown = 2.4s`, `damage = 145`) с крупным AoE-взрывом (`missileExplosionRadius = 4.2`, `edgeDamageMultiplier = 0.65`), собственной иконкой `Icon_HeavyTorpedo.png` и звуком `sfx_heavy_torpedo.wav`.
    - Экипирована на **Центурион** (вместе с Плазменным резаком и Дуговым излучателем), **Шторм** и **Титан**.
  - `CombatHudPresenter.cs`: добавлен fallback на `MenuTheme` при `uiFactory == null` в `CreateImage`/`CreateText`/`AddOutline`/`SetAnchoredRect`, устранён `NullReferenceException`.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (выбор «Центуриона» со стартовым комплектом `[Плазменный резак, Weapon_HeavyTorpedo, Дуговой излучатель (ChainLightning)]`, запуск `Encounter_Boss`) + `read_console` (error + warning): 0 записей.

## Очистка меню Tools/Roguelike, сдвиг GateHint, иконка атаки OFF, фикс ангара и полный перевод RU/EN
- Версия: v0.6.183-tools-cleanup-gatehint-collapse-i18n-hangar
- Что сделано:
  - `Assets/Scripts/Editor/` (`EnemyBasePrefabBuilder`, `EngineVfxPrefabFactory`, `EquipmentUiSceneBuilder`, `RunEncounterTestSetupEditor`, `RunSetupValidatorEditor`, `UnifiedMenuPrefabBuilder`, `WeaponMountPoseEditorTools`):
    - Убраны устаревшие и дублирующиеся пункты меню `Tools/Roguelike/...` (`Bases`, `VFX`, `Weapons`, `UI`, `Fix Ship Visual Helpers`, `Repair Existing Ship Prefabs`, `Setup Test Run Encounter System`, `Validate Run Setup`). Оставлены только актуальные инструменты: `Content Creator (Корабли, Оружие, UI)`, `Create New Ship` и `Create New Weapon`.
  - `CombatLogPresenter.cs`: при сворачивании журнала боя панель `GateHint` («Домашний сектор: подлетите к порталу») автоматически опускается вниз к свёрнутому заголовку (`y: 224 -> 52`), а при разворачивании возвращается наверх (`52 -> 224`).
  - `CombatHudPresenter.cs`: иконка прицела на кнопке автоатаки (`ModulePanel` слот 1) теперь остаётся видимой и при отключённом состоянии (`OFF` с красной подсветкой), а не пропадает.
  - `StartMenuPresenter.cs`: в `BindUnifiedHierarchy` принудительно настроена сетка `3×3` (`196×148`, `spacing 10`) и нижний отступ `ShipsFrame` (`92px`), чтобы карточки не наезжали на кнопки «НАЗАД»/«НАЧАТЬ», а лишние authored-карточки сверх `ships.Count` скрываются.
  - `SettingsPanelView.cs`, `SpaceCombatTextCatalog.cs`, `CombatHudPresenter.cs`, `StartMenuPresenter.cs`:
    - Переведены заголовки настроек (`СИСТЕМА И ЗВУК` / `SYSTEM & AUDIO`, `УПРАВЛЕНИЕ` / `CONTROLS`).
    - Добавлен `TranslateDisplayName` для перевода названий кораблей, врагов, станций и оружия в обзоре (`Overview`), панели цели (`TargetPanel`) и ангаре при выборе английского языка.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`GateHint Y: before=224 collapsed=52 expanded=224`, запуск `Encounter_Boss`) + `read_console` (error + warning): 0 записей.

## Единый размер слотов HUD, иконка атаки, звук Призрака, полёт над базой, перевод и новые классы кораблей
- Версия: v0.6.182-hud-match-reticle-sfx-sort-classes
- Что сделано:
  - `CombatHudPresenter.cs` и `EquipmentUIController.cs`:
    - Выровнен размер слотов оружия (`WeaponsRow`) и дрона (`DroneSlot`) до `46×46` вровень с нижней панелью модулей (`ModulePanel`).
    - Для первого слота автоатаки добавлена процедурная иконка прицела (`GetOrCreateAutoAttackSprite` и `Assets/Sprites/UI/Icon_AutoAttack.png`), а крупный текст `ON` заменён на компактный угловой индикатор `ON`/`OFF`.
  - `CombatLogPresenter.cs`: при сворачивании журнала боя (`-`/`+`) теперь скрываются и кнопки фильтров (`Все`, `Исх. урон`, `Вх. урон`, `Сист.`), а также обновляется перевод заголовка и фильтров при смене языка.
  - `CombatHudPresenter.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`:
    - Добавлено мгновенное обновление подписей HUD (`Щит/Броня/Корпус/Опыт/Заряд`, `ВСЕ/ВРАГ/СОЮЗ`, `БАЗА/BASE`, подсказки портала) при переключении языка в настройках.
  - `Assets/Audio/SFX/sfx_*.wav`: пересинтезированы многослойные 44.1 кГц звуки выстрелов (в т.ч. `sfx_plasma_cutter.wav` и `sfx_pulse_storm.wav` для «Призрака» с суб-басом и FM-транзиентами).
  - `PlayerShipController.cs`, `AlliedRepairBase.cs`, `TargetingController.cs`:
    - Корабль игрока рендерится поверх союзной базы (`sortingOrder` игрока `>= 10`, базы `0`).
    - Клик ЛКМ по союзной базе или порталу больше не блокирует движение — корабль летит в точку клика и выделяет объект.
  - `ShipClass.cs`, `MetaProgressionService.cs`, `StartMenuPresenter.cs`, `PlayerShipController.cs` и новые `ShipDataSO`:
    - Добавлены классы `Destroyer` (`ЭСМИНЕЦ`) и `Dreadnought` (`ДРЕДНОУТ`) с иерархией рангов и сеткой `3×3` в ангаре.
    - Созданы 3 новых сбалансированных корабля: **Центурион** (`Medium`), **Шторм** (`Destroyer`, квест: 2 базы) и **Левиафан** (`Dreadnought`, квест: 2 босса), все 9 кораблей подключены в `GameScene.unity` и `MainMenuScene.unity`.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`w1Size=(46.00, 46.00)`, `dsSize=(46.00, 46.00)`, `bSort=0`, `ships=9`) + `read_console` (error + warning): 0 записей.

## EVE-кольцо заряда, иконка дрона в панели оружия, исправление тултипа, новые иконки/звуки и единое меню порта
- Версия: v0.6.181-eve-cap-ring-weapon-icons-sfx-tooltips
- Что сделано:
  - `ModuleInventoryPanelController.cs` и `SpaceCombatSceneController_AlliedBaseInteraction.cs`:
    - Устранён конфликт тултипов: торговый тултип станции больше не перехватывает `Panel/Tooltip` инвентаря (создаётся отдельный `TradeTooltip`), убран белый квадрат-заглушка (`CompareIcon`), заголовки переведены в `NoWrap` + `Truncate` (больше не наползают на редкость), фон тултипа сделан плотным (`alpha = 0.97`).
  - `Assets/Sprites/Weapons/` и `Assets/Audio/SFX/`:
    - Сгенерированы 5 спрайт-иконок (`Icon_PlasmaCutter.png`, `Icon_PulseStorm.png`, `Icon_HeavyRail.png`, `Icon_SwarmMissile.png`, `Icon_ChainLightning.png`) и 5 звуковых эффектов выстрела (`sfx_*.wav`), назначены на все `WeaponDataSO` в `Resources/Weapons/` и `DataSO/Weapons/`.
  - `EquipmentUIController.cs` и `CombatHudPresenter.cs`:
    - Убран отдельный плавающий блок `ДРОН: В БОЮ` над панелью оружия. Иконка дрона (`DroneSlot`) встроена прямо в `WeaponsRow` с отображением спрайта и кулдауна возрождения.
    - Индикатор энергии (`Заряд`) переделан в 16-сегментное радиальное кольцо в стиле EVE Online (`CapSegments`, `GetOrCreateRingSprite`, `GetOrCreateCapCellSprite`).
    - В `SetFillWidth`/`SetFillHeight` добавлена защита от `uiFactory == null`.
  - `SpaceCombatSceneController_AlliedBaseInteraction.cs`:
    - Окно `РАЗВИТИЕ СТАНЦИИ И ПОРТА` переведено в единый стиль и полноразмерный контейнер вкладок станции (`24, 72` — `-24, -82`), добавлены цветные бейджи категорий и 5-сегментная шкала уровня на каждую карточку.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`CapSegments=16`, `DroneSlot=parent=WeaponsRow active=True`, `OldDroneIconActive=hidden/null`, `PlasmaIcon=Icon_PlasmaCutter_0`) + `read_console` (error + warning): 0 записей.

## Полный флот в главном меню, сегментированная батарея, широкий варп и новые пушки/дроны
- Версия: v0.6.180-menu-ships-capacitor-warp-drones
- Что сделано:
  - `MainMenuScene.unity` и `StartMenuPresenter.cs`:
    - В `MainMenuSharedStartMenuController.availableShips` добавлены все 6 кораблей (`Эгида`, `Эксия`, `Валькирия`, `Титан`, `Призрак`, `Архонт`), включая серые заблокированные карточки с условиями открытия.
    - В главном меню добавлена явная кнопка «ВЫБРАТЬ КОРАБЛЬ» (`main_select_ship`, как в runtime-панели, так и в префабной иерархии `BindUnifiedHierarchy`) и подсказка `СМЕНИТЬ КОРАБЛЬ >` на карточке активного корпуса.
  - `ShipLoadoutSummaryView.cs` и `StartMenuPresenter.cs`: в описании и карточках кораблей теперь явно выводится число и лимит дронов (`X/Y`, плюс пометка `+ КОРВЕТ`).
  - `Ship_Summoner.asset`, `Ship_Titan.asset`, `Ship_Ghost.asset`, `Ship_Archon.asset`: новым кораблям назначено новое стартовое вооружение (`Weapon_ChainLightning`, `Weapon_HeavyRail`, `Weapon_SwarmMissile`, `Weapon_PulseStorm`, `Weapon_PlasmaCutter`).
  - `CombatHudPresenter.cs`:
    - Индикатор энергии (`Заряд`) переделан в 10-сегментную батарею (`CapSegments`) в стиле EVE Online с цветовой индикацией низкого заряда.
    - Индикатор/таймер дрона (`DroneRespawnIcon`) перенесён на панель вооружения (`EquipmentPanel`, `(235, 124)`) и отображает как активный статус (`ДРОН: В БОЮ`), так и обратный отсчёт возрождения.
  - `SectorWarpController.cs`: увеличена область варп-полос `RuntimeWarpStreaksVFX` (`scale = (56, 36, 1)`, `maxParticles = 280`, `rateOverTime = 160`), чтобы при отдалении камеры не были видны границы эффекта.
  - `CompanionDrone.cs`: дроны теперь кружат в разных направлениях (чётные и нечётные в противоположные стороны с плавной органической сменой направления).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`CapSegments=10`, `DroneRespawnIcon=(235.00, 124.00) active=True`) и `MainMenuScene` (`main_select_ship=True`, `Cards` содержит 6 карточек) + `read_console` (error + warning): 0 записей.

## Стилизованная плашка Лома и единый стиль баннера цели/портала (GateHint)
- Версия: v0.6.179-scrap-badge-gatehint-style
- Что сделано:
  - `CombatHudPresenter.cs`: счётчик Лома оформлен в отдельную стилизованную плашку `ScrapBadge` внизу панели «ОБЗОР» с тёмным фоном, золотистой рамкой (`MenuTheme.GoldAccentColor`) и центрированным текстом.
  - `CombatSceneUiBinder.cs` и `GameScene.unity`: баннер `GateHint` переведён в единый стиль `MenuTheme` (тёмный фон `MenuTheme.WindowBg`, тонкая рамка `1.2px`, убран толстый `Outline`, исправлена заглушка «Базы противника: .» на сцене).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Серые иконки неоткрытых кораблей на станции и единое меню улучшений Станции и Порта
- Версия: v0.6.178-station-port-upgrades-grey-locked-ships
- Что сделано:
  - `ModuleInventoryPanelController.cs`:
    - В режиме выбора корабля (`RefreshShipSelectionSlots`) и в тултипе (`ShowShipTooltip`) заблокированные корабли теперь принудительно окрашиваются в тёмно-серый цвет (и иконка, и ячейка) с отображением задания для открытия — единый стиль со стартовым ангаром.
    - В шапке выбора корабля добавлена кнопка «УЛУЧШЕНИЯ ПОРТА», открывающая окно улучшений Станции и Порта напрямую из дока.
  - `SpaceCombatSceneController_AlliedBaseInteraction.cs`: кнопка «СТАНЦИЯ И ПОРТ» и окно «РАЗВИТИЕ СТАНЦИИ И ПОРТА» (`OpenStationAndPortUpgradesFromUi`) доступны как со станции, так и из выбора корабля.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Стрелочка «ВЫ» на карте, переманивание врагов, новые события карты и единые рамки инвентаря
- Версия: v0.6.177-map-arrow-aggro-events-inventory-fix
- Что сделано:
  - `ModuleInventoryPanelController.cs`: сброшены и унифицированы рамки (`MenuTheme.PrimaryFrameOutline`) у всех пустых ячеек инвентаря после режима выбора корабля.
  - `MinimapController.cs`: убран наложенный слой `RadarGridOverlay`, возвращена чистая миникарта.
  - `SectorMapPresenter.cs`: над текущей нодой игрока добавлен зелёный указатель-стрелочка `ВЫ` (`PlayerArrowMarker`), чтобы всегда было видно текущее положение на карте.
  - `CombatService.cs`: в режиме спасения/защиты станции враги теперь переманиваются на игрока (`PlayerDamageContributed > 0` или дистанция `<= 8`), а при сближении поворачиваются носом вперёд по направлению к цели.
  - Созданы и добавлены в `EncounterPool.asset` новые события: «Захват 4 ретрансляторов» (`Objective_Capture4Relays`), «Шторм: Сужение зоны» (`Objective_ShrinkingZone`) и «Союзный конвой: Прорыв» (спавн 3 союзных корветов и увеличенной орды врагов в `SpaceCombatSceneController_SectorSpawning.cs`).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Иконка замка в Обзоре (слева), радар миникарты, общая цель дронов и умные перки
- Версия: v0.6.176-overview-locks-minimap-radar-drone-targeting-perks
- Что сделано:
  - `CompanionDrone.cs`: увеличен радиус обнаружения и боя (`combatEngageDistance = 12`, `maxRange = Mathf.Max(14f, weaponRange * 1.6f)`); добавлен захват общей цели игрока (`TargetingController.TryGetCurrentTargetTransform`) в радиусе `18`, чтобы дроны не простаивали, пока игрок атакует.
  - `CombatHudPresenter.cs`: кнопка блокировки цели (`LockButton`) перенесена влево (первой в строке Обзора, `26x26`), текст `TAG`/`LOCK` заменён на графическую иконку открытого/закрытого замочка (`GetLockIconSprite`), а текст и полоски сдвинуты правее и больше не перекрываются.
  - `MinimapController.cs`: добавлена полупрозрачная тактическая радарная сетка (`RadarGridOverlay` — 2 концентрических кольца и перекрестие осей).
  - `PlayerProgressionController.cs`: перк взрыва ракет (`CreateMissileExplosionPerk`) теперь предлагается только при наличии ракетного оружия (`HasMissileWeapon`), добавлен новый перк «Импульсная перегрузка +14%» (`CreateSpellOverloadPerk`) для усиления оружия, дронов и Плазменной Новы.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Релизная сборка систем: сквозная мета-прогрессия (Титан, Призрак, Архонт), всплывающий урон, щиты фракций и Е2Е-проверка
- Версия: v0.6.175-release-ready-meta-unlocks-vfx-polish
- Что сделано:
  - `MetaProgressionService.cs`: сквозной учёт достижений (`DestroyedBases`, `ClearedSectors`, `DefeatedBosses`) с автоматическим открытием 3 новых кораблей — `Ship_Titan.asset` («Титан»), `Ship_Ghost.asset` («Призрак»), `Ship_Archon.asset` («Архонт»).
  - `StartMenuPresenter.cs` и `ModuleInventoryPanelController.cs`: заблокированные корабли отображаются серыми карточками с живым счётчиком прогресса задания и автоматически разблокируются при его выполнении; все 6 кораблей синхронизированы в `GameScene.unity` и `MainMenuScene.unity`.
  - `PlayerStats.cs`: к `SpeedMultiplier` и `RepairMultiplier` подключены бонусы развития домашнего сектора (`HomeSectorUpgradeService`).
  - `FloatingTextService.cs`: добавлен пул мировых всплывающих цифр урона (белый/золотой — корпус/криты, бирюзовый — урон по щиту, красный — урон по игроку).
  - `EnemySpawner.cs` и `ShipShieldVisual.cs`: щиты врагов имеют оранжево-красный перелив и вспышку при ударе, щиты игрока — голубо-бирюзовый.
  - `Assets/Wave/`: к новым событиям (`Encounter_CorsairAmbush`, `Encounter_DreadnoughtSiege`, `Encounter_LeviathanLair`, `Encounter_OutpostCache`, `Encounter_ReactorAnomaly`) привязаны соответствующие `WaveTimelineSO`.
  - `CombatHudPresenter.cs` (`BindOverviewRowViews`): текст дистанции в строках «ОБЗОР» сдвинут левее кнопки `TAG` (`-56f`) с `AutoSizing`.
- Проверка:
  - `refresh_unity` + сквозной Play Mode тест в `GameScene` (`Ships(6): [Эгида(OPEN), Эксия(OPEN), Валькирия(OPEN), Титан(LOCKED), Призрак(LOCKED), Архонт(LOCKED)]`) и `MainMenuScene`: `read_console` (`error` + `warning`) = 0 записей в обеих сценах.

## Исправление белого квадрата в тултипе, вылезания текста в Обзоре и уровня/роста дронов
- Версия: v0.6.174-tooltip-overview-drone-level-fix
- Что сделано:
  - `ModuleInventoryPanelController.cs`:
    - В `EnsureTooltip` скрыты лишние белые `Image`-заглушки (белый квадрат справа в тултипе модулей и оружия больше не появляется).
    - В `АНГАР ДРОНОВ` на каждый активный слот дрона добавлен бейдж уровня (`Ур. X`), а в тултипе дрона отображаются текущий уровень и точный прирост прочности/урона (`+%`) от уровня и Дока.
  - `CompanionDrone.cs` (`SyncLevelScalingIfNeeded`): дроны теперь динамически пересчитывают и увеличивают свои максимальные щит/броню/корпус прямо в бою при повышении уровня игрока.
  - `CombatHudPresenter.cs` и `GameScene.unity`: в `TargetName` панели Обзора включены `AutoSizing` (`10..16`) и `Ellipsis`, чтобы длинные названия целей не вылезали за правую рамку.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Восстановление оригинального эффекта двигателя Эгиды и точное клонирование на все корабли
- Версия: v0.6.173-exact-aegis-thruster-clone
- Что сделано:
  - Восстановлен оригинальный `Assets/Prefabs/Ships/Aegis/Aegis_Prefab.prefab` из `git`.
  - Точный оригинальный узел `Thruster` со всеми его точками и настройками от Эгиды клонирован на все 6 остальных префабов (`AeXia_Prefab`, `AxeMini_Prefab`, `Tonna_Prefab`, `E1_Prefab`, `Dron_L1_Prefab`, `Boss_Prefab`) с подстройкой масштаба и индивидуального цвета каждого корабля.
- Проверка:
  - Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Устранение предупреждений TMP про глифы ▲/▼ в CompareStats
- Версия: v0.6.172-comparestats-glyph-fix
- Что сделано:
  - `SpaceCombatSceneController_AlliedBaseInteraction.cs`: отсутствующие в `EVE_Sans SDF` символы `▲` (`\u25B2`) и `▼` (`\u25BC`) в сравнении характеристик `CompareStats` заменены на `+` и `-`.
  - Подтверждено отсутствие предупреждений `ShipThrusterEffect: Точки двигателя не найдены` после создания `Thruster/Engine_Fire_1` и `Engine_Fire_2` на всех префабах кораблей.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Точки двигателя Thruster/Engine_Fire_1&2, лимиты дронов, реген брони, манёвры врагов и GateHint
- Версия: v0.6.171-thruster-anchors-drone-limits-enemy-maneuvers
- Что сделано:
  - На всех 7 префабах кораблей (`Aegis_Prefab`, `AeXia_Prefab`, `AxeMini_Prefab`, `Tonna_Prefab`, `E1_Prefab`, `Dron_L1_Prefab`, `Boss_Prefab`) созданы правильные дочерние точки `Thruster/Engine_Fire_1` и `Engine_Fire_2` с конусным спрайтом `Thruster_Cone.png`, устранены предупреждения `ShipThrusterEffect: Точки двигателя не найдены`.
  - `ShipDataSO.cs`, `CompanionDroneService.cs`, `ModuleInventoryPanelController.cs`: добавлен лимит дронов на корпус `maxDroneSlots` (`Эксия` — 1, `Эгида` — 2, `Валькирия` — 4).
  - `PlayerStats.cs` и `PlayerProgressionController.cs`: увеличена базовая регенерация брони (`8 -> 14/с`) и бонус перка регенерации (`+6 -> +10/с`).
  - `CombatService.cs`: добавлены синусоидальные манёвры/слалом врагам при сближении, чтобы они заходили по дуге, а не летели по прямой.
  - `CombatSceneUiBinder.cs` и `GameScene.unity`: расширена рамка `GateHint` (`420x44`) и включены перенос/авторазмер текста, чтобы надпись не вылезала за границы.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Восстановление ParticleSystem-двигателей на всех кораблях и увеличение орд врагов
- Версия: v0.6.170-engine-fire-restored-more-enemies
- Что сделано:
  - На всех 7 префабах кораблей (`Aegis_Prefab`, `AeXia_Prefab`, `AxeMini_Prefab`, `Tonna_Prefab`, `E1_Prefab`, `Dron_L1_Prefab`, `Boss_Prefab`) восстановлены оригинальные префабы `Engine_Fire_L.prefab` и `Engine_Fire_R.prefab` (с `ParticleSystem` и `sortingOrder = 1`) в компактном масштабе у сопел с уникальными цветами.
  - `SpaceCombatSceneController_SectorSpawning.cs`: увеличены лимиты врагов в секторах до `InitialSectorPatrolEnemies = 26`, `MaxSectorPatrolEnemies = 46`.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error): 0 ошибок.

## Конусный плазменный огонь двигателей, переливающиеся щиты (появление при попадании) и ещё больше врагов
- Версия: v0.6.169-cone-thrusters-shimmer-shields-hordes
- Что сделано:
  - Сгенерирован треугольно-конусный спрайт огня двигателя `Assets/Sprites/Generated/Thruster_Cone.png` с пивотом у сопла `(0.5, 1.0)` без плоского края, и установлен ровно в сопла всех 7 префабов кораблей (`Aegis_Prefab`, `AeXia_Prefab`, `AxeMini_Prefab`, `Tonna_Prefab`, `E1_Prefab`, `Dron_L1_Prefab`, `Boss_Prefab`) с уникальными цветами.
  - `ShipShieldVisual.cs`: в покое щит сделан полупрозрачным с лёгким голубо-бирюзовым переливом (`alpha = 0.11`), а при попадании ярко проявляется локальная волна и вспышка щита (`+0.52`).
  - `SpaceCombatSceneController_SectorSpawning.cs`: увеличены лимиты врагов в секторах (`InitialSectorPatrolEnemies = 18`, `MaxSectorPatrolEnemies = 34`).
  - `BackgroundController.cs`: порог включения линий скорости поднят до `speed > 11.5f`, чтобы исключить случайные срабатывания при обычном полёте.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error): 0 ошибок.

## Исправление масштаба и позиции двигательных огней (Engine_Fire_L/R)
- Версия: v0.6.168-thrusters-scale-fix
- Что сделано:
  - Считан точный эталонный масштаб и позиция двигателей у `Aegis_Prefab.prefab` (`localScale = (0.22, 0.42, 1.00)`, `localPosition = (-1.38, -2.96, 0)`).
  - Исправлен масштаб и положение `Engine_Fire_L` / `Engine_Fire_R` на всех 6 префабах кораблей (`AeXia_Prefab`, `AxeMini_Prefab`, `Tonna_Prefab`, `E1_Prefab`, `Dron_L1_Prefab`, `Boss_Prefab`) пропорционально их корпусу вместо увеличенного `0.92..1.45`.
- Проверка:
  - Play Mode в `GameScene` (`manage_editor`) + `read_console` (error): 0 ошибок.

## Мастер создания контента (Tools/Roguelike/Content Creator) и единые двигатели как у Эгиды
- Версия: v0.6.167-content-creator-aegis-thrusters
- Что сделано:
  - Создано Editor-окно `RoguelikeContentCreatorWindow.cs` (`Tools/Roguelike/Content Creator (Корабли, Оружие, UI)`): 3 вкладки для быстрого создания кораблей (`ShipDataSO`), оружия (`WeaponDataSO` в `Resources/Weapons`) и UI-панелей/кнопок прямо в `InspectorUI`.
  - На 6 префабах кораблей (`AeXia_Prefab`, `AxeMini_Prefab`, `Tonna_Prefab`, `E1_Prefab`, `Dron_L1_Prefab`, `Boss_Prefab`) заменены старые эффекты двигателя на эталон от Эгиды (`Engine_Fire_L` / `Engine_Fire_R`) с уникальным цветом для каждого корабля (циановый для Эксии, оранжево-красный/янтарный для пиратов, фиолетово-плазменный для босса).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error): 0 ошибок.

## Отдельное оружие «Дуговой излучатель» (Chain Lightning) и исправление предупреждения TMP
- Версия: v0.6.166-lightning-weapon-glyph-fix
- Что сделано:
  - `ModuleInventoryPanelController.cs`: убраны отсутствующие в шрифте `EVE_Sans SDF` глифы `\u25A0` (`■`) и `●` в пустых слотах — предупреждения TMP полностью устранены.
  - Создано отдельное оружие `Weapon_ChainLightning.asset` («Дуговой излучатель», `Epic`) в `Assets/DataSO/Weapons/l_Laser/` и `Assets/Resources/Weapons/`.
  - `CombatSpellAndVfxController.cs`: цепная молния больше не срабатывает у всех кораблей по умолчанию, а активируется только при наличии установленного оружия «Дуговой излучатель».
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console` (error + warning): 0 записей.

## Крупная база и растущий док, переименование дрона, разрушение щита на 0 и ребаланс ракетчика
- Версия: v0.6.165-scale-shields-missile-balance
- Что сделано:
  - `PlayerProgressionController.cs` и `SpaceCombatTextCatalog.cs`: убраны все упоминания «Дрон-компаньон» -> заменены на «Дрон» с цветным названием типа дрона (`Дрон Перехватчик +1`, `Дрон Корвет` и т.д.).
  - `SpaceCombatSceneController_SectorSpawning.cs` и `ShipDock.cs`: станция увеличена до `2.3x`, док увеличен до `1.55x` (и дополнительно растёт на `+0.12x` за каждый уровень «Расширения Дока»), дистанция от станции до дока увеличена до `11.5`, до портала — до `18+`.
  - `ShipShieldVisual.cs`: обновлён энергетический голубо-бирюзовый оттенок щита и добавлен эффект разрушения/схлопывания щита, когда его прочность падает до `0` (щит полностью исчезает до восстановления).
  - Ребаланс урона оружия игрока: у `Missile.asset` урон повышен с `32` до `88`, а перезарядка ускорена с `2.6с` до `0.42с`; также усилены `l_Laser_WeaponData` (`45`) и `PlazmaV1_WeaponData` (`55`).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene`: `BaseScale=2.30 | DockScale=1.55 | Dist=11.5`, `read_console`: 0 ошибок.

## Масштаб базы и дока, ровный спавн в доке, обломки при взрыве, плавная кривая опыта и развитие Станции/Дока
- Версия: v0.6.164-base-scale-dock-debris-progression
- Что сделано:
  - `SpaceCombatSceneController_SectorSpawning.cs` и `CombatScenePlayerSetupService.cs`:
    - Домашняя станция увеличена в `1.45x` (больше дока); док отодвинут на `8.5` ед. от станции; портал отодвинут дальше (`Mathf.Max(14f, homePortalDistance + 5f)`).
    - При спавне и переносе корабля в док сбрасывается поворот (`Quaternion.identity`), чтобы корабль стоял ровно вдоль стапеля.
  - `CombatSpellAndVfxController.cs`: добавлены вращающиеся металлические обломки корпуса (`VfxDebris`) при взрыве кораблей.
  - `PlayerProgressionController.cs` и `GameScene.unity`: плавная кривая опыта (`baseExperienceToNext = 55`, рост `1.16x`).
  - `HomeSectorUpgradeService.cs`: базовый урон оружия усилен (`+20%` со старта + `+10%` за уровень Оружейного цеха), ветки переименованы и расширены для Станции и Дока («Модернизация Станции», «Расширение Дока», «Оружейный цех», «Синтезатор реактора»).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene`: `BaseScale=1.45 | DistDockToBase=8.5 | PlayerRotZ=0.0`, `read_console`: 0 ошибок.

## Орды врагов, переименование баз/врагов, мини-боссы, рёберный док и портал «Чёрная дыра»
- Версия: v0.6.163-hordes-blackhole-ribbed-dock-russian-names
- Что сделано:
  - Переименованы все вражеские корабли и базы на русском: «Рейдер «Москит»», «Дрон-охотник», «Корвет «Секира»», «Фрегат «Бастион»», «Дредноут «Тиран»», а также базы в секторах («Пиратский форпост #N», «Цитадель рейдеров #N» без `_Prefab_Sector_`).
  - `SpaceCombatSceneController_SectorSpawning.cs`: увеличено количество врагов в секторе (`InitialSectorPatrolEnemies = 12`, `MaxSectorPatrolEnemies = 24`); добавлены мини-боссы `MiniBoss_CorsairCaptain` («Капитан Корсаров») и `MiniBoss_Dreadnought` («Осадный Дредноут») в `Assets/Resources/Enemies/`.
  - Сгенерированы новые спрайты: космический док с рёберными фермами и стапелем (`Dock_Platform.png` -> `ShipDock.prefab` / `ShipDock.cs`) и портал в виде чёрной дыры с фотонным кольцом и аккреционным диском (`WarpGate_Vortex.png` -> `WarpGate`).
  - В `Assets/Resources/Weapons/` добавлены 4 новых оружия (`Weapon_PlasmaCutter`, `Weapon_PulseStorm`, `Weapon_HeavyRail`, `Weapon_SwarmMissile`) для магазина и наград.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene`: `Enemies=4 | Weapons=4 | Modules=12`, `read_console`: 0 ошибок.

## Живой плейтест 1-го сектора: исправление спавна врагов, новые враги в патруле и чистая консоль
- Версия: v0.6.162-live-playtest-fixes
- Что выявлено и исправлено в живом Play Mode:
  - `EnemyBaseLair.cs`: убран ложный warning-спам `[EnemyBaseLair] Не удалось заспавнить врага` при достижении лимита врагов на карте.
  - `SpaceCombatSceneController_SectorSpawning.cs` (`ResolveSectorPatrolShipData`) и `Assets/Resources/Enemies/`: подключены новые враги (`Enemy_Swarm_Flanker` «Корсар-Перехватчик» и `Enemy_Heavy_Artillery` «Осадный Крейсер`) к реальному спавну патруля секторов.
- Проверка:
  - Проведён живой прогон 1-го сектора в Play Mode (старт, 4 дрона, автопилот, боевой сектор с 3 базами, спавн `Resources/Enemies` = 2), `read_console` (error + warning): 0 записей.

## Исправление ParticleSystem, боевые спеллы (Цепная молния и Нова), взрывы и 4 новых модуля
- Версия: v0.6.161-spells-explosions-modules-release
- Что сделано:
  - `SectorWarpController.cs` и `SpaceCombatSceneController_WorldSetup.cs`: добавлен `ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear)` и `playOnAwake = false` перед настройкой `main.duration`, полностью устранена ошибка `Setting the duration while system is still playing is not supported`.
  - `CombatSpellAndVfxController.cs` и `SpaceCombatSceneController_RuntimeLoop.cs`:
    - Добавлены автоматические боевые спеллы в духе *The Spell Brigade*: **Цепная молния** (до 4 врагов, электрический `LineRenderer`) и **Плазменная Нова** (расширяющаяся ударная волна вокруг корабля, AoE-урон).
    - Добавлены сочные взрывы (`SpawnExplosion`) с ударной волной и разлетающимися искрами при гибели каждого врага.
  - Созданы 4 новых модуля (`ModuleDataSO`) в `Assets/Resources/Modules/` (доступны в дропе и магазине станции): «Перегруженный щит» (`Rare`), «Реактивная броня» (`Rare`), «Форсажный двигатель» (`Epic`), «Квантовый реактор» (`Epic`).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console`: 0 ошибок.

## Один портал в Play Mode и полноэкранные линии скорости при варпе/ускорении
- Версия: v0.6.160-single-warpgate-fullscreen-speedlines
- Что сделано:
  - `SpaceCombatSceneController_WorldSetup.cs` (`BuildWorld`): скрыт сценовый `SpaceWorld/WarpGate` при создании рантаймового мира, чтобы в Play Mode отображался ровно 1 портал.
  - `BackgroundController.cs`: область линий скорости (`FlightSpeedLinesVFX`) расширена с `26x26` до `60x36` (42 полосы на весь экран без видимого квадрата), а порог включения поднят до `speed > 9.5f` (срабатывает при ускорении/варпе, а не при обычном медленном полёте).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`): подтверждено `Active WarpGates in PlayMode: 1`, `read_console`: 0 ошибок.

## Применение спрайта WarpGate_Vortex в рантайме (BuildGate)
- Версия: v0.6.159-runtime-warpgate-vortex
- Что сделано:
  - `Assets/Resources/WarpGate_Vortex.png` импортирован как `Sprite`.
  - `SpaceCombatSceneController_WorldSetup.cs` (`BuildGate`): при создании `WarpGate` в рантайме теперь загружается `Resources.Load<Sprite>("WarpGate_Vortex")` вместо старого кольца `ringSprite`.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`): подтверждено `WarpGate sprite=WarpGate_Vortex` в рантайме, `read_console`: 0 ошибок.

## Бесшовные туманности, серые ячейки неоткрытых кораблей, исправление Валькирии и автопилота
- Версия: v0.6.158-seamless-nebula-locked-ships-autopilot
- Что сделано:
  - `BackgroundController.cs`: убран квадратный тайл туманности, дававший швы и склейки; оставлены бесшовные мягкие радиальные туманности. Заменены `ParticleSystem`-полосы скорости на пул из 28 `SpriteRenderer`-линий (`FlightSpeedLinesVFX`), стабильно работающих в URP 2D при полёте и варпе.
  - `StartMenuPresenter.cs`: добавлены 3 «серые» заблокированные ячейки будущих кораблей («Титан», «Призрак», «Архонт») с описанием задания для их открытия.
  - `Ship_Summoner.asset` («Валькирия»): восстановлен чистый корпус без сломанной/съехавшей турели.
  - `AutoPilotController.cs`: добавлено авто-переключение на ближайшую угрозу, если текущая цель дальше более чем на ~45%.
  - `CombatHudPresenter.cs` и `GameScene.unity`: плашка `DroneRespawnIcon` выровнена ровно над `AUTO OFF` (`(-12, 132)`, `72x22`), чтобы не задевать `СОСТОЯНИЕ КОРАБЛЯ`.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console`: 0 ошибок.

## Новые спрайты (туманность, Валькирия, Док, Портал, снаряды), инерция полёта и бонусы базы
- Версия: v0.6.157-sprites-inertia-gamefeel
- Что сделано:
  - Сгенерированы и импортированы новые спрайты в `Assets/Sprites/Generated/` (и `Assets/Resources/Backgrounds/`):
    - `Nebula_DeepSpace.jpg` — готическая тёмно-космическая туманность (через `image-generator`), подключённая в `BackgroundController.cs`.
    - `Ship_Valkyrie.png` — новый уникальный спрайт для корабля «Валькирия» и префаба `Assets/Prefabs/Ships/Valkyrie_Ship.prefab`.
    - `Dock_Platform.png` — восьмиугольная стыковочная платформа для `ShipDock.prefab`.
    - `WarpGate_Vortex.png` — спиральный энергетический вихрь для `SpaceWorld/WarpGate`.
    - `Proj_Plasma.png` и `Proj_Railgun.png` — спрайты плазмы и луча рельсотрона.
  - `CombatService.cs` и `SpaceCombatModels.cs`: добавлена инерция скорости (`EnemyShip.Velocity` с `Vector2.Lerp`) для плавных космических виражей и заносов врагов.
  - `PlayerStats.cs`: урон оружия игрока теперь напрямую усиливается от прокачки «Оружейной» в домашнем секторе (`HomeSectorUpgradeService.GetPlayerWeaponDamageMultiplier()`).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console`: 0 ошибок.

## Новые оружия, мини-боссы, босс, события карты и развитие домашнего сектора
- Версия: v0.6.156-weapons-bosses-events-home-upgrades
- Что сделано:
  - Созданы 4 новых оружия (`WeaponDataSO`): `Weapon_PlasmaCutter` («Плазменный резак»), `Weapon_PulseStorm` («Импульсный шторм»), `Weapon_HeavyRail` («Тяжёлый рельсотрон»), `Weapon_SwarmMissile` («Роевые ракеты»).
  - Созданы 2 мини-босса и 1 босс (`ShipDataSO`): `MiniBoss_CorsairCaptain` («Капитан Корсаров»), `MiniBoss_Dreadnought` («Осадный Дредноут»), `Boss_Leviathan` («Левиафан Бездны»).
  - Созданы 5 новых событий карты (`EncounterSO`) и добавлены в `Assets/Wave/EncounterPool.asset`: «Засада корсаров», «Блокада дредноута», «Логово Левиафана», «Заброшенный аванпост», «Аномалия реактора».
  - Реализовано развитие домашнего сектора (`HomeSectorUpgradeService.cs`): 4 ветки улучшений за Лом с сохранением в `PlayerPrefs` («Штаб «Пилигрим»», «Ангар дронов», «Оружейная», «Реакторный узел»).
  - В меню станции `SpaceCombatSceneController_AlliedBaseInteraction.cs` добавлена кнопка «РАЗВИТИЕ БАЗЫ» с модальным окном карточек улучшений.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console`: 0 ошибок.

## Мягкие туманности, гладкие частицы портала/варпа, картинка дока, баланс Валькирии и манёвры дронов
- Версия: v0.6.155-nebula-dock-valkyrie-balance
- Что сделано:
  - `BackgroundController.cs`: заменён резкий круг туманности на мягкий радиально-гауссовый спрайт (`GetSoftNebulaSprite`), добавлена гладкая текстура и усилены линии звёзд (`FlightSpeedLinesVFX`) при полёте и варпе.
  - `SectorWarpController.cs`, `SpaceCombatSceneController_WorldSetup.cs`, `GameScene.unity`: добавлена мягкая круглая текстура для частиц `GateVortexParticles` и `RuntimeWarpStreaksVFX` вместо квадратных пикселей.
  - `ShipDock.cs` и `ShipDock.prefab`: переименован «ДОК / ПОРТ» в «ДОК», добавлена картинка-платформа `SpaceStation.png` через поле `dockPlatformSprite`.
  - Корабли: переименованы на русском (`Эгида`, `Эксия`, `Валькирия`); у `Валькирии` (`Ship_Summoner.asset`) уменьшено количество орудий до 1 слота для баланса с 3 дронами + корветом.
  - `ModuleInventoryPanelController.cs`: в `АНГАР ДРОНОВ` учитываются все стартовые дроны корабля и корвет (`startingDroneCount + spawnSupportCorvette + BonusDroneSlots`), в тултипе дрона исправлен layout заголовка и скрыт лишний белый квадрат.
  - `CompanionDrone.cs`: добавлены плавные замедления, паузы, «дыхание» радиуса и покачивания при спокойном полёте, а также масштабирование HP (+15%/ур.) и урона (+12%/ур.) от уровня игрока.
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console`: 0 ошибок.

## Синхронизация InspectorUI в Edit Mode на сцене GameScene
- Версия: v0.6.154-editmode-inspector-ui-sync
- Что сделано:
  - `GameScene.unity` (`InspectorUI`): прямо на сцене обновлены 10 UI-элементов для Edit Mode:
    - `menu_short` -> `МЕНЮ`;
    - убрана белая заглушка миникарты в `MinimapPanel` (тёмный космический фон);
    - в `PlayerStatus` переведены подписи `Shield`/`Armor`/`Hull`/`XP`/`Cap`/`LVL` -> `Щит`/`Броня`/`Корпус`/`Опыт`/`Заряд`/`УР.`;
    - скрыт `DroneRespawnIcon` по умолчанию, чтобы не перекрывать `УР. 1`.
- Проверка:
  - Сцена сохранена через `EditorSceneManager.SaveOpenScenes()`.

## Квадратные кнопки HUD, Valkyrie в MainMenuScene, док без розового кольца и эффекты полёта/щита
- Версия: v0.6.153-visuals-square-buttons-speedlines
- Что сделано:
  - `MainMenuScene.unity`: `Ship_Summoner.asset` («Valkyrie (Призыватель)») добавлен в `MainMenuSharedStartMenuController.availableShips`, чтобы корабль был виден в стартовом ангаре главного меню.
  - `AutoPilotController.cs`, `SpaceCombatSceneController_UI.cs` и `GameScene.unity`: кнопки `AutoPilotButton` («AUTO\nOFF») и `EquipmentMenuButton` возвращены к квадратной форме `52x52`.
  - `ShipDock.prefab`: удалены розовый `LineRenderer` без материала и квадратный `Lair_Glow`, восстановлен аккуратный голографический док из `ShipDock.cs`.
  - `BackgroundController.cs`: добавлен постоянный эффект звёздных линий скорости (`FlightSpeedLinesVFX`), усиливающийся от скорости корабля и при варпе.
  - `ShipShieldVisual.cs`: добавлен процедурный fallback-спрайт для волн/вспышек щита при каждом попадании (`GetFallbackImpactSprite`).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`): `AP=(52.00, 52.00) | EQ=(52.00, 52.00) | FlightSpeedLines=OK | Dock=OK`, `read_console`: 0 ошибок.

## Правки на сцене/префабах: Док, Врата, Valkyrie (Призыватель), новые враги и HUD
- Версия: v0.6.152-scene-prefabs-vfx-enemies
- Что сделано:
  - `GameScene.unity` (`InspectorUI`): `DroneRespawnIcon` скрыт по умолчанию и поднят выше кнопок HUD (`(-14, 134)`, `96x22`), чтобы не перекрывать кнопку инвентаря и `AUTO OFF` (синхронизировано с `CombatHudPresenter.cs`).
  - `ShipDataSO.cs` и `CompanionDroneService.cs`: добавлены поля `startingDroneCount` (1..4) и `spawnSupportCorvette`; у `Ship_Summoner.asset` («Valkyrie (Призыватель)») настроены `startingDroneCount = 3` + `spawnSupportCorvette = true` (итого 3 дрона + крупный корвет поддержки), ассет добавлен в `GameScene.unity` и `MainMenuScene.unity`.
  - `Assets/Prefabs/Bases/ShipDock.prefab`: прямо внутрь префаба добавлен `DockVisualRoot` (`DockPlatformBody` со спрайтом станции, `DockEnergyPad` со свечением и `DockHoloRing`).
  - `GameScene.unity` (`SpaceWorld/WarpGate`) и `SpaceCombatSceneController_WorldSetup.cs`: добавлен вихрь частиц `GateVortexParticles` и внутреннее кольцо портала.
  - `BackgroundController.cs`: добавлены многослойные туманности (`NebulaCoreA/B/AccentC/DustD`).
  - Враги: ускорены 4 существующих вражеских корабля (`maxSpeed` и `acceleration`) и созданы 2 новых врага — `Enemy_Swarm_Flanker.asset` («Корсар-Перехватчик») и `Enemy_Heavy_Artillery.asset` («Осадный Крейсер»).
- Проверка:
  - `refresh_unity` + Play Mode в `GameScene` (`manage_editor`) + `read_console`: 0 ошибок; проверено наличие `AvailableShips(3): [Aegis, AeXia, Valkyrie (Призыватель)]`, `ShipDock`, `WarpGate/GateVortexParticles`.

## Исправление меню выбора корабля, тултипа дрона, пустых ячеек и добавление Valkyrie на сцену
- Версия: v0.6.151-ui-drones-summoner-scene
- Что сделано:
  - `ModuleInventoryPanelController.cs`:
    - Скрыт `DronesFrame` («АНГАР ДРОНОВ») в режиме выбора корабля (`shipSelectionMode`), чтобы не перекрывать описание корабля.
    - В `ShowDroneTooltip` заголовок заменён на `Дрон <color=#FFD740>{variantName}</color> #{slotIndex + 1}`, полностью обновляются статус и характеристики дрона.
    - Убраны символы `?` из пустых ячеек инвентаря.
  - `GameScene.unity`: корабль `Ship_Summoner.asset` («Valkyrie (Призыватель)») добавлен напрямую в список `availableShips` у `SpaceCombatSceneController` на сцене, сцена сохранена.
- Проверка:
  - `refresh_unity` (компиляция C#) + `read_console` (0 ошибок).

## Ангар дронов, веерное построение дронов, корабль Valkyrie (Призыватель) и варп-эффекты
- Версия: v0.6.150-summoner-drones-warp-vfx
- Что сделано:
  - `StartMenuPresenter.cs`: исправлено перекрытие кнопок «НАЗАД»/«НАЧАТЬ» с рамкой «ВООРУЖЕНИЕ И МОДУЛИ» в окне выбора корабля.
  - `ModuleInventoryPanelController.cs`: симметричная 9-колоночная сетка инвентаря (`44x44`), исправлено пропорциональное отображение иконки корабля, а блок «АНГАР ДРОНОВ» переделан в 4 интерактивных слота с иконками, бейджами и всплывающим контекстным меню (статы и требования).
  - `CompanionDrone.cs` и `CompanionDroneService.cs`: добавлено равномерное угловое распределение дронов на орбите и веерное построение при атаке (`SetOrbitSlot`), а также world-space полоска HP над каждым дроном.
  - `SectorWarpController.cs`: добавлен процедурный эффект звёздных варп-полос (`RuntimeWarpStreaksVFX`) во время перелёта между секторами.
  - Создан новый корабль среднего класса `Assets/DataSO/Ships/Aegis/Ship_Summoner.asset` («Valkyrie (Призыватель)») и применён к сценам через `Tools/Roguelike/UI/Apply Unified Menu To Scenes`.
- Проверка:
  - `refresh_unity` (компиляция C#) + `read_console` (0 ошибок).
  - Play Mode в `GameScene` через Unity MCP (`manage_editor` play/stop) + `read_console` (0 ошибок).

Формат записи:

```
## <краткий заголовок>
- Версия: vX.Y.ZNNN-slug.fix.
- <что сделано, по файлам>
- Изменены файлы: <список>
- Проверка: <как проверено через Unity MCP / grep>
- Следующий шаг: <что дальше>
```

---

## Расширение `EquipmentMenu`, пропорции иконки корабля, «Ангар дронов» и спавн дополнительных дронов
- Версия: v0.6.149-equipment-drone-hangar-spawn.
- Меню снаряжения (`ModuleInventoryPanelController.cs`):
  - Окно `Panel` расширено до `1060x580`, чтобы 9 колонок инвентаря полностью помещались внутри рамки `InventoryFrame`.
  - Для `shipPortraitImage` включён `preserveAspect = true` (иконка корабля больше не растягивается).
  - Под блоком `ModulesFrame` добавлен блок `DronesFrame` («АНГАР ДРОНОВ»), отображающий число активных дронов (`1 + BonusDroneSlots / 4`) и выбранный тип дрона.
- Дроны-компаньоны (`CompanionDroneService.cs`):
  - `SyncWithShip` теперь спавнит `1 + bonusDroneSlots` дронов веером вокруг корабля (`radius = 2.2f`), так что перк Level Up `Дрон-компаньон +1` сразу добавляет реального дрона в космосе.
  - Добавлена визуальная дифференциация вариантов (`Interceptor`, `Defender` — зелёно-бирюзовый, `Corvette` — золотой и увеличенный масштаб).
- Проверка (Unity MCP): `refresh_unity` (`force`, `scripts`) + `read_console` (`error`) — 0 ошибок компиляции.

## Читаемость цифр на полосах, звёздный фон карты, имена врагов/баз, выбор дрона на базе и перк «Дрон +1»
- Версия: v0.6.148-eve-names-drones-map-bg.
- Читаемость цифр (`CombatHudPresenter.cs`): для `playerShieldValueText`, `playerArmorValueText`, `playerHullValueText`, `playerExperienceValueText` добавлена контрастная тёмная обводка (`outlineWidth = 0.16f`, `#050A14`) и `11.5px Bold`, чтобы белые цифры чётко читались поверх светло-серой брони и красного корпуса.
- Фон карты секторов (`SectorMapPresenter.cs`): добавлена процедурная космическая текстура `GetOrCreateSpaceGridSprite()` с мягкими туманностями, тактической сеткой и звёздами.
- Атмосферные имена (`CombatHudPresenter.cs`): в `GetCompactOverviewDisplayName` сырые коды `E1`/`PirateLair` заменены на осмысленные классы врагов (`Корсар`, `Перехватчик`, `Рейдер`, `Фрегат`, `Охотник`, с префиксом `ЭЛИТА`) и `Пиратский форт`.
- Система дронов-помощников (`CompanionDroneService.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`, `PlayerProgressionController.cs`):
  - Добавлены 3 варианта дрона (`CompanionDroneVariant`: `Interceptor`, `Defender`, `Corvette`) и учёт дополнительных слотов (`BonusDroneSlots`, `AddBonusDroneSlot()`).
  - В меню станции добавлена кнопка переключения дрона (`ДРОН: ПЕРЕХВАТЧИК / ЗАЩИТНИК / КОРВЕТ`).
  - В пул Level Up добавлен перк `Дрон-компаньон +1` (`CreateBonusDronePerk`).
- Проверка (Unity MCP): `refresh_unity` (`force`, `scripts`) + `read_console` (`error`) — 0 ошибок компиляции.

## Финальная полировка таблички под картой и вкладок Журнала боя
- Версия: v0.6.147-tooltip-log-polish.
- Карта секторов (`SectorMapPresenter.cs`): рамка `SectorEffectTooltip` уменьшена до компактных `580x80`, а текст увеличен (`EffectTitle` `20px`, `EffectDescription` `16px`).
- Журнал боя (`CombatLogPresenter.cs`): убрано принудительное расширение `sizeDelta` у кнопок фильтров (которое вызывало наезд вкладок друг на друга), установлен ровный тонкий шрифт `11px`.
- Проверка (Unity MCP): `refresh_unity` (`force`, `scripts`) + `read_console` (`error`) — 0 ошибок компиляции.

## Шрифт `Bahnschrift` (`EVE_Sans SDF`), увеличенные вкладки Журнала боя и описание под картой
- Версия: v0.6.146-bahnschrift-eve-font-tabs.
- Шрифт (`MenuTheme.cs`, `EVE_Sans.ttf`, `EVE_Sans SDF.asset`, `TMP Settings.asset`):
  - `EVE_Sans.ttf` заменён на узкий геометричный sci-fi шрифт `Bahnschrift`, перегенерирован `EVE_Sans SDF.asset` и назначен в `TMP_Settings.defaultFontAsset`.
  - В `MenuTheme.ApplyTextStyle` добавлено принудительное применение `EVE_Sans SDF` ко всем текстам HUD/меню (включая ранее сохранённые объекты сцены с `LiberationSans SDF`).
- Журнал боя (`CombatLogPresenter.cs`):
  - Увеличены кнопки фильтров (`height = 24px`, `minWidth = 54px`, `fontSize = 11.5f`), а `ScrollRect` опущен до `-62f`, чтобы вкладки не перекрывали первую строку лога.
- Карта секторов (`SectorMapPresenter.cs`):
  - Блок `SectorEffectTooltip` увеличен до `740x100` (`EffectTitle` `18px`, `EffectDescription` `15px`), `RouteMap` приподнят до `-258f`.
- Проверка (Unity MCP): `refresh_unity` + `read_console` (`error`) — 0 ошибок компиляции; `TMP_Settings.defaultFontAsset == EVE_Sans SDF`.

## Новый шрифт `EVE_Sans SDF` и перенос описания события сектора в низ карты
- Версия: v0.6.145-eve-font-sector-tooltip.
- Шрифт (`Assets/TextMesh Pro/Resources/Fonts & Materials/EVE_Sans.ttf`, `EVE_Sans SDF.asset`, `TMP Settings.asset`):
  - Создан Dynamic SDF-ассет `EVE_Sans SDF` (90px, SDFAA, 1024x1024) на базе чистого геометричного шрифта `Segoe UI` и назначен как `TMP_Settings.defaultFontAsset`.
- Карта секторов (`SectorMapPresenter.cs`):
  - `SectorEffectTooltip` перенесён в нижнюю центральную часть карты (`640x82`, отступ снизу `16px`), граф `RouteMap` приподнят снизу (`-274f`), размер заголовка увеличен до `16px`, описания до `13px`.
- Изменены/созданы файлы: `SectorMapPresenter.cs`, `EVE_Sans.ttf`, `EVE_Sans SDF.asset`, `TMP Settings.asset`, `VERSION.md`, `.agents/CHANGELOG.md`.
- Проверка (Unity MCP): `refresh_unity` + `read_console` (`error`) — 0 ошибок; `TMP_Settings.defaultFontAsset == EVE_Sans SDF`.

## Минималистичный нижний HUD (без дубля модулей) и перенос индикатора возрождения дрона
- Версия: v0.6.144-hud-drone-unified.
- В [CombatHudPresenter.cs](Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs):
  - Из `EquipmentPanel` убрано дублирование модулей (`ModulesRow` скрывается, `moduleContainer = null` в `EquipmentUIController.Configure`, высота `EquipmentPanel` сжата до `52px` только под оружие), а внизу под ним остаётся единая панель активных модулей `ModulePanel`.
  - Индикатор возрождения дрона `DroneRespawnIcon` перенесён из области `ModulePanel` над кнопкой автопилота (`12, 114`, `114x28`, стиль `MenuTheme` + `UIRectBorder`, текст `ДРОН: Xс`).
- Изменены файлы: `CombatHudPresenter.cs`, `VERSION.md`, `.agents/CHANGELOG.md`. Бекап в `_CodexBackups/20261214-hud-drone-unified/`.
- Проверка (Unity MCP): `refresh_unity` (`force`, `scripts`) + `read_console` (`error`) — 0 ошибок компиляции.

## Спавн игрока в Доке, кнопка «Продолжить» в главном меню, закрытие карты секторов и выравнивание `EquipmentMenu`
- Версия: v0.6.143-dock-spawn-continue-map-close.
- Спавн корабля в Доке (`CombatScenePlayerSetupService.cs`, `PlayerShipController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`):
  - `PrepareForNextEncounter()` и `SpawnShipDockForHomeBase()` ставят `PlayerShip` точно в координаты активного `ShipDock` (вместо `Vector3.zero`), чтобы при старте забега в домашнем секторе корабль появлялся прямо в зоне `ДОК / ПОРТ`.
- Кнопка «ПРОДОЛЖИТЬ» (`MainMenuSharedStartMenuController.cs`):
  - В `RefreshMenu()` передаётся `canContinue = availableShips != null && availableShips.Count > 0` (вместо захардкоженного `false`), отображая кнопку «ПРОДОЛЖИТЬ» над «НОВАЯ ИГРА» с запуском на выбранном корпусе.
- Закрытие карты секторов (`SectorMapPresenter.cs`):
  - В правый верхний угол шапки карты добавлена кнопка `ЗАКРЫТЬ` (`CloseButton`), сдвигающая тултип эффекта сектора левее (`-530..-148`).
- Выравнивание `EquipmentMenu` (`ModuleInventoryPanelController.cs`):
  - Уменьшен размер ячеек `WeaponsContent`/`ModulesContent` до `38x38`, рамки `WeaponsFrame`/`ModulesFrame` заданы до `518px`, `InventoryFrame` сдвинут на `528px` (убран наезд ячеек на правую панель).
  - Слот удаления `TrashSlot` (`96x38`, `-20, 10`) и дочерняя иконка урны приведены внутрь рамки, подсказка `Hint` ограничена до `-132px` справа.
- Изменены файлы: `CombatScenePlayerSetupService.cs`, `PlayerShipController.cs`, `SpaceCombatSceneController_SectorSpawning.cs`, `MainMenuSharedStartMenuController.cs`, `SectorMapPresenter.cs`, `ModuleInventoryPanelController.cs`, `Assets/Scenes/GameScene.unity`, `Assets/Scenes/MainMenuScene.unity`, `VERSION.md`, `.agents/CHANGELOG.md`. Бекап в `_CodexBackups/20261214-final-polish/`.
- Проверка (Unity MCP):
  - `refresh_unity` + `read_console` (`error`) — 0 ошибок компиляции.
  - Выполнен `Tools/Roguelike/UI/Apply Unified Menu To Scenes`.
  - Play Mode `GameScene`: `DockPos=(-6.00, -5.00, 0.00), PlayerPos=(-6.00, -5.00, 0.00)`, `WeaponsMaxX=518, InvMinX=528`, `0` ошибок в консоли.

## Перенос тултипа эффекта сектора в шапку карты
- Версия: v0.6.142-sector-tooltip-header-fix.
- В [SectorMapPresenter.cs](Assets/Scripts/Combat/Presenters/SectorMapPresenter.cs): `CreateSectorEffectTooltip` перенесён из правого нижнего угла графа `RouteMap` (где перекрывал узлы и пунктирные линии) в правый верхний угол шапки `Panel` (`-410..-20, -84..-8`), добавлены фон `MenuTheme.WindowBg`, рамка `UIRectBorder` и `textWrappingMode = Normal`.
- Изменены файлы: `SectorMapPresenter.cs`, `VERSION.md`, `.agents/CHANGELOG.md`.
- Проверка (Unity MCP): `refresh_unity` + `read_console` (`error`) — 0 ошибок компиляции.

## Умные контекстные тултипы, отступы `EquipmentMenu`, визуальная зона «ДОК / ПОРТ» и EVE-Обзорная
- Версия: v0.6.141-dock-overview-smart-tooltips.
- Умные неперекрывающие тултипы (`MenuTheme.cs`, `ModuleInventoryPanelController.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`):
  - В `MenuTheme.PositionTooltipSmart`: контекстное меню автоматически выбирает свободную сторону (справа от слота, либо слева, а при пересечении по X — строго под или над слотом), чтобы никогда не закрывать сам слот и соседние ячейки.
  - Тултип магазина станции приведён к компактному размеру `490x212` в стиле `MenuTheme` + `UIRectBorder` + `ApplyTextStyle`.
  - В `ModuleInventoryPanelController`: кнопка `< НА СТАНЦИЮ` поднята на `-24f` (высота `30f`), а рамки `ShipFrame`/`WeaponsFrame`/`InventoryFrame` сдвинуты вниз до `-60f`, устраняя наложение на шапку.
- Визуальная зона «ДОК / ПОРТ» (`ShipDock.cs`):
  - Реализована процедурная голографическая зона дока в мире: мягкая посадочная платформа, пульсирующее внешнее кольцо `OuterRing`, вращающийся внутренний октагон `InnerOctagon`, 4 стыковочных маркера-стрелки и мировая подпись `ДОК / ПОРТ` (с переключением цвета в активный зелёно-бирюзовый при влёте корабля и подсказкой `[E] КОРАБЛИ И СНАРЯЖЕНИЕ`).
- Обзорная панель в стиле EVE Online (`CombatHudPresenter.cs`):
  - Добавлены 3 вкладки фильтрации в шапке Обзорной (`ВСЕ`, `ВРАГ`, `СОЮЗ` — `OverviewTabs`).
  - Добавлено чередование оттенка строк (zebra-striping), тонкие рамки `UIRectBorder` и акцентная подсветка выбранной/захваченной цели.
- Изменены файлы: `MenuTheme.cs`, `ModuleInventoryPanelController.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`, `ShipDock.cs`, `CombatHudPresenter.cs`, `VERSION.md`, `.agents/CHANGELOG.md`. Бекап в `_CodexBackups/20261214-dock-overview-tooltips/`.
- Проверка (Unity MCP):
  - `refresh_unity` (`force`, `scripts`) + `read_console` (`error`) — 0 ошибок компиляции.
  - Play Mode `GameScene`: подтверждены визуальная зона дока (`dock=True, dockVisual=True`), 3 вкладки Обзорной (`tabsCount=3`), ровно 15 активных слотов выбора корабля (`activeShipSlots=15`), `0` ошибок скриптов в консоли.

## Переработка `EquipmentMenu` (выбор кораблей и возврат на станцию), улучшение Журнала боя и анимированное «Состояние корабля» на русском
- Версия: v0.6.140-equipment-log-hud-v2.
- Меню «Корабли и снаряжение» (`ModuleInventoryPanelController.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`):
  - Исправлен баг повторного выбора корабля (замыкание переменной цикла `i` в `RefreshShipSelectionSlots` -> локальный `shipIndex`), подсветка активного корпуса переведена на `UIRectBorder`.
  - Перекомпонована вёрстка: `StatsFrame` занимает левую колонку донизу (`20..206px`), а `ShipDescFrame` располагается справа от него (`216..-20px`), полностью устраняя наложение описания на характеристики.
  - В режиме выбора корабля (`shipSelectionMode`) сетка переключена на 15 крупных слотов `72x72` (`5x3`), а лишние слоты `15..44` деактивируются в `EnsureSlots`.
  - Добавлена кнопка `< НА СТАНЦИЮ` (`BackToStationButton`) при открытии со станции (`OpenShipSelection(OpenAlliedBaseInteractionMenu)`), позволяющая вернуться обратно в торговлю.
- Журнал боя (`CombatLogPresenter.cs`):
  - Приведён к стилю `MenuTheme` (`WindowBg`, `UIRectBorder`, `ApplyTextStyle`, `lineSpacing = 4f`, обновлённые фильтры и кнопка сворачивания).
- Состояние корабля (`CombatHudPresenter.cs`):
  - Полный перевод на русский: `Щит`, `Броня`, `Корпус`, `Опыт`, `Заряд`, `УР. X`.
  - Гармонизированная сетка полос с тонкими рамками `UIRectBorder` и отдельным фоном `CapBg` для шкалы заряда.
  - Добавлена плавная анимация снижения полосок и слой `DamageTrail` (светлый след урона с задержкой `0.18s` и плавным затуханием).
- Изменены файлы: `ModuleInventoryPanelController.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`, `CombatLogPresenter.cs`, `CombatHudPresenter.cs`, `VERSION.md`, `.agents/CHANGELOG.md`. Бекап в `_CodexBackups/20261214-equipment-log-hud-v2/`.
- Проверка (Unity MCP):
  - `refresh_unity` (`force`, `scripts`) + `read_console` (`error`) — 0 ошибок компиляции после всех правок.
  - Ранее в Play Mode `GameScene` (на скриншотах `v2_ship_selection`, `v2_hud_status_log` до добавления скрытия лишних слотов в `EnsureSlots`) проверены: переключение кораблей (`shipSwitch=1->0->0`), кнопка `< НА СТАНЦИЮ` (`backActive=True`), разделение `StatsFrame` и `ShipDescFrame` (`statsW=186, descLeft=216`), русские подписи `PlayerStatus` (`Щит`, `Броня`, `Корпус`, `Опыт`, `Заряд`, `УР. 1`), наличие `DamageTrail`, стиль `Журнал боя` и `0` ошибок в консоли.

## Чёткий EVE-стиль шрифта/рамок, компактный выбор маршрута, фикс `EquipmentMenu`, кнопки «База», скрытие Обзорной и нижнего HUD
- Версия: v0.6.139-eve-ui-hud-equipment-fix.
- Тонкие неискажаемые рамки и шрифт в стиле EVE Online (`UIRectBorder.cs`, `MenuTheme.cs`, `SpaceCombatUiFactory.cs`):
  - В `UIRectBorder`: минимальная толщина рамки адаптируется к `canvas.scaleFactor` (`1.35f / scaleFactor`) + пересчёт при `OnRectTransformDimensionsChange`/`OnTransformParentChanged`, чтобы линии не исчезали при изменении масштаба/приближении.
  - В `MenuTheme` и `SpaceCombatUiFactory`: убрана мыльная SDF-обводка текста (`outlineWidth = 0f`), добавлен `extraPadding = true` и аккуратный `characterSpacing` для чистого, тонкого и читаемого шрифта на любом разрешении.
- Выбор маршрута без больших карточек (`EncounterChoicePresenter.cs`):
  - Возвращён компактный строковый список маршрутов `600x360` (3 горизонтальные строки `[1]..[3]` с типом узла и угрозой в едином стиле `MenuTheme` + `UIRectBorder`).
- Меню снаряжения (`ModuleInventoryPanelController.cs`):
  - Приведено к единому стилю `MenuTheme` (`WindowBg`, `UIRectBorder`, `MenuPanelAnimator`, кнопка `CloseButton`, чёткий тонкий шрифт), исправлена строка подсказки (убрано длинное тире `—`, вызывавшее пробелы в `LiberationSans SDF`), слот удаления «МУСОР» перенесён внутрь нижней правой рамки (`104x46`, скрывается в режиме выбора корабля).
- Кнопка «БАЗА» (`SpaceCombatSceneController.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`):
  - Увеличен вертикальный мировой сдвиг (`alliedBaseButtonWorldOffset = 4.6f`), чтобы кнопка располагалась над станцией и её щитом, не перекрывая базу.
- Обзорная панель и нижний HUD (`CombatHudPresenter.cs`, `AutoPilotController.cs`, `SpaceCombatSceneController_UI.cs`):
  - В `OverviewPanel` добавлена кнопка полного скрытия (`OverviewCollapseBtn` `-`) и кнопка возврата (`OverviewRestoreButton` `ОБЗОР +`), обновлены рамки и шрифт обзорной.
  - Нижний блок перестроен без наложений: `PlayerStatus` (`-220, 14`, `CapValue` внутри рамки), вертикальный стек кнопок `AutoPilotButton` (`12, 66`) и `EquipmentMenuButton` (`12, 14`), справа `EquipmentPanel` (`235, 70`) и `ModulePanel` (`235, 14`) в единых рамках `MenuTheme` + `UIRectBorder`.
- Изменены файлы: `UIRectBorder.cs`, `MenuTheme.cs`, `SpaceCombatUiFactory.cs`, `EncounterChoicePresenter.cs`, `ModuleInventoryPanelController.cs`, `CombatHudPresenter.cs`, `AutoPilotController.cs`, `SpaceCombatSceneController.cs`, `SpaceCombatSceneController_UI.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`, `VERSION.md`, `.agents/CHANGELOG.md`. Бекап в `_CodexBackups/20261214-eve-ui-hud-equipment-fix/`.
- Проверка (Unity MCP):
  - `refresh_unity` (`force`, `scripts`) + `read_console` (`error`) — 0 ошибок компиляции после всех правок.
  - Ранее в Play Mode `GameScene` (на скриншотах `eve_hud_main`, `eve_equipment_menu`, `eve_route_compact` до финального сдвига отступов на +24px и высоты `TrashSlot` до `46px`) проверены: расположение кнопки «БАЗА» над щитом станции, переключение `ToggleOverviewVisibility()` (`hiddenOv=True`, `restoreActive=True`), единый стиль `EquipmentMenu`, компактный список маршрутов и `0` ошибок в консоли.

## Единый карточный UI (Level Up, Маршруты, Награды, События, Карта), анимации, `UIRectBorder` и чёткая типографика
- Версия: v0.6.138-unified-card-ui-animations.
- Плавные анимации и рамки без артефактов (`MenuPanelAnimator.cs`, `UIRectBorder.cs`, `UIButtonScaleAnimator.cs`, `MenuTheme.cs`):
  - Создан `MenuPanelAnimator`: unscaled-time появление окон (fade + ease-out-back scale) с каскадной задержкой для карточек (`CardsGrid`, карточки кораблей в ангаре), работающее и при `Time.timeScale = 0`.
  - Создан `UIRectBorder` (`MaskableGraphic`): полая 1.5–2px рамка по периметру (без дублирования центрального прямоугольника под `CanvasGroup`), убравшая цветной засвет при анимации fade-in; подключена в `MenuTheme.EnsureBorder`, `CreateFrame`, `CreateChoiceCard`, `CreateButton` и ко всем модальным окнам.
  - В `UIButtonScaleAnimator`: добавлена плавная подсветка `UIRectBorder` и `Outline` при наведении.
  - В `MenuTheme`: добавлены `CreateModalHeader`, `CreateChoiceCard`, `ApplyChoiceCardTheme`, `GetOrAddComponent<T>` (защита от Unity fake-null с `??`), настроена типографика TMP (`outlineWidth = 0.04f`, `extraPadding = true`, `characterSpacing` для заголовков); аналогичная четкость применена в `SpaceCombatUiFactory.cs`.
- Карточный Level Up (`PerkSelectionPresenter.cs`, `PlayerProgressionController.cs`, `SpaceCombatModels.cs`, `SpaceCombatTextCatalog.cs`):
  - Все 14 перков в `PlayerProgressionController` получили `PerkCategory` (`Offense`, `Defense`, `Reactor`, `Systems`) и развёрнутые локализованные описания (`perk_*_desc` в RU/ENG).
  - `PerkSelectionPresenter` перестроен в 4-карточное окно `1140x510` в стиле `MenuTheme`: цветовые бейджи категорий, гор. клавиши `[1..4]`, заголовок, описание, кнопка-плашка `"ВЫБРАТЬ"` / `"SELECT"`, `MenuTheme.BringToFront`, авто-апгрейд старого `PerkPanel` при наличии на сцене.
- Единый стиль остальных игровых окон и HUD:
  - `EncounterChoicePresenter`: 3-карточный выбор маршрута с цветовыми тегами типов локаций (`[БОЙ]`, `[ЭЛИТА]`, `[БОСС]`, `[РЕМОНТ]`, `[СОБЫТИЕ]`, `[МАГАЗИН]`, `[ОТДЫХ]`, `[РЕСУРСЫ]`), уровнем угрозы, описанием и удалением старого dev-текста про тестовый список.
  - `RewardChoicePresenter`: 3-карточный выбор наград с цветами редкости (`Common`/`Rare`/`Epic`), выделением эффекта и описанием.
  - `NonCombatEncounterPresenter`: окно `700x380` с адаптивной цветовой рамкой под тип узла и кнопкой действия.
  - `SectorMapPresenter`: приведена в единый стиль `MenuTheme` (`WindowBg`, верхняя шапка, `UIRectBorder`, `MenuPanelAnimator`, `BringToFront`, локализованные заголовки).
  - Подключён `MenuPanelAnimator` к `StartMenuPresenter` (плюс каскад карточек флота), `PauseMenuPresenter`, `GameOverPresenter`, `ConfirmationDialogPresenter`, `SpaceCombatSceneController_AlliedBaseInteraction`.
  - В `SpaceCombatSceneController_UI` и `_RuntimeLoop`: подключён авто-апгрейд `BindOrUpgrade` для `EncounterChoice`/`NonCombat`/`RewardChoice`, унифицированы кнопки `EquipmentMenuButton` и `AlliedBaseInteractButton`, убран дублирующий ручной опрос кликов `TryHandle*Pointer` перед `Button.onClick`.
- Изменены/созданы файлы: `MenuPanelAnimator.cs` (новый), `UIRectBorder.cs` (новый), `MenuTheme.cs`, `UIButtonScaleAnimator.cs`, `SpaceCombatUiFactory.cs`, `SpaceCombatModels.cs`, `SpaceCombatTextCatalog.cs`, `PlayerProgressionController.cs`, `PerkSelectionPresenter.cs`, `EncounterChoicePresenter.cs`, `RewardChoicePresenter.cs`, `NonCombatEncounterPresenter.cs`, `SectorMapPresenter.cs`, `StartMenuPresenter.cs`, `PauseMenuPresenter.cs`, `GameOverPresenter.cs`, `ConfirmationDialogPresenter.cs`, `SpaceCombatSceneController_UI.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`, `Assets/Prefabs/UI/UnifiedGameMenu.prefab`, `Assets/Scenes/GameScene.unity`, `Assets/Scenes/MainMenuScene.unity`, `VERSION.md`, `.agents/CHANGELOG.md`. Бекап в `_CodexBackups/20261213-unified-menu-ui/`.
- Проверка (Unity MCP):
  - `refresh_unity` (`force`) + `read_console` (`error`) — 0 ошибок компиляции после правок.
  - Выполнен `Tools/Roguelike/UI/Apply Unified Menu To Scenes` — префаб `UnifiedGameMenu.prefab` и сцены обновлены без ошибок.
  - Play Mode `GameScene` + визуальные скриншоты GameView: проверены карточный `PerkPanel` (`ВЫБРАТЬ`, 4 карточки по категориям, после правки надписи кнопки подтверждено `perkAction='ВЫБРАТЬ'`), `EncounterChoicePanel` (3 карточки маршрута), `RewardChoicePanel` (3 карточки наград по редкости), `NonCombatEncounterPanel` (`Ремонтная станция`), наличие `MenuPanelAnimator` (12 объектов) и 0 ошибок в консоли. (`PauseMenu` и `SectorMap` проверены в редакторе на компиляцию/сборку и отсутствие ошибок, но в финальном runtime-сниппете `PauseMenuPresenter`/`SectorMapNode` не вызывались из-за несовпадения тестовой обёртки).

## Разделение MainMenu/GameScene, информативный лоадаут кораблей, космический редизайн и меню базы
- Версия: v0.6.137-cosmic-menu-loadout-base-ui.
- Устранено дублирование стартового меню между сценами:
  - `GameSettingsService.LaunchedFromExternalMenu` + `SpaceCombatSceneController_Lifecycle`: при входе из `MainMenuScene` или при `startDirectlyFromExternalMenu = true` в `GameScene` игра запускается сразу (домашний сектор), а кнопка «В МЕНЮ» в паузе возвращает обратно в `MainMenuScene`.
  - `UnifiedMenuPrefabBuilder.ApplyToGameScene`: устанавливает `startDirectlyFromExternalMenu = true` на `SpaceCombatSceneController`.
- Информативность кораблей (`ShipLoadoutSummaryView.cs`, `StartMenuPresenter.cs`, `ModuleInventoryPanelController.cs`):
  - Новый компонент `ShipLoadoutSummaryView`: отображает визуальные мини-слоты стартового оружия (иконка + название + урон) и стартовых модулей (иконка + название + цвет редкости + пустые слоты), а также сводку `Оружие X/Y | Модули X/Y | Навык | Дрон`.
  - В `StartMenuPresenter`: на главном экране (`ActiveShipFrame`) и в ангаре (`ShipFrame` + `StatsFrame` + новый блок `LoadoutFrame`) видны точный состав оружия, модулей, активный навык корпуса и наличие дрона-компаньона; карточки флота в ангаре также показывают счётчики слотов и навык.
  - В `ModuleInventoryPanelController.BuildShipDescription`: добавлена строка `Оружие X/Y | Модули X/Y | Навык | Дрон` и `SetAsLastSibling()` при открытии.
- Космический дизайн (`MenuTheme.cs`, `MainMenuSharedStartMenuController.cs`, `PauseMenuPresenter.cs`):
  - Обновлена палитра под глубокое космическое стекло, добавлены шапки-разделители секций (`HeaderStrip` + `HeaderLine`) и шапки окон (`CreateWindowHeaderBar`), размер главного окна увеличен до `1180x700`.
  - В `MainMenuSharedStartMenuController`: добавлен живой UI-фон `CosmicBackdrop` с туманностями и 72 мерцающими/дрейфующими звёздами.
- Редизайн меню базы (`SpaceCombatSceneController_AlliedBaseInteraction.cs`):
  - Вместо сломанного старого окна с одной половиной экрана и отрицательными размерами `Title` построена двухколоночная панель `1080x640` в стиле `MenuTheme`: слева «МАГАЗИН СТАНЦИИ (КУПИТЬ)» (24 слота), справа «ВАШ ИНВЕНТАРЬ (ПРОДАТЬ)» (24 слота) одновременно, в шапке название станции и баланс лома, снизу «КОРАБЛИ И СНАРЯЖЕНИЕ» и подсказка; добавлен `MenuTheme.BringToFront` поверх миникарты.
- Общий фикс `MenuTheme.ClearChildren`: отсоединяет удаляемых детей (`SetParent(null)`) до `Destroy`, устраняя поиск удаляемого объекта в том же кадре при перестройке панелей в `Awake`.
- Изменены/созданы файлы: `ShipLoadoutSummaryView.cs` (новый), `MenuTheme.cs`, `GameSettingsService.cs`, `StartMenuPresenter.cs`, `PauseMenuPresenter.cs`, `GameOverPresenter.cs`, `ConfirmationDialogPresenter.cs`, `ModuleInventoryPanelController.cs`, `MainMenuSharedStartMenuController.cs`, `SpaceCombatSceneController_Lifecycle.cs`, `SpaceCombatSceneController_AlliedBaseInteraction.cs`, `SpaceCombatTextCatalog.cs`, `UnifiedMenuPrefabBuilder.cs`, `Assets/Prefabs/UI/UnifiedGameMenu.prefab`, `Assets/Scenes/MainMenuScene.unity`, `Assets/Scenes/GameScene.unity`, `VERSION.md`, `.agents/CHANGELOG.md`. Бекап дополнен в `_CodexBackups/20261213-unified-menu-ui/`.
- Проверка (Unity MCP):
  - `refresh_unity` + `read_console` (`error`) — 0 ошибок компиляции (исправлен `ModuleRarity` в `ShipLoadoutSummaryView.cs`).
  - Выполнен `Tools/Roguelike/UI/Apply Unified Menu To Scenes` — префаб и обе сцены обновлены и сохранены (`0` ошибок).
  - Play Mode `MainMenuScene`: `Stars=76`, `MainLoadoutChips=8`, `HangarLoadoutChips=8`, `HangarActive=Hangar`, `0` ошибок.
  - Play Mode `GameScene`: прямой старт без дублирующего `StartMenu` (`gs=True`, `smVisible=False`, `pbActive=True`), меню базы открывается поверх миникарты (`baseSibling=22 > minimapSibling=20`, `shopActive=True`, `invActive=True`, `shopSlots=24`, `invSlots=24`, `title='СТАНЦИЯ: ПИЛИГРИМ'`, `slot0='-25 лом'`, `interactable=True`), `0` ошибок в консоли.

## Единый UI меню (главный экран, ангар, пауза, встроенные настройки, GameOver, подтверждение) + префаб-билдер
- Версия: v0.6.136-unified-menu-ui.
- Реализована единая система меню в стиле `EquipmentMenu` (тёмно-синяя/бирюзовая основа с цветными акцентами секций, `UIButtonScaleAnimator` и стандартные `Button.onClick` вместо ручного опроса координат).
- Новые модули в `Assets/Scripts/Combat/UI/Menu/`:
  - `MenuTheme.cs`: единая палитра, фабрика рамок/кнопок/слайдеров, поиск панелей внутри префаба `UnifiedGameMenu` (`FindUiPanel`).
  - `GameSettingsService.cs`: единый сервис настроек в `PlayerPrefs` (язык, FPS, громкость, выбранный корабль, режим управления `Auto / Desktop / VirtualJoystick`) для обеих сцен.
  - `SettingsPanelView.cs`: общая панель настроек (язык, FPS, слайдер + кнопки громкости, режим управления и памятка клавиш), встроенная и в главное меню, и в меню паузы.
  - `MenuAssemblyInfo.cs`: `InternalsVisibleTo("Assembly-CSharp-Editor")` для редакторного сборщика префаба.
- Обновлены презентеры:
  - `StartMenuPresenter.cs`: главный экран (навигация + карточка активного корабля + памятка управления), ангар в стиле `EquipmentMenu` с динамической сеткой для любого числа кораблей, общие настройки, автоматическое обновление старых сцен при `Bind`.
  - `PauseMenuPresenter.cs`: меню паузы (Продолжить, Снаряжение, Настройки, В меню, Выход + сводка боя/управления) со встроенной страницей настроек без прыжка в `StartMenu`.
  - `GameOverPresenter.cs` и `ConfirmationDialogPresenter.cs`: приведены к единому стилю `MenuTheme` и `Button.onClick`, добавлена отмена подтверждения по `Esc`.
- Обновлена интеграция в `MainMenuSharedStartMenuController.cs` (добавлен живой космический фон через `BackgroundController`, окно подтверждения выхода, `GameSettingsService`) и в `SpaceCombatSceneController` (`_EnsureSetup`, `_Lifecycle`, `_UI`, `_RuntimeLoop`: корректный стек `Esc` Подтверждение → Настройки паузы → Продолжить; убран дублирующий вызов паузы на PointerDown у `PauseButton`).
- `SpaceCombatTextCatalog.cs`: добавлены RU/ENG-ключи локализации для новых секций меню и настроек.
- Редакторный сборщик `Assets/Scripts/Editor/UnifiedMenuPrefabBuilder.cs`: пункты `Tools/Roguelike/UI/Build Unified Menu Prefab` (создаёт `Assets/Prefabs/UI/UnifiedGameMenu.prefab`) и `Tools/Roguelike/UI/Apply Unified Menu To Scenes` (внедряет префаб в `MainMenuScene.unity` и `GameScene.unity`, синхронизирует `availableShips` в главном меню).
- Полировка по итогам живой проверки через Unity MCP:
  - `PauseButton` сдвинут на `(272, -30)` справа от `MinimapPanel` (не перекрывается миникартой); добавлен `MenuTheme.BringToFront(...)` в `Show()` всех модальных презентеров, чтобы `UnifiedGameMenu` всегда рендерился поверх `MinimapPanel` и HUD.
  - `StartMenuPresenter.cs`: при скрытой кнопке `Продолжить` кнопки `Новая игра` и `Настройки` сдвигаются вверх без пустого зазора.
  - `SpaceCombatTextCatalog.cs`: в `controls_summary` и `hangar_hint_desktop` тире заменены на `:` / `-` для чёткого рендера в `LiberationSans SDF`.
  - `MainMenuSharedStartMenuController.cs`: настроен ортографический фон камеры и плотность спрайта звёзд, ослаблен `Dimmer` на главном экране (`0.24f`).
  - `UnifiedMenuPrefabBuilder.cs`: добавлена защита от запуска `ApplyToScenesMenuItem` в Play Mode.
- Изменены/созданы файлы: `MenuTheme.cs`, `GameSettingsService.cs`, `SettingsPanelView.cs`, `MenuAssemblyInfo.cs`, `StartMenuPresenter.cs`, `PauseMenuPresenter.cs`, `GameOverPresenter.cs`, `ConfirmationDialogPresenter.cs`, `MainMenuSharedStartMenuController.cs`, `SpaceCombatSceneController_EnsureSetup.cs`, `SpaceCombatSceneController_Lifecycle.cs`, `SpaceCombatSceneController_UI.cs`, `SpaceCombatSceneController_RuntimeLoop.cs`, `SpaceCombatTextCatalog.cs`, `UnifiedMenuPrefabBuilder.cs`, `Assets/Prefabs/UI/UnifiedGameMenu.prefab` (новый), `Assets/Scenes/MainMenuScene.unity`, `Assets/Scenes/GameScene.unity`, `VERSION.md`, `.agents/CHANGELOG.md`. Бекап: `_CodexBackups/20261213-unified-menu-ui/`.
- Проверка (Unity MCP):
  - `refresh_unity` (force, compile) + `read_console` (`error`/`warning`) — 0 ошибок компиляции (только предсуществующие `CS0618`/`CS0162` в нетронутых файлах).
  - Выполнен `Tools/Roguelike/UI/Apply Unified Menu To Scenes`: создан префаб `Assets/Prefabs/UI/UnifiedGameMenu.prefab`, обновлён и сохранён в `MainMenuScene.unity` и `GameScene.unity`.
  - Play Mode `MainMenuScene` + `GameScene`: проверены главный экран (`StartMenu`), ангар (`Hangar`), общие настройки (`Settings`), HUD-кнопка `PauseButton` (`pos=(272, -30)`, `active=True`), меню паузы (`PauseMenu` поверх миникарты, `UnifiedSibling=22 > MinimapSibling=20`), встроенные настройки паузы (`IsSettingsVisible=True`), экран поражения (`GameOverPanel`) — 0 ошибок в консоли. Скриншоты: `Assets/Screenshots/menu-main-page.png`, `menu-hangar-page.png`, `menu-settings-page.png`, `game-pause-mainpage.png`, `game-pause-settingspage.png`, `game-gameover.png`.
- Следующий шаг: открыть Unity Editor, убедиться в отсутствии ошибок компиляции, запустить `Tools/Roguelike/UI/Apply Unified Menu To Scenes` и проверить оба сценария (`MainMenuScene` → `GameScene`, пауза/настройки/снаряжение/подтверждение).

## Выбор корабля на базе EquipmentMenu + описание корпуса + док (верфь) у домашней станции
- Версия: v0.6.135-ship-select-equipment-menu.
- Решение владельца: основой выбора кораблей стало готовое «МЕНЮ СНАРЯЖЕНИЯ» (EquipmentMenu), а не отдельная рамка в меню базы.
- `ModuleInventoryPanelController.cs`: режим выбора корабля (`OpenShipSelection()`): блок «Выбор корабля» (бывш. «Инвентарь») показывает иконки корпусов (клик — выбор, выбранный подсвечивается акцентом), свободные слоты — «?» (будущие корабли); заголовок блока и подсказка переключаются динамически; при закрытии меню режим сбрасывается (конфликт перезаписи инвентаря модулями устранён ветвлением). Авторенная рамка `ShipDescFrame` (ShipClassLabel + ShipDescription) под блоками Оружие/Модули заполняется кодом: класс (лёгкий/средний/тяжёлый из `ShipDataSO.shipClass`) + роль + скорость/щит/броня/корпус + описание (descriptionRu). Тултип наведения на корабль — класс, роль, статы.
- `SpaceCombatSceneController_PlayerSetupPart.cs`: публичный API для UI — `GetAvailableShips()`, `GetSelectedShipIndex()`, `SelectShipFromUi(index)`, `OpenEquipmentShipSelection()`.
- `SpaceCombatSceneController_AlliedBaseInteraction.cs`: кнопка «КОРАБЛИ» в меню базы теперь закрывает меню базы и открывает EquipmentMenu в режиме выбора корабля (единый UI). Старый кодовый/авторенный ShipFrame в меню базы — не используется (остаётся в сцене как резерв).
- Док (верфь): новый `Assets/Scripts/Combat/Spawning/ShipDock.cs` — поведение (радиус, подсказка авторенного дочернего объекта Prompt, клавиша E открывает выбор корабля). `SpaceCombatSceneController.cs` + `_SectorSpawning.cs`: поле `shipDockPrefab` и спавн дока рядом с домашней станцией «Пилигрим» (снизу на 5 ед.), перенос к новой домашней базе, очистка вместе с baseRoot. Префаб `Assets/Prefabs/Bases/ShipDock.prefab` создан (только ShipDock + Prompt-текст, визуал владелец добавит сам — жёсткий принцип: визуал авторенный), назначен в сцене.
- `SpaceCombatTextCatalog.cs`: `status_menu` — убрано «1-3 выбор корабля» (теперь «Меню: Enter запуск»); ранее обновлены hangar_title/subtitle/hint («ВЫБОР КОРАБЛЯ»).
- Изменены файлы: Assets/Scripts/Combat/UI/ModuleInventoryPanelController.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_PlayerSetupPart.cs, SpaceCombatSceneController_AlliedBaseInteraction.cs, SpaceCombatSceneController.cs, SpaceCombatSceneController_SectorSpawning.cs, Assets/Scripts/Combat/Spawning/ShipDock.cs (новый), Assets/Scripts/Data/SpaceCombatTextCatalog.cs, Assets/Prefabs/Bases/ShipDock.prefab (новый), Assets/Scenes/GameScene.unity. Бекап: `_CodexBackups/20261213-ship-select-equipment-menu/`.
- Проверка: refresh_unity (compile) + read_console — 0 ошибок (только предсуществующие warning'и и служебный WebSocket-лог MCP). Play-mode проверка UI и дока — на стороне владельца.
- Следующий шаг: владелец тестирует (база → КОРАБЛИ, док у «Пилигрима» → E); затем визуал дока (префаб), переработка UI «Ангар флота» (HangarPanel) под новый стиль, столп A (орды).

## Дрон-компаньон: боевой полёт к врагу + тонкая настройка орбиты/дистанций в инспекторе
- Версия: v0.6.134-companion-drone-combat-flight.
- Замечание владельца по тесту v0.6.133: орбита мала; дрон стоит «турелью» и не летит преследовать врага — не хватает живизны в бою; нужны настройки орбиты и дистанции отлёта в инспекторе.
- `CompanionDrone.cs`: вместо крошечного ладжа (attackLungeDistance) и поводка (orbitLeashMultiplier) — полноценное боевое движение: при наличии цели дрон реально летит к врагу и висит рядом на `combatAttackDistance`, не улетая дальше `combatEngageDistance` от игрока; после боя плавно возвращается на орбиту (`returnToOrbitSpeed`). Убран lungeTimer. Новая секция инспектора «Боевое движение (полёт к врагу)»: combatFlight (вкл/выкл), combatEngageDistance=7, combatAttackDistance=1.8, combatMoveSpeed=9, returnToOrbitSpeed=6.
- Орбита увеличена: followDistance 2.2 → 3.2 (дефолт + префаб). Все параметры орбиты и дистанций сериализуемы и крутятся прямо на префабе `CompanionDrone_Default.prefab`.
- `CompanionDrone_Default.prefab`: обновлены сериализованные поля под новую структуру (followDistance 3.2, followSmoothTime 0.18, combatFlight 1, combatEngageDistance 7, combatAttackDistance 1.8, combatMoveSpeed 9, returnToOrbitSpeed 6).
- Изменены файлы: Assets/Scripts/Combat/Drones/CompanionDrone.cs, Assets/Prefabs/Drones/CompanionDrone_Default.prefab, VERSION.md. Бекап: `_CodexBackups/20261211-companion-drone-combat-flight/`.
- Проверка: refresh_unity (force, compile) + read_console — 0 ошибок, только предсуществующие warning'и (obsolete FindObjectsSortMode и др.). Play-mode проверка — на стороне владельца (полёт к врагам, размер орбиты, плавность).
- Следующий шаг: тест владельцем; при ок — столп A (орды) / шире сектор орудия дрона.

## Дрон-компаньон: плавное движение, догон при варпе, поворот к цели (фиксы замечаний v0.6.132)
- Версия: v0.6.133-companion-drone-smooth.
- Замечания владельца по тесту v0.6.132: (1) дрон двигается резко и повторяет увороты игрока; (2) при варпе между секторами всё ещё дёргается; (3) дрон не смотрит в сторону атаки.
- `CompanionDrone.cs` — фикс 1: `MoveCompanion` переведён с жёсткого `MoveTowards` (35 ед/с к точке орбиты, которая мгновенно следует за игроком) на `Vector3.SmoothDamp` с новым параметром `followSmoothTime` (0.18 с) — движение инерционное, без резких доворотов при смене направления игрока.
- `CompanionDrone.cs` — фикс 2: вместо мгновенного телепорта при разрыве > teleportSnapDistance дрон замеряет скорость игрока (сглаженный замер по смещению за кадр) и при разрыве > порога летит вдогонку со скоростью `playerSpeed * 1.5 + 4` — при варпе 50 ед/с дрон плавно догоняет и не дёргается; мгновенный снап оставлен только для экстремальных разрывов (> 5 × порога, настоящий телепорт). Скорость сбрасывается при BindToPlayer/Respawn.
- `CompanionDrone.cs` — фикс 3 (дедлок поворота): `RotateTowardTarget` вызывалась только внутри `if (weapon.CanFireAt(...))`, но `CanFireAt` проверяет дугу `firingAngle` (у Minigan/l_Laser — 30°) относительно ТЕКУЩЕГО поворота дрона: дрон не повёрнут к цели → CanFireAt всегда false → не поворачивается и не стреляет. Теперь `RotateTowardTarget(currentTarget)` вызывается всегда при наличии цели — до проверки оружия.
- Изменены файлы: Assets/Scripts/Combat/Drones/CompanionDrone.cs, VERSION.md. Бекап: `_CodexBackups/20261211-companion-drone-smooth-fix/`.
- Проверка: refresh_unity (force, compile) + read_console — 0 ошибок, 0 предупреждений; validate_script — 0 errors. Play-mode проверка — на стороне владельца (плавность движения, варп между секторами, поворот к цели).
- Следующий шаг: тест владельцем; при ок — столп A (орды) / шире сектор орудия дрона.

## Дрон-компаньон: орбита, подлёт к атаке, поворот, HP, magenta-фикс, HUD-таймер (столп K + K6)
- Версия: v0.6.132-companion-drone-orbit.
- `CompanionDrone.cs`: движение переработано — вместо «висит снизу» полноценная круговая орбита вокруг игрока (Cos/Sin по радиусу followDistance); добавлен подлёт в сторону цели атаки (attackLungeDistance/attackMoveSpeed, lungeTimer) с жёстким поводком от орбиты (orbitLeashMultiplier) — дрон не улетает далеко; добавлен поворот дрона в сторону атаки (RotateTowardTarget, rotationSpeed, спрайт смотрит вверх); респавн на орбите вместо Vector3.down; maxDurability по умолчанию 160 → 320.
- `CompanionDrone_Default.prefab`: назначен нормальный engineVfxPrefab (Engine_Fire_R.prefab, scale 0.5) и отключён useFallbackWhenPrefabMissing — устранены magenta-квадратики от кодового fallback-партикласа; обновлены значения CompanionDrone под новые поля.
- `CombatHudPresenter.cs` (K6): иконка возрождения дрона — при гибели показывается плашка «DroneRespawnIcon» с обратным отсчётом секунд (CompanionDrone.IsDead/RespawnRemaining), создаётся и в authored, и в runtime-HUD.
- Изменены файлы: Assets/Scripts/Combat/Drones/CompanionDrone.cs, Assets/Prefabs/Drones/CompanionDrone_Default.prefab, Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs, VERSION.md.
- Проверка: refresh_unity + compile, read_console (errors) — CS0034 исправлены, ошибок компиляции нет; play-mode проверка — на стороне пользователя (орбита, плавность варпа, поворот, magenta, HUD-таймер).
- Следующий шаг: тест владельцем; при ок — столп A (орды) / шире сектор орудия дрона.

## Дрон-компаньон: префаб-ориентированность + фиксы боёвки (столп K)
- Версия: v0.6.131-companion-drone-prefab.
- Требование владельца: ВСЕ объекты (включая дроны/доп. корабли) — префабы с полным ручным редактированием; ничего не генерить кодом (иначе нельзя тонко настраивать).
- Дрон переведён на префаб: `Assets/Prefabs/Drones/CompanionDrone_Default.prefab` (SpriteRenderer, CircleCollider2D, Rigidbody2D, ShipThrusterEffect с якорями Engine_Fire_L/R, дочерний CompanionMuzzle, компонент CompanionDrone). Назначен 6 игровым кораблям (кроме Boss) через companionDronePrefab.
- `CompanionDrone.cs`: убрано кодовое создание визуала/заглушки. Параметры дрона теперь сериализуемые поля компонента (followDistance, orbitSpeed, followSpeedMultiplier, baseFollowSpeed, teleportSnapDistance, maxDurability, respawnDelay, weaponsData, muzzle) — настраиваются на префабе. Спавн снарядов оставлен кодом (это поведение, не визуал) — переиспользует пул/ProjectileBehaviour как корабли.
- Фикс «дрон отстаёт при варпе»: добавлен teleportSnapDistance — при разрыве > порога дрон мгновенно переносится к игроку (варп/телепорт между секторами), в бою летит плавно.
- Фикс «не видно атаки»: раньше дрон стрелял через BaseDefenseBattery (hitscan, тонкий трассер, без снаряда). Теперь дрон спавнит реальные снаряды через poolService.Get + ProjectileBehaviour.Initialize (фракция Player) — видимые снаряды/трейлы/импакты как у кораблей.
- `ShipDataSO.cs`: из секции «Дрон-компаньон» убраны числовые поля (перенесены на компонент), остались companionDroneEnabled + companionDronePrefab.
- Проброс IPoolService + projectileRoot: `CombatScenePlayerSetupService.ApplyShipDefinition(..., poolService, projectileRoot)` и вызов в `SpaceCombatSceneController_PlayerSetupPart.cs`.
- Изменены файлы: `Assets/Scripts/Combat/Drones/CompanionDrone.cs`, `Assets/Scripts/Combat/Drones/CompanionDroneService.cs`, `Assets/Scripts/Data/ShipDataSO.cs`, `Assets/Scripts/Runtime/Bootstrap/CombatScenePlayerSetupService.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_PlayerSetupPart.cs`; новый `Assets/Prefabs/Drones/CompanionDrone_Default.prefab`; `VERSION.md`.
- Проверка (Unity MCP): компиляция чистая (исправлена ошибка CS0051 — BindToPlayer/SyncWithShip сделаны internal, т.к. IPoolService internal; консоль 0 ошибок). Play mode: дрон спавнится из префаба, следует (~2.7 ед.), ShipThrusterEffect активен, в полёте 6 снарядов (выстрелы идут), isDead=False. В консоли только предсуществующее предупреждение [EnemyBaseLair] (не связано с дроном).
- Примечание: префаб-заготовка использует спрайт Dron_L1 и fallback-двигатель — владелец заменит спрайт/настроит под свой стиль. Для явного эффекта дрону можно задать оружие с широким сектором (не Missile).
- Следующий шаг: пользователь тестирует; далее K6 (HUD дрона) и столп A (орды).

## Дрон-компаньон игрока (столп K, K1–K5)
- Версия: v0.6.130-companion-drone-k1.
- Реализован дрон/корабль-компаньон у каждого корабля (облегчённые войска Wielders): следует за игроком, авто-атакует через `BaseDefenseBattery` с фракцией Player, имеет прочность и респавн.
- Новые файлы: `Assets/Scripts/Combat/Drones/CompanionDrone.cs` (следование по орбите, прочность `ShipDurabilityState`, `ShipDamageReceiver`, гибель→респавн через `companionRespawnDelay`), `Assets/Scripts/Combat/Drones/CompanionDroneService.cs` (создание/очистка, заглушка-визуал если нет префаба, `RuntimeInitializeOnLoadMethod` сброс статики).
- `Assets/Scripts/Data/ShipDataSO.cs`: секция «Дрон-компаньон» (`companionDroneEnabled`, `companionDronePrefab`, `companionWeapons`, `companionFollowDistance`, `companionOrbitSpeed`, `companionMaxDurability`, `companionRespawnDelay`) + нормализация в `OnValidate`.
- `Assets/Scripts/Runtime/Bootstrap/CombatScenePlayerSetupService.cs`: `ApplyShipDefinition` вызывает `CompanionDroneService.SyncWithShip` (спавн при выдаче/смене корабля).
- Изменены файлы: `Assets/Scripts/Combat/Drones/CompanionDrone.cs` (новый), `Assets/Scripts/Combat/Drones/CompanionDroneService.cs` (новый), `Assets/Scripts/Data/ShipDataSO.cs`, `Assets/Scripts/Runtime/Bootstrap/CombatScenePlayerSetupService.cs`, `.agents/PROJECT_PLAN.md`, `.agents/CHANGELOG.md`, `VERSION.md`.
- Проверка (Unity MCP): компиляция чистая (ошибок консоли нет, тип `CompanionDrone` виден через reflection); play mode — дрон спавнится с кораблём, держится ~1.8–2.2 ед. за игроком, `isDead=False`, засчитан как юнит фракции Player, оружие подхвачено из `startingWeapons` (Missile), `CanFireAt=True` при враге в радиусе. Скриншот боя: `Assets/Screenshots/screenshot-20261210-034033.png`.
- Примечание по стрельбе: фактический запуск снаряда в live-тесте не пойман из-за узкоаркового Missile + постепенного наведения батареи + того, что дрон улетает к игроку; в реальном бою с подступающей ордой (столп A) радиус покрывается. Для явного эффекта дрону стоит задать оружие с широким сектором (Plasma/Laser).
- Изменены-ещё: бекапы в `_CodexBackups/20261209-companion-drone-k1/`.
- Следующий шаг: K6 (HUD-индикатор дрона) и подбор default-оружия компаньона; далее столп A (орды).

## Приоритет: боевая часть вперёд + столп K (дрон-компаньон)
- Версия: v0.6.129-combat-first-drone-concept.
- Решение владельца: сначала делается боевая часть (если бой скучный — остальные правки бессмысленны); новый порядок: K дроны → A орды → S спеллы, затем M/B/H/E.
- Новая механика: у каждого корабля дрон/корабль-компаньон (облегчённая версия войск Wielders) — следует за игроком, авто-атакует, имеет живучесть и респавн.
- Разведка кода: «drone» сейчас = только вражеский профиль (EnemySpawner.IsDroneShip, Dron_L1, камикадзе, DroneLaserProjectileVisual); игроцких компаньонов нет. Игроцкие корабли: AeXia, Aegis, AxeMini, E1, Tonna (DataSO/Ships).
- В `.agents/PROJECT_PLAN.md` добавлен столп K (K1–K7: данные в ShipDataSO, CompanionDrone, живучесть/респавн, спавн-хуки, визуал, HUD, режимы), приоритеты столпов перенумерованы, порядок работ обновлён.
- Изменены файлы: `AGENTS.md`, `.agents/PROJECT_PLAN.md`, `.agents/CHANGELOG.md`, `VERSION.md`. Код игры не менялся.
- Проверка: документационная правка + grep-разведка (Drone в Scripts — только вражеские файлы).
- Следующий шаг: реализовать K1–K4 (данные + CompanionDrone + спавн) и проверить в play mode.

## Концепт: домашний сектор (прокачиваемый хаб как в Wielders)
- Версия: v0.6.128-home-sector-concept.
- Владелец проекта зафиксировал требование: домашний сектор как в Wielders of the Essence — стартовая локация, которую можно развивать; дома улучшаются навыки, отряды, штаб, корабли, станции и базы.
- В `AGENTS.md` концепт дополнен пунктом про домашний сектор с указанием существующего каркаса.
- В `.agents/PROJECT_PLAN.md` столпец C переименован в столп H «Домашний сектор» и расширен задачами H1–H9 (`HomeSectorState`, `BaseUpgradeSO`, persistent-валюта и хранилище, UI построек, прокачка навыков/отрядов/кораблей дома, рост локации, применение бонусов). Столп F привязан к H3. В таблицу соответствий добавлена строка домашнего сектора (каркас: `isHome`, safe-zone, станция «Пилигрим», портал — уже есть; прокачки нет).
- Изменены файлы: `AGENTS.md`, `.agents/PROJECT_PLAN.md`, `.agents/CHANGELOG.md`, `VERSION.md`. Код игры не менялся.
- Проверка: документационная правка; найдены реальные якоря в коде (`SectorMapNode.isHome`, `forceHomeSectorSafeZone`, `SpawnAlliedRepairBase`, `CompleteHomeSectorViaPortal`) — сверено grep'ом.
- Следующий шаг: по-прежнему столп M (карта), затем H3 (persistent-хранилище) раньше углубления экономики дома.

## Миграция документации в .agents + новая концепция проекта
- Версия: v0.6.127-docs-agents-migration.
- Создана единая схема документации для любых AI-агентов: `AGENTS.md` в корне (шлюз: стек, правила, чек-лист подключения) + `.agents/PROJECT_TREE.md` (карта классов, перенесена из архива `.cursor/rules/project_tree.mdc`), `.agents/CHANGELOG.md` (память изменений, перенесена из `.cursor/rules/project.txt`), `.agents/PROJECT_PLAN.md` (живой roadmap). Старые папки `.cursor/` и `.codex/` сохранены как архив и НЕ удаляются.
- В `.agents/CHANGELOG.md` восстановлена повреждённая кодировкой запись v0.6.118 (по читаемым якорям: пути/поля; формулировки приблизительны) и добавлена шапка с форматом записей.
- Концепция проекта зафиксирована в `AGENTS.md` и `.agents/PROJECT_PLAN.md`: стиль — Battlevoid: Harbinger (мрачный готический космос); геймплей — Wielders of the Essence (орды + свои войска + incremental-база) + The Spell Brigade (спеллы как ядро + синергии); ключевая собственная фича — активная карта секторов с событиями/бонусами в точках и главным боссом в конце вместо статичной арены.
- Приоритеты roadmap: M карта (события/бонусы/босс) → S спеллы → A орды → B войска → C база/persistent → E структура/стиль.
- Изменены файлы: `AGENTS.md` (новый), `.agents/PROJECT_PLAN.md` (новый), `.agents/PROJECT_TREE.md` (новый, миграция), `.agents/CHANGELOG.md` (новый, миграция), `VERSION.md`. Код игры не менялся.
- Проверка: правки только документационные — compile/runtime не затрагивались; перенос сверен по архиву (кракозябры `?????` в `.agents/CHANGELOG.md` отсутствуют, `grep` = 0).
- Следующий шаг: столп M — инвентаризация `LocationNodeType`/весов `RunMapConfigSO` и каталог событий точек (M1–M2).

## Latest update
- Version: v0.6.125-autopilot-weapon-arc-refactor.fix.
- Introduced `Assets/Scripts/Runtime/Bootstrap/AutoPilotController.cs` and moved autopilot UI state, sector scan state, retarget gating, target selection, pickup fallback, and stuck guard out of the partial `SpaceCombatSceneController` file into a dedicated controller with nested serializable settings instead of a separate ScriptableObject.
- Kept movement execution in `SpaceCombatSceneController_RuntimeLoop.cs`, but switched scene-side autopilot lifecycle hooks to delegate into the new controller through thin wrappers in `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_AutoPilot.cs` and runtime accessors in `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController.cs`.
- Moved weapon arc visual settings into `Assets/Scripts/Combat/Weapons/WeaponDataSO.cs` via `WeaponArcVisualSettings`, and updated `Assets/Scripts/Combat/Controllers/TargetingController.cs` to treat arc visuals as per-weapon data while remaining only the arc renderer/controller.
- Verification: code scan confirms old global arc-style fields are gone from `TargetingController`, arc drawing now resolves style from `weapon.arcVisual`, and the new `AutoPilotController` no longer references stale `LiveEnemies/LiveEnemyBases` names.
- Changed files: `Assets/Scripts/Runtime/Bootstrap/AutoPilotController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_AutoPilot.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Lifecycle.cs`, `Assets/Scripts/Combat/Weapons/WeaponDataSO.cs`, `Assets/Scripts/Combat/Controllers/TargetingController.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- Next step: wire selected-target arc preview and move overview target-lock UI out of `SpaceCombatSceneController` into dedicated controllers.

# Project Memory
## Последнее изменение
- Версия: v0.6.122-shipdata-targeting-cleanup.fix.
- В `Assets/Scripts/Combat/Controllers/TargetingController.cs` восстановлены русские заголовки и подсказки инспектора, чтобы поля снова читались нормально, а не как мусор из кодировки.
- В `Assets/Scripts/Data/ShipDataSO.cs` перенесены параметры ремонтной ауры корабля: доли восстановления щита, брони, корпуса, энергии, а также sprite/color для пульса навыка.
- В `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs` ремонтная аура теперь берёт настройки из `ShipDataSO`, а не из жёстких констант; сообщение о нехватке энергии исправлено на ремонт.
- В `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController.cs` убраны лишние пустые строки, файл стал ровнее и легче читать в редакторе.
- Проверка: новые поля ShipDataSO и русские заголовки присутствуют; живую проверку в Unity Editor в этой сессии не запускал.
- Изменены файлы: `Assets/Scripts/Combat/Controllers/TargetingController.cs`, `Assets/Scripts/Data/ShipDataSO.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- Следующий шаг: если нужно, можно отдельно вынести и другие способности кораблей в отдельную структуру или ScriptableObject.



## Последнее изменение
- Версия: v0.6.121-scanpulse-custom-sprite.fix.
- В `Assets/Scripts/Runtime/Bootstrap/CombatSceneReferences.cs` добавлена отдельная настраиваемая картинка `ScanPulseSprite` для пульса сканирования и ремонтной ауры.
- В `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipCatalog.cs` пульс теперь берёт картинку из сцены, если она задана, иначе использует кольцо по умолчанию.
- В `Assets/Scripts/Visuals/SectorScanPulseVfx.cs` эффект стал sprite-based и принимает внешний sprite override, чтобы ты мог подставить свою плавную картинку.
- Проверка: изменение не затрагивает щиты и портал, только отдельный пульс сканирования/ауры; живую проверку через Unity Editor в этой сессии не запускал.
- Изменены файлы: `Assets/Scripts/Runtime/Bootstrap/CombatSceneReferences.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipCatalog.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_AutoPilot.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs`, `Assets/Scripts/Visuals/SectorScanPulseVfx.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- Следующий шаг: если захочешь, можно отдельно так же перевести на configurable sprite и сам щитовой aura-рендер корабля.



## Последнее изменение
- Версия: v0.6.120-scanpulse-sprite.fix.
- `Assets/Scripts/Visuals/SectorScanPulseVfx.cs` переведен с `LineRenderer` на один `SpriteRenderer` с кольцом, чтобы убрать расчет точек окружности и снизить стоимость эффекта для автопилота и ремонтной ауры.
- В `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_AutoPilot.cs` и `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs` пульс теперь получает `ringSprite` из сцены, чтобы визуал был картинкой, а не линиями.
- Проверка: в файле пульса больше нет `LineRenderer`; живую проверку через Unity Editor в этой сессии не запускал.
- Изменены файлы: `Assets/Scripts/Visuals/SectorScanPulseVfx.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_AutoPilot.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- Следующий шаг: если FPS все еще проседает, смотреть `ShipShieldVisual` и частые обновления щита/ауры у кораблей.



## Последнее изменение
- Версия: v0.6.119-combat-log-text.fix.
- В `Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs` восстановлены русские подписи журнала боя после поломки текста (`Вы`, `Союз. база`, `Уворот`, `Промах`, `Крит`, `Вним.`, `Урон`, `Инфо`).
- Проверка: в `CombatLogPresenter.cs` больше нет `????`; код-верификация через Unity Editor в этой сессии не запускалась.
- Изменены файлы: `Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- Следующий шаг: уже не про строки, а про живую проверку журнала и фильтров в Unity.


## Последнее изменение
- Версия: v0.6.118-combat-log-attribution-perf.fix.
- В `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Lifecycle.cs` исправлен источник в записях исходящего урона `player_damage_out`: урон от `AlliedRepairBase/BaseDefenseBattery` помечается как `ally_damage_out`, а не как урон игрока.
- В `Assets/Scripts/Data/SpaceCombatModels.cs` в `EnemyShip` добавлены поля `PlayerDamageContributed` и `TotalDamageContributed` для учёта вклада игрока и суммарного урона по цели.
- В `Assets/Scripts/Combat/Services/CombatService.cs` исправлено определение источника урона и добавлено ограничение на учёт вклада (кап 20% урона).
- В `Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs` добавлен фильтр для типа `ally_damage_out` и throttle отрисовки журнала, чтобы не перерисовывать UI-текст каждый кадр.
- В `Assets/Scripts/Combat/Controllers/TargetingController.cs` добавлен throttle перерисовки прицела, чтобы не запускать redraw каждый кадр.
- Изменены файлы: `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Lifecycle.cs`, `Assets/Scripts/Data/SpaceCombatModels.cs`, `Assets/Scripts/Combat/Services/CombatService.cs`, `Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs`, `Assets/Scripts/Combat/Controllers/TargetingController.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- Проверка: live Unity Console и журнал боя проверялись через MCP, compile/runtime ошибок не найдено; отдельные замеры FPS не проводились — вероятные узкие места VFX на орбите/секторе и HUD-обновления.
- Примечание: исходная запись v0.6.118 была повреждена кодировкой в архиве; текст восстановлен по читаемым якорям (пути и имена полей), формулировки приблизительны.

﻿# Project Memory


## Последнее изменение
- Версия: v0.6.117-module-autopilot-reactor-fps.fix.
- В `Assets/Scripts/Player/PlayerModuleController.cs` разделены ручной и автопилотный пути для toggle-способности: автопилот больше не переармливает выключенную вручную toggle-способность, а toggle-скилл включается автопилотом только при старте боя.
- В `PlayerModuleController.TickCooldowns()` убрано per-frame обновление визуала реактора; реген энергии остался, но UI больше не дергается каждый кадр.
- В `Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs` добавлен кэш последнего визуального состояния слота, чтобы TMP/Image не перерисовывались без изменений.
- Изменены файлы: `Assets/Scripts/Player/PlayerModuleController.cs`, `Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs`, `Assets/Scripts/Data/SpaceCombatModels.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- Проверка: сборка через `Rogulike AI 1.slnx` пока не проходит в корне, потому что в репозитории отсутствуют `Assembly-CSharp.csproj` и `Assembly-CSharp-Editor.csproj`; финальный compile-check нужно делать через Unity Editor.
- Следующий риск: если просадка FPS останется, смотреть `SectorScanPulseVfx`, `UIButtonScaleAnimator` и другие частые UI/VFX-обновления.
# Project Memory


## Последнее изменение
- Версия: v0.6.116-localization-hud-russian.fix.
- Убраны видимые английские fallback-строки из HUD: `Target: none`, `Ship: none`, `Level: 1`, `Capacitor: 100%`, а также заголовок списка врагов в `CombatHudPresenter` теперь русские по умолчанию.
- Боевой лог и ship abilities остаются на русском; временные ASCII-метки и остаточные английские warning/info строки в `CombatLogPresenter` и `SpaceCombatSceneController_ShipAbilities` уже заменены назад на русский.
- В `TargetingController` сохранён антиспам для `WarpGate` и повторного лога одной и той же цели подряд через `lastTargetLockLogName`.
- Изменены файлы: Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs, Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs, Assets/Scripts/Combat/Controllers/TargetingController.cs, VERSION.md, .cursor/rules/project.mdc.
- Проверка: код-скан больше не находит временные английские метки журнала боя (`YOU`, `DODGE`, `MISS`, `CRIT`, `WARN`, `DMG`) в боевых скриптах; видимые fallback-строки HUD переведены на русский.
# Project Memory


## Последнее изменение
- Версия: v0.6.115-combat-log-russian-warpgate.fix.
- В `Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs` возвращены русские подписи журнала боя: `Вы`, `Уворот`, `Промах`, `Крит`, `Вним.`, `Урон`, `Инфо`. Английские ASCII-плейсхолдеры временно убраны.
- В `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs` предупреждения и сообщения ship abilities снова русские: `Недостаточно энергии для ауры Aegis`, `Нет цели для телепорта`, `Недостаточно энергии для телепорта`, `AeXia: телепорт за цель`.
- В `Assets/Scripts/Combat/Controllers/TargetingController.cs` добавлен антиспам для журнала цели: `LogTargetLocked()` игнорирует `WarpGate` и не повторяет один и тот же target name подряд, чтобы сообщение `Цель захвачена: WarpGate` не засоряло боевой лог.
- Изменены файлы: Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs, Assets/Scripts/Combat/Controllers/TargetingController.cs, VERSION.md, .cursor/rules/project.mdc.
- Проверка: код-скан подтверждает, что `YOU`/`DODGE`/`MISS` и английские warning-строки больше не используются в боевых сообщениях; `lastTargetLockLogName` присутствует в `TargetingController`.
# Project Memory


## Последнее изменение
- Версия: v0.6.114-combat-log-glyphs-fps.fix.
- `Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs` переписан чисто: убраны битые строки форматирования, вместо проблемных символов в логе используются безопасные ASCII-метки (`YOU`, `DODGE`, `MISS`, `CRIT`, `WARN`, `DMG`).
- Обновление боевого лога стало дешевле: `LogMessage()` теперь только кладет запись в буфер и ставит `refreshQueued`, а полная сборка текста делается один раз в `LateUpdate`; дополнительно `BuildFilteredText()` переведен с `List<string> + string.Join` на один `StringBuilder`.
- Это убирает источник новых GC-рывков после увеличения `maxLogEntries` и снижает микрофризы при плотной стрельбе и активном боевом логе.
- Найден и вычищен второй источник квадратов: в `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs` были остаточные `U+FFFD` в warning/info строках ауры и телепорта; строки заменены на безопасные ASCII-сообщения.
- Проверка: в связанных скриптах `CombatLogPresenter.cs` и `SpaceCombatSceneController_ShipAbilities.cs` символ `U+FFFD` больше не найден; в Unity Console больше нет предупреждений `The character with Unicode value \uFFFD ... was replaced by \u25A1`.
- Изменены файлы: Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs, VERSION.md, .cursor/rules/project.mdc.
# Project Memory


## Последнее изменение
- Версия: v0.6.113-combat-log-buffer-aura-cycle.fix.
- Исправлен цикл ship ability для ауры: `PlayerModuleController.TryActivateReadyShipAbility()` больше не переключает toggle-навык туда-сюда при каждом вызове автопилота; если аура уже включена, автопилот только дожидается отката и активирует импульс без отключения модуля.
- Для ручного управления добавлен отдельный путь `ToggleShipAbilityActivation()`: authored кнопка `ModuleSlot_5`, HUD-hitpath и hotkey `6` снова работают как честный `вкл/выкл`, независимо от логики автопилота.
- Убран повторный системный спам от ауры: `TryActivateShipAbility()` больше не пишет лог на каждый автоматический импульс toggle-навыка; в журнале остаются только ручное включение/выключение и релевантные боевые события.
- В authored `Assets/Scenes/GameScene.unity` физически увеличен буфер `CombatLogPresenter.maxLogEntries` до `240`, а у `InspectorUI/CombatLog/Viewport/Content/Text` поднят `TextMeshProUGUI.lineSpacing` до `4.5`, чтобы вкладки входящего/исходящего урона хранили больше строк и читались с большим интервалом.
- Изменены файлы: Assets/Scripts/Player/PlayerModuleController.cs, Assets/Scripts/Runtime/Bootstrap/CombatSceneUiBinder.cs, Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs, Assets/Scenes/GameScene.unity, VERSION.md, .cursor/rules/project.mdc.
- Проверка: `GameScene` сохранена через Unity MCP; в Unity Console после правок нет новых compile/runtime errors по изменённым скриптам, видны только служебные предупреждения MCP о websocket/parallel mode.
# Project Memory

## ��������� ���������
- ������: v0.6.112-combat-log-filters-silence.fix.
- � authored `Assets/Scenes/GameScene.unity` � `InspectorUI/CombatLog` ��������� ��������� ������ `CombatLogFilterAll`, `CombatLogFilterOutgoing`, `CombatLogFilterIncoming`, `CombatLogFilterSystem`; ���� `CombatLog` � `GateHint` �� ��������������, ��������� ���� ������ �������.
- `CombatLogPresenter` ��������� � �������� ������ ����� �� ��������� �������: `All`, `OutgoingDamage`, `IncomingDamage`, `System`; ������ ������ ���������� ���� ��� runtime-�������� ������� � ������������ �������� ������� �������.
- `CombatSceneUiBinder` ������ ����������� authored-������� ������� ��� �� ��������, ���� ��� ���� � `CombatLog`.
- ����� ��� �� �������: `SpaceCombatSceneController_AutoPilot` ������ �� ����� ������ ������� �������, `TargetingController` ���������� `WarpGate` � `���� ���������`, `SpaceCombatSceneController_ShipAbilities` ������ �� ������ �������� `Aegis: ��������� ����`.
- ���� �� ��������� ���� ��������� � `player_damage_out`, ������� �� �������� � ������ ���������� ����� ��� ��, ��� ���� �� ������� ������.
- ������������� ���������� ����� ������ � `SpaceCombatSceneController_ShipAbilities.cs`: �������������� ��� ����/�������� � ��� `AeXia: �������� �� ����` ����� ����������.
- �������� �����: Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs, Assets/Scripts/Runtime/Bootstrap/CombatSceneUiBinder.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_AutoPilot.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs, Assets/Scripts/Combat/Controllers/TargetingController.cs, Assets/Scripts/Combat/Spawning/EnemyBaseLair.cs, Assets/Scenes/GameScene.unity, VERSION.md, .cursor/rules/project.mdc.
- ��������: `GameScene` ���������, Unity ����� � play mode ��� compile errors; � ������� �������� ������ ������ warnings �� obsolete API � unreachable code, ����� ������ �� CombatLog/�������� ���.
# Project Memory

## ��������� ���������
- ������: v0.6.111-combat-log-scroll-color.fix.
- ���������� ������� ������ ������� � ������ ������������ �������: `CombatLogPresenter` ������ �� ����� ������������ `−`, � authored `InspectorUI/CombatLog/CombatLogToggle/Label` � `Assets/Scenes/TestScene4AI.unity` ��������� �������� � ������� `-`.
- ������ ��� �������� �� ������������ �����: `PlayerShipController` ������ ����� �������� ���� ��� `player_damage_in`, � `SpaceCombatSceneController_Lifecycle` ����� ��������� ���� ������ �� ���� ��� `player_damage_out` � ���������� ������ ���� (`enemy.Type` ������ ������������ id, ���� ��� ����).
- `CombatLogPresenter` ��������� �� rich-text ��������������: ����, ��������������, ���������, ���� ������ � ���� �� ������ �������� ������ �������� �����; ��� ���������� �������, ����� ����� ������.
- � authored ����� `Assets/Scenes/TestScene4AI.unity` �������� ���������� `CombatLogScrollbar` � ���� `Viewport`, ������� ��������� ������ ���������� ��� ������������� ������ � ��������, � �� ������ ��� ������ `ScrollRect`.
- ��������: Unity ������� ����� � play mode ��� compile errors ����� ������; � ������� �������� ������ ������ �������������� ��� `ShieldHit_SG` � `Engine VFX Prefab`.
- �������� �����: Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs, Assets/Scripts/Player/PlayerShipController.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Lifecycle.cs, Assets/Scenes/TestScene4AI.unity, VERSION.md, .cursor/rules/project.mdc.
# Project Memory

## ��������� ���������
- ������: v0.6.110-combat-log-text-rect.fix.
- ������� ������ ������� ������� ������� ���: CombatLogPresenter.UpdateScroll() ��� ����� logText � ������������� ������� ����� SetAnchoredRect(... offsetMax = -preferredHeight), ��-�� ���� TMP-����� ���� ���������� rect � �� �������������, ���� ��������� � 	ext ��� ����.
- CombatLogPresenter ���������: logText.rectTransform ������ ����������� � top-stretch/top-left layout � ������������� sizeDelta.y = preferredHeight.
- Authored CombatLog � Assets/Scenes/TestScene4AI.unity ������������� �������� ��������� ����� Unity MCP: Viewport/Content � Viewport/Content/Text ������ �� ����� �������� anchoredPosition/sizeDelta.
- ���������� ���� �������� CombatSceneUiBinder �������� � ����: ������ ������ � ��������� �������������, � ��������� ������ �����.
- �������� �����: Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs, Assets/Scenes/TestScene4AI.unity, VERSION.md, .cursor/rules/project.mdc.
- ��������: Unity ���������� ��������� ��� compile errors; � TextMeshProUGUI.text ������� ����� MCP �������� �������� [INFO] ... ������, ������ ������ ������ ��������, �������� ���� ������ � rect/layout.
# Project Memory

## ��������� ���������
- ������: v0.6.109-combat-log-binding-russian-text.fix.
- ������� ������������� ���������� ����� ������� ������ � runtime/UI-��������: SpaceCombatSceneController, SpaceCombatSceneController_RuntimeLoop, SpaceCombatSceneController_ShipCatalog, CombatLogPresenter, CombatHudPresenter, TargetingController, ModuleInventoryPanelController, PlayerShipController, SpaceCombatTextCatalog.
- ���������� ��������� ������� ������� ������� ���: CombatSceneUiBinder ������ �� ������� ������ ������ ���� Viewport/Content/Text, � ����� �������� authored title/content/logText �� ���������� fallback-��������� ������ ��� ������������ ������ CombatLog.
- Runtime CreateCombatLogPanel ������ �� ������ ���� ������������ ������� ����� ��� �����; authored CombatLog ������ �������������� ���������� ���� ����� ������ ��������� � ��������.
- ������������� ���������� ������� ������ ��������� �� ����� ������� � tooltip'� ������� ���/����������.
- �������� �����: Assets/Scripts/Runtime/Bootstrap/CombatSceneUiBinder.cs, Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipCatalog.cs, Assets/Scripts/Combat/Controllers/TargetingController.cs, Assets/Scripts/Combat/UI/ModuleInventoryPanelController.cs, Assets/Scripts/Data/SpaceCombatTextCatalog.cs, Assets/Scripts/Player/PlayerShipController.cs, VERSION.md, .cursor/rules/project.mdc.
- ��������: ��������� grep/������� �� ���������� ������ ����� ������� ����� ������ �� ��������; ������� ������� LogMessage -> CombatLogPresenter ������������ �� ����.
# Project Memory

## ��������� ���������
- ������: v0.6.108-ui-text-drone-fps.fix.
- ��������� ������� ����� runtime-����� � ������ HUD � ������ ��������� �������: ��������� ��������, ��� ��������� ������, ��� scrap � ������������ ������������� ������ �� ���������� ����������.
- HUD ������ ������ �� ���������� ��������� E-0001 ��� �������� ��� ����: � CombatHudPresenter � TargetingController ��� target/overview ������ ������������ ���������������� ��� ������� (EnemyShip.Type) � fallback �� Id.
- ��� ������ ������� ����������� visual-path � EnemySpawner: ��� ������ drone-������� ������ �� ������ ������ ShipThrusterEffect � ShipShieldVisual; pooled-������� ��������� ����������� � ����� ����� ����� ConfigureThrusterEffect � ConfigureShieldVisual.
- ����� ���� Aegis ���������� � SectorScanPulseVfx: ���������� ��������� ������� 64 -> 28, ������������� �������� � ��� UnitCirclePoints, � per-frame ���������� ������� �� SetPositions �� �������� ������� ������ ����������� SetPosition � sin/cos.
- �������� �����: Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs, Assets/Scripts/Combat/Controllers/TargetingController.cs, Assets/Scripts/Combat/Spawning/EnemySpawner.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs, Assets/Scripts/Visuals/SectorScanPulseVfx.cs, VERSION.md, .cursor/rules/project.mdc.
- ��������: Assembly-CSharp.csproj � ������� ����� �����������, ������� ��������� dotnet build �� ���������; ��������� �������� �� ��������� ������ � grep-�����������.

# Project Memory

## ��������� ���������
- ������: v0.6.107-target-required-hover-label.fix.
- ��� ������ ��������� AeXia �������� ��������� authored TMP-������ TargetRequiredHoverLabel � InspectorUI/ModulePanel ����� GameScene � TestScene4AI, ����� ����� ����������� ��������� � �������� � ��� ����� ���� ������� ������.
- PlayerModuleController ������ ���� TargetRequiredHoverLabel � ��� ShipAbilityType.TeleportBehindTarget ����� � ���� hover-����� ������� ���� ������ ������ hover-������ ������.
- �������� �����: Assets/Scripts/Player/PlayerModuleController.cs, Assets/Scenes/GameScene.unity, Assets/Scenes/TestScene4AI.unity, VERSION.md, .cursor/rules/project.mdc.
- ������� ������: ���������� hover-label ������������ � ����� ������; ������ ���������� ������ ������� ������� ����, FPS � ���������� � ���� ������� �� ���������.

# Project Memory

## ��������� ���������
- ������: v0.6.106-skill-toggle-aura.fix.
- ����� `Aura` ������ �� �������� ��� one-shot: � `PlayerModuleController` �������� ��������� toggle-path ��� `ShipAbilityType.RepairAura`.
- `ToggleModule()` ������ ��� toggle-skill ����������� `Active` �������, ��������� ������� ��������� �����, � `TickCooldowns()` ��� �������� ��������� ���� �� ������, ���� skill ������� ����������.
- `TryActivateShipAbility()` ������ �� ���������� `module.Active=false` ��� toggle-skill, � `TryActivateReadyShipAbility()` ����������� toggle-skill ����� ��� �� ����, ������� ������ ������ � hotkey `6` �������� ���������.
- �������� �� ��������: toggle-����� ������� ������ ��� `RepairAura`; ��������� ship abilities �������� ������������.
- Runtime-�������� � `GameScene` ��� `Aegis/Aura`: `before active=False`, `after on active=True`, `after off active=False`, ��������� ��������� ������ `active=True` � ����� `TickCooldowns(3.1f)` cooldown ����� ������ �� `3`, �� ���� ���� ���������� ���������������, ���� ��������.
- �������� �����: Assets/Scripts/Player/PlayerModuleController.cs, VERSION.md, .cursor/rules/project.mdc.
- ������� ������: compile errors = 0; ������ ���/���� ������ ���������� � play mode.
# Project Memory

## ��������� ���������
- ������: v0.6.105-module-button-outline-toggle.fix.
- ������� �������� ������� ���� "����� ��������, �� ������ ���������": ���� � ��� �� ���� �� ModulePanel ������������� ������ � ����� `CombatSceneUiBinder` (`Button.onClick`) � ����� ������ pointer-path `PlayerModuleController.TryToggleModuleFromHud()` � `SpaceCombatSceneController_RuntimeLoop`.
- �� `RuntimeLoop` ����� ����������� ������ toggle ��� ModulePanel; ������ ���������� ������ `ModuleSlot_0..5` �������� ����� ���� ����� `Button.onClick`.
- `CombatHudPresenter.UpdateModuleVisual()` ������ ������ ����� ����� ����� authored `Outline`: `green`, ���� ������ �������, `red`, ���� ��������. ��� ������� ����� ����� ���� ������ � ������� off-state.
- Runtime-�������� � `GameScene` ����� `StartRun(false)` ��� `Basic Shield`: `before active=False outline=red`, `after on active=True outline=green`, `after off active=False outline=red`.
- �������� �����: Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs, Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs, VERSION.md, .cursor/rules/project.mdc.
- ������� ������: compile errors = 0; ���� ���� = ���� ������������; �������/������ ����� ������������ � play mode.
# Project Memory

## ��������� ���������
- ������: v0.6.104-module-armed-state-visual.fix.
- ������������, ��� ������ HUD-toggle ������� �������� � � `TestScene4AI`, � � `GameScene`: `TryToggleModuleFromHud()` � `ToggleActivationSlot()` ������ `module.Active` ���������.
- ������� ����������������� �������� "�� ��������": armed-state ����� �� ��������� �� ������������ ���������, ���� ������ ��� �������, �� ��� �� ����� �� ������ ������� ������������.
- `CombatHudPresenter.UpdateModuleVisual()` ������ ���������� ����� ��������� ���������: �������� ������ ��� cooldown �������� ������ ��� � ����� `ON`; cooldown ��-�������� ���������� �������� ������.
- Runtime-�������� � `GameScene` ����� `StartRun(false)`: ��� `Basic Shield` ����� ������� toggle `active=True`, `SlotImage=RGBA(0.080, 0.420, 0.280, 1.000)`, `CooldownText=ON`, `textActive=True`.
- �������� �����: Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs, VERSION.md, .cursor/rules/project.mdc.
- ������� ������: compile errors = 0; ������ ������� toggle � ��� ��������� ������������ � play mode.
# Project Memory

## ��������� ���������
- ������: v0.6.103-manual-module-toggle-cycle.fix.
- ��������� ������ ���� ������ �������: `PlayerModuleController.ToggleModule()` ������ �� �������� `TryActivateBurstModule()` ��� `Weapon` � `Reactor`, ������� ������ ���� ������ �������� ��� ��, ��� ������������ ���� `SetModuleActive()`.
- ������� ����: ����� ������� ������ ������������ ���� ��� �������� `Weapon/Reactor` �� burst-������, � ������ ���� ��������� ������, ��-�� ���� ������ ��������� ���� ������ �������� �� ��� toggle-�����.
- Runtime-�������� � `TestScene4AI`: ��� ���������� `Weapon` ������������� `True -> False -> True` ��� ������ �������, `Reactor` ������������� `True -> False -> True` � ����� ��������� ������� ��������������� capacitor (`700 -> 833.2` �� 1 �������), `Shield/Engine` �������� �� ���������� ��������� � ���� ����� �������.
- �������� �����: Assets/Scripts/Player/PlayerModuleController.cs, VERSION.md, .cursor/rules/project.mdc.
- ������� ������: compile errors = 0; ������ toggle-���� ���������� � play mode; �������� ����� ���������� �� `GameScene`.
# Project Memory

## ��������� ���������
- ������: v0.6.102-testscene4ai-autopilot-module-hover.fix.
- TestScene4AI ������ ��������� �������� � �� ��� ���������� ������� �������: TestScene4AIDirectCombatBootstrap ������ �� �������� ������, ���� CurrentNode �� home, � ����� �������� SelectEncounter(currentNode.encounter).
- ��������� � ��� ����� ������� �� ����: � runtime-�������� ����� ��������� utoPilot=True, ����� utoApproach=True, moveActive=True, ��������� �� ����� ����� �������� �� 2.44.
- � ModulePanel �������� ���������� HoverLabel � �������� TestScene4AI; ModuleSlotHoverLabel ������ ����� � ���� ����� ������ ������ ������ ������� ������ ������.
- �� ModuleSlot_0..5 �������� UIButtonScaleAnimator ��� ���������� ��������� �����; hover/press-�������� ������ ������������� �� ��������.
- ��������� ������� ���� �����: ������ ������ ��� cooldown-overlay � ��� countdown-text, � �� ������ ���.
- �������� �����: Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_AutoPilot.cs, Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs, Assets/Scripts/Player/PlayerModuleController.cs, Assets/Scripts/Combat/UI/ModuleSlotHoverLabel.cs, Assets/Scripts/Combat/Presenters/CombatHudPresenter.cs, Assets/Scripts/Runtime/Testing/TestScene4AIDirectCombatBootstrap.cs, Assets/Scenes/TestScene4AI.unity, VERSION.md, .cursor/rules/project.mdc.
- ������� ������: compile errors = 0; HoverLabel ���������� � InspectorUI/ModulePanel; �� ���� ModuleSlot_0..5 ���� UIButtonScaleAnimator; � runtime enemies=4, enemyBases=1.
- ���������� �������������� �� �� ����� �����: Engine VFX Prefab �� �������� � ShipDataSO � SRP Batcher warning �� ShieldHit_SG.
## ��������� ���������
- ������: v0.6.101-module-energy-idle-guards.fix.
- ������ ����������� ��������� �������� � Aegis � AeXia: ����� ��������� module-slot ������ ������, � �� ������ Basic Reactor.
- PlayerModuleController ������ �� ������ capacitor �������: ShieldRep ������������ ������ ��� ��������� ����, ArmorRep ������ ��� ��������� �����, Afterburner ������ ����� ������� ������� �������� ��� ����� �� �������.
- CombatService ������ �� ������ ����� �������� Afterburner ������ �� ����� Active; ��������� ��������� ������ ���� ��� EffectRemaining.
- �������� �� TestScene4AI: compile errors = 0, runtime modules = Weapon / Shield / Armor / Engine / Reactor / Empty / Ability, ��������� capacitor � Aegis = 870.68 / 880, ����������� ����� ������� ��� ��������� ���������� ������ ���.
- ���������� �������������� �� ������� � ������: Engine VFX Prefab �� �������� � ShipDataSO � 2D SRP Batcher warning �� ShieldHit_SG.


## ��������� ���������
- ������: `v0.6.100-reactor-low-energy-autopilot.fix`.
- ������� ������ ������� �������� �������������� capacitor, ����� ������� ����, ����� ������ �� �������� ����������� � ����������� ����.
- ��������� ������ �� ������ ���������� ��������� ��������� burst-������� ��� �������� capacitor: ��� ShieldRep/ArmorRep/Afterburner �������� �������� backoff � ���������� warning-����.
- ������� ������: fix ��������� �� ���������� ������ reactor �� ������ ������� � �������� �������� FPS ��� ��������� ����������.
- ������: 0.6.99-autopilot-module-cooldowns.fix.
- ��������� ������ �������� ���������� ������� ������ ������ �� ������ ����� `PlayerModuleController.TickAutopilotCombatModules()`.
- `EnableAutopilotCombatModules()` �������� ����� �����������, � `SpaceCombatSceneController_RuntimeLoop` �������� ��� ���������� ������ ���� ����� `TickCooldowns()`.
- ��� ��������� `ShieldRep`, `ArmorRep`, `Afterburner` � ship ability ������������� ����������� ����� ����� ���������� cooldown, ������ ������������ ��������� ��� ������ ����������.
- ������� ������: ������ ����� �� �������, ��������� ���� ����������� ������������ ������� �������.
- ������: `v0.6.99-basic-start-modules.fix`.
- ��������� ������� ���������� ������� �� ������� ������: `BasicReactor`, `BasicArmor`, `BasicEngine`.
- ������ ���������� ������ ��������� ��� loot/upgrade-tier, �� ������ �� �������� �� ������ ����� `startingModules`.
- ��� ���������� ��������� ��������� power curve: ������� ����� �� ������, ���������� ������ ������ ��� �������/����������.
- ������: `v0.6.98-module-dataso-migration.fix`.
- ���������� runtime-������ ������� �� `Assets/DataSO/Modules`: `ShipDataSO.startingModules` � �������� � `guaranteedFirstKillModuleDrop` � ������ ������ ��������� �� ����� ���������.
- `Assets/Scenes/GameScene.unity` � `Assets/Scenes/TestScene.unity` ���������� �� `Reactor` �� `DataSO/Modules`, ����� first-kill drop ������ �� ����� ������ `Resources` ����.
- ��� ������ `Assets/DataSO/Modules` ������� ���������� ������ ��� loadout � �����, � �� ������ ��������������� ������.
- ��������: ������ `Resources/Modules` ������ � ������ ���������� ��������; �������� ������ icon-������ �� ����� art asset.
- ������: `v0.6.97-module-folder-organization.fix`.
- ��������� broken `icon` PPtr � `Assets/DataSO/Modules/Reactor/Reactor.asset` � ��������� � `Assets/Resources/Modules/Reactor.asset`: ������ ������ ��������� ������, ����� ������� �� �������� �� �������������� local file identifier.
- `ModulePickup_Reactor.prefab` ��������, ������ ��� ��� ��������� pickup prefab ��� ����: �� �������� �� Rigidbody2D, collider, sprite � `ModulePickupBehaviour`, � `ModuleDataSO` ������ ������ ������ ������.
- ������� ������: ��������� ������� �� ������ ���������, reactor data ������ �� ��� broken PPtr warnings.
- ������: `v0.6.97-module-folder-organization.fix`.
- ��������� ��������� ������� � ������ �� �����: `Assets/DataSO/Modules/Armor`, `Assets/DataSO/Modules/Engine`, `Assets/DataSO/Modules/Reactor`.
- � `Assets/DataSO/Modules/Reactor/` ������������� `BasicReactor.asset` � `Reactor.asset`, ����� ����� ������ �� ���� ������.
- `Assets/DataSO/Modules` ������ �� �������� �������� `ModuleDataSO` assets; ��� ������ ����� � ������������.
- ��������: ��������� ������������ ��� �������, runtime-������ �� ��������.
- ������: `v0.6.96-module-data-restoration.fix`.
- ������������� ������������� `ModuleDataSO` assets � `Assets/DataSO/Modules/`: `Armor`, `BasicArmor`, `Engine`, `BasicEngine`.
- ��� ������ ��������� ���������� �������� �� `Assets/Resources/Modules/`, ����� ������������ ���������� ��������� ����� �������� ��� ��������� runtime-������.
- ������� ������: ��������� ������ ����� ����� � � `Resources`, � � `DataSO`, �� `Resources` ������� runtime-���������� �������� ����� `Resources.Load`.
- �������� ����� ��������������: ����� ����� �������, ������ ������ � `Modules` �� ������.
- ������: `v0.6.95-energy-reactor-balance.fix`.
- `PlayerStats.UpdateCapacitor()` �������� �� ����� �����: ��������� ��������� ������� ������ ����������� �� `1` ������� � �������, � ��������� ������� �������� ����������� ��� � `5` ������ � �������������� ����� `CapacitorRechargeRate`.
- `ShipDataSO.capacitorRechargeTime` ������ ������������ ��� �������� ��������������� �����, � `capacitorRechargeRate` ��� ��������� ���� ��������; tooltip'� � UI-������� ��������� ��� ���� �����.
- ��������� ������� � ������� ������ ������� �� �������: `Aegis`, `AeXia`, `Tonna`, `AxeMini`, `E1`, `Dron_L1`, `Boss`, `BasicReactor`, `Reactor`, `BasicEngine` � `Engine` ������ �� ���� ������� ������ ��������� �����.
- ��� �������� weapon assets � base weapon assets ���������� � ���� �������� `1-3` ������� �� �������, � `capacitorPerShot` ������ ���, ��� ������ ������� ������ ���������.
- `SpaceCombatTextCatalog`, `ModuleDataSO` � `ModuleInventoryPanelController` ������������� �������� ������� ������� � ������� ��������, ����� UI �������� � ����� �������.
- ������� ���� �� �������: ������� ������ ���� ���������� ��������, � ������� � �������� ������� ������ ����� ��������� ��� ����������� ���������, � �� ��� ���������.
- ��������: `git diff --check` ������; ��������� `GameScene.unity` ������� �����/��������� ���������� � �� ���������.

- ������: `v0.6.88-raider-weapon-pose-fix.fix`.
- ���������� ������� ������������� �������� ������ ���������� ����: 4 ���������� ������ `Base_Raider_Railgun_360` ����� ������ ��������� `WeaponMount/Muzzle` offsets.
- ��������� `WeaponSlot_3/WeaponMount_3` ����� ��� ������ � ��������� � `Base_Raider_Railgun_360.asset` ����� `applySharedMountPose = true`.
- � `RaiderLair_Prefab` ��� 4 ������ ���������� ���� ������������� ��� ����� pose: `mountLocalPosition=(0,-0.72,0)`, `muzzleLocalPosition=(0,1.27,0)`, `visualLocalPosition=(0,0,0)`.
- ������ ��������� ���������� ����� ���� ������ ����� ������������� �������� ���������� ������� ����� `WeaponMountPoseUtility`.
- ��������: ��������� prefab ��������� ����� Unity MCP; Unity console �������� ������ ������ ������/�������������� `ShieldHit_SG` �� 2D SRP Batcher, �� ��������� � weapon pose.

- ������: `v0.6.87-weapon-pose-presets.fix`.
- � `WeaponDataSO` �������� ����������� �� ��������� preset ������� ������: `applySharedMountPose`, `mountLocalPosition`, `visualLocalPosition`, `visualLocalEulerAngles`, `visualLocalScale`, `muzzleLocalPosition`, `muzzleLocalEulerAngles`.
- �������� `WeaponMountPoseUtility`, ������� ��������� preset � `WeaponMount_N`, `WeaponVisualInstance` � `Muzzle` ��� ������, ������, runtime-�������� � editor-builder ���.
- `BaseDefenseBattery` ������ ��������� shared pose � ��� ������������ prefab-������� ���, ���� preset ������� � `WeaponDataSO`.
- �������� editor tool `Tools/Roguelike/Weapons/Copy Selected Mount Pose To WeaponData`: ������� ����������� `WeaponMount_N` � Hierarchy � ������ `WeaponDataSO` � Project, ����� ������� �������� ������� ������� � weapon data � ������� preset.
- �� ��������� preset ��������, ����� �� ���������� ������ ��������� ������� �������� ���.
- ��������: Unity compile ������ ��� C# ������; � ������� ������� ������ ������ MCP WebSocket exception �� package cache.

- ������: `v0.6.86-weapon-visual-offset-fix.fix`.
- ����� runtime-���������� `WeaponVisualInstance.localPosition = 0` � `BaseDefenseBattery`: ������ ����� ������� ������ ������ ������������ `WeaponMount_N`, ����� pivot/��� �������� ���� �����, � �������� � ����� ������ �������.
- ���������� �������� ��������� ������ ����: `WeaponSlot_N` ����� ������ ������� socket �� ����, `WeaponMount_N` ����� ����������� ��� ��������/pivot, `WeaponVisualInstance` ����� ������� ������������ mount ��� ���������� ������� �������, `Muzzle` ����� ����� ������ �������.
- `Debug_MountPoint` � `Debug_MuzzlePoint` �������� ������ �����������; ������� ���� ������������ `WeaponMount_N`/`Muzzle`, � �� ���� debug-�������.
- ��������: Unity compile ������; Unity console errors = 0.

- ������: `v0.6.85-base-weapon-pivot-debug.fix`.
- ���������� ��������� ������ ���: `CombatService` � `BaseDefenseBattery` ������ ������� ����������� �������� �� `WeaponMount`/pivot, � �� �� ���������� `Muzzle`; `Muzzle` ������� ������ ������ ������ �������.
- � `BaseDefenseBattery` �������� `lockWeaponVisualRootToMount`: runtime ������������� ������ `WeaponVisualInstance.localPosition = 0`, ����� ������ ������ �� �������� ������ ����� ��������� ��-�� root-offset.
- � `PirateLair_Prefab` � `RaiderLair_Prefab` ��������� ������������� debug-������� `Debug_MountPoint` � `Debug_MuzzlePoint` � ����������� `WeaponMountDebugGizmo`; �� ����� ���������/�������� ����� ���������.
- � `PirateLair_Prefab` � `RaiderLair_Prefab` ������� root-offset � `WeaponVisualInstance`; ������� ��������� �������� � `WeaponSlot_N`, ����� ������ � `Muzzle`.
- ������ �������� ��� ��������� ������: ������� ����� ��������� ����� `WeaponSlot_N`, �������/pivot ��������� � `WeaponMount_N`, ����� ������� ����� `Muzzle`, `WeaponVisualInstance` ������ ���������� � ���� ������������ mount.
- ��������: Unity compile ������; Unity console errors = 0.

- ������: `v0.6.84-weapon-mount-aexia-energy.fix`.
- ������������ ������ �������� ��������� ������: `WeaponSlot_N` ��������� ����� �� �������, `WeaponMount_N` ��������� ������ ����� �����, `Muzzle` ������� ����� � ������������ ��� ����� ��������.
- `WeaponInstance` ������ ��������������� ���������� aim mount � arc root; `CombatService`, `EnemySpawner`, `PlayerShipController` � `BaseDefenseBattery` ���������� ���� �������� ������ ���������� `parent`.
- Runtime fallback ������ �� ���������� ��� `WeaponSlot` ��� muzzle: ���� � ������� ��� `WeaponMount/Muzzle`, ��� ��������� ������������� ������ �����, ����� �� ������� ���� `WeaponSlots` � �� �������� �� ������.
- ������� AeXia ������� ��� ��������� �������: capacitor `1200 -> 1700`, recharge `1.4 -> 2`, recharge time `92 -> 72`, dodge cost `45 -> 30`, teleport cost `120 -> 85`.
- ������ �������: `Assets/Content/Bases/AlliedRepairBase/AlliedRepairBase_Prefab.prefab` ������ �������� ������ ���������� ���� ������������; ��� �� ������� � �� ��������� ��� ������ �������.
- ��������: ��������� C# ����� ������������ ��� errors; Unity compile ����������, � ������� �������� ������ Inspector `SerializedObjectNotCreatableException` ��� �������� � ��������� ��������.

- ������: `v0.6.83-kamikaze-phase-boss-exit-cleanup.fix`.
- Kamikaze � ������ ������ �� ��������� ��������� �������, � ����: ������ drone-capable ���� �������� `KamikazeEnabled`, � `CombatService` �������� `IsKamikaze` ��� ��������� ��������� ���� `KamikazeHealthThreshold = 0.5`.
- ��� ����� � kamikaze-���� ���� ��������� retreat/flanking, ����������, ����� ����� � ������ � ������� ���� ������� ��� ��������.
- `BossWaveTimeline` ������ �� ������ �������: � ��������� boss/exit ������� ��������� ������ `Boss_ShipData`.
- ��� �������� `LocationNodeType.Boss` `SpawnSectorBases()` ������ ���������� ���� � ��������� �������; timeline-����� ������ �� �������� ������ ��� sector patrol.
- ���������� timeline encounter ������ ������� �� ������ ��������� ���������, �� � ���������� ����� ������, ����� ������ �� ���������� �� ������ �����.
- `WeaponInstance.CooldownMultiplier` ��������� ��� ������� ����������� `EnemySpawner` ��� ���������� E1 attack cadence.
- ������� ������� �����: ����� ������ untracked ����� (`Assets/Plugins`, `Assets/UnityMCP`, screenshots/recovery), ������������� unrelated tracked �����; �� `Packages` ����� ������ `com.gamelovers.mcp-unity`, �������� `com.coplaydev.unity-mcp`.
- ��������: ��������� ������� ������������ ��� C# errors; ���� ������ ��������� warning ��� string concat � `SpaceCombatSceneController_RuntimeLoop`.

- ������: `v0.6.82-kamikaze-loot-autopilot.fix`.
- ����� �������� ����� kamikaze-������� � `EnemyShip`: ����, ������ ��������, ���� ������ � ��������� �������� ���������.
- `EnemySpawner` ���� ��������� drone kamikaze-������� � ������� �������� ���, ����� ����� ������� �������� �� �������.
- `CombatService` ��� kamikaze-������ ��������� ��������� ���������: ��� ����� ����� � ������, ��� �������� ������� ���� ������� � ���������������� ����� ������� destroy flow.
- ��������� ����� �������� ������� ������ ������� ���� ��������� `ScrapPickupBehaviour`/`ModulePickupBehaviour` � ������� `autoPilotPostClearPickupSearchRadius`, ����� � loot, � ������ ����� �������� ������.
- ��������: ��������� ������� ������������ ��� diagnostics; Unity refresh/compile ������ ��� C# ������, � ������� ������� ������ ������ MCP WebSocket exception.

- ������: `v0.6.81-dodge-energy-green-boss.fix`.
- ���������/������ ������ ������ ������������� ����� `ShipDataSO`: ����, ��������� ������� � cooldown; `ShipDamageReceiver` ��������� capacitor ����� �������� dodge.
- � `ShipDataSO` ��������� ����������� `allowedWeaponMode`, � `PlayerShipController` � `EnemySpawner` �� ������ ������ ������������� ����: �������� ������� ���������� ������, beam-������� beam � �.�.
- `WeaponDataSO` ������� `rarity`; ����� � tooltip ������/������� ������ ������������ �� ��������, tooltip ������ ���������� �������� + fire mode.
- ���������� runtime-�������� tooltip ���������: `Icon`, `Title`, `Rarity` ������ �� �������� ������������� ������, ������� ��������/������/�������� ������� ����� ������.
- ��������� ������ weapon assets: `Minigan505_Green_WeaponData`, `Missile_Green`, `l_Laser_Green_WeaponData`.
- �������� ��������� boss encounter: `Boss_Prefab` �� ������ Aegis, `Boss_ShipData`, `BossWaveTimeline`, `Encounter_Boss`; `EncounterPool` �������� boss, � `4RunMapConfig` ��� ������ boss �� ��������� �������.
- ��������: ��������� ������� ������������ ��� diagnostics; Unity refresh/compile ������ ��� C# ������, � ������� ������� ������ ������ MCP WebSocket exception.

- ������: `v0.6.80-dodge-patrol-drone-tooltip.fix`.
- Dodge ������ ������ �� ���������� `VisualRoot` � ����� ����� �����: ��������� ��� �������, � ���������� offset ��������.
- ����������� dodge ������ �������� ������� � ��������� ��������������� ���������� �������, ����� ��������� �������� �����/������, � �� ������ ������.
- ���������� dodge ���� ����� � ������: ���������� ������ `ease-out`, ��������� ���������, ������������ ���������; ��������� �������� `[SerializeField]` � ����������.
- ������� ������� ������ ������ ��������� ������� ������ � ����� fallback �� `availableShips`, ���� � ���� ���������� `SpawnShipData`.
- ����� �������: ���� ��������/���������/�������/������, kamikaze-like ������� ���� � �����������.
- Tooltip runtime layout �������� �� `320x180`; �������� tooltip ��� ���������� �� ���� `InspectorUI/EquipmentMenu/Panel/Tooltip` � ��������� `Icon`, `Title`, `Rarity`, `Bonuses`.
- ��������: Unity validation ��� ������, Unity console errors = 0.

- ������: `v0.6.79-tooltip-dodge-drone-startmods.fix`.
- ��������� tooltip ��������� � `ModuleInventoryPanelController`: authored-������ `Tooltip` �������� ������������� � ��������, �� ��� ����������� ������� layout, ����� ����� ���� ����� ������, ��������, �������� � ������.
- ������ ������ ������ ����� � ��������: ����������, ������ ���������, ������ ���������� �����, ����������� ���������� ���� �� �������, � �� ��������/��������� ���������.
- �� ����� ����������� ��������� sway � visual dodge, ����� ������� �� ����������� ������� ��� �������� ����� ���������.
- ����� �������� � ����� �����������: ����� �������� � ������, ���� ���������, ����� �������� kamikaze-like ������� � �������� ���������� �����.
- ��������� ��������� ���������� �������� ������� � ����-������, ���������� ���� ������� ������ ������.
- ��������� ������� ��������� ������: `Basic Reactor`, `Basic Armor`, `Basic Engine`; ��� ��������� � `startingModules` �������� ��������.
- ��������: Unity validation ��� ������, `Resources.Load` ��� ����� ������� �������, Unity console errors = 0.

## �����������
- ������ �������� �� �������, � �� �� ����� Unity-����������.
- �������� ������ ��������� � `Assets/Scripts/`, �������� �������� `Editor`, `Runtime/Bootstrap`, `Data`, `Encounters`, `Combat`, `Player`, `Visuals`.
- ������� � ������� ���/������� �������� � `Assets/DataSO/`, ���������� � ������� ������� ����� � `Assets/Prefabs/`, ���-������� ����� � `Assets/Art/`, � ������������ ������� ������� � `Assets/Generated/`.

## �������� �����
- `Assets/Scripts/Combat/` � ���� ������ �������, �������, UI, �����, ������, ����������.
- `Assets/Scripts/Encounters/` � ����� �������, ����� �������, �������, �������, ������� ������.
- `Assets/Scripts/Player/` � ���������� �������, ����������, �����, �����������.
- `Assets/Scripts/Visuals/` � ������, ���, ���������, ���������� ������� �������.
- `Assets/Scripts/Runtime/Bootstrap/` � ��������� ����������� ���� � �������������.
- `Assets/Scripts/Data/` � ������ ������ � �������� ������.
- `Assets/Scripts/Editor/` � editor-������� � ���������� �������/��������.
- `Assets/Scripts/Runtime/Testing/` � ����������������� bootstrap-������� � �������� ������� �������.
- `Assets/Wave/` � ������� �������, ��������� ����, ��������� ����� � ����.
- `Assets/DataSO/` � ������� ������, ship/weapon SO, �������� �������, ������� ������� � ��������� data-assets.
- `Assets/Prefabs/` � ������� ������� ��������, ������, ���, VFX � UI.
- `Assets/Art/` � ��������, ������ � ������ ���-������ ��� ������.
- `Assets/Generated/` � ������������������� ��������� ��� ��������� assets, ������� �� ������ ����������� � ������ ���������.
- `Assets/Scenes/` � �������� �����: `MainMenuScene`, `GameScene`.
- `Assets/Scenes/TestScene.unity` � ����������������� ����� `GameScene` ��� �������� ������� �������/�������.
- `Assets/Resources/` � �������, ��������� ����� `Resources.Load`.
- `Assets/Settings/` � �������/��������� ����� � ������-���������.
- `Assets/TextMesh Pro/` � ���������� TMP-������� � �������.
- `Assets/RockingProjects/` � ���������/����-�������, ������� URP-��������� � �������.

## ������� ������ � �������
- `CombatService`, `PoolService`, `DamageContracts`, `SpaceCombatContracts` � ��������� ����� ���.
- `EnemySpawner`, `TimelineSpawnController`, `WaveTimelineSO` � ����� � �����.
- `PlayerShip`, `PlayerShipController`, `PlayerMovementService`, `PlayerProgressionController`, `PlayerStats` � ����� � ����������.
- `EncounterFlowController`, `RunManager`, `RunMapDirector`, `SectorMapController`, `RunRewardController` � ������ ������ � �����.
- `CombatHudPresenter`, `CombatLogPresenter`, `PauseMenuPresenter`, `StartMenuPresenter`, `RewardChoicePresenter` � UI-����������.
- `CombatCameraController`, `MinimapController`, `BackgroundController`, `ShipThrusterEffect`, `ShipShieldVisual` � ���������� �����������.
- Editor-������� ����� `ShipDataSOEditor`, `EnemyBasePrefabBuilder`, `EquipmentUiSceneBuilder` � ��������� � �������� ���������.

## ������������ ����������
- Unity Input System (`Assets/InputSystem_Actions.inputactions`).
- TextMesh Pro.
- URP / Universal Render Pipeline.
- ScriptableObject ��� �������� ������ ������.
- `Resources`-������ ��� ����� �������.
- ���� ��������: ���� `PoolService`, ������ ����������� �������, ��������, ����������������.
- ������������� ����������� ���������/������� TMP � URP-������.
- DOTween � Addressables � ��������� �� ����� �� ������ ������, ����� ������ ���.

## ������ �������� / �����
- ������� ����� domain-specific �������� � `Combat` � `Encounters` �������� ���� ��������� ����� ���������.
- ���� �������� runtime, editor � data-�������� � ����� `Assets/Scripts` ������, ����� �� ������ editor-����������� � runtime.
- TMP � ��������� ������� ������ `Assets/TextMesh Pro/` ����� �������� �����, ���� �� ������������ �������.
- ����� ������� ����� � `Resources`, ������ ����� ������� �� �������� � ����������� runtime-load ������������.
- `Assets/Content/FactoryGenerated` ��������� �� �������������, �������� ��������� ��� ����������� � ��������� ���������.

## ������� �����
- ������� �����: ������� ������ ������� �� �������� ���������, ������ ������ ��������� � ��������� ������ ������� ������������ �����, ������� � �������.
- ��������� ���: ��������� `Assets/Scripts/` �� �����, ������ ����������������� ������ � �������������� �����, ����� ������� ��������� ��.

- ������� ������� ���: ������������ `SpaceCombatSceneController`.
- ��� �������� `CombatSceneReferences` ��� ������ ��������� �������� ������, ����, HUD � shared graphics.
- UI ������ ����������� � �������-��������� �����: `CombatSceneUiBinder` ��������� `CombatLog`, `GateHint`, `ModulePanel`, `VirtualJoystick` � ��������� ����� ��� ������ ��������� UI.
- Cleanup � player setup ��� �������� � `CombatSceneCleanupService` � `CombatScenePlayerSetupService`.
- UI/flow ������ ������ �������� � partial-���� `SpaceCombatSceneController_UI.cs`, ����� ���� ��� �������� � �������� UI �� ������������ ������ ��������� �����������.
- ��������� ������� ���������� ����: `RefreshStartMenuPresenter()` ����� ��������� `StartMenuPresenter.Refresh(...)`, � �� �������� ���������� �����, ����� ����� ������� � ������ ������������������ � `selectedShipIndex`.
- ������� ������� ������� ������: `v0.5.1-startmenu-refresh-fix`.
- ��������� ���������: ��������� ��������� ���� �� �����, ����� ���������� � `enemy/base spawning`.
- ������ ������������ ����������� � ����� ������� EVE-�������� �����: ��������� ������� ������ � ������ ����� � `EquipmentUIController`, ����� ������� ��������� ����������.
- ������ ������ �� ������������ ��� �������� ����� ���������: `StartRun(false)` ��������� ��������� `PlayerModuleController`, ����� ������� ������ ��� ������ ������.
- ������� ������� ������� ������: `v0.6-equipment-panel-persistence`.
- ��������� ���������: ��������� ������ ������ � ���������� on/off ��������� ������� �� �������� � ����� ������.
- ��� �������� ��������� ������� ������/����� ������ �������������� `Time.timeScale`, ����� ����, ����� � ������ ������ ������� �� ���������� �������� �� ����� ������ ���������/�������.
- ������� ������� ������� ������: `v0.6.1-modal-freeze-fix`.
- ��������� ���������: ���������, ��� ��� ������ ���������/������/������� ��� ������� ���������������, � ��� ����� �������� ���������� `Time.timeScale` ������������ � `1`.
- ������ ��� ������ ����� ������������� � ��������������� ����� ������, ����� ��������� ����� �� HUD; ��� ��������� ���� ������� ������ ������, ��� ��� � ��� ����������.
- ������� ������� ������� ������: `v0.6.7-ui-scene-lock`.
- ��������� ���������: ��������� � �����, ��� ������ ������� ����������� � ������, � �� ������ � �������, � ��� collapse/expand �� ������ �������.
- ����������� Play Mode-������ ����� MCP ������ ����������: ���� ������� � Unity-������������ �� ���������, ������� �������� ���������� ������, ��������� � ��������.
- � ������� ��� ����� ������� �����: �������������� ��� `Engine VFX Prefab` � `ShipDataSO` � �������������� SRP Batcher �� `ShieldHit_SG`.
- ������ websocket-MCP �� `8090` ��������: � `ProjectSettings/McpUnitySettings.json` ��������� `AutoStartServer = false`, � ������ ��� ���������� �� Unity, ����� �� ������ HTTP-MCP �� `8081`.
- ������� MCP-����� ������ `unityMCP` ����� HTTP `http://127.0.0.1:8081/mcp`; �� �������� �� ������� � ��� ������ � �����/������� ����� `mcp__unityMCP`.
- ������ websocket-MCP �� `8090` �������� �������, ����� �� ������ ������� `Port 8090 is already in use` � �������.
- ��������� ��� �� ��������������: ������������ `mcp__unityMCP` ��� �������� ����� � �� ������������ � legacy websocket-������ ��� ��������� �������������.
- ������ overview ������ ���������� �� ������ ������, �� � ���� �������: `CombatHudPresenter` �������� ����� ������ �����, ��������� �� ��������� � ����� �������� ���� �� ������.
- ������� ���� �� ���� � overview ������ �������� ���������� � standoff-��������� ������ ����� `TargetingController` � `UpdatePlayerTargetAssist`, ��� ���� ������ ���� �� ���� ��� �������� ���� �����.
- ������ ��� ������� ��������� ��������� � ���������� ��� �������, � ����� ���� ����� overview ���������� ������ `Target locked`-������� � ���.
- ������� ����� `SpaceCombatSceneController.cs` �� ���������� ������ ����������� �� 3328 �����, �� ���� �� ��� ������� ������� � ��� ������������ ������������.
- ��������� ���������: ��������� � ����� ����� �����, ������� ���� � ����������, ����� ���������� � `enemy/base spawning`.
- ���� authored HUD �� �������� `CombatLog`, ������ ������� ������ �������� fallback-������� �������������, ����� ��� �� ������� �� �����.
- � ����������� � manual target ��������� ��������� ���������: standoff ������ ������ �� ����� ��������� ���������, � � �������, ����� ������� �� �������� �������� � ����.
- ��������� ���������: ��������� � �����, ��� ������ ���� ������� � ��� ������� ���������� ����� ���������� ��������� �� ����.
- ������ ��� ������ �������� � ��������� ������� `CombatLog`: `CombatLogPresenter` ����� �� ������, � `SpaceCombatSceneController` ������� ���� ��� � ����� � ������ ����� ������ �������� ��������� �� �����������.
- �������� ������ ��������� ������ ����: `WeaponInstance.CanFireAt(...)` ������� ���������� � `targetRadius`, � `CombatService` ������� ������ ������� ���� �� `TargetingController`.
- ��������� ���������: ���������, ��� ������ �������� �������� ������ ��� ������� ���� ����, � �� ������ ��� ��������� � �����.
- ����� ������ ��� �� ��������� ������ ���� ��� ��������, `CombatService` ������ ����� � ��� ���� ������� ��������� ��������, � ��������� �������� ��������� ������ ������ ��� �������� ���������.
- ��������� ���������: ��������� � �����, ��� � ������� ����� ��������, ��������� � ����������� ��� ������ �������.
- ������ ��� ������������� ������������ ��� ��������, ����� �� ���������� ������ ��������� ��-�� ������������ collapsed-���������.
- ���� ����� ������� ������� �������: ��������� `Debug.Log`-���� ��������, � ������ ������ ������ �� ����� ������ �� ������ �������.
- Overview ������ ������ ���� ���� ����� � �������� ������� ����/������ ��� ��������� selectable-��������.
- ��������� ���������: ��������� � �����, ��� ������ �����, � ������� ���� �� ������� ���� � ������� ������������� ���� � ���.
- �������� `ModulePanel`, `EquipmentPanel` � `CombatLog` ������ ��������� ��������� HUD: ��� ������ �� ������������ � �� ����������� �� �� runtime-������� ��� ������.
- ������ ����-�������� `EquipmentPanel` � `ModulePanel`, ����� ������� � �������, ������������ ������� �� �����, ����������� ��� ��������.
- `EquipmentUIController` ������ �� ����������� ��������� ������ � `OnEnable`; �� ���������� �������� `EquipmentPanel` �� �������� `WeaponsRow` / `ModulesRow` � ��������� ��� transform �� ������� ��������.
- `EquipmentUIController` ������ �� ��������� responsive-pass ��� ���������� `EquipmentPanel`, ����� �� ������ ������� ����� � ������ �� ������.
- `CombatLogPresenter` ������ ���� expanded-height �� ��������� `CombatLog`, � �� �� ������ ���������, ����� ������ �� ����� ������ ��� �������.
- `InspectorUI` ������ ������ �������� `CanvasScaler.referenceResolution` ��� runtime-��������������� ��� authored HUD; � Play Mode HUD ������� �� �������� `0.510506`, � `EquipmentPanel` / `ModulePanel` ������ �� ������ ��� ������.
- `ModulePanel` hotkeys now use plain digits without brackets, and TMP sizes were lowered so the scene-authored HUD stays compact.
- `EquipmentPanel` slots were reduced to `32x32`, keybind labels are hidden, and the prefab/runtime fallback now matches the compact EVE-like look.
- ������� ������� ������� ������: `v0.6.11-ui-equipment-compact`.
- ��������� ���������: ������� ��������� ������������� combat HUD � �����, ����� ������������ � `enemy/base spawning`.
- ������������ ����� ������� � ���������� ���� ����� ������� ��������� ��������� ��� ������.
- ��������� ������ ����� �� ������� �������: �������� AeXia ������ ������������� ������ ��������������� `TeleportTrailVfx`, ��������� ��� ����� � ����� ������� ��� �������� ������, ���������� `SCAN...` � ��������� `SectorScanPulseVfx`, � ����� �������� ����.
- ��������� ������ ������� ������� �� standoff, ���� ���� ������� ������� ������, ����� ��������� ����� � ���� ��������� ������.
- � ������� ��� ��������� ��� �������� ��������� ��������� ������� ����� `SpawnInitialSectorPatrols()`: ������� ������� �� `EnemyBaseLair.SpawnShipData`, ����������� ����� � ����� � ������� �� ������.
- ���������� �������� ���������� ����: `RaiderLair_Prefab` � `EnemyBasePrefabBuilder` ������ ���������� `Dron_L1_ShipData`, ��������� ���� ������� �� `E1_ShipData`.
- ��� ��-������ ������� ����������� strafe jitter, ����� ���� ��� �����; ����� �������� ��� ������ �����������.
- ������� ������� ������� ������: `v0.6.69-sector-autopilot-patrol-vfx.fix`.
- ��������� ���������: ��������� �������� ������� ����������� fog-of-war/scan reveal �� ���������, ������ ��� ������ ��������� ������ ������� ����-����� � �������� ������� ����������.
- ��������� oscillation ���������� ��� ��������� ���������: �������� ������ ������ �� ������������ ������ ���� ��-�� `inRange && inArc`, ���� ������� �� ��� ������� ������ � ������ ����.
- ��������� ��� ������� ������� ��������� ������ ����� �������� retreat-step �� ����, � �� ������� ������� � ������ standoff-�����; ��� ������ ������ ���� ����� �����.
- `PlayerShip.SuppressMovementRotation` ��������� � ������ ���������� ������� ��� �� ���� � �� ������������� ������ �� ����������� ������, ����� �������� � kite-�������� �� �������� ���� � ������.
- ������� ������� ������� ������: `v0.6.70-autopilot-kiting-fix.fix`.
- ��������� ����� ������������ ������� ������ ������ ����� `READY...` ����� ������� ��������, ����� ������� `scan -> attack` �� �������� ������.
- ��� ������� ���������� �������� `AutopilotMoveSpeedMultiplier`: ������ ���/����� ��� ���������, ������ � ���� ���������, ������� ����� �� ��������� ���� ��� ���������.
- � ���� ���������� ��������� ��������� ������ �� ����� ��������� �� �����: �������� �������� ������� maneuver point, ����� ������� ������ ������������, �������� ��� �� ����.
- �������� stuck-guard ����������: ���� �������� move-������� ����� �� ������� ������� ������ �������, ������� ������������ � ���������������, ����� �� �������� ����� ���/��������.
- ������ ������ material allocations � `SectorScanPulseVfx` � `TeleportTrailVfx`; scan-���� ������ �� 64 ���������, ��������� ������ shared runtime.
- ����������� strafe jitter ��� ��-������ ������, ����� ������ ������ ���� ��������; ����� ��-�������� ����� ��� ������ �����������.
- ������� ������� ������� ������: `v0.6.71-autopilot-maneuver-fps-fix.fix`.
- ��������� ��������� ����� ����������: ���� ������� ����, �� ����� ���� ����� ����, ��������� ������������� �� ����� � �� ���������� ����������� ������� ����.
- ��������� ������ �� �������� manual/double-click auto-approach ��� ������ ������ ���� �� overview, ������� ������ ����� ����������� ������ �� ����� ������������ ������.
- �������� ������� ������ ������� ���������� ����� `AutopilotMoveSpeedMultiplier` � � `desiredVelocity`, � � `maxSpeed` ����������� ��������; ������� ��������� ������ ����� ������ �� `0.34`.
- �������� ���������� sway/pitch ��� `BodyRenderer` ������ � ��-������: ����������� ������� ��������� ������� �������, ����� ������������� ��������� �����������; ����� �������� ��� sway.
- ������� ������� ������� ������: `v0.6.72-autopilot-retarget-sway-fix.fix`.
- `EquipmentPanel` ������ �� �������������� ����� `localScale`: ������� ����� ������� � `1`, � `sizeDelta` ������� � �������� �������, ����� ����� ��������� � ���������.
- �� `EquipmentPanel` ������� `VerticalLayoutGroup`, � `ContentSizeFitter` ��������, ����� ������ ��������������� ��� ������ ���� ��� ��������������� ��� ������.
- ������� ������� ������� ������: `v0.6.12-ui-equipment-frame-fix`.
- ��������� ���������: ��������� ��������� `EquipmentPanel` � ����� � ������ ����� ������������ � `enemy/base spawning`.
- `CombatHudPresenter` ������ ������ overview �� ����� �����: ������� ���� �����, ����� �������, ������ ��������� �����; ��������� ������ ������� ����� ����������.
- ������� ���� `AlliedRepairBase` �������� ������� `ShipDurabilityState`, ����� � ����� ���� ���������� � overview � �� �������� ���� � ������/�����/��������.
- ������� ���� �� overview ������ ���� ������������ ������� ���� ����� ��������� `TrySelectFromOverview(AlliedRepairBase, ...)`, � ������ ������� ������� ���������-����� ��� ����������.
- ������� ������� ������� ������: `v0.6.13-combat-overview-ally-targeting`.
- ��������� ���������: ��������� � Play Mode ����� ������� ���� � �������, ����� ���������� � `enemy/base spawning`.
- ��������� �������������� �������� `CS0136` � `CombatHudPresenter`: ��������� �������� ��� ������� ���� ������������� � `alliedShieldPercent`, `alliedArmorPercent`, `alliedHullPercent`.
- �������� Unity console ����� MCP ����� ������� � �������, ������� runtime-������������� ������� �� ������� ���������.
- ������� ������� ������� ������: `v0.6.13-combat-overview-ally-targeting.fix`.
- World-���� ������ ���� ������������ double-click: `SpaceCombatSceneController` ������� ������ ������� � `TargetingController`, � ��� ����� �������� �� ������ ������, �� � enemy bases, allied bases � ������.
- `CombatHudPresenter` ������ ��������� ������� �������� ��� � `������`, ����� ������ �� �������� �� ������.
- ��� ����� overview ������� `TextOverflowModes.Ellipsis` � �������� wrap, ����� ����� �� ����������� �� ������� UI.
- ������� ������� ������� ������: `v0.6.14-combat-targeting-world-doubleclick.fix`.
- ����� � ������� �����: ���������� ������� �������� ������, ������ ���������� � �����������, ������ ��� ��������� ��������� ������ ��������� � double-click.
- ������� ������� ������� ������: `v0.6.41-spacecombat-progression-curve.fix`.
- ��������� ���������: ������ ��������� ��������� ������ �� ���� ���� ���������� �����, ��� ����� ������ � ��������.
- ��������� ������ �� ������ ����������� ������ ����������: ��� ������������ ������ ������ ������������ ��� ��������, � `PlayerMovementService` ������� ����� `ResetState()`.
- �� level-up ������ ����������������� ������ `Hull`; `Shield` � `Armor` ������ �� ����������� �������������.
- ���������� �������� �������� �������� �� ������������� UI-��������� (`Selectable`), ����� ������������ ������ �� ������ ���������� �� ���� �����.
- ������� ������� ������� ������: `v0.6.38-spacecombat-progression-curve.fix`.
- `�����` ������ ��������� ��������� ����� ����� double-click �� ������, � ������ � overview ������ �� ���������� ��� ���� ��� ������.
- ������� ������� ������� ������: `v0.6.39-spacecombat-progression-curve.fix`.
- ��� ������� ��� � ������� �������� ����������� ���� ����������, ����� ������� �� ������ �� ���� ���������� ������ � �� ������� �� �����.
- � ������ �������� ��������� ����� `Shield/Armor/Hull` ������ ���� ����� `PlayerStats.UpdatePassiveRecovery()`.
- Double-click �� ������� �������� ������ ����� ������ ������ �������� � �������� �����, ����� �� �������� �� ����������� ���� �����������.
- ����� ������� ������� ��������� �������� �������� �������� ����� ������� ��������� ���� ��� ����.
- ����� ������ ������ ��� ����: `Shield` � `Armor` ����������������� �������, ��� `Hull`.
- ������� ������� ������� ������: `v0.6.41-spacecombat-progression-curve.fix`.
- ��������� ���������: ��������� � �����, ��� double-click �� ������� ���� � ������� ������� ������� �������, � ��������� ����� ������� �� ��������� ����� �� ���� �����.
- �������� ������� ������ �����: ���� ���� �� ������� �� ����� ��� � `������` ������ �������� ����, ������� ���� �������� ���������.
- ��� ������ � ��������� ��� ��������� ������ ��������� ��������� ������; ��� ������� ��� � ������� ��������� ��� � ���� ������� ����� ��������.
- `SpaceCombatSceneController` ������ �� ���������� ������ ���� `enableAutoApproachToManualTarget`, ����� ��������� ���� �� �������� ��������.
- `SpaceCombatSceneController` ������ ������������� �������������� �������� `PlayerShip` ����� `TargetingController`, `MoveCommandVisualController`, `MinimapController`, `BackgroundController`, `CombatCameraController`, `PlayerModuleController` � `PlayerProgressionController`, ����� ����� ����� ������� � ��������� �� ���������� ������� ������.
- ������� ���� �� ������ ���� ������ �� ������ �������� ������� �� ���������, �� � ������������� ������ � ������� ���� ���� ��� ����������� ������� `enableHullAutoAim`; ��� ��������� ��������, ����� ���� ��� � �������, �� ��� ���� ����.
- �������� ����� �������� `unityMCP`: `SpaceCombatSceneController` ��� C# ������; � ������� Unity ����� ������ ������� ������ warning `MCP-FOR-UNITY [WebSocket] Unexpected receive error: WebSocket is not initialised`.
- ������� ������� ������� ������: `v0.6.16-combat-doubleclick-pursuit.fix`.
- ��������� ����������� ����� ������� ��������� � `.cursor/rules/project_tree.mdc`: ������ �������� �����, ������, �������� �������� � �������� ������������ ��� Combat/Player/Encounters/Visuals/Bootstrap.
- ������� ������� bootstrap/scene-wiring � `SpaceCombatSceneController_Bootstrap.cs` ��������� ���������: partial-������� ������� ����������, ������� ������ ������� ������� � `SpaceCombatSceneController.cs`.
- ������� ����� `SpaceCombatSceneController.cs` ����� ��������������: 3479 �����.
- ������� ������� ������� ������: `v0.6.19-spacecombat-bootstrap-restore`.
- ��������� ���������: ����� ������ ���������� ����� ���������, ������ ���������� ������������ �������, ��� ���������� partial bootstrap.
- MCP ��� Unity �������� ��� ����������� ���� ������� Unity: `ProjectSettings/McpUnitySettings.json` ��������� �� ���������� ��������, ������ ��� HTTP Local ��� ��� �������� � ������� ����� UI.
- ������� ������ MCP: ����� ������� ����� �������� Unity-�������, ������ ���������� �� project settings �� �����.
- ����� ����������� ����������, ��� `ProjectSettings/McpUnitySettings.json` ��� �������� � ������� ����� `8090`; �� �������� �� `8081`, � `AutoStartServer` �������, ����� ���� ���������� ������ � Unity Editor.
- ������� ������ MCP-��������������: �����������, ��� Unity ����� ������������ ������� � `mcpforunity://instances` �������� ���������� `instance_count: 0`.
- ��������� ��������� ���� ���������� ��� ������� �������: `ModuleInventoryPanelController` ������ runtime overlay, ���������� `Installed` � `Inventory`, ��������� ����������� � ������� ������, � `SpaceCombatSceneController` ������� API ��� ������ � ��������� �������.
- ���� ���������� ����������� ������� `LOADOUT` � ������� �������� `I`; ��� �������� ��� �������� �� ����� ����� `Time.timeScale = 0`.
- ������� ������� ������ ����� ���������� ����: `v0.6.43-equipment-menu`.
- ���� ���������� ��������� ��� ����� ������������: ����� ����� ���������� ����� �������, ����� - ��������� ����, ����� - �������������� �������, ������� - ��������� �������.
- ������ ���������� �� ��������, �������� ������ ���������� � ���������� �������� ����.
- ������� ������� ������ ����� �������� layout: `v0.6.44-equipment-menu-layout`.
- ���� ���������� ���������� ��� ���: `ModuleInventoryPanelController` ������ ���� `shipIcon` �� `ShipDataSO`, ���������� ��������� ship portrait, ������� �������������� ������� � ����� ����� � ������ ������/��������� ��� �������� �� ���������.
- ��������� ���� � ������ layout: � ����� ������ ������ ���� ����� ������� �����, ����� installed modules � inventory �� ������������ � ������ ����.
- ������� ������� ������ ����� ����������� �����������: `v0.6.45-equipment-menu-layout.fix`.
- ��������� ���������: ��������� ���� � Play Mode, ���������, ��� ������ ������� � ������� �����, ����� ��� ������������� ��������� ������� ������.
- ����� ������ ������ �������� �� ������������� �������: installed ������ �� `ship.moduleSlotCount`, inventory �������� � ������� ������ �����, ����� ������ ���� ������������� � �� ��������� ������.
- `ContentSizeFitter` �� runtime grid ��������, ����� ������ �� ������������ � �� ������ ���������� ���� ������.
- ������� ������� ������ ����� ������ �����: `v0.6.46-equipment-menu-layout.fix`.
- ��������� ���������: ��������� ���������, ��� ������ ����� ������� ����� � �����������, � ����� ��� ������������� ������ ������� spacing/�������.
- ���� ���������� ���������� � �������� ��������: � `InspectorUI` ������ ��������� `EquipmentMenu` � `Panel`, `ShipFrame`, `ModulesFrame`, `StatsFrame`, `InventoryFrame`, `Hint` � ������� ������ `Content`.
- `ModuleInventoryPanelController` ������ ������� ��������� �� ������������ �������� `EquipmentMenu`, � runtime-��������� ������� ������ ��� fallback.
- ����� `GameScene.unity` ��������� ����� ������ �������� ������.
- ������� ������� ������ ����� �������� � �����: `v0.6.47-equipment-menu-scene-authored.fix`.
- ��������� ���������: � ��������� ������ ��������� ��������� ����� � �����, ���� �����������, ��� ��� ������ � runtime-����������.
- ��������� �����: `EquipmentMenu` �������� �������� � `GameScene`, ������ ��� full-screen authored UI ��� ����� ����� � ����.
- ��������� ��� ����� ��������������: �������� `EquipmentMenu` ������ ����� �������� ��������/������ `Panel` � `Dimmer`, ����� �� ����������� ���� ����� ����� ��������.
- `EquipmentMenu` ����� �������� � �����: `ShipFrame` � `ModulesFrame` �������� ���� � �����, ��������� �������� �� ���������� ����� ��� ������ `Empty`.
- ��������� 3 ����� ��������� ����� � `ModulesFrame`, ����� ���� ���� ���������� �������� ������ �������.
- ������� ������� ������ ����� ������ ��������� ������: `v0.6.48-equipment-menu-weapons-slots.fix`.
- ��������� ���������: ��������� �������� ������/�������� ��������� ������ � ���� 3 ������ � ��� ������������� ��� ������� spacing �����.
- ������ ������ �������� �� ����� ������ �������� �������� `EquipmentMenu` � `InspectorUI`; ������ ������ ������������� � `EquipmentMenu_OLD` � ���������.
- ����� ������ `EquipmentMenu` ������� �������������: ��������� ����� `ShipFrame`, `WeaponsFrame`, `StatsFrame`, `InventoryFrame`, 3 ��������� ����� � ���������� ����� ��������� ��� `Empty`.
- ����� `GameScene.unity` ��������� ����� �������� ����� ������.
- ������� ������� ������ ����� ������ ������ ������: `v0.6.49-equipment-menu-v2.fix`.
- ��������� ���������: ���� �����, ��������� �������� ������ ��������� ������ � ��������� ������ � ��������� ����������� � Play Mode.
- ������� ������ ������������� ����������������� � �����: ����� ������������ ����� �� ������, `Hint` ������ ��������������, ��������� � ����� ���������.
- ����� ��������� � ��������� ����� ��������� �����������, ����� �� ����� ���� ������������� ������� � ����� ��� `Empty`.
- ������� ������� ������ ����� ��������� ���������: `v0.6.50-equipment-menu-reformat.fix`.
- ��������� ���������: ��� ������������� ��������� ������ �������� ��������� ������ � 3 ��������� ����� � ����� ��� ������ ����� ��������� spacing.
- ��������� �������� `EquipmentMenu*` ������� �� `GameScene`: � `InspectorUI` �������� ���� ������ �������� `EquipmentMenu`, ����������� �� ���������, ����� ������ �� ����������� ����.
- `ModuleInventoryPanelController` ������ ������������� � �������� �������� `Panel/ShipFrame/WeaponsFrame/ModulesFrame/StatsFrame/InventoryFrame`, ��������� ��������� ����� �� `InstalledWeapons`, ������ �� `InstalledModules`, ��������� ������� �� 30 ���������� ����� � ������� ����� `Empty` � ������ ������.
- � �������� �������� ������� ������� ������������� ������: 3 `WeaponSlot`, 3 `ModuleSlot` � 30 `InventorySlot` � ��������� `Icon`/`Label`, ����� ������ ����� ���� ������� ������ ��� runtime-��������� ������ ���������.
- ��������/�������� ���� �������� ����� ������������ `LOADOUT`, `I`, `Esc` � ������ `CloseButton`; ��� �������� ��� �������� �� �����, ��� �������� `Time.timeScale` ������������ � `1`.
- ��������� ����� `Canvas` ��� ������, ����� `ModuleInventoryPanelController` ����������� �� `SpaceCombatSceneController`, � `InspectorUI` ����� ����� � ��������: ������ ���� fallback �� ������������ ��� ����� Canvas � �����.
- ������� ������� ������ ����� ������ ���������� ����: `v0.6.51-equipment-menu-clean.fix`.
- ��������� ���������: ��������� ���� � Play Mode ��������� � ��� ������������� ������ ����� ��������� �������/spacing ��� � �������� ��������.
- ���������� ������ ������ ��� `Hull = 0`: `UpdatePlayer()` ������ ��������� `IsAlive()` �� ���������� �������������� � ����� ��������� ��� � `GameOver`, � `PlayerStats.UpdatePassiveRecovery()` ������ �� ������������ ������ �������.
- ������� ���� ���� � ������� �����: ���� ��������� � `UpdateCombat()` ����� `UpdatePlayer()`, � �� ��������� ����� ����� ������� ������� ������� `Hull` ���� ���� �� �������� ������.
- ������� ������� ������ ����� ����� ������ ������: `v0.6.52-player-death-fix`.
- ��������� ���������: ������� ��������� � Play Mode, ��� ��� �������� ������� ����� ����� ������ � `Game Over` � ������ �� ����������� �������.
- ��������� �������-���� ����������: `StartRun()` ������ ���������� ����� `suppressPointerMovementUntilRelease`, � ���� ��������� ��� �������, ����� ���������� ������ ������� ������ �������� ������ ������, ������� retarget delay � ����� �������� ����� ���� ��� ����� ������ �������.
- ��������� leak ������ �� ��������� UI: `RewardChoice`, `EncounterChoice`, `NonCombat`, `PerkSelection` � `GameOver` ������ �������� pointer ��� consumed ����� `suppressPointerMovementUntilRelease`, � `IsPointerOverAnyUi()` ��������� �� ������ `Selectable`, �� � ����� `Graphic` � `raycastTarget`, ������� dimmer/background ��������� �������.
- ������� ������� ������ ����� ����� ���������� � UI-�����: `v0.6.53-autopilot-ui-input-fix`.
- ��������� ���������: ��������� � Play Mode ��� �������� ������: `������ -> Retry -> AUTO ON`, � `���� �� perk/reward button` ��� ������� move-command ����� ���������� ������ ����.
- ���� ������� �������� �����: ����� `IsGameplayHudBlocked()` ������ �� ������������� `PauseButton` ������ `pauseMenuPresenter.IsHudButtonClicked(...)`, ������� ������������� pause-���� ����� ����������� ������ �� ������.
- ������ `Retry`/����� run ������ ������������� �������� � `AUTO OFF` ����� `SetAutoPilotEnabled(false)` ������ `StartRun(resetRunState: true)`, ����� ��������� �� ������� ����� ������ � �� ������� ������ ���������� � ������ �������.
- ������� ������� ������ ����� rollback-fix ���������� � �����: `v0.6.54-autopilot-pause-regression-fix`.
- ��������� ���������: ������� ��������� ��� �������� ������: `PauseButton`, `AUTO OFF ����� Retry`, `������ ���������� ����� ������� ��� ����������������� �����������`.
- ������������� ���������� ����� �� �������: �� `IsPointerOverAnyUi()` ������ ������� ������� ���������� �� ������ `Graphic.raycastTarget`, ������ ��� ��� ������� ���� ���� UI� ����� ������ � ������ world-click/move.
- ��������� ������ ���������� ����������� ���� ���������� early-return ������� (`RewardChoice`, `EncounterChoice`, `NonCombat`, `PerkSelection`, `GameOver`), ������� ������� ����� �������� �� ��������� ������� ������ leak �������.
- ������� ������� ������ ����� �������� �������� world-input: `v0.6.55-mouse-input-restore.fix`.
- ��������� ���������: ������ ��������� ������ �������� ������: `���� �� �������`, `���� �� perk/reward`, `PauseButton`, `Retry -> AUTO OFF`.
- ������������� ���� ������ �����: � ����� `GameScene` ����� ������ `InspectorUI/PauseMenu` � `Dimmer`, `Panel` � �������� `pause_resume`, `pause_settings`, `pause_menu`, `pause_exit`; `PauseButton` ������ �� ������ ���� � ����� �� �������.
- ��� authored HUD �������� �������� fallback: ���� `PauseButton` ����, � `PauseMenu` � ����� �����������, `PauseMenuPresenter` ������ ����� ��������� runtime-���� ��� ���������� ��������� `HasMenu`.
- ������� ������� ������ ����� �������������� pause menu: `v0.6.56-pause-menu-restore.fix`.
- ��������� ���������: ������� ��������� �������� `PauseButton -> ���� ����� ����������� -> Continue ��������� ���� � ������� �����`.
- �������� ��������� UI/sprite helper-������ � `SpaceCombatSceneController_VisualHelpers.cs`; �������� `SpaceCombatSceneController.cs` �������� �� 3440 ����� � ����� ������������� ��� ������.
- ������� ������� ������� ������: `v0.6.20-spacecombat-visual-helpers-split`.
- ��������� ���������: ������� ������ ��������� ����������� �����, ������� �������� bootstrap-split.
- ������� �������� AoE-���� �� �������: `WeaponDataSO` ������� `missileExplosionRadius` � `missileExplosionEdgeDamageMultiplier`, � `ProjectileBehaviour` ������ ������� splash damage ����� � ������� ������.
- ��� ������ �������� ������� runtime-VFX: ����� ����-����� `MissileExplosionVfx`, ������� ����������� � ������ ���.
- `Missile.asset` � `Base_Pirate_Missile_360.asset` �������� ������� �������� ������� ������, ����� AoE ������� ��������� � ����.
- ������� ������� ������� ������: `v0.6.21-missile-aoe-explosion`.
- ��������� ���������: �������������� �������� ����� � Play Mode � ��� ������������� ���������� ������/���� ����� � ������ VFX.
- ��� �������� ������ ������� ��������� ���������� ������: `EnemyBasePrefabBuilder` ������ ��������� ��������� ������� `visualPrefab`, � `BaseDefenseBattery` ������ �� ���������� ���������� ������� ������ ����.
- ����� ������ ���� ����������� ������� ������� `PirateLair_Prefab`, `RaiderLair_Prefab` � `AlliedRepairBase_Prefab`, ����� ��������� ��������� ������ � ����������� ���������� �� ������ �������.
- ������� ������� ������� ������: `v0.6.22-pirate-base-weapon-visual-fix`.
- ��������� ���������: ��������� ��������� ��������� ���� � ����� �, ���� �����������, ���������� ���������� `WeaponVisualInstance` ������ ������ ��� ����� ������.
- ��������� ���� ������ �� ������� ������� player-hull `AeXia_ShipData`: `PirateLair_Prefab` � `EnemyBasePrefabBuilder` ���������� �� `E1_ShipData`, ����� ����� �� ��������� ��� ������� ������ � �� ����� ���������� �����.
- ���� ������ ����� �������� �� ������: � `EnemySpawner` �������� `EnemyDamageCurveMultiplier = 0.7f`, � �� ������ ������ � �� `WeaponDamageMultiplier`, � �� ������� `enemyDamage`.
- ������� ������� ������� ������: `v0.6.23-enemy-ship-balance`.
- ��������� ���������: ��������� � �����, ��� ��������� ����� ������ ������ � �� ������� ������ ������� ������, ����� ���� ��� ������������� ���������� ��� ������ ������� ���� ��������� ������� �����.
- `SpaceCombatSceneController` ����� ��������� ��������: ��������� ������ ��������� �������� � ���������� �������� �������� �������� � `SpaceCombatSceneController_ShipCatalog.cs`, �������� ���� �������� �� 3265 ����� � ����� ������������� ��� ������.
- ����� ������� ������� ������: `v0.6.24-spacecombat-ship-catalog-split`.
- ��������� ���������: ���������� ������ `SpaceCombatSceneController` ������ ���������� ������������ �������, ��� �������� � �������� bootstrap-split.
- `BuildWorld` � `BuildGate` �������� � `SpaceCombatSceneController_WorldSetup.cs`; �������� ���� �������� �� 3212 ����� � ������������� ��� ������ ����� ������������ ��������.
- ����� ������� ������� ������: `v0.6.25-spacecombat-world-setup-split`.
- ��������� ���������: �������� ��������� ����������� ���� �������������, �� ������ ������ ��� � ������.
- `RefreshPlayerBindings`, `SpawnPlayer`, `SelectShip`, `GetInitialShipIndex`, `ApplyShipDefinition` � `PreparePlayerForNextEncounter` �������� � `SpaceCombatSceneController_PlayerSetup.cs`; �������� ���� �������� �� 3138 ����� � ����� ������������� ��� ������.
- ����� ������� ������� ������: `v0.6.26-spacecombat-player-setup-split`.
- ��������� ���������: ����������, ����� ��� ����������� ����� ����� ��������� ��������, �� ������ ������ ������ � ��������.
- ��� ������������ `PlayerSetup` Unity ����� �� ������ partial-���� � ��������� ������ `PlayerShip`-error; �������� ����� ����� ������������ partial ��� ����� ������ `SpaceCombatSceneController_PlayerSetupPart.cs` � `AssetDatabase.Refresh()`.
- ������� ������� ������� ������ ����� ����� �������: `v0.6.26-spacecombat-player-setup-split.fix`.
- ��������� ���������: ���������� ������� ���������� ������ ����� ��������, ��� ����� partial ��������� ������������� ��� ��������� ����.
- ���� `Ensure*`-������������� � �������� wiring ������� � `SpaceCombatSceneController_EnsureSetup.cs`; �������� ���� �������� �� 2462 �����, ������� Unity ������ �� ������ ����� ����������.
- ����� ������� ������� ������: `v0.6.27-spacecombat-ensure-setup-split`.
- ��������� ���������: �������� ��������� ����������� ���� �� `Update`/input ��� `Spawn/Reset` ��� ������� ������ ������.
- ��������� �����/cleanup ������� � `SpaceCombatSceneController_SectorSpawning.cs`: `SpawnEnemyFromTimeline`, `SpawnSectorBases`, `SpawnHomePortal`, `SpawnAlliedRepairBase`, cleanup � reset ���������� ��������� ������ ��������; �������� ���� �������� �� 2174 �����.
- ����� ������� ������� ������: `v0.6.28-spacecombat-sector-spawning-split`.
- ��������� ���������: ����� �������� ������� ���������� � `Update`/input ��� `StartRun`/reset, �� ������ ��� ���������� partial-�����.
- Runtime-���� � ���� �������� � `SpaceCombatSceneController_RuntimeLoop.cs`: `Update`, input-handling, target assist, HUD, pause/continue, reward/perk input, travel and visuals ������ �������� �� ��������� bootstrap-������.
- �������� `SpaceCombatSceneController.cs` ����� ����� ���� �������� �� 934 �����; � �� ������� ������ ������� bootstrap � `LogMessage`, ����� RuntimeLoop �������.
- ������� ������� ������� ������: `v0.6.29-spacecombat-runtime-loop-split`.
- ��������� ���������: ���������, ��� partial-������� ������ � Unity ����� refresh, � ����� ���������� ��������� ����������� ���� ����������.
- ��������� ��� ������ ������������ �������: `SpaceCombatSceneController_Lifecycle.cs` ����� lifecycle/settings/player-binding �����, `SpaceCombatSceneController_VisualHelpers.cs` ����� sprite/weapon/editor helper��, � `SpaceCombatSceneController_UI.cs` ������� ����������� `CreateImage`/`CreateText`/`AddOutline`/`SetAnchoredRect`.
- �������� `SpaceCombatSceneController.cs` ������ ������ ������ ���� � `LogMessage`; ��� ������� runtime-����� ��� �������� � partial-�����.
- ������� ������� ������� ������: `v0.6.30-spacecombat-bootstrap-tail-split`.
- ��������� ���������: ������� �� ��������� bootstrap � ��������� ������� ����, ������� � ������� ���������� ������ � EVE-��������� �������� �������/��������.
- ������ � ���� ������������� FPS-������: verbose `[WeaponDebug]`-���� � `ProjectileBehaviour` � `ShipDamageReceiver` ��������� ����� `EnableWeaponDebugLogs = false`, ����� ������� � ��������� �� ������� Console � ���.
- ������� ������� ������� ������ ����� ����� �����: `v0.6.30-spacecombat-bootstrap-tail-split.fix`.
- ��������� ���������: ���� FPS �� ��� ���������, ��������� ���������� �������� projectile/���������� �������� � ����� ��� ���������� � ��������� ����������.
- ������ �������� ����������: �������� �������� `AutoPilotButton` � `InspectorUI`, �� �������� � ������ partial `SpaceCombatSceneController_AutoPilot.cs`, ������� ��������/��������� ����� � ��� �������� ���� �� ���������� `����� -> ���� -> ������`.
- ��������� � `RuntimeLoop` ������ ������������ ���� �������������, � ������ ���� � ����� ��� ������������� ������, � �� �������� ����� ��� ������.
- ������� ������� ������� ������: `v0.6.31-spacecombat-autopilot-mode`.
- ��������� ���������: �������������� ��������� � �����, ����� ��� ������������� ���������� ���������� ����� � ��������� ������� � �������.
- ��������� leak ������ UI � world input: `IsGameplayHudBlocked()` ������ ������ ����� `EventSystem` raycast �� �������� ������� � ��������� ���������� ��� ����� �� ����� �������� ������/������, ������� ��������� � upgrade menus.
- ������� ������� ������� ������: `v0.6.31-spacecombat-autopilot-mode.fix`.
- ��������� ���������: ������� ���������, ��� ����� �� UI ������ �� ������������� ������� � �� ������� ��� � ����� �������.
- ��������� ������ �������� ������ ������ ������� ��� ��������� (`Weapon`, `ShieldRep`, `ArmorRep`) � ���������� ��������� ������� �� ������ ����, ���� ���� ���� ����� �� ���� ����; ��� ������� ��������� �� ���� ���������� �������.
- ������� ������� ������� ������: `v0.6.32-spacecombat-autopilot-module-fix`.
- ��������� ���������: ��������� � Play Mode, ��� ��������� �� �������� �� ���� ����, � ����� ��� ��������� ������������� �� ������.
- ���������� ������ ����������� � `PlayerModuleController`: `SetModuleActive(...)` �������� � `internal`, ����� �� �������������� `internal`-��� `ModuleType` ������; ������� ����� ���������� ������ �� ����������.
- ������� ������� ������� ������: `v0.6.32-spacecombat-autopilot-module-fix.fix`.
- ��������� ���������: ���������� ������� �������� ���������� � ��������� �����.
- ������ ������ �������� `navigation-only` �����: � `TargetingController` �������� `TargetAllowsWeaponFire`, � `CombatService` ������ �� ��������, ���� ������ ������ ��� ������ �������� ����.
- ������� ������� ������� ������: `v0.6.33-spacecombat-portal-nofire`.
- ��������� ���������: ��������� � Play Mode, ��� �� ������� ������ �� ������ �����, �� ��������� � ���� �����������.
- ��������� ���������� `CombatUpdateContext`: �������� `TargetAllowsWeaponFire`, � `SpaceCombatSceneController_RuntimeLoop` ������ ����������� ��� �� `TargetingController`, ����� `CombatService` �������������� � ��������� �������� ������/������������� ����.
- ������� ������� ������� ������: `v0.6.33-spacecombat-portal-nofire.fix`.
- ��������� ���������: ����� ��������� ��������� �� ������� � Play Mode.
- ����� ��������/��������a ������ ��������� ������ �������������� ������ ������ ������� � ������������� ����, � ���������� ��� ������ �� ������ ����� � ����� ��������� �������: �������� ����-��� ����� ��� ����� ����� ����� ���������.
- ������� ������� ������� ������: `v0.6.34-spacecombat-postcombat-buffer`.
- ��������� ���������: ��������� � Play Mode, ��� ����� ������ ��������� ����� ��������, � ����� �������� ���� ���� �� ���� ���� �� �������� ������.
- ����� �������� ������ ������ ��������� ������ ��� ��������� ���� `postCombatPortalOpen`: ������ ������� �� �����, � ������� � ��������� ����� ���������� ������ ����� ������� � ����.
- ������� ������� ������� ������: `v0.6.35-spacecombat-postcombat-portal-open`.
- ��������� ���������: ��������� � Play Mode, ��� ����� clear ������ ������� ����� � �������� ��� ������, � �� �������� �����.
- ������ ���������� ������ ���������� �� �������: `ExperienceToNext` ������ ����� �� ������� + �������� ��������, core growth ��� ���������� ���� � ����/�����/�������, � level-up ������ ��������� �� offense/defense/utility � ������ `perk_armor` � `perk_hull`.
- ������� ������� ������� ������: `v0.6.36-spacecombat-progression-curve`.
- ��������� ���������: ��������� � Play Mode, ��� ���� ������ ��������� �������, �� ��� �� ���� ������� �����; ��� ������������� ���������� ������������, � �� �����������.
- ����� ���������� ������������ `SpaceCombatSceneController` ������������� ������������ ���������� ������: ������ �������, ����� �������� level-up ������, ���� ��������� ��� �������� ����������.
- ����� ���������� ������������ ������� �� ������� �����: ������� ������ ����� � �������, ����� ������ � �������.
- ����� ������� ���������� � �������� �� �������� �� ��������� �����������/��������� `SpaceCombatSceneController`, ����� �� ���������� ��������� ��� � ����� �����.
- ������� ������ ����� �������������� ����� � ���������� ��������� ��� ����: `v0.6.56-pause-menu-restore.fix`.
- ������ ������ `Assets/Content/Weapons/Missile/Missile.asset` ������� �����: ������� ���� ������ � `28` �� `32`, ��� ��������� ����� ��������� ���.
- �������� �������� loot-������ `Reactor`: `Assets/Resources/Modules/Reactor.asset` � ������� � `Assets/Content/Modules/Reactor/`, ������� `+250` � ������� � `+0.45` � �������� ����������� �������.
- `ModuleDataSO` ������� runtime-������ `capacitorFlatBonus` � `capacitorRechargeRateBonus`; `PlayerShipController.RefreshInstalledModuleBonuses()` �����������/������� �� ������� ��� ��������� ����������.
- ��� ����� ������ ������ ���� ������ ������ �������������� ������� `ModulePickup_Reactor`; pickup ��������� ������ � inventory ����� `AddModuleToInventory`, ����� ������ ����� ���������� ����� ���� ����������.
- ������� ������� ������� ������: `v0.6.57-reactor-loot-missile-balance.fix`.
- ��������� ���������: ������� ��������� � Play Mode �������� `����� ������� ����� -> ��������� Reactor -> ������� EquipmentMenu -> ���������� ������ -> ������� ���� MaxCapacitor/regen`, ����� �������� ��������������� ���� �� ����/�������.
- ���������� ������ inventory/equipment ��� �������: ��������� ������ ��������� ���� ��������� �� `OwnedModules` � `InstalledModules`, ������ ���������� ������ ������ � ���������, ������ ������ ���������� ��� � ���������.
- ��������� ������������� ������ ������ �� ����������� � `OwnedModules`, ������� ���� � ��� �� ������ ������ ��������� � ��������� ������ ����� ���� inventory-slot.
- `ModuleDataSO` ������� `ModuleRarity`; `Reactor` ������� ��� `Uncommon`, � `ModuleInventoryPanelController` ���������� editable tooltip � �������, ���������, ��������� � �������� ��� ��������� �� ������.
- � ����� `GameScene` �������� ������������� ������ `InspectorUI/EquipmentMenu/Panel/Tooltip`; runtime-��� ������ ��������� ��� ������� � ������������� ����� �� ������.
- ������� ������� ������� ������: `v0.6.58-module-inventory-tooltip.fix`.
- Level-up ��������� �� 4 �������� ������ ������ 3: �������� ������� �� ���� �������� flat-������� � �����, ����, �����, �������, �������, �����������, ��������� ������, ��������� �����, double-shot, AoE ����� � ��������.
- `PlayerStats` ������� ������������� combat-������: flat weapon damage, weapon range, pickup range, missile explosion radius � extra projectile count; `CombatService`, `WeaponInstance`, `ProjectileBehaviour` � pickup-������� ������� ��������� ��� ������ � ���.
- `PerkSelectionPresenter` ������������ 4 ����� � ������� `4`; ���� �������� `PerkPanel` ������, �������� ������ �������� �������������, � � `GameScene` �������� ������������� `PerkOption_3`.
- � `EquipmentMenu` ��������� ������������� ������ `TrashSlot`; drag/drop �� �� ���������� ������ �� ���������, ������������� ������ � ������������� ������.
- ������� ������� ������� ������: `v0.6.59-progression-inventory-upgrade.fix`.
- ����� �������� � ��������� ��� �������� � 2 ���� �� ������ `EnemyBaseLair`, ������� damage-trigger � continuous cycles.
- Timeline-����� ������ ��������� ���������� ��������� �������: �������� 5 ����� patrol-������, ��� ������ ������ ����� ��������� � ��������� � ����� ������ ��� ����� ������ � aggro-radius.
- ������������, ��������� ������ ����� external spawn, �� �������� patrol-��������� � ���������� ����� ��������� ������.
- ��� ���������� `E1_ShipData` �������� ����� ������� � 2 ���� ����� runtime-��������� `WeaponInstance.CooldownMultiplier`, ��� ��������� ������ asset ������.
- ������� ������� ������� ������: `v0.6.60-sector-patrol-spawn-balance.fix`.
- Backlog ����, ������� ����� ���������: ������� ���� � ���� ����/��������/���������/�������� ������; ������ �������; �������� ������; ������� � ���������; ������� �������; set-������ �������; ��������� ������/rare affixes; ����-����� � ��������� ����/������� ��� ���� ������.
- ��������� ����� ������ ���: `BaseDefenseBattery` ������ �� ������������ ��������� `WeaponMount` �� ���������, ����� ������ ���������� �� ����������� ������� ������; ��� ������������� ������� ����� �������� ������ `rotateWeaponMountsToTarget`.
- ������� ������� ������� ������: `v0.6.61-base-weapon-anchor.fix`.
- ����� ������ ��� �������� �� ����������� ��������: `WeaponMount`, `Muzzle` � `WeaponVisualInstance` �������� �� ��������� ��������, � `BaseDefenseBattery` ������ ������ rotation � `Muzzle` � visual.
- `rotateWeaponsToTarget` ������� �� ���������: ������ ��� �������������� � ������, �� ������� ����������� �������� �� �������� � runtime-�������� �� ���������������.
- ������� ������� ������� ������: `v0.6.63-base-weapon-fixed-rotation.fix`.
- ���������� ���������� ������� ���������� ������: `BaseDefenseBattery` ������ ��������� ��������� visual rotation offset ������� � ��������� `muzzle.rotation * offset`, ������� `Minigan505_WeaponVisual` � `localRotation z=90` ������ �� ������� ������ �� ����.
- �������� �� `PirateLair_Prefab`: `offsetAngle=90`, `muzzleAngleToTarget=0`, `muzzleMove=0`, `visualMove=0`.
- ������� ������� ������� ������: `v0.6.64-base-weapon-visual-offset.fix`.
- ������� ����������� ����������� ��������� ������ ������� ���������� � ���������� �����: `RailgunWeaponVisual` � �������� ����� ������ root-pivot � ��������� child `Body`, � ��������� `Minigan505_WeaponVisual` ������ ������� �� �����.
- ��� ��������� ���� ������ ��������� ������ `Assets/Content/Bases/Weapons/Base_Pirate_Minigan_WeaponVisual.prefab`: root rotation `0`, child `Body` rotation `90`, ��� � ����������� �������.
- `Base_Pirate_Missile_360.asset` ������ ��������� �� ����� base-only visual prefab, � � `PirateLair_Prefab` �������� 4 `WeaponVisualInstance` ��� `WeaponMount_*`; ����� `Minigan505_WeaponVisual` �� ��������.
- ��������: `visualRootRotZ=0`, `bodyRotZ=90`, `weaponVisual=Assets/Content/Bases/Weapons/Base_Pirate_Minigan_WeaponVisual.prefab`, `mounts=4`, `visuals=4`, `cleanPivotWithBody=4`.
- ������� ������� ������� ������: `v0.6.65-pirate-base-weapon-pivot.fix`.
- Reactor ������ ����� ������������� prefab-������ ���� `Assets/Content/Modules/Reactor/ModulePickup_Reactor.prefab`; `SpaceCombatSceneController` ������� ���� `guaranteedFirstKillModulePickupPrefab`, � �������� first-kill drop ���������� prefab, ���� �� ��������.
- `GameScene` ��������� � ����������� `ModulePickup_Reactor.prefab` � `SpaceCombatSceneController`, fallback runtime-�������� pickup �������� ��� ������������.
- `ModuleInventoryPanelController` �������� �� ������������ drag/drop: ������ �������� ������� �� ��������, weapon slots ��������� ������ ������, module slots ��������� ������ ������, inventory slots ��������� ������ ������, trash ���������� ������� ��������������� �������.
- ��������� �������� loadout: swap �������������� ������, swap ������������� �������, ������� �������������� ������ ������� � inventory slot, reorder ������� ������ inventory.
- `PlayerShipController.SwapInstalledWeapons(...)` ������������ runtime weapons, ���������� ������� � ��������� ������� ������ �� �������.
- ��������: `ModuleInventoryPanelController`, `SpaceCombatSceneController_Loadout`, `PlayerShipController`, `SpaceCombatSceneController_RuntimeLoop` ������������ ��� ������; Unity console ����� �������� ������ �� ����������.
- ������� ������� ������� ������: `v0.6.66-equipment-dragdrop-reactor-prefab.fix`.
- � `ModuleInventoryPanelController` �������� tooltip ��� ������������� ������: ������, ��������, fire mode, ����, cooldown, ���������, ������, ������ ������� � ������ ������ ��� �����.
- ��������� data-driven ������ ���������� ������������ ��������: `ShipAbilityType` � ���� `shipAbility`, `shipAbilityDisplayName`, `shipAbilityCooldown`, `shipAbilityCapacitorCost`, `shipAbilityRangeFactor`, `shipAbilitySafetyOffset` � `ShipDataSO`.
- `PlayerModuleController` ������ ��������� �������� HUD-������ ship ability ������ ������� module slots, ���� � ������� ������ �����������; cooldown ������������ ������ �� ������.
- ��� `AeXia_ShipData` ������� `TeleportBehindTarget`: ������� module slots ������� 3, �� HUD ������ 4 ������, ��� �������� `Teleport/ShipAbility/TeleportBehindTarget`.
- `SpaceCombatSceneController_ShipAbilities.cs` ��������� �������� �� ������� ������ ���� ��� ��������� ����� ����; ������� ���������� �� ����� �� `weapon range * factor + target radius + safety offset`, ����� ������ ������� ��������������� � ���� � ���������� ��������.
- �������� ����� MCP: `shipAbility=TeleportBehindTarget; moduleSlotCount=3; hudModules=4; fourth=Teleport/ShipAbility/TeleportBehindTarget; cooldown=14; cap=120`; Unity console ��� compile errors, ����� ������� MCP websocket ����.
- ������� ������� ������� ������: `v0.6.67-weapon-tooltip-aexia-teleport.fix`.
- Cooldown ��������� AeXia �������� �� 5 ������ � `AeXia_ShipData.asset`; runtime-��������: `assetCooldown=5`, `moduleCooldown=5`.
- HUD-������ ������� �������� runtime cooldown overlay: `CooldownOverlay` radial fill � `CooldownText` ��������� ������������� � `PlayerModuleController.BindModuleSlots()`, ��� ������ ������ �����.
- `CombatHudPresenter.UpdateModuleVisual()` ������ ���������� ����������/���������� ����������� � �������� ������, �� ������� �������� �����������.
- �������� `TeleportPulseVfx`: �������� �������� ����������/��������� � ����� ������������ � ��������� ��� ���������.
- ��������� ������ ���������� ship ability �� ������, �� ������ ����� ������� ����� ��������� ����/����; ��� ������� � �������� ����� ����������� �� �����������.
- ��������: ��������� ������� ������������ ��� ������; Unity console ��� compile errors, ������� ������ ������ ��� `MCP WebSocket not initialised`.
- ������� ������� ������� ������: `v0.6.68-aexia-teleport-cooldown-vfx.fix`.
- ��������� ������� ������� ������: ������ ������ ������ �� �������������� �� ���� � �� ������ ������, � �������� ����������� �� ��������� ������� �������.
- ���� �� ���� ������������ ��� `FireMode.Projectile`, `FireMode.Missile` � hitscan, ������� ������ Aegis ���� �������� ������ ������� ������ ��� ����������� �� ����.
- �������� �����: `Assets/Scripts/Combat/Services/CombatService.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- ��������: `CombatService.cs` ������������ ��� diagnostics; Unity compile request ������, � ������� ��� C# ������, ������� ������ ������ ��� `MCP WebSocket not initialised`.
- ������� ������� ������� ������: `v0.6.73-double-shot-parallel.fix`.
- ���������� ���������� ��������� ������ � ���������� ����� ���������� ������������� sway: � ������ sway ������ ����������� � ������ `PlayerVisual`, � �� ������ � `BodyRenderer`, ������� `WeaponSlots`, `WeaponMount`, `Muzzle` � engine VFX �������� ���������� �� �������.
- Fallback `WeaponSlots`, ���� �� ��� � prefab �������, ������ ��������� ��� `PlayerVisual`, � �� �������� ��� root �������.
- � ������ �������� ��������� ��������� ������� ������ `BodyRenderer`, ������ ��� �� ��������� ������� ������ �� ����������� ��������� � ������������ �����; ���������� strafe/jitter �������� �������.
- �������� �����: `Assets/Scripts/Player/PlayerShip.cs`, `Assets/Scripts/Player/PlayerShipController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- ��������: ��������� ������� ������������ ��� ������; Unity compile request ������, � ������� ��� C# ������, ������� ������ ������ ��� `MCP WebSocket not initialised`.
- ������� ������� ������� ������: `v0.6.74-weapon-mount-sway-fix.fix`.
- RaiderLair ������ �� ������ �� ������ PirateLair: trigger spawn `6`, interval `0.85`, continuous spawn `3`, continuous interval `5.1`.
- ������ level-up ����� ��������: `WeaponRangeBonus` ������ � `+1.5` �� `+4`, `PickupRangeBonus` � `+1.5` �� `+5`, ������ ������ ��������� ���������.
- `TryGetPrimaryWeaponEnvelope()` ������ ��������� `player.BonusWeaponRange`, ����� ���������, ��������� ��������� � ����������� ������ ����������� ���������, � �� ������ ���� ��������.
- ��������� ����� ����������� ������� `ShipAbilityType.RepairAura`: ������ scan-like �����, cooldown 3 �������, ��������������� Aegis ����/�����/������/������� � ������� ������� ��������/��������� ���������.
- `Aegis_ShipData` ������� `shipAbility=RepairAura`, `shipAbilityDisplayName=Aura`, `shipAbilityCooldown=3`, `shipAbilityCapacitorCost=0`.
- �������� �����: `Assets/Scripts/Data/ShipDataSO.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs`, `Assets/Scripts/Player/PlayerProgressionController.cs`, `Assets/Scripts/Data/SpaceCombatTextCatalog.cs`, `Assets/Content/Ships/Aegis/Aegis_ShipData.asset`, `Assets/Content/Bases/RaiderLair/RaiderLair_Prefab.prefab`, `VERSION.md`, `.cursor/rules/project.mdc`.
- ��������: ��������� ������� ������������ ��� C# ������; Unity compile request ������, � ������� ��� C# ������, ������� ������ ������ ��� `MCP WebSocket not initialised`.
- ������� ������� ������� ������: `v0.6.75-aegis-aura-raider-range-fix.fix`.
- ������������ ��������� ������ ������ ��������� `player.BonusWeaponRange` � `TargetingController`, ������� ���� ������������� ������ � ���������� ��������� ���������.
- ������ `RepairAura` ������ �� ������� �� `BonusWeaponRange`: �� ���� ������ ������� ��������� �������� ������, ����� aura �� ����� �� ��������� ���������.
- `RepairAura` ��������� �� ��������������� �����������: �� ��������� ��������������� �������� `2.5%` shield, `1.8%` armor, `1.2%` hull � `4%` capacitor.
- �������� ������ pass ���������� ��������� ������: `ShipDamageReceiver` ��� ������ 50% ���� ���������� �� ��������� `Projectile`/`Missile`; ������� projectile ������� 0 �����, missile ������� 20-60% direct damage.
- `DamageInfo.WasDodged` ������� ���� ��������� � UI/���; `PlayerShipController` ����� `���������` � ��� ����� thruster pulse ��� ��������� �������� �������.
- �������� �����: `Assets/Scripts/Combat/Controllers/TargetingController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs`, `Assets/Scripts/Combat/Services/DamageContracts.cs`, `Assets/Scripts/Combat/Weapons/ShipDamageReceiver.cs`, `Assets/Scripts/Player/PlayerShipController.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- ��������: ��������� ������� ������������ ��� C# ������; Unity compile request ������, � ������� ��� C# ������, ������� ������ ������ ��� `MCP WebSocket not initialised`.
- ������� ������� ������� ������: `v0.6.76-range-visual-dodge-aura-balance.fix`.
- �������� ������ ��������: �������� ������ ���������� `Quaternion.RotateTowards` � ������������ ��������� ������ frame-rate-���������� `Lerp`, � ���������/auto-aim ������� � ������ ������������� �� ������� ���������.
- `RepairAura` ��� ������� ������� �� �������: capacitor �������������� ������ `1%` �� ������������, ����� Reactor-������ ���������� ���������.
- ��������� ������ ����� ����������: ��� `DamageInfo.WasDodged` `PlayerVisual` �������� �������� ������� dodge-offset � ������ ������������, �� ����� �������� �������, ������� ��� ���������.
- Visual dodge ������������ ��� ������������ �������, ����� ����� ������ �� ���������� ������ �������.
- �������� �����: `Assets/Scripts/Player/PlayerShip.cs`, `Assets/Scripts/Player/PlayerShipController.cs`, `Assets/Scripts/Player/PlayerMovementService.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_ShipAbilities.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.
- ��������: ��������� ������� ������������ ��� C# ������; Unity compile request ������, � ������� ��� C# ������, ������� ������ ������ ��� `MCP WebSocket not initialised`.
- ������� ������� ������� ������: `v0.6.77-smooth-turn-dodge-visual-aura-energy.fix`.
- ��������� ������ ����� ����� ������ � ����� �������: `ShipDamageReceiver` ������� ������������� chance/cooldown/missile partial damage, � `PlayerShipController` ����� ������������, ���������� ��������� � ���������� ��������� dodge ����� Inspector.
- Dodge ������ ��������� ���� ������� ������� ���������� ����� root-������� ����� `SmoothStep` � �� ��������������� �� ������� ��������� �������, ������� ���� ���������� ������ ������ �� �������� ������������ �����.
- `RepairAura` � Aegis ���������� � toggle-�����: ������ ��������/��������� ����, � �������� ���� ���� ���������� �� cooldown � ���������� ������������ ������� ������ scan-like ��������.
- `ModuleDataSO` �������� editable-�������� shield/armor/hull/speed/acceleration; ��������� `Armor Plating` � `Vector Engine` � `Assets/Resources/Modules/`, � ������ ������ ���� ������� ����������� Reactor + Armor + Engine.
- ���� ���������� ���������� ������ `(+bonus)` � ��������������� �� ������������� �������, � tooltip ������� ������ ����������� ����� ������.
- �������� �����: `Assets/Scripts/Combat/Weapons/ModuleDataSO.cs`, `Assets/Scripts/Combat/Weapons/ShipDamageReceiver.cs`, `Assets/Scripts/Player/PlayerShip.cs`, `Assets/Scripts/Player/PlayerShipController.cs`, `Assets/Scripts/Player/PlayerModuleController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController.cs`, `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_RuntimeLoop.cs`, `Assets/Scripts/Combat/UI/ModuleInventoryPanelController.cs`, `Assets/Resources/Modules/Armor.asset`, `Assets/Resources/Modules/Engine.asset`, `VERSION.md`, `.cursor/rules/project.mdc`.
- ��������: ��������� ������� ������������ ��� C# ������; Unity compile ������ ��� C# errors; `Resources.Load` ������������ �������� Reactor/Armor/Engine.
- ������� ������� ������� ������: `v0.6.78-dodge-aura-modules.fix`.

















