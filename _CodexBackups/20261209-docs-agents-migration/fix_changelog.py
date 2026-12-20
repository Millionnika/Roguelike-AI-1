# -*- coding: utf-8 -*-
# Разовый скрипт миграции: восстановить повреждённую запись v0.6.118 и добавить шапку в CHANGELOG.md
import io

p = r"E:\Unity\Projects\Rogulike AI 1\.agents\CHANGELOG.md"
with io.open(p, "r", encoding="utf-8") as f:
    lines = f.readlines()

# Найти повреждённый блок v0.6.118 (заголовок ## ??? стоит строкой выше)
start = None
for i, l in enumerate(lines):
    if "v0.6.118-combat-log-attribution-perf" in l:
        start = i - 1
        break

end = start
while end < len(lines) and lines[end].strip() != "":
    end += 1

restored = (
    "## Последнее изменение\n"
    "- Версия: v0.6.118-combat-log-attribution-perf.fix.\n"
    "- В `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Lifecycle.cs` исправлен источник в записях исходящего урона `player_damage_out`: урон от `AlliedRepairBase/BaseDefenseBattery` помечается как `ally_damage_out`, а не как урон игрока.\n"
    "- В `Assets/Scripts/Data/SpaceCombatModels.cs` в `EnemyShip` добавлены поля `PlayerDamageContributed` и `TotalDamageContributed` для учёта вклада игрока и суммарного урона по цели.\n"
    "- В `Assets/Scripts/Combat/Services/CombatService.cs` исправлено определение источника урона и добавлено ограничение на учёт вклада (кап 20% урона).\n"
    "- В `Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs` добавлен фильтр для типа `ally_damage_out` и throttle отрисовки журнала, чтобы не перерисовывать UI-текст каждый кадр.\n"
    "- В `Assets/Scripts/Combat/Controllers/TargetingController.cs` добавлен throttle перерисовки прицела, чтобы не запускать redraw каждый кадр.\n"
    "- Изменены файлы: `Assets/Scripts/Runtime/Bootstrap/SpaceCombatSceneController_Lifecycle.cs`, `Assets/Scripts/Data/SpaceCombatModels.cs`, `Assets/Scripts/Combat/Services/CombatService.cs`, `Assets/Scripts/Combat/Presenters/CombatLogPresenter.cs`, `Assets/Scripts/Combat/Controllers/TargetingController.cs`, `VERSION.md`, `.cursor/rules/project.mdc`.\n"
    "- Проверка: live Unity Console и журнал боя проверялись через MCP, compile/runtime ошибок не найдено; отдельные замеры FPS не проводились — вероятные узкие места VFX на орбите/секторе и HUD-обновления.\n"
    "- Примечание: исходная запись v0.6.118 была повреждена кодировкой в архиве; текст восстановлен по читаемым якорям (пути и имена полей), формулировки приблизительны.\n"
)

lines[start:end] = [restored]

header = (
    "# Project Changelog\n"
    "\n"
    "Живая память изменений проекта. Полная история унаследована из архива "
    "`.cursor/rules/project.txt` (старая папка Cursor/Codex сохранена как архив, не удаляется).\n"
    "Новые записи добавляются СВЕРХУ, сразу после этой шапки.\n"
    "\n"
    "Формат записи:\n"
    "\n"
    "```\n"
    "## <краткий заголовок>\n"
    "- Версия: vX.Y.ZNNN-slug.fix.\n"
    "- <что сделано, по файлам>\n"
    "- Изменены файлы: <список>\n"
    "- Проверка: <как проверено через Unity MCP / grep>\n"
    "- Следующий шаг: <что дальше>\n"
    "```\n"
    "\n"
    "---\n"
    "\n"
)

with io.open(p, "w", encoding="utf-8") as f:
    f.write(header)
    f.writelines(lines)

print("done; replaced block at lines", start + 1, "..", end)
