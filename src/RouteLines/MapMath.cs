using System;
using HarmonyLib;
using UnityEngine;

namespace RouteLines;

/// <summary>
///     The game's own world -> map -> GUI conversions (private on Minimap), bound once as open
///     delegates so a redraw calls them without reflection or allocation.
/// </summary>
internal static class MapMath
{
    private delegate void WorldToMapPointFn(Minimap map, Vector3 p, out float mx, out float my);

    private delegate Vector2 MapPointToLocalGuiPosFn(Minimap map, float mx, float my, Rect uvRect, Rect transformRect);

    private static WorldToMapPointFn _worldToMapPoint;
    private static MapPointToLocalGuiPosFn _mapPointToLocalGuiPos;

    internal static bool Bind()
    {
        var worldToMap = AccessTools.Method(typeof(Minimap), "WorldToMapPoint",
            new[] { typeof(Vector3), typeof(float).MakeByRefType(), typeof(float).MakeByRefType() });
        var mapToGui = AccessTools.Method(typeof(Minimap), "MapPointToLocalGuiPos",
            new[] { typeof(float), typeof(float), typeof(Rect), typeof(Rect) });
        if (worldToMap == null || mapToGui == null) return false;
        _worldToMapPoint = (WorldToMapPointFn)Delegate.CreateDelegate(typeof(WorldToMapPointFn), worldToMap);
        _mapPointToLocalGuiPos = (MapPointToLocalGuiPosFn)Delegate.CreateDelegate(typeof(MapPointToLocalGuiPosFn), mapToGui);
        return true;
    }

    /// <summary>Map texture coordinates (0..1 over the whole world) of a world point.</summary>
    internal static Vector2 WorldToMap(Minimap map, Vector2 xz)
    {
        _worldToMapPoint(map, new Vector3(xz.x, 0f, xz.y), out var mx, out var my);
        return new Vector2(mx, my);
    }

    /// <summary>
    ///     Position of a map point inside a map image showing <paramref name="uvRect" />, measured
    ///     from the image's bottom-left corner, the way Minimap.UpdatePins places pins.
    /// </summary>
    internal static Vector2 MapToGui(Minimap map, Vector2 m, Rect uvRect, Rect rect) =>
        _mapPointToLocalGuiPos(map, m.x, m.y, uvRect, rect);
}
