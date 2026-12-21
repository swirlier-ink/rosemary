using Terraria.Graphics.Effects;

namespace Rosemary.Core;

public static class ScreenShaders
{
    [OnLoad]
    private static void Load()
    {
        Filters.Scene["HeatDistortion"]._priority = EffectPriority.VeryLow;
        Filters.Scene["WaterDistortion"]._priority = EffectPriority.VeryLow;
    }
}
