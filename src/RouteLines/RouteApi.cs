using System.Collections.Generic;
using UnityEngine;

namespace RouteLines;

/// <summary>A named polyline in world XZ, drawn on both maps until cleared.</summary>
internal sealed class Route
{
    public string Name;
    public Vector2[] Points;
    public float[] Xz;
    public Color Color;
    public string Label;
    public float Length;

    // Set by RouteProgress while the player is near the route: the travelled part and the rest.
    public Vector2[] Done;
    public Vector2[] Rest;
}

/// <summary>
///     Public API for other mods. Uses only BCL types so a caller can bind it by reflection
///     without referencing this assembly. Call it on the Unity main thread. Routes live until
///     cleared or until the player leaves the world.
/// </summary>
public static class RouteApi
{
    public const int MaxPoints = 4000;

    private static readonly Color[] Palette =
    {
        new(1f, 0.82f, 0.25f), new(0.25f, 0.82f, 1f), new(1f, 0.37f, 0.54f),
        new(0.49f, 1f, 0.37f), new(0.75f, 0.49f, 1f), new(1f, 0.6f, 0.25f)
    };

    internal static readonly List<Route> Routes = new();

    /// <summary>Bumped on every change; the map layers redraw when it moves.</summary>
    internal static int Version { get; private set; }

    private static int _drawn;

    /// <summary>
    ///     Adds the route <paramref name="name" />, or replaces the one with that name.
    ///     <paramref name="xz" /> is x0, z0, x1, z1, ... in world coordinates, at least two points.
    ///     <paramref name="color" /> is an HTML colour ("#ff8800", "#ff880080", "red"); null keeps the
    ///     replaced route's colour or takes the next of a fixed palette. <paramref name="label" />,
    ///     if not empty, is shown at the first point on the large map.
    ///     Returns null on success, else the reason it was refused.
    /// </summary>
    public static string Draw(string name, float[] xz, string color, string label)
    {
        if (Minimap.instance == null) return "not_in_game";
        if (string.IsNullOrEmpty(name)) return "a route needs a name";
        if (xz == null || xz.Length % 2 != 0 || xz.Length < 4) return "a route needs at least two x,z points";
        if (xz.Length / 2 > MaxPoints) return "a route is limited to " + MaxPoints + " points";

        var points = new Vector2[xz.Length / 2];
        var length = 0f;
        for (var i = 0; i < points.Length; i++)
        {
            float x = xz[2 * i], z = xz[2 * i + 1];
            if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(z) || float.IsInfinity(z))
                return "point " + i + " is not a finite number";
            points[i] = new Vector2(x, z);
            if (i > 0) length += Vector2.Distance(points[i - 1], points[i]);
        }

        var index = Routes.FindIndex(r => r.Name == name);
        Color c;
        if (!string.IsNullOrEmpty(color))
        {
            if (!ColorUtility.TryParseHtmlString(color, out c)) return "unknown colour: " + color;
        }
        else
        {
            c = index >= 0 ? Routes[index].Color : Palette[_drawn % Palette.Length];
        }

        var route = new Route
        {
            Name = name, Points = points, Xz = (float[])xz.Clone(), Color = c, Label = string.IsNullOrEmpty(label) ? null : label, Length = length
        };
        if (index >= 0)
        {
            Routes[index] = route;
        }
        else
        {
            Routes.Add(route);
            _drawn++;
        }
        Version++;
        return null;
    }

    /// <summary>Removes the route <paramref name="name" />. False when there is none.</summary>
    public static bool Clear(string name)
    {
        if (Routes.RemoveAll(r => r.Name == name) == 0) return false;
        Version++;
        return true;
    }

    /// <summary>Removes every route and returns their names.</summary>
    public static string[] ClearAll()
    {
        var names = Routes.ConvertAll(r => r.Name).ToArray();
        if (Routes.Count > 0)
        {
            Routes.Clear();
            Version++;
        }
        return names;
    }

    /// <summary>
    ///     One entry per route in drawing order: name (string), color ("#RRGGBBAA"), label (string or
    ///     null), points (int), length (float, metres in XZ), startX, startZ, endX, endZ (float).
    /// </summary>
    public static List<Dictionary<string, object>> List() =>
        Routes.ConvertAll(r => new Dictionary<string, object>
        {
            { "name", r.Name },
            { "color", "#" + ColorUtility.ToHtmlStringRGBA(r.Color) },
            { "label", r.Label },
            { "points", r.Points.Length },
            { "length", r.Length },
            { "startX", r.Points[0].x },
            { "startZ", r.Points[0].y },
            { "endX", r.Points[r.Points.Length - 1].x },
            { "endZ", r.Points[r.Points.Length - 1].y }
        });

    /// <summary>Forces a redraw (config change).</summary>
    internal static void Touch() => Version++;
}
