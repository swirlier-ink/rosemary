using Terraria.ID;
using Terraria.ModLoader;

namespace Rosemary.Content.Misc;

public static partial class MiscTileSets
{
    // Should be noted that this works above the encumbering stone and will disable pickups for hearts and mana.
    private static bool[] noPassiveFall = [];

    private static Mod Mod => ModContent.GetInstance<ModImpl>();

    [ModSystemHooks.ResizeArrays]
    private static void ResizeArrays()
    {
        noPassiveFall = CreateSet(nameof(noPassiveFall), false);

        return;

        static T[] CreateSet<T>(string name, T defaultState)
        {
            return TileID.Sets.Factory.CreateNamedSet(Mod, name)
                         .RegisterCustomSet(defaultState);
        }
    }

    extension(TileID.Sets)
    {
        public static bool[] NoPassiveFall => noPassiveFall;
    }
}
