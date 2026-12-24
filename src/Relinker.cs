using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ShaderRelink;

/// <summary>
/// Bundles made for an older game version point at shaders by an id that no longer exists, which leaves the material
/// without a shader. The material still has the settings it was saved with, and each shader has its own set of them,
/// so those tell which shader it was made for. Only changes materials in memory, never the files.
/// </summary>
public static class Relinker
{
    private const string Main = "p0/Reflective/Bumped Specular SMap";
    private const string ErrorShader = "Hidden/InternalErrorShader";
    private const float MissingWeight = 1.25f;
    private const int EnoughNames = 6;

    // Shaders that items use, most common first
    private static readonly string[] Names =
    [
        Main,
        "p0/Reflective/Specular",
        "p0/Reflective/Bumped Specular",
        "p0/Reflective/Bumped Emissive Specular SMap",
        "p0/Reflective/Bumped Emissive Specular",
        "p0/Reflective/Bumped Specular SMap Transparent Cutoff",
        "p0/Reflective/Bumped Specular SMap Transparent",
        "p0/Bumped Specular",
        "p0/Bumped Specular SMap",
        "p0/Cutout/Bumped Diffuse",
        "p0/Transparent/Reflective/Specular",
        "Global Fog/Transparent Reflective Specular",
        "CW FX/OpticSight",
        "CW FX/BackLens",
        "CW FX/Collimator",
        "Custom/OpticGlass",
        "Custom/LaserBeam",
        "Custom/LaserPoint",
        "Unlit/Color2",
        "EFT/Glass",
        "EFT/CollimatorGlass",
        "EFT/BumpedGlass",
        "Transparent/DepthZwrite"
    ];

    private static readonly MaterialPropertyType[] PropertyTypes =
    [
        MaterialPropertyType.Float,
        MaterialPropertyType.Int,
        MaterialPropertyType.Vector,
        MaterialPropertyType.Texture
    ];

    private static readonly List<Candidate> Candidates = [];
    private static readonly Dictionary<string, float> Weights = [];
    private static readonly HashSet<string> Logged = [];

    /// <summary>Returns whether anything on the model was broken.</summary>
    public static bool Fix(GameObject model, string path)
    {
        bool found = false;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null)
            {
                continue;
            }

            foreach (Material material in renderer.sharedMaterials)
            {
                if (material != null && IsBroken(material))
                {
                    found = true;
                    Fix(material, path);
                }
            }
        }

        return found;
    }

    /// <summary>Logs the shaders of a modded item that didn't need a fix, in case it looks wrong anyway.</summary>
    public static void Describe(GameObject model, string path)
    {
        var shaders = new HashSet<string>();
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material material = renderer != null ? renderer.sharedMaterial : null;
            shaders.Add(material != null ? material.shader?.name ?? "none" : $"no material on {renderer?.name}");
        }

        LogOnce(path, $"Nothing to fix in [{path}], uses {string.Join(", ", shaders)}");
    }

    private static bool IsBroken(Material material)
    {
        Shader shader = material.shader;
        return shader == null || shader.name == ErrorShader || !shader.isSupported;
    }

    private static void Fix(Material material, string path)
    {
        if (!LoadCandidates())
        {
            LogOnce("candidates", "The game's shaders aren't loaded yet");
            return;
        }

        string original = material.shader != null ? material.shader.name : ErrorShader;
        Il2CppStringArray keywords = material.shaderKeywords;
        int queue = material.rawRenderQueue;

        HashSet<string> saved = SavedNames(material);
        Shader target = Candidates.FirstOrDefault(c => c.Name == original)?.Shader;
        string reason = "same name";
        if (target == null && saved.Count >= EnoughNames)
        {
            target = BestMatch(saved);
            reason = $"{saved.Count} saved settings";
        }

        if (target == null)
        {
            target = MatchByTextures(material, path);
            reason = "textures";
        }

        material.shader = target;
        if (keywords != null)
        {
            material.shaderKeywords = keywords;
        }

        if (queue >= 0 && material.rawRenderQueue != queue)
        {
            material.renderQueue = queue;
        }

        LogOnce(path + material.name, $"{material.name}: {original} -> {target.name} ({reason}) [{path}]");
    }

    private static HashSet<string> SavedNames(Material material)
    {
        var names = new HashSet<string>();
        foreach (MaterialPropertyType type in PropertyTypes)
        {
            Il2CppStringArray saved = material.GetPropertyNames(type);
            for (int i = 0; i < (saved?.Length ?? 0); i++)
            {
                names.Add(saved[i]);
            }
        }

        return names;
    }

    /// <summary>Settings that few shaders have count for more. Ones the material lacks count against the shader.</summary>
    private static Shader BestMatch(HashSet<string> saved)
    {
        Candidate best = null;
        float bestScore = float.MinValue;
        foreach (Candidate candidate in Candidates)
        {
            float score = candidate.Properties.Sum(p => saved.Contains(p) ? Weights[p] : -MissingWeight * Weights[p]);
            if (score > bestScore)
            {
                best = candidate;
                bestScore = score;
            }
        }

        return best?.Shader;
    }

    /// <summary>
    /// Fallback for when Unity doesn't report the saved settings of a material without a shader. Saved textures can
    /// still be read once a shader that has them is assigned, and lens parts have their own ones.
    /// </summary>
    private static Shader MatchByTextures(Material material, string path)
    {
        string name = material.name;
        if (Contains(name, "backlens", "back_lin", "rear lens"))
        {
            return Find("CW FX/BackLens") ?? Find(Main);
        }

        if (name.StartsWith("unlit", StringComparison.OrdinalIgnoreCase))
        {
            return Find("Unlit/Color2") ?? Find(Main);
        }

        string target;
        if (Has(material, Main, "_SpecMap"))
        {
            target = Has(material, "p0/Reflective/Bumped Emissive Specular SMap", "_EmissionMap")
                ? "p0/Reflective/Bumped Emissive Specular SMap"
                : Main;
        }
        else if (Has(material, "CW FX/Collimator", "_FadeTex"))
        {
            target = "CW FX/Collimator";
        }
        else if (Has(material, "CW FX/OpticSight", "_MaskTex") || Has(material, "CW FX/OpticSight", "_MaskTex2"))
        {
            target = "CW FX/OpticSight";
        }
        else if (Has(material, "CW FX/OpticSight", "_MarkTex"))
        {
            target = Contains(path, "/scopes/") ? "CW FX/OpticSight" : "CW FX/Collimator";
        }
        else if (Has(material, "Custom/OpticGlass", "_SpecTex") || Contains(name, "opticglass"))
        {
            target = "Custom/OpticGlass";
        }
        else if (Has(material, "Custom/LaserBeam", "_Tex3D"))
        {
            target = "Custom/LaserBeam";
        }
        else if (Has(material, "Custom/LaserPoint", "_NoiseTex"))
        {
            target = "Custom/LaserPoint";
        }
        else if (Contains(name, "glass"))
        {
            target = "EFT/Glass";
        }
        else if (Has(material, Main, "_BumpMap"))
        {
            target = "p0/Reflective/Bumped Specular";
        }
        else
        {
            target = "p0/Reflective/Specular";
        }

        return Find(target) ?? Find(Main);
    }

    private static bool Has(Material material, string shaderName, string texture)
    {
        Shader shader = Find(shaderName);
        if (shader == null)
        {
            return false;
        }

        material.shader = shader;
        return material.GetTexture(texture) != null;
    }

    private static bool Contains(string text, params string[] parts)
    {
        return parts.Any(part => text.Contains(part, StringComparison.OrdinalIgnoreCase));
    }

    private static Shader Find(string name)
    {
        return Candidates.FirstOrDefault(c => c.Name == name)?.Shader;
    }

    private static bool LoadCandidates()
    {
        if (Candidates.Count > 0 && Candidates.All(c => c.Shader != null))
        {
            return true;
        }

        Candidates.Clear();
        Weights.Clear();

        Dictionary<string, Shader> loaded = null;
        foreach (string name in Names)
        {
            Shader shader = Shader.Find(name);
            if (shader == null || !shader.isSupported)
            {
                loaded ??= LoadedShaders();
                if (!loaded.TryGetValue(name, out shader))
                {
                    continue;
                }
            }

            var properties = new HashSet<string>();
            for (int i = 0; i < shader.GetPropertyCount(); i++)
            {
                properties.Add(shader.GetPropertyName(i));
            }

            Candidates.Add(new Candidate(name, shader, properties));
        }

        if (Find(Main) == null)
        {
            Candidates.Clear();
            return false;
        }

        foreach (string property in Candidates.SelectMany(c => c.Properties).Distinct())
        {
            int uses = Candidates.Count(c => c.Properties.Contains(property));
            Weights[property] = 1f + MathF.Log((float)Candidates.Count / uses);
        }

        Plugin.LogSource.LogInfo($"Found {Candidates.Count} of {Names.Length} item shaders");
        return true;
    }

    private static Dictionary<string, Shader> LoadedShaders()
    {
        var shaders = new Dictionary<string, Shader>();
        foreach (Shader shader in Resources.FindObjectsOfTypeAll<Shader>())
        {
            if (shader != null && shader.isSupported)
            {
                shaders.TryAdd(shader.name, shader);
            }
        }

        return shaders;
    }

    private static void LogOnce(string key, string message)
    {
        if (Logged.Add(key))
        {
            Plugin.LogSource.LogInfo(message);
        }
    }

    private sealed record Candidate(string Name, Shader Shader, HashSet<string> Properties);
}
