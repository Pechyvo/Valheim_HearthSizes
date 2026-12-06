using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace Pechyvo.HearthSizes;

[BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
[BepInDependency(Jotunn.Main.ModGuid)]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
public sealed class Plugin : BaseUnityPlugin
{
    private enum LoggingLevel { Off, Basic, Verbose }

    private const float VanillaWidth = 4f;
    private const float VanillaDepth = 3f;
    private ConfigEntry<string> variants = null!;
    private ConfigEntry<bool> serverSync = null!;
    private ConfigEntry<LoggingLevel> loggingLevel = null!;
    private ConfigEntry<string> savedWorldSizes = null!;
    private ConfigEntry<bool> worldUsesServerVariants = null!;
    private ConfigEntry<string> worldActiveVariants = null!;
    private string localVariants = "";
    private readonly ConfigurationManagerAttributes variantPermissions = new();
    private readonly Dictionary<(int Width, int Depth), int> retainedSizes = new();
    private WorldHearthMemory worldMemory = null!;
    private string? appliedVariants;
    private readonly Dictionary<(int Width, int Depth), CustomPiece> registeredPieces = new();
    private readonly List<GameObject> registeredEffects = new();

    private void Awake()
    {
        serverSync = Config.Bind("Multiplayer", "ServerSyncAndLock", true,
            new ConfigDescription("Use the server's buildable sizes and lock editing for non-admins. Reload the hosted world or restart the dedicated server after changing this setting, then reconnect.",
                null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
        variants = Config.Bind("Hearths", "Variants", "4x4:20, 4x2:10, 2x2:5",
            new ConfigDescription(
                "Comma-separated width x depth : stone cost entries, e.g. 4x4:20, 2x2:5. Dimensions are in whole metres. Size and cost changes apply on world reload.",
                null, variantPermissions));
        loggingLevel = Config.Bind("Debug", "Logging level", LoggingLevel.Basic,
            new ConfigDescription(
                "Off: warnings and errors only. Basic: reload and sync summaries. Verbose: includes exact sizes, costs, and save details.",
                null, new ConfigurationManagerAttributes { IsAdvanced = true }));
        variantPermissions.IsAdminOnly = serverSync.Value;
        localVariants = variants.Value;
        var worldConfig = new ConfigFile(System.IO.Path.Combine(BepInEx.Paths.ConfigPath, PluginInfo.PluginGuid + ".world.cfg"), false)
        {
            SaveOnConfigSet = false
        };
        savedWorldSizes = worldConfig.Bind("World", "RetiredSizes", "",
            new ConfigDescription("Internal world data.", null,
                new ConfigurationManagerAttributes { IsAdminOnly = true, Browsable = false }));
        savedWorldSizes.Value = "";
        worldUsesServerVariants = worldConfig.Bind("World", "UsesServerVariants", true,
            new ConfigDescription("Internal world data.", null,
                new ConfigurationManagerAttributes { IsAdminOnly = true, Browsable = false }));
        worldActiveVariants = worldConfig.Bind("World", "ActiveVariants", "",
            new ConfigDescription("Internal world data.", null,
                new ConfigurationManagerAttributes { IsAdminOnly = true, Browsable = false }));
        SynchronizationManager.Instance.RegisterCustomConfig(worldConfig);
        worldMemory = new WorldHearthMemory(this);
        Harmony.CreateAndPatchAll(typeof(WorldHearthMemory), PluginInfo.PluginGuid);
        PrefabManager.OnVanillaPrefabsAvailable += RegisterHearths;
        SynchronizationManager.OnConfigurationSynchronized += ApplySynchronizedHearths;
    }

    private void OnDestroy()
    {
        PrefabManager.OnVanillaPrefabsAvailable -= RegisterHearths;
        SynchronizationManager.OnConfigurationSynchronized -= ApplySynchronizedHearths;
        new Harmony(PluginInfo.PluginGuid).UnpatchSelf();
        worldMemory?.Dispose();
    }

    private void RegisterHearths()
    {
        if (!ZNet.instance || ZNet.instance.IsServer())
        {
            Config.Reload();
            variantPermissions.IsAdminOnly = serverSync.Value;
            localVariants = variants.Value;
        }
        ApplyVariants(variants.Value, false);
    }

    private void ApplySynchronizedHearths(object? sender, ConfigurationSynchronizationEventArgs args)
    {
        if (!ZNet.instance || ZNet.instance.IsServer())
            return;

        if (args.InitialSynchronization)
        {
            variantPermissions.IsAdminOnly = worldUsesServerVariants.Value;
            SetRetainedSizes(ParseVariants(savedWorldSizes.Value));
            ApplyVariants(worldUsesServerVariants.Value ? worldActiveVariants.Value : localVariants, true);
            string source = worldUsesServerVariants.Value ? "server sizes (locked for non-admins)" : "local sizes (unlocked)";
            if (loggingLevel.Value != LoggingLevel.Off)
                Logger.LogInfo($"Multiplayer hearths: using {source}.");
            if (loggingLevel.Value == LoggingLevel.Verbose)
                Logger.LogInfo($"Multiplayer saved hearth sizes: {DescribeSizes(retainedSizes)}.");
        }
    }

    private void ApplyVariants(string requestedVariants, bool registerInCurrentWorld)
    {
        if (requestedVariants == appliedVariants)
            return;

        var enabled = ParseVariants(requestedVariants);
        if (enabled.Count == 0 && !string.IsNullOrWhiteSpace(requestedVariants))
        {
            Logger.LogWarning("No valid hearth sizes found. Keeping the last applied list.");
            requestedVariants = appliedVariants ?? string.Empty;
            enabled = ParseVariants(requestedVariants);
        }

        RegisterVariants(requestedVariants, registerInCurrentWorld, enabled);
    }

    private Dictionary<(int Width, int Depth), int> ParseVariants(string requestedVariants)
    {
        var enabled = new Dictionary<(int Width, int Depth), int>();
        foreach (string entry in requestedVariants.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] fields = entry.Split(':');
            string[] dimensions = fields[0].Split('x', 'X', '×');
            if (fields.Length != 2 || dimensions.Length != 2 ||
                !int.TryParse(dimensions[0], out int width) || width <= 0 ||
                !int.TryParse(dimensions[1], out int depth) || depth <= 0 ||
                !int.TryParse(fields[1], out int stoneCost) || stoneCost <= 0)
            {
                Logger.LogWarning($"Ignoring invalid hearth variant '{entry.Trim()}'. Expected width x depth : stone cost.");
                continue;
            }

            if (!enabled.TryAdd((width, depth), stoneCost))
                Logger.LogWarning($"Ignoring duplicate hearth size {width}x{depth}.");
        }

        return enabled;
    }

    private void RegisterVariants(string requestedVariants, bool registerInCurrentWorld,
        Dictionary<(int Width, int Depth), int> enabled)
    {
        var hammer = PieceManager.Instance.GetPieceTable("Hammer");
        // Keep existing clones: Jotunn can still resolve their names after removal.
        foreach (var entry in registeredPieces)
        {
            var piece = entry.Value.Piece;
            piece.m_enabled = enabled.TryGetValue(entry.Key, out int stoneCost);
            if (piece.m_enabled)
                foreach (var requirement in piece.m_resources)
                    if (requirement.m_resItem && requirement.m_resItem.name == "Stone")
                        requirement.m_amount = stoneCost;
        }

        var added = new List<CustomPiece>();
        var needed = new Dictionary<(int Width, int Depth), int>(enabled);
        foreach (var entry in retainedSizes)
            needed.TryAdd(entry.Key, entry.Value);
        foreach (var entry in needed)
        {
            if (registeredPieces.ContainsKey(entry.Key))
                continue;
            AddHearth(entry.Key.Width, entry.Key.Depth, entry.Value);
            if (registeredPieces.TryGetValue(entry.Key, out var piece))
            {
                piece.Piece.m_enabled = enabled.ContainsKey(entry.Key);
                added.Add(piece);
            }
        }

        if (registerInCurrentWorld && ZNetScene.instance)
        {
            foreach (var effect in registeredEffects)
                PrefabManager.Instance.RegisterToZNetScene(effect);
            foreach (var piece in added)
            {
                PrefabManager.Instance.RegisterToZNetScene(piece.PiecePrefab);
                if (hammer)
                    PieceManager.Instance.RegisterPieceInPieceTable(piece.PiecePrefab, "Hammer", string.Empty);
            }
        }

        int appliedCount = 0;
        foreach (var size in enabled.Keys)
            if (registeredPieces.ContainsKey(size))
                appliedCount++;
        if (appliedCount == enabled.Count)
            appliedVariants = requestedVariants;
        if (loggingLevel.Value == LoggingLevel.Verbose)
            Logger.LogInfo($"Applied hearth sizes: {appliedCount}/{enabled.Count} buildable ({DescribeSizes(enabled)}).");
        else if (loggingLevel.Value == LoggingLevel.Basic)
            Logger.LogInfo($"Applied hearth sizes: {appliedCount}/{enabled.Count} buildable.");
    }

    private void SetRetainedSizes(Dictionary<(int Width, int Depth), int> sizes)
    {
        retainedSizes.Clear();
        foreach (var entry in sizes)
            retainedSizes.Add(entry.Key, entry.Value);
        appliedVariants = null;
    }

    internal void RestoreWorldHearths(Dictionary<(int Width, int Depth), int> sizes)
    {
        SetRetainedSizes(sizes);
        savedWorldSizes.Value = string.Join(", ", System.Linq.Enumerable.Select(sizes,
            entry => $"{entry.Key.Width}x{entry.Key.Depth}:{entry.Value}"));
        ApplyVariants(variants.Value, true);
        worldUsesServerVariants.Value = serverSync.Value;
        worldActiveVariants.Value = serverSync.Value ? appliedVariants ?? "" : "";
        if (loggingLevel.Value == LoggingLevel.Verbose)
            Logger.LogInfo($"Saved hearth sizes loaded: {DescribeSizes(sizes)}. Server sync and lock: {serverSync.Value}.");
    }

    internal void RecordWorldHearths(IEnumerable<ZDO> objects)
    {
        var definitions = new Dictionary<int, (int Width, int Depth, int Stone)>();
        foreach (var entry in registeredPieces)
        {
            int cost = 1;
            foreach (var requirement in entry.Value.Piece.m_resources)
                if (requirement.m_resItem && requirement.m_resItem.name == "Stone")
                    cost = requirement.m_amount;
            definitions[entry.Value.PiecePrefab.name.GetStableHashCode()] = (entry.Key.Width, entry.Key.Depth, cost);
        }
        var savedSizes = loggingLevel.Value == LoggingLevel.Verbose
            ? new Dictionary<(int Width, int Depth), int>()
            : null;
        foreach (var zdo in objects)
            if (definitions.TryGetValue(zdo.GetPrefab(), out var definition))
            {
                WorldHearthMemory.Record(zdo, definition.Width, definition.Depth, definition.Stone);
                savedSizes?.TryAdd((definition.Width, definition.Depth), definition.Stone);
            }
        if (savedSizes != null)
            Logger.LogInfo($"Hearth sizes in world save snapshot: {DescribeSizes(savedSizes)}.");
    }

    private static string DescribeSizes(Dictionary<(int Width, int Depth), int> sizes) =>
        sizes.Count == 0 ? "none" : string.Join(", ", System.Linq.Enumerable.Select(sizes,
            entry => $"{entry.Key.Width}x{entry.Key.Depth}:{entry.Value}"));

    private void AddHearth(int width, int depth, int stoneCost)
    {
        string prefabName = $"piece_hearth_{width}x{depth}";
        var hearth = new CustomPiece(prefabName, "hearth", "Hammer");
        if (!hearth.PiecePrefab || !hearth.Piece)
        {
            Logger.LogError($"Could not clone the vanilla hearth for {prefabName}.");
            return;
        }

        var piece = hearth.Piece;
        piece.m_name = $"Hearth {width}x{depth}";
        piece.m_description = $"A {width}x{depth} hearth.";
        var requirements = piece.m_resources;
        var resizedRequirements = new Piece.Requirement[requirements.Length];
        for (int i = 0; i < requirements.Length; i++)
        {
            var requirement = requirements[i];
            resizedRequirements[i] = new Piece.Requirement
            {
                m_resItem = requirement.m_resItem,
                m_amount = requirement.m_resItem.name == "Stone" ? stoneCost : requirement.m_amount,
                m_amountPerLevel = requirement.m_amountPerLevel,
                m_recover = requirement.m_recover
            };
        }
        piece.m_resources = resizedRequirements;

        GameObject prefab = hearth.PiecePrefab;
        Vector3 vanillaScale = prefab.transform.localScale;
        float widthScale = width / VanillaWidth;
        float depthScale = depth / VanillaDepth;
        prefab.transform.localScale = new Vector3(
            vanillaScale.x * widthScale,
            vanillaScale.y,
            vanillaScale.z * depthScale);
        float effectScale = Mathf.Sqrt(widthScale * depthScale);
        ScaleVisualEffects(prefab, effectScale);
        ScaleFuelAddedEffects(prefab, widthScale, depthScale, effectScale);

        if (PieceManager.Instance.AddPiece(hearth))
        {
            registeredPieces.Add((width, depth), hearth);
            if (loggingLevel.Value == LoggingLevel.Verbose)
                Logger.LogInfo($"Queued {prefabName} for the Hammer build menu.");
        }
        else
            Logger.LogError($"Could not register {prefabName}.");
    }

    private void ScaleFuelAddedEffects(GameObject prefab, float widthScale, float depthScale, float scale)
    {
        var fireplace = prefab.GetComponent<Fireplace>();
        if (!fireplace || fireplace.m_fuelAddedEffects?.m_effectPrefabs == null)
            return;

        var source = fireplace.m_fuelAddedEffects.m_effectPrefabs;
        var effects = new EffectList.EffectData[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            var original = source[i];
            var effectPrefab = original.m_prefab;
            if (original.m_enabled && effectPrefab &&
                (effectPrefab.GetComponentInChildren<ParticleSystem>(true) ||
                 effectPrefab.GetComponentInChildren<Light>(true)))
            {
                var resized = PrefabManager.Instance.CreateClonedPrefab($"{prefab.name}_fuel_{i}", effectPrefab);
                if (resized)
                {
                    // This effect spawns unparented, so it needs its own emitter scale.
                    resized.transform.localScale = Vector3.Scale(
                        resized.transform.localScale, new Vector3(widthScale, scale, depthScale));
                    ScaleVisualEffects(resized, scale);
                    foreach (var light in resized.GetComponentsInChildren<Light>(true))
                        light.intensity *= Mathf.Min(1f, scale * scale);
                    PrefabManager.Instance.AddPrefab(new CustomPrefab(resized, false));
                    registeredEffects.Add(resized);
                    effectPrefab = resized;
                }
            }

            effects[i] = new EffectList.EffectData
            {
                m_prefab = effectPrefab,
                m_enabled = original.m_enabled,
                m_variant = original.m_variant,
                m_attach = original.m_attach,
                m_follow = original.m_follow,
                m_inheritParentRotation = original.m_inheritParentRotation,
                m_inheritParentScale = original.m_inheritParentScale,
                m_multiplyParentVisualScale = original.m_multiplyParentVisualScale,
                m_randomRotation = original.m_randomRotation,
                m_scale = effectPrefab == original.m_prefab && original.m_scale,
                m_childTransform = original.m_childTransform
            };
        }

        fireplace.m_fuelAddedEffects = new EffectList { m_effectPrefabs = effects };
    }

    private static void ScaleVisualEffects(GameObject prefab, float scale)
    {
        foreach (var particles in prefab.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = particles.main;
            // Inherit the rectangular emitter footprint and scale particle size separately.
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.startSizeXMultiplier *= scale;
            if (main.startSize3D)
            {
                main.startSizeYMultiplier *= scale;
                main.startSizeZMultiplier *= scale;
            }
            main.startSpeedMultiplier *= scale;
        }

        foreach (var light in prefab.GetComponentsInChildren<Light>(true))
            light.range *= scale;
    }
}
