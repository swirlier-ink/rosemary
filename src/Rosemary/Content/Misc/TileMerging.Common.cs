using Rosemary.Core;
using Terraria.ID;
using Terraria.ModLoader;

namespace Rosemary.Content.Misc;

public static class CommonTileMerging
{
    [ModSystemHooks.PostSetupContent]
    private static void PostSetupContent()
    {
        TileMerging.AddCustomMerge(
            TileID.Stone,
            Assets.Misc.Stone_Merge.Asset,
            ModContent.TileType<GravelTile>()
        );
    }
}
