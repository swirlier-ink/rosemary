using Microsoft.Xna.Framework;
using Rosemary.Common;
using System;
using Rosemary.Core;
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

public sealed class GravelTile : ModTile, ISteppableTile
{
    public override string Texture => Assets.Misc.GravelTile.KEY;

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

    void ISteppableTile.PlayerStep(int i, int j, Player player, TileStepCondition condition)
    {
        if (i != (int)(player.Center.X / 16f))
        {
            return;
        }

        switch (condition)
        {
            case TileStepCondition.OnMovement:
            {
                var chance = 7 - (int)(MathF.Abs(player.velocity.X));
                chance = Math.Max(chance, 2);

                var dust = Dust.NewDustDirect(new Vector2(player.position.X, player.Bottom.Y - 2), player.width, 6, DustType, 0f, 0f, 50, Color.White);

                if (!Rand.NextBool(chance))
                {
                    dust.active = false;

                    return;
                }

                dust.position.X -= player.velocity.X * 0.6f;
                dust.position.Y -= 3f;
                dust.velocity = new Vector2(-(player.velocity.X * 0.2f), Rand.Next(-2f, -0.4f));
            }
            break;

            case TileStepCondition.OnFall:
            {
                for (var k = 0; k < 8; k++)
                {
                    var dust = Dust.NewDustDirect(new Vector2(player.position.X, player.Bottom.Y - 2), player.width, 6, DustType, 0f, 0f, 50, Color.White);

                    var diff = (dust.position.X - player.Center.X);

                    var halfWidth = player.width * 0.5f;
                    var spike = (halfWidth - MathF.Abs(diff)) / halfWidth;

                    spike += 0.2f;

                    dust.velocity = new Vector2(diff * 0.2f, spike * Rand.Next(-2.3f, -1f));

                    dust.scale = Rand.Next(0.8f, 1.05f);
                }
            }
            break;
        }
    }

    void ISteppableTile.StepRecencyDecay(int i, int j, TileStepHandler.StepInfo info)
    { }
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
