# AGENTS.md — точка входа для AI-агентов

Единая стартовая точка для любого агента (Koda, Codex, Cursor и др.), который подключается к проекту.
Читай этот файл первым, затем переходи к деталям в `.agents/`.

## Что это за проект
Космический rogue-lite / horde-survival с мета-картой секторов, прогрессией корабля/модулей и
перками за забег.

**Художественный стиль — Battlevoid: Harbinger**: мрачный готический космос, top-down,
автоматические атаки корабля, ARPG-ощущение плотности апгрейдов.

**Геймплей — смесь Wielders of the Essence и The Spell Brigade**:
- из Wielders: орды врагов (bullet-heaven), командование своими войсками, incremental-развитие базы между забегами;
- из The Spell Brigade: **спеллы — ядро геймплея** (несколько активных заклинаний + синергии между ними);
- собственная фича (главное отличие от обеих игр): **активная карта секторов**, по которой корабль
  реально перемещается; каждая точка = событие + бонус, в конце забега — главный босс.
  Каркас уже есть: `SectorMapController`, `SectorMapPresenter`, `SectorWarpController`, `EncounterSO`.
- **Домашний сектор как в Wielders of the Essence**: стартовая локация, которую игрок развивает —
  в ней качаются навыки и отряды, улучшаются штаб, корабли, станции и базы. Каркас частично есть:
  домашняя нода `isHome`, safe-zone, союзная станция «Пилигрим», возврат через портал;
  системы прокачки дома — нет (см. столп H в `.agents/PROJECT_PLAN.md`).
- **Дрон-компаньон у каждого корабля** (облегчённые войска Wielders): следует за игроком и
  авто-атакует. Внимание: «drone» в текущем коде — это вражеский профиль полёта, компаньонов нет.
**Решение владельца (2026-12-09): сначала делается боевая часть** (дрон → орды → спеллы),
остальное — после того как бой станет интересным сам по себе.

Сейчас в проекте сильны бой и рогалик-слой, но не хватает «орд», спеллов, своих войск и роста базы.
Полный разбор и приоритеты — в `.agents/PROJECT_PLAN.md`.

## Стек
- **Unity 6000.4.3f1** (Unity 6), **URP 17.4.0**, **2D**.
- **Input System 1.19.0** (новые `.inputactions`, не old Input).
- **TextMeshPro 4.0** (весь текст — `TMP_Text`/`TextMeshProUGUI`).
- **Unity CLI (`unity command` / `unity eval`)** — основной и приоритетный инструмент управления запущенным Unity Editor (быстрее и экономичнее по токенам). **Unity MCP** (`com.coplaydev.unity-mcp`) использовать только в крайнем случае.
- Тесты: `com.unity.test-framework` (EditMode/PlayMode), папка `Assets/Tests`.

## Карта документации (где что искать)
| Файл | Назначение |
|---|---|
| `AGENTS.md` (этот файл) | Шлюз: стек, правила, как подключиться. |
| `.agents/PROJECT_PLAN.md` | Живой roadmap по столпам Wielders + чек-лист со статусами. **Смотри сюда, чтобы понять «что делать дальше».** |
| `.agents/PRODUCTION_STANDARDS.md` | **Единый стандарт качества (VFX, свет, звук, анимации, слои, производительность, чек-лист). Читай перед любой новой фичей/эффектом.** |
| `.agents/PROJECT_TREE.md` | Карта классов и ключевых runtime-систем. **Сюда — чтобы быстро сориентироваться в коде.** |
| `.agents/CHANGELOG.md` | Память изменений по версиям (сверху — самые свежие). |
| `.agents/KNOWN_ISSUES.md` | Журнал игровых проблем: симптомы, найденные причины, статусы и места в коде. |
| `VERSION.md` | Текущая версия проекта в одну строку. |
| `Assets/Scenes/GameScene.unity` | Основная игровая сцена (активная). |

> Архив старой документации Cursor/Codex сохранён в `.cursor/rules/` и НЕ удаляется. Новые записи ведутся в `.agents/`.

## Структура кода (кратко)
- `Assets/Scripts/Runtime/Bootstrap/` — бутстрап сцены и `SpaceCombatSceneController` (partial-класс, разнесён по файлам `_RuntimeLoop`, `_Lifecycle`, `_UI`, `_AutoPilot`, `_ShipAbilities`, `_ShipCatalog`, `_VisualHelpers`), `AutoPilotController`, сервисы сборки сцены.
- `Assets/Scripts/Combat/` — бой: `Services` (CombatService, DamageService, PoolService), `Controllers` (TargetingController, CombatAudioController), `Presenters` (весь HUD/оверлеи), `Spawning` (враги, базы, таймлайны), `Weapons` (WeaponDataSO, WeaponInstance, ProjectileBehaviour), `UI`.
- `Assets/Scripts/Player/` — игрок: `PlayerShip`, `PlayerShipController`, `PlayerModuleController`, `PlayerProgressionController`, `PlayerStats`, движение.
- `Assets/Scripts/Encounters/` — рогалик-слой: `RunManager`, `RunMapDirector`, `RunEventDirector`, `SectorMapController`, `EncounterFlowController`, все SO (`EncounterSO`, `RewardTableSO`, `RunPresetSO`, `SectorMapConfigSO`).
- `Assets/Scripts/Data/` — модели и SO (`ShipDataSO`, `SpaceCombatModels`, `SpaceCombatTextCatalog`).
- `Assets/Scripts/Visuals/` — VFX/визуал кораблей, фон, камера, миникарта.
- Данные: `Assets/DataSO/**` (Ships, Weapons, Modules, Bases, Test/Encounters), `Assets/Resources/**`, префабы в `Assets/Prefabs/**`.

## Правила работы (обязательно)
1. **Бекап перед правкой.** Перед изменением затронутых файлов скопируй их в
   `_CodexBackups/YYYYMMDD-slug/` (например `_CodexBackups/20261209-docs-agents-migration/`).
2. **Версионирование.** Формат версии: `vX.Y.ZNNN-slug.fix` (например `v0.6.127-docs-agents-migration`).
   После осмысленной правки: обнови `VERSION.md` (одна строка) и добавь запись СВЕРХУ в `.agents/CHANGELOG.md`.
3. **Проверка через Unity MCP.** Финальный compile/runtime-чек делай через редактор (MCP), а не только grep:
   после правок скриптов — `refresh_unity`/compile, затем при необходимости play-mode и скриншот.
   В `.agents/CHANGELOG.md` в поле «Проверка» честно указывай, что реально проверено.
4. **Минимальные изменения.** Правь ровно то, что нужно задаче; следуй стилю существующего кода.
5. **Partial-класс сцены.** `SpaceCombatSceneController` разбит на несколько файлов — правь в том partial-файле,
   который соответствует подсистеме, не раздувай один файл.
6. **Язык.** Пользователю отвечай по-русски. Комментарии в коде — по-английски, если рядом нет русских (исторически много русских — сверяйся с файлом).
7. **Простота и понятность с первого раза (обязательное правило UX).** Проектируй любой интерфейс, обучение и игровые механики так, чтобы их с первой секунды понял даже ребёнок или новичок без объяснений:
   - Никаких скрытых правил: **подсвечивай и пульсируй/мигай** именно те ячейки, кнопки или объекты, куда игрок может/должен нажать или поставить выбранный предмет.
   - Показывай **форму и размер предмета визуально заранее** (мини-сетка прямо в карточке магазина/награды), а не только текстом.
   - Пиши короткие пошаговые подсказки простым русским языком в контексте текущего действия («Поставьте оружие на мигающие бирюзовые клетки с ПРИЦЕЛОМ!»).
   - Подсвечивай клетки с выгодными связями/синергиями ярче обычных, чтобы игрок визуально видел оптимальное место.
8. **Предлагай идеи и упрощения.** Если видишь более простой, красивый или надёжный способ решить задачу (или улучшить UX с меньшими затратами) — **сразу предлагай варианты** с коротким плюсом/минусом перед правкой или вместе с отчётом.
9. **Стандарт новых префабов (зафиксировано 2026-12-26).** При создании **любых новых** префабов/оружия сразу следуй разделу «ВАЖНЫЙ СТАНДАРТ ДЛЯ ВСЕХ НОВЫХ ПРЕФАБОВ И ОРУЖИЯ» в `.agents/PROJECT_PLAN.md`:
   - Иерархия `Body / Shield / Engines(Engine_*, Flame) / Weapons(WeaponSlot_N → WeaponMount → WeaponVisual, FirePoint)`, направление ствола `transform.up`, `WeaponMount` оставляем для дуги `firingAngle`.
   - Тени (`HullDepthShadow`, `WeaponShadow`) — только кодом, не в префабе.
   - Новые двигатели — только `SpaceThruster_*` (не `RockingProjects`, на него осталось 77 старых GUID-ссылок).
   - `PolygonCollider2D`: всегда `m_UseDelaunayMesh: 0`.
   - Массовый рефакторинг старых 17 префабов, `ProjectileSO`, чистку `_Recovery`/`FX_Hit_Collection`/`RockingProjects` и `ContentBuilderWindow` **не начинать без явной команды владельца**.
10. **Единый стандарт качества (зафиксировано 2026-12-26).** Все новые эффекты, свет, звук, анимации, UI и оптимизации делай строго по `.agents/PRODUCTION_STANDARDS.md` (палитра, таблица `sortingOrder`, `CombatGpuVfxPool`, `AdditiveGlow2D`, `sharedMaterial + MaterialPropertyBlock`, поддержка `Слабые устр.`, префабы как источник истины).

## Чек-лист подключения нового агента
1. Прочитать `VERSION.md` (текущая версия) и верхушку `.agents/CHANGELOG.md` (последние шаги).
2. Прочитать `.agents/PRODUCTION_STANDARDS.md` (обязательный стандарт VFX/света/звука/анимаций/оптимизации).
3. Открыть `.agents/PROJECT_PLAN.md` — выбрать ближайшую незакрытую задачу по приоритету.
4. Для ориентира в коде открыть `.agents/PROJECT_TREE.md`.
5. Убедиться, что Unity MCP подключён (`manage_editor` → `telemetry_ping`).
6. Сделать бекап → правка → проверка через MCP → `VERSION.md` + запись в `CHANGELOG.md`.

## равила экономии токенов (Unity CLI)
- сегда запускай команды Unity CLI с флагами: --json --no-banner --quiet.
- роверяй компиляцию через: unity recompile --json --no-banner --quiet.
- апрещено читать .meta, Library/, Temp/, Logs/.
- е перечитывай уже написанные или изменённые файлы без ошибки.
