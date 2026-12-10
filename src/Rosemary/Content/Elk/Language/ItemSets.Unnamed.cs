using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.Cil;
using Newtonsoft.Json.Linq;
using ReLogic.Graphics;
using Rosemary.Common;
using Rosemary.Common.IO;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI.Chat;

namespace Rosemary.Content.Elk;

// Should be noted that this will NOT work with elklang named items, as they've already been "named."
partial class ElkLangItemSets
{
    public static string NamedItemsPath => Path.Combine(RosemaryIO.SavePath, "item_names.rsmry");

    private static readonly Dictionary<int, LocalizedText> unnamed_prior_names = [];

    [OnLoad]
    private static void Load_Unnamed()
    {
        using var _ = ModLoader.LoadingSubText("Item names...?");

        LoadNames();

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
                if (popupText.Data is not {  } data) // Unnamed: true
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

                using (sb.Scope())
                using (lease.Scope(clearColor: Color.Transparent))
                {
                    sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise);

                    var viewport = Graphics.Device.Viewport.Bounds;
                    var center = viewport.Center();

                    if (phrase is not null)
                    {
                        sb.DrawPhrase(phrase, center, Color.White, 1f, size * 0.5f);
                    }
                    else
                    {
                        sb.DrawString(font, text, center, Color.White, 0f, size * 0.5f, 1f, SpriteEffects.None, 0f);
                    }

                    var ratio = Utils.Remap(popupText.framesSinceSpawn, 0f, 90, 0f, 1f);

                    sb.Draw(TextureAssets.MagicPixel.Value, new Rectangle(0, 0, (int)(viewport.Width * (1f - ratio)), viewport.Height), Color.White);

                    sb.End();
                }

                var scale = popupText.scale;

                if (phrase is not null)
                {
                    scale *= ELK_NAME_POPUP_SCALE;
                }

                var position = popupText.position - Main.screenPosition + (size * 0.5f);

                var scaleRatio = popupText.scale / scaleTarget;

                var shadowColor = Color.Black;

                var interpolant = (popupText.color.A / (float)byte.MaxValue) * scaleRatio * popupText.alpha;
                shadowColor.A = (byte)MathF.Lerp(60f, 127f, interpolant);

                var backingColor = new Color(0, 0, 0, (byte)(interpolant * byte.MaxValue));
                backingColor = Color.Lerp(backingColor, shadowColor, 0.5f);

                for (var i = 0; i < 4; i++)
                {
                    var off = ChatManager.ShadowDirections[i];
                    off *= scaleTarget * 2f;

                    sb.Draw(lease.Target, position + off, null, backingColor, 0f, Origin.Center, scale, SpriteEffects.None, 0f);
                    sb.Draw(lease.Target, position + off, null, shadowColor, 0f, Origin.Center, scale, SpriteEffects.None, 0f);
                }

                var color = popupText.color * scaleRatio * popupText.alpha;

                // TODO: Account for PopupText.rotation
                sb.Draw(lease.Target, position, null, color, 0f, Origin.Center, scale, SpriteEffects.None, 0f);

                return true;
            }
        );
        c.EmitBrtrue(contLoopTarget);
    }

    [OnUnload]
    private static void Unload_Unnamed()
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
                return;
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
