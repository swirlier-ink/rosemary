using Microsoft.Xna.Framework;
using MonoMod.Cil;
using Rosemary.Common;
using System;
using System.Diagnostics;
using System.Threading.Channels;
using Terraria;
using Terraria.GameContent.Creative;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;

namespace Rosemary.Content.Misc;

public sealed class GravelDust : ModDust
{
    public override string Texture => Assets.Misc.GravelDust.KEY;

    public override void OnSpawn(Dust dust)
    {
        dust.frame = new Rectangle(0, Main.rand.Next(3) * 14, 14, 14);
    }

    public override bool Update(Dust dust)
    {
        dust.rotation += 0.09f * dust.velocity.X;

        dust.scale -= 0.02f;
        dust.velocity.Y += 0.085f;

        dust.velocity.X *= 0.985f;

        dust.position += dust.velocity;

        if (dust.scale < 0.15f)
        {
            dust.active = false;
        }

        return false;
    }
}

public sealed class GravelItem : ModItem
{
    public override string Texture => Assets.Misc.Gravel.KEY;
    
    public override string LocalizationCategory => "Content.Misc";
    
    public override void SetStaticDefaults()
    {
        CreativeItemSacrificesCatalog.Instance.SacrificeCountNeededByItemId[Type] = 100;
    }

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<GravelTile>());
    }
}

public sealed class GravelTile : ModTile
{
    public override string Texture => Assets.Misc.GravelTile.KEY;

    public override void Load()
    {
        // In the future, tModLoader hooks will be tolerable
        // TODO: Move out if needed elsewhere
        IL_Player.MakeFloorDust += MakeFloorDust_ModifyGravelDust;
    }

    private static void MakeFloorDust_ModifyGravelDust(ILContext il)
    {
        var c = new ILCursor(il);

        var typeIndex = ParameterIndex.Invalid;
        var playerIndex = ParameterIndex.Invalid;
        var fallingIndex = ParameterIndex.Invalid;

        var dustIndexIndex = VariableIndex.Invalid;

        ILLabel? continueLabel = null;

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdarg(out typeIndex),
            i => i.MatchCall(typeof(TileLoader), nameof(TileLoader.HasWalkDust))
        );

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdarg(out playerIndex),
            i => i.MatchCall<Player>(nameof(Player.CanSpawnWalkingEffects)),
            i => i.MatchLdarg(out fallingIndex),
            i => i.MatchOr(),
            i => i.MatchBrfalse(out continueLabel)
        );

        c.GotoNext(
            MoveType.After,
            i => i.MatchCall<Dust>(nameof(Dust.NewDust)),
            i => i.MatchStloc(out dustIndexIndex)
        );

        Debug.Assert(continueLabel is not null);

        c.EmitLdarg(playerIndex);
        c.EmitLdarg(fallingIndex);
        c.EmitLdarg(typeIndex);
        c.EmitLdloc(dustIndexIndex);

        c.EmitDelegate(
            static (Player player, bool falling, int type, int index) =>
            {
                if (type != ModContent.TileType<GravelTile>())
                {
                    return false;
                }

                AdvancedWalkDust(player, falling, Main.dust[index]);

                return true;
            }
        );

        c.EmitBrtrue(continueLabel);
    }

    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;

        TileID.Sets.ChecksForMerge[Type] = true;
        Main.tileMergeDirt[Type] = true;
        Main.tileBrick[Type] = true;

        TileID.Sets.CanBeDugByShovel[Type] = true;
        TileID.Sets.Falling[Type] = true;
        TileID.Sets.Suffocate[Type] = true;
        TileID.Sets.NoPassiveFall[Type] = true;

        TileID.Sets.FallingBlockProjectile[Type] = new(ModContent.ProjectileType<GravelBall>());

        TileID.Sets.CanBeClearedDuringOreRunner[Type] = true;

        AddMapEntry(new Color(130, 119, 107));

        RegisterItemDrop(ModContent.ItemType<GravelItem>());

        DustType = ModContent.DustType<GravelDust>();

        MineResist = 0.5f;
    }

    public override void EmitParticles(int i, int j, Tile tile, short tileFrameX, short tileFrameY, Color tileLight, bool visible)
    {
        if (!visible)
        {
            return;
        }

        var below = Framing.GetTileSafely(i, j + 1);

        if ((below.HasTile
          && Main.tileSolid[below.TileType]
          && !TileID.Sets.Platforms[below.TileType]
          && TileDrawing.IsVisible(below))
         || !Rand.NextBool(16))
        {
            return;
        }

        var topLeft = new Point(i, j).ToWorldCoordinates(0f, 0f);

        var dust = Dust.NewDustDirect(topLeft, 16, 16, ModContent.DustType<GravelDust>());

        dust.scale -= Rand.Next(0.6f);
        dust.velocity = new Vector2(Rand.Next(-0.4f, 0.4f), Rand.Next(0.4f));
        dust.rotation = Rand.Next(MathF.Tau);
    }

    public override void NumDust(int i, int j, bool fail, ref int num)
    {
        num = fail ? 1 : 3;
    }

    public override bool HasWalkDust() => true;

    public override void WalkDust(ref int dustType, ref bool makeDust, ref Color color)
    {
        dustType = DustType;
    }

    public static void AdvancedWalkDust(Player player, bool falling, Dust dust)
    {
        if (falling)
        {
            if (!Rand.NextBool(3))
            {
                dust.active = false;

                return;
            }

            var diff = (dust.position.X - player.Center.X);

            var halfWidth = player.width * 0.5f;
            var spike = (halfWidth - MathF.Abs(diff)) / halfWidth;

            spike += 0.2f;

            dust.velocity = new Vector2(diff * 0.2f, spike * Rand.Next(-2.3f, -1f));

            dust.scale = Rand.Next(0.8f, 1.05f);
        }
        else
        {
            var chance = 7 - (int)(MathF.Abs(player.velocity.X));
            chance = Math.Max(chance, 2);

            if (!Rand.NextBool(chance))
            {
                dust.active = false;

                return;
            }

            dust.position.X -= player.velocity.X * 0.6f;
            dust.position.Y -= 3f;
            dust.velocity = new Vector2(-(player.velocity.X * 0.2f), Rand.Next(-2f, -0.4f));
        }
    }
}

public sealed class GravelBall : ModProjectile
{
    public override string Texture => Assets.Misc.Gravel_Falling.KEY;

    public override void SetStaticDefaults()
    {
        Main.projFrames[Type] = 3;

        ProjectileID.Sets.FallingBlockDoesNotFallThroughPlatforms[Type] = true;
        ProjectileID.Sets.ForcePlateDetection[Type] = true;

        ProjectileID.Sets.FallingBlockTileItem[Type] = new(ModContent.TileType<GravelTile>(), ModContent.ItemType<GravelItem>());
    }

    public override void SetDefaults()
    {
        Projectile.CloneDefaults(ProjectileID.SiltBall);

        Projectile.frame = Rand.Next(Main.projFrames[Type]);
    }
}
