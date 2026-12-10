using Rosemary.Common;
using Rosemary.Common.IO;
using System.Collections.Generic;
using System.IO;
using MonoMod.Cil;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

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

        c.GotoNext()
    }

    [OnUnload]
    private static void Unload_Unnamed()
    {
        SaveNames();
    }

    public static bool IsUnnamed(int type) => unnamed[type];

    public static void Name(int type)
    {
        if (!unnamed[type]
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
        for (var i = 0; i < unnamed.Length; i++)
        {
            if (!unnamed[i])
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
            unnamed[type] = false;
        }
    }

    private static void SaveNames()
    {
        var tag = new TagCompound();

        var namedItems = new List<string>();

        for (var i = 0; i < unnamed.Length; i++)
        {
            if (unnamed[i]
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
