using System;
using Rosemary.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Rosemary.Content.Misc;

public static partial class MiscTileSets
{
    [OnLoad]
    private static void Load_Anchors()
    {
        using var _ = ModLoader.LoadingSubText("Tile anchors...");

        On_TileObject.CanPlace += CanPlace_AllowSlopedTiles;
    }

    private static bool CanPlace_AllowSlopedTiles(On_TileObject.orig_CanPlace orig, int x, int y, int type, int style, int dir, out TileObject objectData, bool onlyCheck, int? forcedRandom, bool checkStay)
    {
        if (!TileID.Sets.AllowSlopedAnchor[type])
        {
            return orig(x, y, type, style, dir, out objectData, onlyCheck, forcedRandom, checkStay);
        }

        var tileData = TileObjectData.GetTileData(type, style);
        var alternates = Math.Max(tileData.AlternatesCount, 1);

        var priorFlattenAnchors = new bool[alternates];

        for (var i = 0; i < alternates; i++)
        {
            var data = TileObjectData.GetTileData(type, style, i);
            
            priorFlattenAnchors[i] = data.FlattenAnchors;
            data.FlattenAnchors = true;
        }
        try
        {
            return orig(x, y, type, style, dir, out objectData, onlyCheck, forcedRandom, checkStay);
        }
        finally
        {
            for (var i = 0; i < alternates; i++)
            {
                var data = TileObjectData.GetTileData(type, style, i);

                data.FlattenAnchors = priorFlattenAnchors[i];
            }
        }
    }
}
