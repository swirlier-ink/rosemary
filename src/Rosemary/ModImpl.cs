using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Rosemary.Content;
using Rosemary.Content.Elk;
using System;
using System.IO;
using Rosemary.Common;
using Rosemary.Content.Authorship;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;

namespace Rosemary;

partial class ModImpl : IHasCustomAuthorMessage
{
    public static readonly ElkPhrase ELK_NAME =
        ElkLanguage.NewPhrase
                   .CurlB       .UseHeight(6f).UseOffset(new Vector2(-16f, 0f))
                   .Rosemary                  .UseOffset(new Vector2(-8f, 4f))
                   .BranchRightB.UseHeight(5f).UseOffset(new Vector2(17f, 0f))
                   .DotSmall    .UseHeight(0f).UseOffset(new Vector2(-20f, -8f))
                   .FullStop;

    public static readonly ElkPhrase SMALL_SCRIPT_ELK_NAME =
        ElkLanguage.NewPhrase
                   .OpenBracketA .UseHeight(16f)
                   .BranchRightC .UseHeight(18f)
                   .BranchRightF .UseHeight(12f).UseOffset(new Vector2(-4f, 2f))
                   .CurlA        .UseHeight(22f).UseOffset(new Vector2(4f, -2f))
                   .BranchLeftD  .UseHeight(14f).UseOffset(new Vector2(6f, 0f))
                   .CloseBracketA.UseHeight(12f)
                   .FullStopSmall               .UseOffset(new Vector2(6f, 2f));

    public override void Load()
    {
        ModSourceBestiaryInfoElement = new ModBestiaryInfo.RosemarySourceBestiaryInfoElement(this, string.Empty);

        /*
        MonoModHooks.Add(
            typeof(UIModItem).GetMethod(
                "DrawSelf",
                BindingFlags.Instance | BindingFlags.NonPublic
            ),
            DrawSelf_AuthorTooltip
        );
        */
    }

    private static void DrawSelf_AuthorTooltip(Action<UIModItem, SpriteBatch> orig, UIModItem self, SpriteBatch sb)
    {
        orig(self, sb);

        if (self._modName?.IsMouseHovering is not true
         || self._tooltip != Language.GetTextValue("tModLoader.ModsByline", self._mod.properties.author)
         || !ModLoader.TryGetMod(self._mod.Name, out var mod)
         || mod is not ModImpl)
        {
            return;
        }

        self._tooltip = null;

        Main.SetCustomTooltip(new AuthorTooltip(mod));
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        PacketHandler.Handle(this, reader, whoAmI);
    }

    string IHasCustomAuthorMessage.GetAuthorText()
    {
        Main.SetCustomTooltip(new AuthorTooltip(this));

        return null!;
    }
}
