using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rosemary.Common;
using Rosemary.Content.Misc;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Rosemary.Content.Elk;

public sealed class CrystallizedNought : ModItem
{
    public override void Load()
    {
        On_Main.DrawStar += DrawStar_Offset;
        On_Star.UpdateStars += UpdateStars_UpdateFlicker;

        On_Main.DrawStarsInBackground += DrawStarsInBackground_Batch;
    }

    private static void DrawStarsInBackground_Batch(On_Main.orig_DrawStarsInBackground orig, Main self, Main.SceneArea sceneArea, bool artificial)
    {
        if (!artificial)
        {
            orig(self, sceneArea, artificial);
            return;
        }

        var sb = Main.spriteBatch;

        sb.End(out var ss);
        sb.Begin(ss with { SortMode = SpriteSortMode.Texture });
        {
            orig(self, sceneArea, artificial);
        }
        sb.Restart(ss);
    }

    private static readonly Vector2 star_bounds = new Vector2(1920, 1200);

    private const float flicker_start_delay = 60f * 3.4f;

    private static int flickerDelay;

    private static float flickerTimer;

    private static void StartShimmerStare()
    {
        flickerDelay = 0;

        flickerTimer += 0.01f;
    }

    private static void UpdateStars_UpdateFlicker(On_Star.orig_UpdateStars orig)
    {
        orig();

        if (flickerTimer <= 0f || flickerDelay++ < flicker_start_delay)
        {
            return;
        }

        flickerTimer += 0.01f;

        if (flickerTimer >= 3f)
        {
            flickerTimer = 0f;
        }
    }

    private static void DrawStar_Offset(On_Main.orig_DrawStar orig, Main self, ref Main.SceneArea sceneArea, float starOpacity, Color bgColorForStars, int i, Star star, bool artificial)
    {
        if (!artificial
         || flickerTimer <= 0f
         || star.falling
         || star.hidden)
        {
            orig(self, ref sceneArea, starOpacity, bgColorForStars, i, star, artificial);
            return;
        }

        var topY = sceneArea.bgTopY;

        if (Main.worldSurface <= 30f)
        {
            topY = 0;
        }

        var bounds = new Vector2(sceneArea.totalWidth, sceneArea.totalHeight);

        var focus = Main.LocalPlayer.Center - Main.screenPosition;

        var starPosition = star.position / star_bounds;
        starPosition *= bounds;
        starPosition.Y += topY;

        var difference = starPosition - focus;
        var distance = 1f - MathF.Saturate(difference.Length() / 2200f);

        var endDist = (1f - distance * 0.4f) + 2f;

        var inRange = flickerTimer > distance && endDist > flickerTimer;

        var offset = -difference.Normalized;

        offset.Magnitude =
            inRange
          ? Utils.Remap(flickerTimer, distance, distance + 0.01f, 0f, 13f * star.scale)
          : 0f;

        var scale = MathF.Max(1f - MathF.Abs(flickerTimer - distance), 1f - MathF.Abs(flickerTimer - endDist));
        scale = Utils.Remap(scale, 0.95f, 1f, 1f, 0f);

        var sb = Main.spriteBatch;

        if (inRange)
        {
            var texture = Assets.Elk.Particles.ExpandingCircle.Asset.Value;

            var fastScale = MathF.Pow(scale, 3f);

            var destSize = (new Vector2(28f * fastScale, 50f) * star.scale) / texture.Size();

            var color = Color.White * Utils.Remap(fastScale, 0f, 1f, 1f, 0.07f * star.scale);
            color.A = 0;

            sb.Draw(texture, starPosition, null, color, offset.ToRotation() + MathF.PiOver2, Origin.Center, destSize, SpriteEffects.None, 0f);
        }

        using var _ = star.position.Override(star.position + offset);
        using var __ = star.scale.Override(star.scale * scale);
        using var ___ = star.twinkle.Override(inRange ? 1f : star.twinkle);

        orig(self, ref sceneArea, starOpacity, bgColorForStars, i, star, artificial);
    }

    public override string Texture => Assets.Elk.Shimmer.CrystallizedNought.KEY;

    public override string LocalizationCategory => "Content.Elk";

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 20;

        ItemID.Sets.SolidShimmerReaction[Type] = true;

        Main.itemAnimations[Type] = new DrawAnimationStatic(1, 4);

        ItemID.Sets.Unnamed[Type] = true;
    }

    public override void SetDefaults()
    {
        Item.CloneDefaults(ItemID.FallenStar);

        Item.maxStack = Item.CommonMaxStack;

        Item.rare = ItemRarityID.Purple;

        Item.ammo = AmmoID.None;

        Item.value = Item.buyPrice(gold: 3);
    }

    public override bool OnPickup(WorldItem item, Player player)
    {
        if (ItemNaming.IsUnnamed(Type))
        {
            StartShimmerStare();
        }

        return base.OnPickup(item, player);
    }

    [GlobalItemHooks.PostModifyItemDraw]
    private static void PostModifyItemDraw(Item item, ref PlayerDrawSet drawInfo, DrawData drawData, DrawData? coloredDrawData, [OriginalName("glowmaskDrawData")] DrawData? glowMaskDrawData)
    {
        if (item.type != ModContent.ItemType<CrystallizedNought>())
        {
            return;
        }

        var worldPosition = drawData.position - (drawData.origin * drawData.scale);
        worldPosition += Main.screenPosition;

        Main.NewText(worldPosition);

        var frame = drawData.sourceRect ?? drawData.texture.Bounds;

        var lightDirection = GetWorldLightDirection(worldPosition, frame.Size() * drawData.scale, drawData.rotation);

        var data = GetDrawData(lightDirection, drawData.texture, drawData.position, frame, drawData.rotation, drawData.origin, drawData.scale, drawData.effect);

        drawInfo.DrawDataCache.AddRange(data);
    }

    public override bool PreDrawInWorld(WorldItem item, SpriteBatch sb, Color lightColor, Color alphaColor, ref float rotation, ref float scale, int whoAmI)
    {
        Main.instance.DrawItem_GetBasics(item.inner, whoAmI, out var texture, out var frame, out _);

        var origin = frame.Size() * 0.5f;

        var off = new Vector2((item.width * 0.5f) - origin.X, item.height - frame.Height);

        var position = (item.position + origin + off);

        var lightDirection = GetWorldLightDirection(position, item.Size * scale, rotation);

        var data = GetDrawData(lightDirection, texture, position - Main.screenPosition, frame, rotation, origin, new Vector2(scale), SpriteEffects.None);

        foreach (var d in data)
        {
            d.Draw(sb);
        }

        return false;
    }

    private static Vector2 GetWorldLightDirection(Vector2 position, Vector2 size, float rotation)
    {
        var right = Lighting.GetSubLight(position + new Vector2(size.X * 0.5f, 0f));
        var down = Lighting.GetSubLight(position + new Vector2(0f, size.Y * 0.5f));
        var diagRight = Lighting.GetSubLight(position + new Vector2(size.X, size.Y * 0.5f));
        var diagDown = Lighting.GetSubLight(position + new Vector2(size.X * 0.5f, size.Y));

        var lightDirection = new Vector2(Sum(diagRight) - Sum(down), Sum(diagDown) - Sum(right));

        lightDirection = lightDirection.RotatedBy(-rotation);
        lightDirection.Y -= 0.15f;

        return lightDirection;

        static float Sum(Vector3 vector)
        {
            return vector.X + vector.Y + vector.Z;
        }
    }

    public override bool PreDrawInInventory(SpriteBatch sb, Vector2 position, Rectangle frame, Color drawColor, Color itemColor, Vector2 origin, float scale)
    {
        var texture = TextureAssets.Item[Type].Value;

        var lightDirection = new Vector2(Main.screenWidth * 0.3f, 0f) - position;

        var data = GetDrawData(lightDirection, texture, position, frame, 0f, origin, new Vector2(scale), SpriteEffects.None, true);

        foreach (var d in data)
        {
            d.Draw(sb);
        }

        return false;
    }

    private static List<DrawData> GetDrawData(
        Vector2 lightDirection,
        Texture2D texture,
        Vector2 position,
        Rectangle frame,
        float rotation,
        Vector2 origin,
        Vector2 size,
        SpriteEffects effects,
        bool drawWhite = false
    )
    {
        var data = new List<DrawData>();

        lightDirection = lightDirection.Normalized;

        if (effects.HasFlag(SpriteEffects.FlipVertically))
        {
            lightDirection.Y *= -1;
        }

        if (effects.HasFlag(SpriteEffects.FlipHorizontally))
        {
            lightDirection.X *= -1;
        }

        var redColor = Color.White * (Vector2.Dot(Vector2.UnitX, lightDirection) + 0.25f);
        var greenColor = Color.White * (Vector2.Dot(-Vector2.UnitX, lightDirection) + 0.1f);
        var blueColor = Color.White * (Vector2.Dot(-Vector2.UnitY, lightDirection) + 0.4f);
        redColor.A = 0;
        greenColor.A = 0;
        blueColor.A = 0;

        data.Add(new DrawData(texture, position, frame, Color.Black, rotation, origin, size, effects));

        data.Add(new DrawData(texture, position, texture.Frame(1, 4, 0, 1), redColor, rotation, origin, size, effects));
        data.Add(new DrawData(texture, position, texture.Frame(1, 4, 0, 2), greenColor, rotation, origin, size, effects));
        data.Add(new DrawData(texture, position, texture.Frame(1, 4, 0, 3), blueColor, rotation, origin, size, effects));

        if (drawWhite)
        {
            data.Add(new DrawData(texture, position, frame, Color.White * 0.4f, rotation, origin, size, effects));
        }

        return data;
    } 
}
