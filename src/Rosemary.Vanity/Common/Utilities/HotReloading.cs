using System;
using System.Linq;
using Microsoft.Xna.Framework;
using MonoMod.RuntimeDetour;
using MonoMod.RuntimeDetour.HookGen;
using Rosemary.Common;
using Terraria;
using Terraria.ModLoader;

#if DEBUG
[assembly: System.Reflection.Metadata.MetadataUpdateHandler(typeof(Rosemary.Vanity.Common.HotReloading))]

namespace Rosemary.Vanity.Common;

file static class HotReloading
{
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

        OnHotReload?.Invoke(updatedTypes);
    }

    private static event Action<Type[]>? OnHotReload;

    [OnLoad]
    private static void Load()
    {
        OnHotReload += OnHotReload_SetStaticDefaults;
        OnHotReload += OnHotReload_MonoModHooks;
    }

    private static void OnHotReload_SetStaticDefaults(Type[] updatedTypes)
    {
        foreach (var type in updatedTypes)
        {
            // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
            if (type is null
             || !type.IsAssignableTo(typeof(ModType)))
            {
                return;
            }

            Main.NewText($"Running {nameof(ModType.SetStaticDefaults)} for type {type.Name}...", Color.Yellow);

            ModContent.GetInstanceAs<ModType>(type).SetStaticDefaults();
        }
    }

    private static void OnHotReload_MonoModHooks(Type[] updatedTypes)
    {
        var edits = MonoModHooks._hookCache.Values.Where(IsEditAndFromUpdatedType).Select(p => p as ILHook);

        edits = edits.Union(HookEndpointManager.ILHooks.Values.Where(FromUpdatedType));

        foreach (var edit in edits)
        {
            Main.NewText($"Reapplying {nameof(ILHook)} {edit?.Manipulator.Method.DeclaringType?.Name}::{edit?.Manipulator.Method.Name} for {edit?.Method.DeclaringType?.Name}::{edit?.Method.Name}...", Color.Yellow);

            try
            {
                edit?.Undo();
                edit?.Apply();
            }
            catch (Exception ex)
            {
                Main.NewText($"Error reapplying {nameof(ILHook)}: {ex.Message}", Color.Red);
            }
        }

        return;

        bool IsEditAndFromUpdatedType(IDisposable potentialEdit)
        {
            return potentialEdit is ILHook edit && FromUpdatedType(edit);
        }

        bool FromUpdatedType(ILHook edit)
        {
            return updatedTypes.Contains(edit.Manipulator.Method.DeclaringType);
        }
    }
}
#endif
