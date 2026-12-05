using Microsoft.Xna.Framework;
using Rosemary.Common;
using Rosemary.Content.Misc;
using Rosemary.Core;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.Metadata;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Rosemary.Content.Flowers;

public sealed class HeatherTile : ModTile, ISteppableTile
{
    public override string Texture => Assets.Flowers.HeatherTile.KEY;

    public override void SetStaticDefaults()
    {
        Main.tileCut[Type] = true;
        Main.tileBlockLight[Type] = false;
        Main.tileLavaDeath[Type] = true;
        Main.tileWaterDeath[Type] = true;
        Main.tileNoFail[Type] = true;
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileSolid[Type] = false;

        TileID.Sets.TileCutIgnore.Regrowth[Type] = true;
        TileID.Sets.SwaysInWindBasic[Type] = true;
        TileID.Sets.BreakableWhenPlacing[Type] = true;
        TileID.Sets.SpawnsNatureFlies[Type] = true;
        TileID.Sets.IgnoredByGrowingSaplings[Type] = true;

        TileMaterials.SetForTileId(Type, TileMaterials._materialsByName["Plant"]);

        this.NewTileData(TileObjectData.Style1x1)
            .CoordinateHeights(18)
            .DrawFlipHorizontal(true)
            .LavaDeath(true)
            .WaterPlacement(LiquidPlacement.NotAllowed)
            .AnchorBottom(new AnchorData(AnchorType.SolidTile | AnchorType.SolidSide, 1, 0))
            .AnchorValidTiles(
                 TileID.Grass,
                 TileID.GolfGrass,
                 TileID.HallowedGrass,
                 TileID.JungleGrass,
                 TileID.GolfGrassHallowed,
                 ModContent.TileType<GravelTile>()
             )
            .RandomStyleRange(15)
            .StyleHorizontal(true)
            .StyleWrapLimit(7)
            .Register();

        DustType = DustID.GrassBlades;
        HitSound = SoundID.Grass;

        AddMapEntry(new Color(253, 66, 226));
        AddMapEntry(new Color(213, 47, 212));
        AddMapEntry(new Color(253, 67, 112));

        RegisterItemDrop(ItemID.None);
    }

    public override ushort GetMapOption(int i, int j)
    {
        var tile = Framing.GetTileSafely(i, j);

        return (ushort)(tile.TileFrameY / 20);
    }

    void ISteppableTile.PlayerStep(int i, int j, Player player, TileStepCondition condition)
    { }

    void ISteppableTile.StepRecencyDecay(int i, int j, TileStepHandler.StepInfo info)
    {
        if (info.Recency <= 0f)
        {
            return;
        }

        info.Recency += 0.02f;
        info.Recency -= 0.01f;
    }

    public override bool CanPlace(int i, int j) => WorldGen.IsFitToPlaceFlowerIn(i, j, Type);

    public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY, ref int height, ref short tileFrameX, ref short tileFrameY)
    {
        const int half = 5;

        var squish = 0f;

        if (TileStepHandler.STEP_RECENCY.TryGetValue(new Point(i, j), out var info))
        {
            squish = Utils.Remap(info.Time, 0f, 5f, 0f, 1f);
            squish *= info.Recency;
        }

        squish = MathF.Pow(squish, 2f);

        var dist = DistanceFromEdge();

        var slope = dist == -1
            ? (0)
            : (((half - dist) / (float)half) * 12f);

        var off = Math.Min(
            (int)(8 * squish) + (int)slope,
            10
        );

        if ((int)slope >= 6)
        {
            tileFrameY = 60;
        }
        
        offsetY += off;

        return;

        int DistanceFromEdge()
        {
            for (var k = 0; k < half; k++)
            {
                if (!CheckTile(k) || !CheckTile(-k))
                {
                    return k;
                }
            }

            return -1;

            bool CheckTile(int k)
            {
                var tile = Framing.GetTileSafely(i + k, j);

                return tile.HasTile && tile.TileType == Type;
            }
        }
    }
}
