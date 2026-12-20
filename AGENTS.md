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

## Чек-лист подключения нового агента
1. Прочитать `VERSION.md` (текущая версия) и верхушку `.agents/CHANGELOG.md` (последние шаги).
2. Открыть `.agents/PROJECT_PLAN.md` — выбрать ближайшую незакрытую задачу по приоритету.
3. Для ориентира в коде открыть `.agents/PROJECT_TREE.md`.
4. Убедиться, что Unity MCP подключён (`manage_editor` → `telemetry_ping`).
5. Сделать бекап → правка → проверка через MCP → `VERSION.md` + запись в `CHANGELOG.md`.

## равила экономии токенов (Unity CLI)
- сегда запускай команды Unity CLI с флагами: --json --no-banner --quiet.
- роверяй компиляцию через: unity recompile --json --no-banner --quiet.
- апрещено читать .meta, Library/, Temp/, Logs/.
- е перечитывай уже написанные или изменённые файлы без ошибки.
