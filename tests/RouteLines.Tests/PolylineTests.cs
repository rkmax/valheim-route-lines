using RouteLines;
using Xunit;

public class PolylineTests
{
    // An L: 100 m east, then 50 m north.
    private static readonly float[] L = { 0f, 0f, 100f, 0f, 100f, 50f };

    [Fact]
    public void Progress_is_measured_along_the_line_not_straight()
    {
        Assert.True(Polyline.Project(L, 100f, 30f, out var along, out var distance, out var segment, out _));
        Assert.Equal(130f, along, 3);
        Assert.Equal(0f, distance, 3);
        Assert.Equal(1, segment);
    }

    [Fact]
    public void Off_the_line_reports_the_distance_to_the_closest_point()
    {
        Polyline.Project(L, 40f, -25f, out var along, out var distance, out _, out _);
        Assert.Equal(40f, along, 3);
        Assert.Equal(25f, distance, 3);
    }

    [Fact]
    public void Before_the_start_and_past_the_end_clamp_to_the_ends()
    {
        Polyline.Project(L, -30f, 0f, out var before, out var d0, out _, out _);
        Polyline.Project(L, 100f, 90f, out var after, out var d1, out _, out _);
        Assert.Equal(0f, before, 3);
        Assert.Equal(30f, d0, 3);
        Assert.Equal(150f, after, 3);
        Assert.Equal(40f, d1, 3);
    }

    [Fact]
    public void A_route_that_doubles_back_picks_the_closest_pass()
    {
        // Out 100 m east and back to the start: a point near the way back is on the second leg.
        var loop = new[] { 0f, 0f, 100f, 0f, 0f, 10f };
        Polyline.Project(loop, 20f, 9f, out var along, out _, out var segment, out _);
        Assert.Equal(1, segment);
        Assert.InRange(along, 100f, 200f);
    }
}
