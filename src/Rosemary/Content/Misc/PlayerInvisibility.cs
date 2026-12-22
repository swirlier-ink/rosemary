using System.Reflection;
using MonoMod.Cil;
using Rosemary.Common;
using Terraria;
using Terraria.GameContent.UI;
using Terraria.ModLoader;

namespace Rosemary.Content.Misc;

public static class PlayerInvisibility
{
    [OnLoad]
    private static void Load_Visual_HidePlayers()
    {
        IL_Main.RefreshPlayerDrawOrder += RefreshPlayerDrawOrder_HidePlayers;
        On_Main.DrawPlayerMapIcon_CanBeSeen += DrawPlayerMapIcon_HidePlayers;

        // Electing to ignore LegacyMultiplayerClosePlayersOverlay
        IL_NewMultiplayerClosePlayersOverlay.Draw += Draw_HidePlayers;

        MonoModHooks.Modify(
            typeof(Player).GetProperty(
                nameof(Player.ShouldNotDraw),
                BindingFlags.Instance | BindingFlags.Public
            )!.GetMethod,
            ShouldNotDraw_HidePlayers
        );
    }

    private static void ShouldNotDraw_HidePlayers(ILContext il)
    {
        var c = new ILCursor(il);

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdfld<Player>(nameof(Player.itemAnimation))
        );

        c.EmitPop();
        c.EmitLdcI4(0);
    }

    private static void Draw_HidePlayers(ILContext il)
    {
        var c = new ILCursor(il);
        var playerIndex = VariableIndex.Invalid;

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdloc(out playerIndex),
            i => i.MatchLdfld<Player>(nameof(Player.active))
        );

        c.EmitLdloc(playerIndex);
        c.EmitDelegate(static (Player player) => player.invis);

        c.EmitAnd();
    }

    private static bool DrawPlayerMapIcon_HidePlayers(On_Main.orig_DrawPlayerMapIcon_CanBeSeen orig, int playerIndex)
    {
        if (playerIndex == Main.myPlayer
         || !Main.player[playerIndex].invis)
        {
            return orig(playerIndex);
        }

        return false;
    }

    private static void RefreshPlayerDrawOrder_HidePlayers(ILContext il)
    {
        var c = new ILCursor(il);

        var playerIndex = VariableIndex.Invalid;

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdloc(out playerIndex),
            i => i.MatchLdfld<Player>(nameof(Player.outOfRange))
        );

        c.EmitLdloc(playerIndex);
        c.EmitDelegate(static (Player player) => player.invis && Main.myPlayer != player.whoAmI);

        c.EmitOr();
    }
}
