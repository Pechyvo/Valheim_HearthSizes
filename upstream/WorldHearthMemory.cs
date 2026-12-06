using System;
using System.Collections.Generic;
using HarmonyLib;

namespace Pechyvo.HearthSizes;

[HarmonyPatch]
internal sealed class WorldHearthMemory : IDisposable
{
    private static readonly int WidthKey = "Pechyvo.HearthSizes.Width".GetStableHashCode();
    private static readonly int DepthKey = "Pechyvo.HearthSizes.Depth".GetStableHashCode();
    private static readonly int StoneKey = "Pechyvo.HearthSizes.Stone".GetStableHashCode();
    private static readonly AccessTools.FieldRef<ZDOMan, Dictionary<ZDOID, ZDO>> WorldObjects =
        AccessTools.FieldRefAccess<ZDOMan, Dictionary<ZDOID, ZDO>>("m_objectsByID");
    private static WorldHearthMemory? instance;
    private readonly Plugin plugin;

    internal WorldHearthMemory(Plugin plugin)
    {
        this.plugin = plugin;
        instance = this;
    }

    public void Dispose() => instance = null;

    internal static void Record(ZDO zdo, int width, int depth, int stone)
    {
        if (zdo.GetInt(WidthKey, 0) != width)
            zdo.Set(WidthKey, width);
        if (zdo.GetInt(DepthKey, 0) != depth)
            zdo.Set(DepthKey, depth);
        if (zdo.GetInt(StoneKey, 0) != stone)
            zdo.Set(StoneKey, stone);
    }

    [HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.PrepareSave))]
    [HarmonyPrefix]
    private static void BeforeSave(ZDOMan __instance)
    {
        if (ZNet.instance && ZNet.instance.IsServer())
            instance?.plugin.RecordWorldHearths(WorldObjects(__instance).Values);
    }

    [HarmonyPatch(typeof(ZNet), "LoadWorld")]
    [HarmonyPostfix]
    private static void AfterLoad(ZNet __instance, bool __result)
    {
        if (instance == null || !__instance.IsServer() || !__result || ZDOMan.instance == null)
            return;

        var sizes = new Dictionary<(int Width, int Depth), int>();
        foreach (var zdo in WorldObjects(ZDOMan.instance).Values)
        {
            int width = zdo.GetInt(WidthKey, 0);
            int depth = zdo.GetInt(DepthKey, 0);
            int stone = zdo.GetInt(StoneKey, 0);
            if (width > 0 && depth > 0 && stone > 0 &&
                zdo.GetPrefab() == $"piece_hearth_{width}x{depth}".GetStableHashCode())
                sizes.TryAdd((width, depth), stone);
        }

        instance.plugin.RestoreWorldHearths(sizes);
    }
}
