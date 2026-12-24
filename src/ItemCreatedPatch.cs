using System;
using System.Collections.Generic;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Custom.Utils;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace ShaderRelink;

/// <summary>Every item model, for icons, inspecting and in raid, comes out of this method.</summary>
public class ItemCreatedPatch : ModulePatch
{
    private const int CleanChecks = 3;

    // Bundles that never needed a fix are only checked a few times, since casings and such are created constantly.
    // Bundles that did are always checked, because the game can unload and reload them.
    private static readonly Dictionary<string, int> Clean = [];

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(ObjectsFactory.Pools), nameof(ObjectsFactory.Pools.PopOrCreate),
            [typeof(ResourceKey), typeof(bool)]);
    }

    [PatchPostfix]
    public static void Postfix(ResourceKey resourceKey, GameObject __result)
    {
        try
        {
            if (!Plugin.Enabled.Value || __result == null)
            {
                return;
            }

            string path = resourceKey?.path ?? string.Empty;
            Clean.TryGetValue(path, out int clean);
            if (clean >= CleanChecks)
            {
                return;
            }

            bool found = Relinker.Fix(__result, path);
            if (clean == 0 && !found && BundleManager.Bundles.ContainsKey(path))
            {
                Relinker.Describe(__result, path);
            }

            Clean[path] = found ? int.MinValue : clean + 1;
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
        }
    }
}
