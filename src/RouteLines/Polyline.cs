using System;

namespace RouteLines;

/// <summary>Distance math on a world XZ polyline, kept free of Unity types so it can be unit tested.</summary>
internal static class Polyline
{
    /// <summary>
    ///     Closest point to (<paramref name="px" />, <paramref name="pz" />) on the polyline
    ///     <paramref name="xz" /> (x0, z0, x1, z1, ...). <paramref name="along" /> is the distance
    ///     from the start to that point following the line, <paramref name="distance" /> how far the
    ///     point is from the line, <paramref name="segment" /> the index of the segment it lies on and
    ///     <paramref name="t" /> its 0..1 position on that segment. False when there are fewer than two points.
    /// </summary>
    internal static bool Project(float[] xz, float px, float pz, out float along, out float distance, out int segment,
        out float t)
    {
        along = 0f;
        distance = 0f;
        segment = 0;
        t = 0f;
        if (xz == null || xz.Length < 4) return false;

        var best = float.MaxValue;
        var walked = 0f;
        for (var i = 0; i + 3 < xz.Length; i += 2)
        {
            float ax = xz[i], az = xz[i + 1];
            float dx = xz[i + 2] - ax, dz = xz[i + 3] - az;
            var sq = dx * dx + dz * dz;
            var u = sq > 0f ? Math.Max(0f, Math.Min(1f, ((px - ax) * dx + (pz - az) * dz) / sq)) : 0f;
            float ex = px - (ax + u * dx), ez = pz - (az + u * dz);
            var d = ex * ex + ez * ez;
            var len = (float)Math.Sqrt(sq);
            if (d < best)
            {
                best = d;
                along = walked + u * len;
                segment = i / 2;
                t = u;
            }
            walked += len;
        }
        distance = (float)Math.Sqrt(best);
        return true;
    }
}
