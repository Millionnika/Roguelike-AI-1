public enum SectorEffectType
{
    None,
    AlliedDefense,
    MeteorStorm,
    GravityWell,
    BlackHole,
    ConvoyEscort
}

public static class SectorEffectTypeExtensions
{
    public static bool IsDebuff(this SectorEffectType effect)
    {
        return effect == SectorEffectType.MeteorStorm ||
               effect == SectorEffectType.GravityWell ||
               effect == SectorEffectType.BlackHole;
    }

    public static string GetDisplayName(this SectorEffectType effect)
    {
        switch (effect)
        {
            case SectorEffectType.AlliedDefense: return "Защита станции";
            case SectorEffectType.ConvoyEscort: return "Сопровождение конвоя";
            case SectorEffectType.MeteorStorm: return "Метеоритный поток";
            case SectorEffectType.GravityWell: return "Гравитационная аномалия";
            case SectorEffectType.BlackHole: return "Гравитация чёрной дыры";
            default: return "Разведка сектора";
        }
    }

    public static string GetShortBadge(this SectorEffectType effect)
    {
        switch (effect)
        {
            case SectorEffectType.AlliedDefense: return "ЗАЩИТА";
            case SectorEffectType.ConvoyEscort: return "КОНВОЙ";
            case SectorEffectType.MeteorStorm: return "МЕТЕОР";
            case SectorEffectType.GravityWell: return "ГРАВ.";
            case SectorEffectType.BlackHole: return "Ч.ДЫРА";
            default: return string.Empty;
        }
    }

    public static string GetDescription(this SectorEffectType effect)
    {
        switch (effect)
        {
            case SectorEffectType.AlliedDefense: return "Союзная станция просит помощи. Удерживайте зону и эвакуируйте экипаж.";
            case SectorEffectType.ConvoyEscort: return "Союзный транспорт идёт к точке прыжка. Защищайте его от варп-атак!";
            case SectorEffectType.MeteorStorm: return "Метеориты периодически пролетают через сектор и повреждают корабли.";
            case SectorEffectType.GravityWell: return "Гравитация звезды делает перемещение кораблей вязким и медленным.";
            case SectorEffectType.BlackHole: return "Сильная гравитация чёрной дыры замедляет движение и затягивает корабли к центру.";
            default: return "Особых модификаторов сектора нет.";
        }
    }
}