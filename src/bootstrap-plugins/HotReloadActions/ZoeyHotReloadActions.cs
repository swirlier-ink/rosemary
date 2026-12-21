using Bootstrap.HotReloadActions;
using log4net;
using System;
using Terraria.ModLoader;
using Tomat.TML.ClientBootstrap.Framework;

[assembly: System.Reflection.Metadata.MetadataUpdateHandler(typeof(ZoeyHotReloadActionsPlugin))]

namespace Bootstrap.HotReloadActions;

public sealed class ZoeyHotReloadActionsPlugin : LaunchPlugin
{
    public override LaunchPluginMetadata Metadata { get; } = new(
        UniqueId: "zoey.hotreloadactions",
        DisplayName: "Hot Reload Actions",
        Version: "1.0.0",
        Authors: "zoey✦✦",
        Description: "."
    );

    public static ILog Logger { get; } = LogManager.GetLogger("HotReloadActions");

    public static void UpdateApplication(Type[]? updatedTypes)
    {
        if (updatedTypes is null)
        {
            return;
        }

        if (ModLoader.isLoading)
        {
            return;
        }

        Logger.Info("--TEST--");
    }
}
