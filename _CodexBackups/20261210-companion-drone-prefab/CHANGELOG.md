# Project Changelog

Живая память изменений проекта. Полная история унаследована из архива `.cursor/rules/project.txt` (старая папка Cursor/Codex сохранена как архив, не удаляется).
Новые записи добавляются СВЕРХУ, сразу после этой шапки.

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

















