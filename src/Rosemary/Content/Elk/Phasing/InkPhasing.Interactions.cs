using Rosemary.Common;
using System;
using System.Linq;
using System.Text;
using MonoMod.Cil;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Tile_Entities;
using Terraria.ModLoader;

namespace Rosemary.Content.Elk;

public readonly ref struct PhasingGhostScope : IDisposable
{
    private readonly bool[] prior = new bool[Main.maxPlayers];

    public PhasingGhostScope(bool ignoreSelf)
    {
        prior = new bool[Main.maxPlayers];

        for (var i = 0; i < Main.maxPlayers; i++)
        {
            prior[i] = Main.player[i].ghost;

            if (!Main.player[i].active)
            {
                continue;
            }

            if (!Main.player[i].Phasing
             || (ignoreSelf
              && i == Main.myPlayer))
            {
                continue;
            }

            Main.player[i].ghost = true;
        }
    }

    public PhasingGhostScope() : this(false)
    { }

    public void Dispose()
    {
        if (prior is null)
        {
            Main.NewText("how");

            return;
        }

        for (var i = 0; i < Main.maxPlayers; i++)
        {
            Main.player[i].ghost = prior[i];
        }
    }
}

partial class InkPhasing
{
    [OnLoad]
    private static void Load_Interactions()
    {
        using (ModLoader.LoadingSubText("X₀ - Player spectation..."))
        {
            On_Player.CanSpectate += CanSpectate_Disable;
            IL_Player.AnyoneToSpectate += _ => { };
            IL_Player.ClosestSpectatablePlayerTo += _ => { };
            IL_Player.SpectateNextPlayer += _ => { };
            IL_Player.SetOrRequestSpectating += _ => { };
        }

        using (ModLoader.LoadingSubText("X₀ - Player water..."))
        {
            On_Player.CheckDrowning += CheckDrowning_Disable;
        }

        using (ModLoader.LoadingSubText("X₀ - Logic sensors..."))
        {
            On_TELogicSensor.FillPlayerHitboxes += static orig => { using (new PhasingGhostScope()) { orig(); } };
            IL_TELogicSensor.UpdateStartInternal += _ => { };
        }

        using (ModLoader.LoadingSubText("X₀ - Tile interactions..."))
        {
            On_Player.LookForTileInteractions += LookForTileInteractions_Disable;
        }

        using (ModLoader.LoadingSubText("X₀ - Items..."))
        {
            On_Player.GrabItems += GrabItems_Disable;
        }

        using (ModLoader.LoadingSubText("X₀ - Misc..."))
        {
            On_Main.DrawPlayerChatBubbles += static (orig, self) => { using (new PhasingGhostScope()) { orig(self); } };
            On_Main.UpdateWorld_NPCs += static (orig, self) => { using (new PhasingGhostScope()) { orig(self); } };
            On_Projectile.AI_016_Bombs += static (orig, self) => { using (new PhasingGhostScope()) { orig(self); } };
            On_Player.DoDeadCellsBeheadedParticles += DoDeadCellsBeheadedParticles_Disable;
            IL_Main.DrawMouseOver += DrawMouseOver_DisableWorld;
        }

        IL_Player.Update += _ => { };
    }

    private static void GrabItems_Disable(On_Player.orig_GrabItems orig, Player self, int i)
    {
        if (self.Phasing)
        {
            return;
        }

        orig(self, i);
    }

    private static void LookForTileInteractions_Disable(On_Player.orig_LookForTileInteractions orig, Player self)
    {
        if (self.Phasing)
        {
            return;
        }

        orig(self);
    }

    private static void DrawMouseOver_DisableWorld(ILContext il)
    {
        var c = new ILCursor(il);

        var jumpWorldHoveringLabel = c.DefineLabel();

        c.GotoNext(
            MoveType.Before,
            i => i.MatchLdsfld<Main>(nameof(Main.mouseText))
        );

        c.EmitDelegate(static () => Main.LocalPlayer.Phasing);
        c.EmitBrtrue(jumpWorldHoveringLabel);

        c.GotoNext(
            MoveType.After,
            i => i.MatchCall<Main>(nameof(Main.HoverOverNPCs))
        );

        c.MarkLabel(jumpWorldHoveringLabel);
    }

    private static void DoDeadCellsBeheadedParticles_Disable(On_Player.orig_DoDeadCellsBeheadedParticles orig, Player self)
    {
        if (!self.Phasing)
        {
            orig(self);
            return;
        }

        using var _ = self.ghost.Override(true);

        orig(self);
    }

    private static void CheckDrowning_Disable(On_Player.orig_CheckDrowning orig, Player self)
    {
        if (!self.Phasing)
        {
            orig(self);
            return;
        }

        using var _ = self.shimmering.Override(true);

        orig(self);
    }

    private static bool CanSpectate_Disable(On_Player.orig_CanSpectate orig, Player self, int who)
    {
        if (who < 0
         || who == self.whoAmI
         || !Main.player[who].Phasing)
        {
            return orig(self, who);
        }

        return false;
    }
}