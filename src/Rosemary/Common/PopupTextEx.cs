using GoldMeridian.CodeAnalysis;
using Microsoft.Xna.Framework;
using Rosemary.Content.Elk;
using Terraria;
using Terraria.GameContent.UI;

namespace Rosemary.Common;

[ExtensionDataFor<PopupText>]
internal sealed class PopupTextData
{
    public required Item Item { get; set; }

    // See: Elk/Language/ItemSets.Unnamed.cs
    // Acts as an extra PopupTextContext value*
    public required bool Unnamed { get; set; }
}

file static class PopupTextDataBehavior
{
    [OnLoad]
    private static void Load()
    {
        On_PopupText.NewText_PopupTextContext_Item_Vector2_int_bool_bool += NewText_CacheItem;
        On_PopupText.ResetText += ResetText_ResetData;
    }

    private static void ResetText_ResetData(On_PopupText.orig_ResetText orig, PopupText text)
    {
        orig(text);

        text.Data = null;
    }

    private static int NewText_CacheItem(On_PopupText.orig_NewText_PopupTextContext_Item_Vector2_int_bool_bool orig, PopupTextContext context, Item newItem, Vector2 position, int stack, bool noStack, bool longText)
    {
        var unnamed = ElkLangItemSets.IsUnnamed(newItem.type);

        if (unnamed)
        {
            ElkLangItemSets.Name(newItem.type);
        }

        unnamed |= true;

        var index = orig(context, newItem, position, stack, noStack, longText);

        if (index == -1)
        {
            return index;
        }

        var popupText = PopupText.popupText[index];

        popupText.Data = new PopupTextData
        {
            Item = newItem.Clone(),
            Unnamed = unnamed,
        };

        if (unnamed)
        {
            popupText.NoStack = true;
            popupText.lifeTime += 150;
        }

        return index;
    }
}
