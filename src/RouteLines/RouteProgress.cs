using System.Collections.Generic;
using UnityEngine;

namespace RouteLines;

/// <summary>
///     Where the player is along each route. Refreshed a few times a second, and only when the player
///     moved or the routes changed, so the map layers redraw rarely.
/// </summary>
internal static class RouteProgress
{
    private const float Interval = 0.5f;
    private const float MinMove = 1f;

    /// <summary>Bumped when the split of any route or the text changed.</summary>
    internal static int Version { get; private set; }

    /// <summary>Metres left on the route the player is closest to, "" when none is near.</summary>
    internal static string Text { get; private set; } = "";

    private static float _next;
    private static Vector2 _last;
    private static int _routesVersion = -1;
    private static bool _active;

    internal static void Reset() => _routesVersion = -1;

    internal static void Tick(float now)
    {
        if (now < _next) return;
        _next = now + Interval;

        var player = Player.m_localPlayer;
        if (!Plugin.ShowProgress.Value || player == null || RouteApi.Routes.Count == 0)
        {
            if (_active) Clear();
            return;
        }

        var pos = player.transform.position;
        var here = new Vector2(pos.x, pos.z);
        if (_routesVersion == RouteApi.Version && (here - _last).sqrMagnitude < MinMove * MinMove) return;
        _routesVersion = RouteApi.Version;
        _last = here;

        Route nearest = null;
        var nearestDistance = float.MaxValue;
        var left = 0f;
        var changed = false;
        foreach (var route in RouteApi.Routes)
        {
            var near = Polyline.Project(route.Xz, here.x, here.y, out var along, out var distance, out var segment,
                            out var t) && distance <= Plugin.ProgressDistance.Value;
            if (!near)
            {
                if (route.Done != null)
                {
                    route.Done = null;
                    route.Rest = null;
                    changed = true;
                }
                continue;
            }
            Split(route, segment, t);
            changed = true;
            if (distance < nearestDistance)
            {
                nearest = route;
                nearestDistance = distance;
                left = route.Length - along;
            }
        }

        var text = nearest == null ? "" : (nearest.Label ?? nearest.Name) + ": " +
            Lang.T(Mathf.RoundToInt(left) + " m left", "faltan " + Mathf.RoundToInt(left) + " m");
        if (text != Text)
        {
            Text = text;
            changed = true;
        }
        _active = true;
        if (changed) Version++;
    }

    private static void Clear()
    {
        _active = false;
        _routesVersion = -1;
        Text = "";
        foreach (var route in RouteApi.Routes)
        {
            route.Done = null;
            route.Rest = null;
        }
        Version++;
    }

    private static void Split(Route route, int segment, float t)
    {
        var p = route.Points;
        var a = p[segment];
        var at = a + (p[segment + 1] - a) * t;
        var done = new List<Vector2>(segment + 2);
        for (var i = 0; i <= segment; i++) done.Add(p[i]);
        done.Add(at);
        var rest = new List<Vector2>(p.Length - segment) { at };
        for (var i = segment + 1; i < p.Length; i++) rest.Add(p[i]);
        route.Done = done.ToArray();
        route.Rest = rest.ToArray();
    }
}
