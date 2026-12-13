using MonoMod.Cil;
using Rosemary.Common.IO;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rosemary.Common;
using Rosemary.Content.Elk;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI.Chat;

namespace Rosemary.Content.Misc;

// Works* wit elklang item names, although, should not be used for them.
public static class ItemNaming
{
    public static string NamedItemsPath => Path.Combine(RosemaryIO.SavePath, "item_names.rsmry");

    private static readonly Dictionary<int, LocalizedText> unnamed_prior_names = [];

    private static bool[] unnamed = [];

    private static Mod Mod => ModContent.GetInstance<ModImpl>();

    [ModSystemHooks.ResizeArrays]
    private static void ResizeArrays()
    {
        unnamed = CreateSet(nameof(unnamed), false);

        return;

        static T[] CreateSet<T>(string name, T defaultState)
        {
            return ItemID.Sets.Factory.CreateNamedSet(Mod, name)
                         .RegisterCustomSet(defaultState);
        }
    }

    extension(ItemID.Sets)
    {
        public static bool[] Unnamed => unnamed;
    }

    [OnLoad]
    private static void Load_Unnamed()
    {
        using var _ = ModLoader.LoadingSubText("Item names...?");

        IL_PopupText.DrawItemTextPopups += DrawItemTextPopups_NameCreation;
    }

    private static void DrawItemTextPopups_NameCreation(ILContext il)
    {
        var c = new ILCursor(il);

        var popupTextIndex = VariableIndex.Invalid;
        var scaleTargetIndex = ParameterIndex.Invalid;

        ILLabel? contLoopTarget = null;

        c.GotoNext(
            MoveType.After,
            i => i.MatchLdloc(out popupTextIndex),
            i => i.MatchLdfld<PopupText>(nameof(PopupText.active)),
            i => i.MatchBrfalse(out contLoopTarget)
        );

        c.Clone().GotoNext(
            MoveType.After,
            i => i.MatchLdarg(out scaleTargetIndex),
            i => i.MatchStloc(out int _)
        );

        Debug.Assert(contLoopTarget is not null);

        c.EmitLdloc(popupTextIndex);
        c.EmitLdarg(scaleTargetIndex);
        c.EmitDelegate(
            static (PopupText popupText, float scaleTarget) =>
            {
                if (popupText.Data is not { Unnamed: true } data)
                {
                    return false;
                }

                var item = data.Item;

                var phrase = ItemID.Sets.UsesElkName[item.type];

                var text = popupText.displayText;

                var font = FontAssets.MouseText.Value;

                var size = phrase?.Measure(1f)
                        ?? FontAssets.MouseText.Value.MeasureString(text);

                var bounds = size.ToPoint();

                bounds.X += 60;
                bounds.Y += 30;

                using var lease = RenderTargetPool.Shared.Rent(Graphics.Device, bounds.X, bounds.Y);

                var sb = Main.spriteBatch;

                var expandRatio = Utils.Remap(popupText.framesSinceSpawn, 10f, 35f, 0f, 1f);
                var expand = MathF.Pow(expandRatio, 1.3f);

                using (sb.Scope())
                using (lease.Scope(clearColor: Color.Transparent))
                {
                    var viewport = Graphics.Device.Viewport.Bounds;
                    var center = viewport.Center();

                    if (expandRatio >= 1f)
                    {
                        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);
                        {
                            if (phrase is not null)
                            {
                                sb.DrawPhrase(phrase, center, Color.White, 1f, size * 0.5f);
                            }
                            else
                            {
                                sb.DrawString(font, text, center, Color.White, 0f, size * 0.5f, 1f, SpriteEffects.None, 0f);
                            }
                        }
                        sb.End();
                    }
                    sb.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearWrap, DepthStencilState.None, RasterizerState.CullCounterClockwise);
                    {
                        var effect = Assets.Elk.Language.NameFormation.CreateNameFormationShader();

                        var disintegrationRatio = Utils.Remap(popupText.framesSinceSpawn, 55f, 180f, 0f, 1f);

                        var areaSize = size;
                        areaSize.X *= expand;

                        var area = Utils.CenteredRectangle(center, areaSize);

                        if (phrase is null)
                        {
                            area.Height -= 4;
                        }

                        effect.Parameters.Threshold = disintegrationRatio;
                        effect.Parameters.Source = area.Size();

                        effect.Apply();

                        sb.Draw(Assets.Noise.WebNoise.Asset.Value, area, Color.White);
                    }
                    sb.End();
                }

                var scale = popupText.scale;

                if (phrase is not null)
                {
                    scale *= ElkLangItemSets.ELK_NAME_POPUP_SCALE;
                }

                var position = popupText.position - Main.screenPosition + (size * 0.5f);

                var scaleRatio = popupText.scale / scaleTarget;

                var color = popupText.color;

                var shadowLight = color;
                shadowLight.Hue += 0.2f;
                shadowLight.A = 0;

                var shadowColor = Color.Black;
                shadowColor = Color.Lerp(shadowLight, shadowColor, expandRatio);

                var interpolant = (popupText.color.A / (float)byte.MaxValue) * scaleRatio * popupText.alpha;
                shadowColor.A = (byte)MathF.Lerp(60f, 127f, interpolant);

                var backingColor = new Color(0, 0, 0, (byte)(interpolant * byte.MaxValue));
                backingColor = Color.Lerp(backingColor, shadowColor, 0.5f);

                DrawSparkles();

                var glowRatio = Utils.Remap(popupText.framesSinceSpawn, 5f, 220f, 0f, 1f);
                color = Color.Lerp(Color.White, color, 1f - MathF.Pow(1f - glowRatio, 3f));

                for (var i = 0; i < 4; i++)
                {
                    var off = ChatManager.ShadowDirections[i];
                    off *= scaleTarget * 2f;

                    sb.Draw(lease.Target, position + off, null, backingColor, popupText.rotation, Origin.Center, scale, SpriteEffects.None, 0f);
                    sb.Draw(lease.Target, position + off, null, shadowColor, popupText.rotation, Origin.Center, scale, SpriteEffects.None, 0f);
                }

                sb.Draw(lease.Target, position, null, color, popupText.rotation, Origin.Center, scale, SpriteEffects.None, 0f);

                return true;

                void DrawSparkles()
                {
                    var e98 = TextureAssets.Extra[ExtrasID.NinetyEight].Value;

                    var white = Color.White;
                    white.A = 0;

                    var backing = color * scaleRatio * popupText.alpha;

                    var sparkleScale = Utils.Remap(popupText.framesSinceSpawn, 5f, 40f, 0f, 1f);
                    sparkleScale = MathF.Sin(sparkleScale * MathF.PI) * scale;
                    sparkleScale = 1f - MathF.Pow(1f - sparkleScale, 2f);

                    var off = size.X * scale * 0.5f * expand;

                    var rotation = Main.GlobalTimeWrappedHourly;

                    sb.Draw(e98, position + new Vector2(off, -4f), null, backing, rotation, Origin.Center, new Vector2(0.2f, 0.6f) * sparkleScale, SpriteEffects.None, 0f);
                    sb.Draw(e98, position + new Vector2(-off, -4f), null, backing, rotation, Origin.Center, new Vector2(0.2f, 0.6f) * sparkleScale, SpriteEffects.None, 0f);

                    sb.Draw(e98, position + new Vector2(off, -4f), null, backing, 0f, Origin.Center, new Vector2(0.6f, 1.5f) * sparkleScale, SpriteEffects.None, 0f);
                    sb.Draw(e98, position + new Vector2(-off, -4f), null, backing, 0f, Origin.Center, new Vector2(0.6f, 1.5f) * sparkleScale, SpriteEffects.None, 0f);

                    sb.Draw(e98, position + new Vector2(off, -4f), null, white, 0f, Origin.Center, new Vector2(0.3f, 1.2f) * sparkleScale, SpriteEffects.None, 0f);
                    sb.Draw(e98, position + new Vector2(-off, -4f), null, white, 0f, Origin.Center, new Vector2(0.3f, 1.2f) * sparkleScale, SpriteEffects.None, 0f);
                }
            }
        );
        c.EmitBrtrue(contLoopTarget);
    }

    [ModSystemHooks.PostSetupContent]
    private static void PostSetupContent()
    {
        LoadNames();
    }

    [OnUnload]
    private static void Unload()
    {
        SaveNames();
    }

    public static bool IsUnnamed(int type) => ItemID.Sets.Unnamed[type];

    public static void Name(int type)
    {
        if (!ItemID.Sets.Unnamed[type]
         && unnamed_prior_names.ContainsKey(type))
        {
            return;
        }

        unnamed[type] = false;
        Lang._itemNameCache[type] = unnamed_prior_names[type];
    }

    [ModPlayerHooks.PostSavePlayer]
    private static void PostSavePlayer() => SaveNames();

    [ModSystemHooks.OnWorldUnload]
    private static void OnWorldUnload() => SaveNames();

    // Ran after ItemLoader.FinishSetup, TODO: Move to a separate hook? Should this load order be relied on?
    [ModSystemHooks.ModifyGameTipVisibility]
    private static void ModifyGameTipVisibility(IReadOnlyList<GameTipData> gameTips)
    {
        for (var i = 0; i < ItemID.Sets.Unnamed.Length; i++)
        {
            if (!ItemID.Sets.Unnamed[i])
            {
                continue;
            }

            unnamed_prior_names[i] = Lang._itemNameCache[i];
            Lang._itemNameCache[i] = LocalizedText.Empty;
        }
    }

    private static void LoadNames()
    {
        try
        {
            Directory.CreateDirectory(RosemaryIO.SavePath);
        }
        catch
        {
            ModContent.GetInstance<ModImpl>().Logger.Warn($"Could not create directory at: \"{RosemaryIO.SavePath}\"!");
            return;
        }

        if (!File.Exists(NamedItemsPath))
        {
            CreateEmpty();

            return;
        }

        var tag = TagIO.FromFile(NamedItemsPath);

        var namedItems = tag.Get<string[]>(nameof(unnamed));

        foreach (var name in namedItems)
        {
            if (ModContent.TryFind<ModItem>(name, out var item))
            {
                MarkNamed(item.Type);

                continue;
            }

            if (int.TryParse(name.Split('/')[1], out var id))
            {
                MarkNamed(id);
            }
        }

        return;

        static void CreateEmpty()
        {
            var tag = new TagCompound();

            TagIO.ToFile(tag, NamedItemsPath);
        }

        static void MarkNamed(int type)
        {
            ItemID.Sets.Unnamed[type] = false;
        }
    }

    private static void SaveNames()
    {
        var tag = new TagCompound();

        var namedItems = new List<string>();

        for (var i = 0; i < ItemID.Sets.Unnamed.Length; i++)
        {
            if (ItemID.Sets.Unnamed[i]
             || !unnamed_prior_names.ContainsKey(i))
            {
                continue;
            }

            if (ItemLoader.GetItem(i) is { } modItem)
            {
                namedItems.Add(modItem.FullName);
            }
            else
            {
                namedItems.Add($"Terraria/{i}");
            }
        }

        tag[nameof(unnamed)] = namedItems.ToArray();

        TagIO.ToFile(tag, NamedItemsPath);
    }

#if DEBUG
    public sealed class ResetNamesCommand : ModCommand
    {
        public override string Command => "clrnames";

        public override CommandType Type => CommandType.Chat;

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            var tag = new TagCompound();

            TagIO.ToFile(tag, NamedItemsPath);
        }
    }
#endif
}
