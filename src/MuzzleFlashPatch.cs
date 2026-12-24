using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace ShaderRelink;

/// <summary>
/// Guns made for an older game version lose the link to the muzzle flash and smoke materials. Their flash shapes are
/// still there, so this only gives them the game's own materials, the ones a stock AK-105 uses.
/// </summary>
public class MuzzleFlashPatch : ModulePatch
{
    private static readonly StockMaterial Flash = new("MuzzleFlashTest",
        "assets/systems/effects/muzzleflash/muzzleflash.bundle",
        "Assets/Systems/Effects/MuzzleFlash/MuzzleFlashTest.mat");

    private static readonly StockMaterial Smoke = new("MuzzleSmoke",
        "assets/systems/effects/smoke.bundle",
        "Assets/Systems/Effects/Smoke/MuzzleSmoke.mat");

    private static readonly HashSet<string> Logged = [];

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(FirearmsEffects), nameof(FirearmsEffects.Init));
    }

    [PatchPrefix]
    public static void Prefix(FirearmsEffects __instance)
    {
        try
        {
            if (!Plugin.FixMuzzleFlash.Value)
            {
                return;
            }

            foreach (MuzzleManager manager in __instance.GetComponentsInChildren<MuzzleManager>(true))
            {
                if (manager.JetMaterial == null)
                {
                    manager.JetMaterial = Flash.Get();
                    LogOnce(manager.name, "flash", manager.JetMaterial != null);
                }
            }

            foreach (MuzzleSmoke smoke in __instance.GetComponentsInChildren<MuzzleSmoke>(true))
            {
                if (smoke.Material == null)
                {
                    smoke.Material = Smoke.Get();
                    LogOnce(__instance.name, "smoke", smoke.Material != null);
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
        }
    }

    private static void LogOnce(string weapon, string effect, bool found)
    {
        if (Logged.Add(weapon + effect + found))
        {
            Plugin.LogSource.LogInfo(found
                ? $"{weapon}: gave it the stock muzzle {effect}"
                : $"{weapon}: muzzle {effect} is missing, and the stock one isn't loaded yet");
        }
    }

    private sealed class StockMaterial(string name, string bundleName, string assetPath)
    {
        private Material _material;

        public Material Get()
        {
            if (_material != null)
            {
                return _material;
            }

            foreach (Material material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (material != null && material.name == name)
                {
                    return _material = material;
                }
            }

            // The bundle can be loaded before anything has used the material in it
            foreach (AssetBundle bundle in Resources.FindObjectsOfTypeAll<AssetBundle>())
            {
                if (bundle != null && bundle.name.EndsWith(bundleName, StringComparison.OrdinalIgnoreCase))
                {
                    return _material = bundle.LoadAsset(assetPath)?.TryCast<Material>();
                }
            }

            return null;
        }
    }
}
