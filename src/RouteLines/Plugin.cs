using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace RouteLines;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "rkmax.routelines";
    public const string Name = "RouteLines";
    public const string Version = "1.0.0";

    internal static ManualLogSource Log;

    internal static ConfigEntry<float> WidthLarge;
    internal static ConfigEntry<float> WidthSmall;
    internal static ConfigEntry<float> Outline;
    internal static ConfigEntry<bool> ShowProgress;
    internal static ConfigEntry<float> ProgressDistance;

    private void Awake()
    {
        Log = Logger;
        WidthLarge = Config.Bind("Lines", "WidthLarge", 5f,
            new ConfigDescription("Line width on the large map, in UI pixels. It stays the same at every zoom.",
                new AcceptableValueRange<float>(1f, 20f)));
        WidthSmall = Config.Bind("Lines", "WidthSmall", 3f,
            new ConfigDescription("Line width on the minimap, in UI pixels.", new AcceptableValueRange<float>(1f, 20f)));
        Outline = Config.Bind("Lines", "Outline", 1.5f,
            new ConfigDescription("Dark border on each side of a line so it reads over any terrain or fog, in UI pixels. 0 turns it off.",
                new AcceptableValueRange<float>(0f, 6f)));
        ShowProgress = Config.Bind("Progress", "ShowProgress", true,
            "Draw the part of a route you already travelled dimmer and show the metres left next to the minimap.");
        ProgressDistance = Config.Bind("Progress", "MaxDistance", 60f,
            new ConfigDescription("Progress counts only while you are this close to the route line, in meters.",
                new AcceptableValueRange<float>(5f, 500f)));

        WidthLarge.SettingChanged += (_, _) => RouteApi.Touch();
        WidthSmall.SettingChanged += (_, _) => RouteApi.Touch();
        Outline.SettingChanged += (_, _) => RouteApi.Touch();
        ShowProgress.SettingChanged += (_, _) => RouteProgress.Reset();
        ProgressDistance.SettingChanged += (_, _) => RouteProgress.Reset();

        if (!MapMath.Bind())
        {
            Log.LogError("Minimap.WorldToMapPoint / MapPointToLocalGuiPos not found in this game version; routes are not drawn.");
            return;
        }
        new Harmony(Guid).PatchAll();
    }

    private void Update() => RouteProgress.Tick(Time.unscaledTime);
}
