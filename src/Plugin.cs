using System;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;

namespace ShaderRelink;

[BepInPlugin("com.ramen.shaderrelink", "Shader Relink", "1.0.5")]
[BepInDependency("com.sptushonka.core")]
public class Plugin : BasePlugin
{
    public static ManualLogSource LogSource;
    public static ConfigEntry<bool> Enabled;
    public static ConfigEntry<bool> FixWeaponPose;
    public static ConfigEntry<bool> FixMuzzleFlash;

    public override void Load()
    {
        LogSource = Log;
        Enabled = Config.Bind("Shader Relink", "Enabled", true,
            "Give pink modded items a working game shader. Restart the game after changing this.");
        FixWeaponPose = Config.Bind("Shader Relink", "Straighten modded guns", true,
            "Fix modded guns that are tilted in icons and previews.");
        FixMuzzleFlash = Config.Bind("Shader Relink", "Stock muzzle flash", true,
            "Give modded guns that lost their muzzle flash the game's own one.");

        try
        {
            new ItemCreatedPatch().Enable();
            Log.LogInfo("Shader Relink loaded");
            ResetIcons();
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to enable: {ex}");
        }

        try
        {
            new MuzzleFlashPatch().Enable();
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to enable the muzzle flash fix: {ex}");
        }

        try
        {
            // Turning animators back on comes first, so guns can't get stuck if a later patch fails
            new WeaponInitPatch().Enable();
            new WeaponCreatedPatch().Enable();
            new JammedWeaponCreatedPatch().Enable();
        }
        catch (Exception ex)
        {
            Log.LogError($"Failed to enable the gun pose fix: {ex}");
        }
    }

    /// <summary>
    /// The game keeps item icons on disk, including ones made while the items were pink. Moves them aside once per
    /// version of this plugin, before the game reads them. The game then makes new ones.
    /// </summary>
    private void ResetIcons()
    {
        const string version = "1.0.5";
        ConfigEntry<string> done = Config.Bind("Shader Relink", "Icons reset for version", string.Empty,
            "Clear this to make the game redraw all item icons on the next start.");
        if (!Enabled.Value || done.Value == version)
        {
            return;
        }

        try
        {
            string icons = Path.Combine(BepInEx.Paths.GameRootPath, "SPT_Runtime", "user", "sptappdata", "live");
            if (Directory.Exists(icons))
            {
                Directory.Move(icons, $"{icons}_old_{DateTime.Now:yyyyMMdd_HHmmss}");
                Log.LogInfo("Moved the old item icons aside, the game will draw new ones");
            }
            else
            {
                Log.LogWarning($"No item icons found at {icons}");
            }

            done.Value = version;
        }
        catch (Exception ex)
        {
            Log.LogError($"Couldn't move the old item icons: {ex.Message}");
        }
    }
}
