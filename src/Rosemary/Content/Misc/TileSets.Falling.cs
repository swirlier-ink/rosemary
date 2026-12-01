using System.Diagnostics;
using MonoMod.Cil;
using Rosemary.Common;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.ModLoader;

namespace Rosemary.Content.Misc;

public static partial class MiscTileSets
{
    [OnLoad]
    private static void Load_Falling()
    {
        using var _ = ModLoader.LoadingSubText("Tile falling logic...");

        On_WorldGen.SectionTileFrameWithCheck += SectionTileFrameWithCheck_DisableFalling;

        On_WorldGen.SpawnFallingBlockProjectile += SpawnFallingBlockProjectile_Disable;

        WorldGen.ModifyPass((PassLegacy)WorldGen.VanillaGenPasses[GenPassNameID.GravitatingSandCleanup], GravitatingSandCleanup_Exclusions);

        IL_WorldGen.SecretSeed.FinalSeedCleanup += FinalSeedCleanup_Exclusions;
    }

    private static void FinalSeedCleanup_Exclusions(ILContext il)
    {
        var c = new ILCursor(il);

        var tileIndex = VariableIndex.Invalid;

        ILLabel? jumpBadStuffNoLike = null;

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdsfld(typeof(TileID.Sets), nameof(TileID.Sets.Falling)),
            i => i.MatchLdloca(out tileIndex),
            i => i.MatchCall<Tile>($"get_{nameof(Tile.type)}"),
            i => i.MatchLdindU2(),
            i => i.MatchLdelemU1(),
            i => i.MatchBrfalse(out jumpBadStuffNoLike)
        );

        Debug.Assert(jumpBadStuffNoLike is not null);

        c.EmitLdloc(tileIndex);

        c.EmitDelegate(
            static (Tile tile) => TileID.Sets.NoPassiveFall[tile.TileType]
        );

        c.EmitBrtrue(jumpBadStuffNoLike);
    }

    private static void GravitatingSandCleanup_Exclusions(ILContext il)
    {
        var c = new ILCursor(il);

        var typeIndex = VariableIndex.Invalid;

        ILLabel? jumpLoopTarget = null;

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdsfld(typeof(TileID.Sets), nameof(TileID.Sets.Falling)),
            i => i.MatchLdloc(out typeIndex),
            i => i.MatchLdelemU1(),
            i => i.MatchBrfalse(out jumpLoopTarget)
        );

        Debug.Assert(jumpLoopTarget is not null);

        c.EmitLdloc(typeIndex);

        c.EmitDelegate(
            static (int type) => TileID.Sets.NoPassiveFall[type]
        );

        c.EmitBrtrue(jumpLoopTarget);
    }

    private static bool inSectionTileFrame;

    private static bool SpawnFallingBlockProjectile_Disable(On_WorldGen.orig_SpawnFallingBlockProjectile orig, int i, int j, int type, Tile tileCache)
    {
        if (inSectionTileFrame
         && TileID.Sets.NoPassiveFall[type])
        {
            return false;
        }

        return orig(i, j, type, tileCache);
    }

    private static void SectionTileFrameWithCheck_DisableFalling(On_WorldGen.orig_SectionTileFrameWithCheck orig, int startX, int startY, int endX, int endY)
    {
        using var _ = inSectionTileFrame.Override(true);

        orig(startX, startY, endX, endY);
    }
}
