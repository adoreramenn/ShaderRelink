using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace ShaderRelink;

/// <summary>
/// Guns made for an older game version lack the simple model that 5.0 guns come with, and icons and previews can catch
/// them in their first animation, tilted. While nobody holds such a gun, its animator is off and it's in the pose its
/// model was made in. The animator is turned back on as soon as the game sets the gun up again, such as for the hands.
/// </summary>
public static class WeaponPose
{
    private const float NoticeableAngle = 1f;

    private static readonly string[] Bones =
        ["Weapon_root", "Weapon_root/Weapon_root_anim", "Weapon_root/Weapon_root_anim/weapon"];

    private static readonly HashSet<IntPtr> Frozen = [];
    private static readonly HashSet<string> Logged = [];

    public static void Freeze(WeaponPrefab weapon)
    {
        if (!Plugin.FixWeaponPose.Value || weapon == null || weapon._weaponObjectSimple != null ||
            weapon._weaponObject == null || weapon._objectInstance == null)
        {
            return;
        }

        Animator animator = weapon._objectInstance.GetComponent<Animator>();
        if (animator != null && animator.enabled)
        {
            animator.enabled = false;
            Frozen.Add(weapon.Pointer);
        }

        foreach (string bone in Bones)
        {
            // The original is the model file itself, which is never animated
            Transform original = weapon._weaponObject.transform.Find(bone);
            Transform current = weapon._objectInstance.transform.Find(bone);
            if (original == null || current == null)
            {
                continue;
            }

            float angle = Quaternion.Angle(original.localRotation, current.localRotation);
            if (angle > NoticeableAngle && Logged.Add(weapon.name + bone))
            {
                Plugin.LogSource.LogInfo($"{weapon.name}: {bone} was turned by {angle:0} degrees, straightened");
            }

            current.localPosition = original.localPosition;
            current.localRotation = original.localRotation;
        }
    }

    public static void Unfreeze(WeaponPrefab weapon)
    {
        if (weapon == null || !Frozen.Remove(weapon.Pointer) || weapon._objectInstance == null)
        {
            return;
        }

        Animator animator = weapon._objectInstance.GetComponent<Animator>();
        if (animator != null)
        {
            animator.enabled = true;
        }
    }
}

/// <summary>Last step of creating a gun that isn't jammed.</summary>
public class WeaponCreatedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(WeaponPrefab), nameof(WeaponPrefab.RevertMalfunctionState));
    }

    [PatchPostfix]
    public static void Postfix(WeaponPrefab __instance, bool hasPlayer)
    {
        try
        {
            if (!hasPlayer)
            {
                WeaponPose.Freeze(__instance);
            }
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
        }
    }
}

/// <summary>Last step of creating a jammed gun.</summary>
public class JammedWeaponCreatedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(WeaponPrefab), nameof(WeaponPrefab.InitMalfunctionState));
    }

    [PatchPostfix]
    public static void Postfix(WeaponPrefab __instance, bool hasPlayer)
    {
        WeaponCreatedPatch.Postfix(__instance, hasPlayer);
    }
}

public class WeaponInitPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.DeclaredMethod(typeof(WeaponPrefab), nameof(WeaponPrefab.Init));
    }

    [PatchPrefix]
    public static void Prefix(WeaponPrefab __instance)
    {
        try
        {
            WeaponPose.Unfreeze(__instance);
        }
        catch (Exception ex)
        {
            Plugin.LogSource.LogError(ex);
        }
    }
}
