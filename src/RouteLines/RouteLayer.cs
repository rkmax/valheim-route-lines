using System.Collections.Generic;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RouteLines;

/// <summary>
///     Draws every route as a UI mesh over one map image (large map or minimap). It sits as the
///     first child of the map's RawImage, so it covers the map and its fog and stays under the
///     pins. The mesh is rebuilt only when the routes change or the map pans, zooms or resizes.
/// </summary>
internal sealed class RouteLayer : MaskableGraphic
{
    // Unity UI meshes use 16-bit indices.
    private const int MaxVerts = 65000;

    // Consecutive points closer than this many UI pixels are merged when drawing.
    private const float MinStep = 1f;

    // The travelled part of a route keeps this share of its opacity.
    private const float DimAlpha = 0.35f;

    private static readonly Color OutlineColor = new(0f, 0f, 0f, 0.75f);

    private static readonly AccessTools.FieldRef<Minimap, GameObject> PinNamePrefab =
        AccessTools.FieldRefAccess<Minimap, GameObject>("m_pinNamePrefab");

    private Minimap _map;
    private RawImage _image;
    private bool _large;
    private GameObject _labelPrefab;

    private Rect _lastUv;
    private Vector2 _lastSize;
    private int _lastVersion = -1;
    private int _lastProgress = -1;
    private bool _warnedVerts;

    private readonly List<Route> _labelRoutes = new();
    private readonly List<RectTransform> _labels = new();
    private TMP_Text _progressText;

    private static RouteLayer Create(Minimap map, RawImage image, bool large)
    {
        var go = new GameObject(large ? "RouteLinesLarge" : "RouteLinesSmall", typeof(RectTransform));
        go.layer = image.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(image.transform, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var layer = go.AddComponent<RouteLayer>();
        layer._map = map;
        layer._image = image;
        layer._large = large;
        layer._labelPrefab = large ? PinNamePrefab(map) : null;
        if (!large) layer.CreateProgressText(map);
        layer.raycastTarget = false;
        layer.color = Color.white;
        if (large && layer._labelPrefab == null)
            Plugin.Log.LogWarning("Minimap has no pin name prefab; route labels are not shown.");
        return layer;
    }

    private void LateUpdate()
    {
        if (_map == null) return;
        var uv = _image.uvRect;
        var size = rectTransform.rect.size;
        var changed = false;
        if (RouteApi.Version != _lastVersion)
        {
            _lastVersion = RouteApi.Version;
            if (_large) RebuildLabels();
            changed = true;
        }
        if (RouteProgress.Version != _lastProgress)
        {
            _lastProgress = RouteProgress.Version;
            if (_progressText != null) _progressText.text = RouteProgress.Text;
            changed = true;
        }
        if (uv != _lastUv || size != _lastSize)
        {
            _lastUv = uv;
            _lastSize = size;
            changed = true;
        }
        if (!changed) return;
        SetVerticesDirty();
        PlaceLabels(uv);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_map == null || RouteApi.Routes.Count == 0) return;

        var uv = _image.uvRect;
        var rect = rectTransform.rect;
        var half = (_large ? Plugin.WidthLarge.Value : Plugin.WidthSmall.Value) / 2f;
        var outline = Plugin.Outline.Value;
        var halfOuter = half + outline;
        // Segments are clipped inside the image by the widest half-width, so caps never spill out.
        var clip = new Rect(rect.xMin + halfOuter, rect.yMin + halfOuter, rect.width - 2f * halfOuter,
            rect.height - 2f * halfOuter);
        if (clip.width <= 0f || clip.height <= 0f) return;

        foreach (var route in RouteApi.Routes)
        {
            if (route.Done != null)
            {
                AddRoute(vh, route.Done, route.Color, DimAlpha, uv, rect, clip, half, halfOuter, outline);
                AddRoute(vh, route.Rest, route.Color, 1f, uv, rect, clip, half, halfOuter, outline);
            }
            else
            {
                AddRoute(vh, route.Points, route.Color, 1f, uv, rect, clip, half, halfOuter, outline);
            }
        }
    }

    private void AddRoute(VertexHelper vh, Vector2[] points, Color color, float alpha, Rect uv, Rect rect, Rect clip,
        float half, float halfOuter, float outline)
    {
        if (outline > 0f)
        {
            var o = OutlineColor;
            o.a *= color.a * alpha;
            AddPolyline(vh, points, uv, rect, clip, halfOuter, o);
        }
        color.a *= alpha;
        AddPolyline(vh, points, uv, rect, clip, half, color);
    }

    private void AddPolyline(VertexHelper vh, Vector2[] points, Rect uv, Rect rect, Rect clip, float half, Color32 c)
    {
        var prev = ToLocal(points[0], uv, rect);
        for (var i = 1; i < points.Length; i++)
        {
            var p = ToLocal(points[i], uv, rect);
            if (i < points.Length - 1 && (p - prev).sqrMagnitude < MinStep * MinStep) continue;
            var a = prev;
            var b = p;
            prev = p;
            if (!ClipSegment(ref a, ref b, clip)) continue;
            if (vh.currentVertCount + 4 > MaxVerts)
            {
                if (!_warnedVerts) Plugin.Log.LogWarning("Too many route segments on screen; some are not drawn.");
                _warnedVerts = true;
                return;
            }
            AddSegment(vh, a, b, half, c);
        }
    }

    private Vector2 ToLocal(Vector2 worldXZ, Rect uv, Rect rect) =>
        rect.min + MapMath.MapToGui(_map, MapMath.WorldToMap(_map, worldXZ), uv, rect);

    // A quad of width 2*half from a to b, extended by half at both ends so joints have no gaps.
    private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float half, Color32 c)
    {
        var d = b - a;
        var len = d.magnitude;
        var dir = len > 1e-4f ? d / len : Vector2.right;
        var n = new Vector2(-dir.y, dir.x) * half;
        a -= dir * half;
        b += dir * half;

        var i = vh.currentVertCount;
        var v = UIVertex.simpleVert;
        v.color = c;
        v.position = a - n;
        vh.AddVert(v);
        v.position = a + n;
        vh.AddVert(v);
        v.position = b + n;
        vh.AddVert(v);
        v.position = b - n;
        vh.AddVert(v);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i + 2, i + 3, i);
    }

    // Liang-Barsky: trims a..b to the part inside r; false when none of it is.
    private static bool ClipSegment(ref Vector2 a, ref Vector2 b, Rect r)
    {
        float t0 = 0f, t1 = 1f;
        var d = b - a;
        if (!ClipEdge(-d.x, a.x - r.xMin, ref t0, ref t1) || !ClipEdge(d.x, r.xMax - a.x, ref t0, ref t1) ||
            !ClipEdge(-d.y, a.y - r.yMin, ref t0, ref t1) || !ClipEdge(d.y, r.yMax - a.y, ref t0, ref t1))
            return false;
        var start = a;
        a = start + t0 * d;
        b = start + t1 * d;
        return true;
    }

    private static bool ClipEdge(float p, float q, ref float t0, ref float t1)
    {
        if (p == 0f) return q >= 0f;
        var t = q / p;
        if (p < 0f)
        {
            if (t > t1) return false;
            if (t > t0) t0 = t;
        }
        else
        {
            if (t < t0) return false;
            if (t < t1) t1 = t;
        }
        return true;
    }

    // The metres left sit just under the minimap, in the pin name font.
    private void CreateProgressText(Minimap map)
    {
        var prefab = PinNamePrefab(map);
        if (prefab == null || map.m_smallRoot == null) return;
        var go = Instantiate(prefab, map.m_smallRoot.transform);
        go.name = "RouteProgress";
        foreach (var g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
        _progressText = go.GetComponentInChildren<TMP_Text>(true);
        if (_progressText == null)
        {
            Destroy(go);
            return;
        }
        _progressText.richText = false;
        _progressText.text = "";
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, -14f);
    }

    private void RebuildLabels()
    {
        foreach (var label in _labels)
            if (label != null)
                Destroy(label.gameObject);
        _labels.Clear();
        _labelRoutes.Clear();
        if (_labelPrefab == null) return;

        foreach (var route in RouteApi.Routes)
        {
            if (route.Label == null) continue;
            var go = Instantiate(_labelPrefab, transform);
            go.name = "RouteLabel";
            foreach (var g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            var text = go.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.richText = false;
                text.text = route.Label;
                text.color = route.Color;
            }
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            _labelRoutes.Add(route);
            _labels.Add(rt);
        }
    }

    // Each label sits on its route's first point, like a pin name on its pin.
    private void PlaceLabels(Rect uv)
    {
        var rect = rectTransform.rect;
        for (var i = 0; i < _labels.Count; i++)
        {
            var m = MapMath.WorldToMap(_map, _labelRoutes[i].Points[0]);
            var visible = uv.Contains(m);
            _labels[i].gameObject.SetActive(visible);
            if (visible) _labels[i].anchoredPosition = MapMath.MapToGui(_map, m, uv, rect);
        }
    }

    [HarmonyPatch(typeof(Minimap), "Start")]
    private static class MinimapStart
    {
        private static void Postfix(Minimap __instance)
        {
            Create(__instance, __instance.m_mapImageLarge, true);
            Create(__instance, __instance.m_mapImageSmall, false);
        }
    }

    /// <summary>Leaving the world drops its routes.</summary>
    [HarmonyPatch(typeof(Minimap), "OnDestroy")]
    private static class MinimapOnDestroy
    {
        private static void Postfix() => RouteApi.ClearAll();
    }
}
