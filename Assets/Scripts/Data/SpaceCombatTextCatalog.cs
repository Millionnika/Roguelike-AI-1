internal sealed class SpaceCombatLocalizationService : ILocalizationService
{
    public string Localize(string key, bool ru)
    {
        switch (key)
        {
            case "overview": return ru ? "ОБЗОР" : "OVERVIEW";
            case "enemy_header": return ru ? "ID          ТИП        ДИСТ.      СТАТУС" : "ID          TYPE        DIST       STATUS";
            case "combat_log": return ru ? "ЖУРНАЛ БОЯ" : "COMBAT LOG";
            case "ship_status": return ru ? "СОСТОЯНИЕ КОРАБЛЯ" : "SHIP STATUS";
            case "target_none": return ru ? "Цель: нет" : "Target: none";
            case "target_none_name": return ru ? "нет" : "none";
            case "ship_none": return ru ? "Корабль: нет" : "Ship: none";
            case "capacitor": return ru ? "Энергия: " : "Capacitor: ";
            case "scrap": return ru ? "Лом: " : "Scrap: ";
            case "ship_label": return ru ? "Корабль: " : "Ship: ";
            case "target_label": return ru ? "Цель: " : "Target: ";
            case "level_label": return ru ? "Уровень: " : "Level: ";
            case "xp_label": return ru ? "XP: " : "XP: ";
            case "stat_speed": return ru ? "Скорость" : "Speed";
            case "stat_shield": return ru ? "Щит" : "Shield";
            case "stat_armor": return ru ? "Броня" : "Armor";
            case "stat_hull": return ru ? "Корпус" : "Hull";
            case "stat_capacitor": return ru ? "Энергия" : "Capacitor";
            case "stat_recharge": return ru ? "Перезаряд" : "Recharge";
            case "stat_weapon_slots": return ru ? "Слоты оружия" : "Weapon slots";
            case "stat_module_slots": return ru ? "Слоты модулей" : "Module slots";
            case "stat_guns": return ru ? "Пушки" : "Guns";
            case "distance": return ru ? "Дистанция: " : "Distance: ";
            case "timeline_missing": return ru ? "Таймлайн волн не назначен." : "Wave timeline is not assigned.";
            case "timeline_complete": return ru ? "Таймлайн завершён." : "Timeline complete.";
            case "timeline_next_event": return ru ? "Следующий эвент через " : "Next event in ";
            case "seconds_short": return ru ? "с" : "s";
            case "warp_inactive": return ru ? "Варп-гейт неактивен" : "Warp gate inactive";
            case "warp_active": return ru ? "Варп-гейт активен. Подлетите и нажмите [G]." : "Warp gate active. Move to the ring and press [G].";
            case "status_menu": return ru ? "Меню: Enter запуск" : "Menu: Enter start";
            case "status_gameover": return ru ? "ИГРА ОКОНЧЕНА" : "GAME OVER";
            case "status_levelup": return ru ? "НОВЫЙ УРОВЕНЬ: выберите 1-4" : "LEVEL UP: choose 1-4";
            case "status_play_desktop": return ru ? "WASD или ЛКМ движение  ЛКМ по списку выбирает цель  1-4 модули  G варп" : "WASD or LMB move  LMB on list selects target  1-4 modules  G warp";
            case "status_play_mobile": return ru ? "Джойстик слева  тап по космосу автополёт  тап по списку выбирает цель" : "Left joystick  tap space to autopilot  tap list to target";
            case "main_title": return ru ? "КОСМИЧЕСКИЙ РУБЕЖ" : "SPACE FRONTIER";
            case "main_subtitle": return ru ? "Тактический бой среди звёзд" : "Tactical combat among the stars";
            case "menu_new_game": return ru ? "НОВАЯ ИГРА" : "NEW GAME";
            case "menu_continue": return ru ? "ПРОДОЛЖИТЬ" : "CONTINUE";
            case "menu_settings": return ru ? "НАСТРОЙКИ" : "SETTINGS";
            case "menu_exit": return ru ? "ВЫХОД" : "EXIT";
            case "menu_short": return ru ? "МЕНЮ" : "MENU";
            case "retry": return ru ? "ПОВТОРИТЬ" : "RETRY";
            case "confirm_title": return ru ? "ПОДТВЕРЖДЕНИЕ" : "CONFIRM";
            case "confirm_yes": return ru ? "ДА" : "YES";
            case "confirm_no": return ru ? "НЕТ" : "NO";
            case "confirm_exit": return ru ? "Вы уверены, что хотите выйти?" : "Are you sure you want to exit?";
            case "confirm_to_menu": return ru ? "Выйти в главное меню?" : "Return to main menu?";
            case "pause_to_menu": return ru ? "В МЕНЮ" : "MAIN MENU";
            case "hangar_title": return ru ? "ВЫБОР КОРАБЛЯ" : "SHIP SELECT";
            case "hangar_subtitle": return ru ? "Выберите корпус корабля для вылета. Новые корпуса открываются по мере прогресса." : "Choose a hull to launch. New hulls unlock as you progress.";
            case "hangar_hint_desktop": return ru ? "Enter или START - вылет." : "Press Enter or START to launch.";
            case "hangar_hint_mobile": return ru ? "Тап по карточке корабля и кнопке START для вылета." : "Tap a ship card and START to launch.";
            case "start_operation": return ru ? "НАЧАТЬ" : "START";
            case "back": return ru ? "НАЗАД" : "BACK";
            case "settings_title": return ru ? "НАСТРОЙКИ" : "SETTINGS";
            case "settings_subtitle": return ru ? "Язык интерфейса и лимит кадров" : "Interface language and frame rate limit";
            case "settings_language": return ru ? "Язык" : "Language";
            case "settings_fps": return ru ? "FPS" : "FPS";
            case "settings_master_volume": return ru ? "Общая громкость" : "Master Volume";
            case "lang_ru": return "RU";
            case "lang_eng": return "ENG";
            case "joystick_hint": return ru ? "Джойстик" : "Joystick";
            case "perk_title": return ru ? "НОВЫЙ УРОВЕНЬ" : "LEVEL UP";
            case "perk_pick": return ru ? "Нажмите 1, 2, 3 или 4 для выбора." : "Press 1, 2, 3 or 4 to choose.";
            case "log_docked": return ru ? "Корабль в ангаре. Системы в режиме ожидания." : "Docked and awaiting launch.";
            case "log_choose_hull": return ru ? "Выберите корпус и начните операцию." : "Choose a hull and begin operation.";
            case "log_launch": return ru ? "Старт подтверждён: " : "Launch confirmed: ";
            case "log_sector_scan": return ru ? "Сканирование сектора завершено. Обнаружены цели." : "Sector scan complete. Hostiles incoming.";
            case "log_hostiles": return ru ? "Обнаружено противников: " : "Hostiles detected: ";
            case "log_target_locked": return ru ? "Цель захвачена: " : "Target locked: ";
            case "log_move_gate": return ru ? "Подлетите ближе к варп-гейту для прыжка." : "Move closer to the warp gate to jump.";
            case "log_cap_dry": return ru ? "Энергия исчерпана. " : "Capacitor dry. ";
            case "log_offline": return ru ? " отключён." : " offline.";
            case "log_cap_insufficient": return ru ? "Недостаточно энергии для " : "Insufficient capacitor for ";
            case "log_shot_missed": return ru ? "Промах по " : "Shot missed ";
            case "log_hit": return ru ? "Попадание по " : "Hit ";
            case "log_for": return ru ? " на " : " for ";
            case "log_destroyed": return ru ? " уничтожен" : " destroyed";
            case "log_levelup": return ru ? "Достигнут новый уровень. Выберите улучшение." : "Level up reached. Choose an upgrade.";
            case "log_perk_selected": return ru ? "Выбрано улучшение: " : "Perk selected: ";
            case "log_warp_active": return ru ? "Варп-гейт активирован" : "Warp gate activated";
            case "log_warp_sector": return ru ? "Прыжок выполнен. Вход в сектор " : "Warp jump complete. Entering sector ";
            case "log_enemy_hits": return ru ? " наносит урон " : " hits you for ";
            case "log_hull_breach": return ru ? "Корабль уничтожен. Корпус разрушен." : "Hull breach detected. Ship destroyed.";
            case "log_module_on": return ru ? " Модуль активирован." : " engaged.";
            case "log_module_off": return ru ? " Модуль отключён." : " disengaged.";
            case "perk_damage": return ru ? "Урон +15%" : "Damage +15%";
            case "perk_capacitor": return ru ? "Энергия +20%" : "Capacitor +20%";
            case "perk_shield": return ru ? "Щит +25%" : "Shield +25%";
            case "perk_armor": return ru ? "Броня +20%" : "Armor +20%";
            case "perk_hull": return ru ? "Корпус +18%" : "Hull +18%";
            case "perk_speed": return ru ? "Скорость +20%" : "Speed +20%";
            case "perk_repair": return ru ? "Ремонт +30%" : "Repair +30%";
            case "perk_flat_damage": return ru ? "Урон оружия +10" : "Weapon damage +10";
            case "perk_flat_shield": return ru ? "Щит +250" : "Shield +250";
            case "perk_flat_armor": return ru ? "Броня +250" : "Armor +250";
            case "perk_flat_hull": return ru ? "Корпус +250" : "Hull +250";
            case "perk_flat_capacitor": return ru ? "Объём энергии +250" : "Capacitor capacity +250";
            case "perk_regen_shield": return ru ? "Регенерация щита +8/с" : "Shield regeneration +8/s";
            case "perk_regen_armor": return ru ? "Регенерация брони +6/с" : "Armor regeneration +6/s";
            case "perk_regen_hull": return ru ? "Регенерация корпуса +3/с" : "Hull regeneration +3/s";
            case "perk_regen_capacitor": return ru ? "Импульс энергии +0.25" : "Energy pulse +0.25";
            case "perk_weapon_range": return ru ? "Дальность поражения +12%" : "Weapon range +12%";
            case "perk_pickup_range": return ru ? "Дальность сбора +5" : "Pickup range +5";
            case "perk_double_shot": return ru ? "Двойной выстрел" : "Double shot";
            case "perk_missile_explosion": return ru ? "Площадь взрыва ракет +1.2" : "Missile explosion radius +1.2";
            case "perk_flat_speed": return ru ? "Скорость перемещения +1" : "Movement speed +1";
            case "perk_flat_damage_desc": return ru ? "<color=#58ff8a>▲ +10 урон</color>\nДля каждого выстрела всех орудий корабля." : "<color=#58ff8a>▲ +10 damage</color>\nFor every weapon shot.";
            case "perk_flat_shield_desc": return ru ? "<color=#58ff8a>▲ +250 макс. щит</color>\nМгновенно восстанавливает +250 щита." : "<color=#58ff8a>▲ +250 max shield</color>\nRestores +250 immediately.";
            case "perk_flat_armor_desc": return ru ? "<color=#58ff8a>▲ +250 макс. броня</color>\nМгновенно добавляет +250 брони." : "<color=#58ff8a>▲ +250 max armor</color>\nRestores +250 immediately.";
            case "perk_flat_hull_desc": return ru ? "<color=#58ff8a>▲ +250 макс. корпус</color>\nМгновенно чинит +250 корпуса." : "<color=#58ff8a>▲ +250 max hull</color>\nRestores +250 immediately.";
            case "perk_flat_capacitor_desc": return ru ? "<color=#58ff8a>▲ +250 макс. энергия</color>\nДля частых залпов и навыков." : "<color=#58ff8a>▲ +250 max energy</color>\nFor sustained fire and skills.";
            case "perk_regen_shield_desc": return ru ? "<color=#58ff8a>▲ +8/с реген щита</color>\nПостоянно заряжает щит прямо в бою." : "<color=#58ff8a>▲ +8/s shield regen</color>\nSteady recharge during combat.";
            case "perk_regen_armor_desc": return ru ? "<color=#58ff8a>▲ +6/с реген брони</color>\nНано-ремонт брони даже под огнём." : "<color=#58ff8a>▲ +6/s armor regen</color>\nContinuous armor repair.";
            case "perk_regen_hull_desc": return ru ? "<color=#58ff8a>▲ +3/с реген корпуса</color>\nПостоянно восстанавливает обшивку." : "<color=#58ff8a>▲ +3/s hull regen</color>\nSteady hull regeneration.";
            case "perk_regen_capacitor_desc": return ru ? "<color=#58ff8a>▲ +0.25 реген энергии</color>\nУсиливает каждый импульс реактора." : "<color=#58ff8a>▲ +0.25 energy regen</color>\nStronger reactor pulses.";
            case "perk_weapon_range_desc": return ru ? "<color=#58ff8a>▲ +12% дальность</color>\nВсе турели и ракеты бьют дальше." : "<color=#58ff8a>▲ +12% weapon range</color>\nLonger targeting and firing reach.";
            case "perk_pickup_range_desc": return ru ? "<color=#58ff8a>▲ +5 м захват лута</color>\nПроще собирать лом и сферы опыта." : "<color=#58ff8a>▲ +5m pickup radius</color>\nEasier scrap & XP collection.";
            case "perk_double_shot_desc": return ru ? "<color=#58ff8a>▲ +1 доп. снаряд</color>\nКаждое орудие выпускает двойной залп." : "<color=#58ff8a>▲ +1 projectile</color>\nEvery weapon fires double volleys.";
            case "perk_missile_explosion_desc": return ru ? "<color=#58ff8a>▲ +1.2 м радиус взрыва</color>\nРакеты задевают больше врагов в орде." : "<color=#58ff8a>▲ +1.2m blast radius</color>\nBigger missile splash.";
            case "perk_flat_speed_desc": return ru ? "<color=#58ff8a>▲ +1 скорость полёта</color>\nПроще уклоняться и маневрировать." : "<color=#58ff8a>▲ +1 flight speed</color>\nEasier evasion and positioning.";
            case "perk_subtitle": return ru ? "Выберите одно тактическое улучшение для вашего корабля" : "Choose one tactical upgrade for your vessel";
            case "perk_cat_offense": return ru ? "ВООРУЖЕНИЕ" : "OFFENSE";
            case "perk_cat_defense": return ru ? "ЗАЩИТА" : "DEFENSE";
            case "perk_cat_reactor": return ru ? "РЕАКТОР" : "REACTOR";
            case "perk_cat_systems": return ru ? "СИСТЕМЫ" : "SYSTEMS";
            case "perk_pick_card": return ru ? "Клик по карточке или клавиши 1-4" : "Click a card or press keys 1-4";
            case "encounter_choice_title": return ru ? "ВЫБОР МАРШРУТА" : "SECTOR NAVIGATION";
            case "encounter_choice_subtitle": return ru ? "Укажите следующий сектор для варп-прыжка" : "Select the next sector node for warp jump";
            case "reward_choice_title": return ru ? "НАГРАДА ЗА СЕКТОР" : "SECTOR REWARD";
            case "reward_choice_subtitle": return ru ? "Выберите одну из доступных наград" : "Select one reward from this sector";
            case "pause_title": return ru ? "ПАУЗА" : "PAUSED";
            case "pause_subtitle": return ru ? "Бой приостановлен" : "Combat paused";
            case "pause_equipment": return ru ? "СНАРЯЖЕНИЕ" : "EQUIPMENT";
            case "settings_controls": return ru ? "Режим управления" : "Control Mode";
            case "controls_auto": return ru ? "Авто" : "Auto";
            case "controls_desktop": return ru ? "ПК (мышь)" : "PC (Mouse)";
            case "controls_mobile": return ru ? "Сенсор (Android)" : "Touch (Android)";
            case "controls_summary":
                return ru
                    ? "ПК: WASD / ЛКМ — движение, 1-4 — модули, 6 — навык\nЛКМ по врагу/списку — захват, I — отсек, M — карта\nE — база/док, G — варп-гейт, Esc — пауза\nСенсор / Android: левый джойстик — полёт, тап — цель\nДва пальца (щипок) — масштаб камеры, кнопки на экране"
                    : "PC: WASD / LMB move, 1-4 modules, 6 ship ability\nClick enemy/list lock, I bay, M map, E dock, G gate\nTouch / Android: left joystick move, tap lock target\nTwo-finger pinch: camera zoom, on-screen skill buttons";
            case "main_nav_title": return ru ? "КОМАНДНЫЙ МОСТИК" : "COMMAND BRIDGE";
            case "main_ship_preview": return ru ? "АКТИВНЫЙ КОРПУС" : "ACTIVE HULL";
            case "main_controls_title": return ru ? "УПРАВЛЕНИЕ" : "CONTROLS";
            case "hangar_ships_list": return ru ? "КОРПУСА ФЛОТА" : "FLEET HULLS";
            case "hangar_stats": return ru ? "ХАРАКТЕРИСТИКИ" : "SPECIFICATIONS";
            case "hangar_loadout": return ru ? "ВООРУЖЕНИЕ И МОДУЛИ" : "LOADOUT & SLOTS";
            case "loadout_weapons": return ru ? "ОРУЖИЕ" : "WEAPONS";
            case "loadout_modules": return ru ? "МОДУЛИ" : "MODULES";
            case "loadout_ability": return ru ? "Навык" : "Ability";
            case "loadout_drone": return ru ? "Дрон" : "Drone";
            case "ability_none": return ru ? "Нет" : "None";
            case "ability_teleport": return ru ? "Телепорт за цель" : "Blink Behind Target";
            case "ability_repair_aura": return ru ? "Ремонтная аура" : "Repair Aura";
            case "drone_active": return CompanionDroneService.GetVariantDisplayName(ru);
            case "drone_none": return ru ? "Нет" : "None";
            case "slot_empty": return ru ? "Пустой слот" : "Empty Slot";
            case "base_shop_title": return ru ? "МАГАЗИН СТАНЦИИ (КУПИТЬ)" : "STATION SHOP (BUY)";
            case "base_inventory_title": return ru ? "ВАШ ИНВЕНТАРЬ (ПРОДАТЬ)" : "YOUR INVENTORY (SELL)";
            case "base_ships_btn": return ru ? "КОРАБЛИ И СНАРЯЖЕНИЕ" : "SHIPS & EQUIPMENT";
            case "base_hint": return ru ? "Клик по товару слева — купить. Клик по модулю справа — продать. Наведите курсор для сравнения." : "Click left slot to buy. Click right slot to sell. Hover to compare.";
            case "gameover_subtitle": return ru ? "Связь с кораблём потеряна" : "Signal lost - vessel destroyed";
            default: return key;
        }
    }

    public string GetShipRoleText(ShipDataSO ship, bool ru)
    {
        if (!ru)
        {
            return ship != null ? ship.role : string.Empty;
        }

        if (ship == null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(ship.roleRu))
        {
            return ship.roleRu;
        }

        switch (ship.displayName)
        {
            case "Aegis": return "Сбалансированный фрегат";
            case "Bulwark": return "Тяжёлый крейсер";
            case "Raptor": return "Ударный перехватчик";
            default: return ship.role;
        }
    }

    public string GetShipDescriptionText(ShipDataSO ship, bool ru)
    {
        if (!ru)
        {
            return ship != null ? ship.description : string.Empty;
        }

        if (ship == null)
        {
            return string.Empty;
        }

        if (!string.IsNullOrWhiteSpace(ship.descriptionRu))
        {
            return ship.descriptionRu;
        }

        switch (ship.displayName)
        {
            case "Aegis":
                return "Универсальный корабль с надёжной энергосистемой и хорошей живучестью. Лучший выбор для спокойного старта.";
            case "Bulwark":
                return "Медленный, но очень крепкий корабль с мощными щитами и бронёй. Дольше всех держится в затяжном бою.";
            case "Raptor":
                return "Быстрый охотник с повышенным уроном и бодрым восстановлением энергии. Требует движения и точного приоритета целей.";
            default:
                return ship.description;
        }
    }

    public static string TranslateDisplayName(string rawName, bool ru)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return rawName;
        }

        if (ru)
        {
            return rawName.Replace("WarpGate", "Варп-врата");
        }

        string s = rawName;
        s = s.Replace("Эгида", "Aegis")
             .Replace("Эксия", "Aexia")
             .Replace("Призрак", "Ghost")
             .Replace("Валькирия", "Valkyrie")
             .Replace("Центурион", "Centurion")
             .Replace("Шторм", "Tempest")
             .Replace("Титан", "Titan")
             .Replace("Архонт", "Archon")
             .Replace("Левиафан Бездны", "Abyssal Leviathan")
             .Replace("Левиафан", "Leviathan")
             .Replace("Пилигрим", "Pilgrim")
             .Replace("Северный Причал", "North Pier")
             .Replace("Северный Пр", "North Pier")
             .Replace("Цитадель рейдеров", "Raider Citadel")
             .Replace("Цитадель ре", "Raider Cit")
             .Replace("Пиратский форпост", "Pirate Outpost")
             .Replace("Осадный Дредноут", "Siege Dreadnought")
             .Replace("Осадный Крейсер", "Siege Cruiser")
             .Replace("Капитан Корсаров", "Corsair Captain")
             .Replace("Корсар-Перехватчик", "Corsair Interceptor")
             .Replace("Рейдер «Москит»", "Mosquito Raider")
             .Replace("Дрон-охотник", "Hunter Drone")
             .Replace("Фрегат «Бастион»", "Bastion Frigate")
             .Replace("Корвет «Секира»", "Axe Corvette")
             .Replace("Лазерный снайпер", "Laser Sniper")
             .Replace("ЭМИ-перехватчик", "EMP Interceptor")
             .Replace("Плазменный резак", "Plasma Cutter")
             .Replace("Импульсный шторм", "Pulse Storm")
             .Replace("Тяжёлый рельсотрон", "Heavy Railgun")
             .Replace("Роевые ракеты", "Swarm Missiles")
             .Replace("Weapon_HeavyTorpedo", "Heavy Torpedo")
             .Replace("Weapon_LaserBlue", "Blue Laser")
             .Replace("Weapon_LaserRed", "Red Laser")
             .Replace("Weapon_LaserGreen", "Green Laser")
             .Replace("Weapon_EmpBlaster", "EMP Blaster")
             .Replace("Синий лазер", "Blue Laser")
             .Replace("Красный лазер", "Red Laser")
             .Replace("Зелёный лазер", "Green Laser")
             .Replace("ЭМИ-бластер", "EMP Blaster")
             .Replace("Тяжёлая торпеда", "Heavy Torpedo")
             .Replace("Дуговой излучатель", "Chain Lightning");
        return s;
    }
}

