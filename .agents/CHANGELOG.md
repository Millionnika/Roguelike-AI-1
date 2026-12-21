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

