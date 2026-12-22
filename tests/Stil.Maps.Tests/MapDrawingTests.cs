using System.Text.RegularExpressions;
using Stil.Maps.Internal;

namespace Stil.Maps.Tests;

/// <summary>Projection, areas and color scales.</summary>
public class MapDrawingTests
{
    public static TheoryData<string> Areas => ["World", "Europe", "Nordics", "SE", "NO", "DK", "FI", "IS", "DE", "FR", "US", "NZ", "RU", "FJ", "VA"];

    private static StilMapArea Area(string name) => name switch
    {
        "World" => StilMapArea.World,
        "Europe" => StilMapArea.Europe,
        "Nordics" => StilMapArea.Nordics,
        _ => StilMapArea.Country(name)
    };

    [Fact]
    public void The_world_projection_keeps_the_equator_and_the_middle_straight()
    {
        var origin = MapProjection.World.Project(new(0, 0));
        Assert.Equal((0, 0), (Math.Round(origin.X, 9), Math.Round(origin.Y, 9)));
        // The published size of the projection: 0.8707 π to each side, and 1.4224 to the poles.
        Assert.Equal(0.8707 * Math.PI, MapProjection.World.Project(new(180, 0)).X, 6);
        Assert.Equal(-1.4224, MapProjection.World.Project(new(0, 90)).Y, 3);
    }

    [Fact]
    public void A_regional_projection_keeps_areas()
    {
        var projection = MapProjection.Around(15, 60);

        // One square degree at 45° and at 70°, against the areas on a sphere.
        foreach (var latitude in new[] { 45d, 70d })
        {
            var corners = new MapPoint[] { new(30, latitude), new(31, latitude), new(31, latitude + 1), new(30, latitude + 1) }
                .Select(projection.Project).ToArray();
            var area = Math.Abs(corners.Select((a, i) => (a, b: corners[(i + 1) % 4])).Sum(p => p.a.X * p.b.Y - p.b.X * p.a.Y)) / 2;
            var expected = Math.PI / 180 * (Math.Sin((latitude + 1) * Math.PI / 180) - Math.Sin(latitude * Math.PI / 180));
            Assert.Equal(1, area / expected, 2);
        }
    }

    [Theory]
    [MemberData(nameof(Areas))]
    public void Every_region_of_an_area_is_inside_its_frame(string name)
    {
        var layout = Area(name).Layout;

        Assert.NotEmpty(layout.Regions);
        Assert.InRange(Math.Max(layout.Width, layout.Height), 3990, 4010);
        Assert.All(layout.Regions, region =>
        {
            Assert.Matches(@"^(M-?\d+[ -]\d+l-?\d+([ -]\d+)+z)+$", region.Path);
            Assert.InRange(region.Label.X, 0, layout.Width);
            Assert.InRange(region.Label.Y, 0, layout.Height);
        });
    }

    [Fact]
    public void A_label_is_inside_its_region()
    {
        foreach (var layout in new[] { StilMapArea.Sweden.Layout, StilMapArea.Norway.Layout })
        {
            foreach (var region in layout.Regions)
            {
                Assert.True(region.LabelWidth > 0, region.Id);
                Assert.Equal(1, Crossings(region.Path, region.Label) % 2);
            }
        }
    }

    [Fact]
    public void Europe_has_the_land_around_it_and_ends_at_its_frame()
    {
        var layout = StilMapArea.Europe.Layout;

        Assert.NotEmpty(layout.Context);
        Assert.Contains("SE", StilMapArea.Europe.RegionKeys);
        Assert.DoesNotContain("MA", StilMapArea.Europe.RegionKeys);
        // Russia goes on to the Pacific, but not on this map.
        Assert.True(Points(layout.Regions.Single(r => r.Id == "RU").Path).Max(p => p.X) <= layout.Width + 24);
        Assert.Empty(StilMapArea.Nordics.Layout.Context);
    }

    [Fact]
    public void A_country_is_its_mainland_and_the_islands_near_it()
    {
        // With French Guiana and Réunion in the frame, France would be a speck.
        var france = StilMapArea.Country("fr").Layout;
        Assert.InRange(france.Width / france.Height, 0.7, 1.4);
        Assert.True(Points(france.Regions[0].Path).Max(p => p.X) > france.Width * 0.95);

        // Both of New Zealand's main islands.
        Assert.True(StilMapArea.Country("NZ").Layout.Regions[0].Path.Count(c => c == 'M') >= 2);
    }

    [Fact]
    public void A_Nordic_country_has_its_regions_and_others_are_one()
    {
        Assert.Same(StilMapArea.Sweden, StilMapArea.Country("se"));
        Assert.Equal(21, StilMapArea.Sweden.RegionKeys.Count);
        Assert.Equal(["DE"], StilMapArea.Country("DE").RegionKeys);
        Assert.Same(StilMapArea.Country("DE"), StilMapArea.Country("de"));
        Assert.DoesNotContain("AQ", StilMapArea.World.RegionKeys);
        Assert.Throws<ArgumentException>(() => StilMapArea.Country("XX"));
    }

    [Fact]
    public void The_paths_stay_small_enough_to_send()
    {
        // The drawing is in the page's HTML, so its size counts on every visit.
        Assert.InRange(Size(StilMapArea.World), 1, 110_000);
        Assert.InRange(Size(StilMapArea.Europe), 1, 90_000);
        Assert.InRange(Size(StilMapArea.Nordics), 1, 90_000);
        Assert.InRange(Size(StilMapArea.Sweden), 1, 50_000);

        static int Size(StilMapArea area) => area.Layout.Context.Length + area.Layout.Regions.Sum(r => r.Path.Length);
    }

    [Theory]
    [InlineData(new double[] { 45, 940 }, 5, new double[] { 0, 200, 400, 600, 800, 1000 })]
    [InlineData(new double[] { 0.1, 0.32 }, 5, new double[] { 0.1, 0.15, 0.2, 0.25, 0.3, 0.35 })]
    [InlineData(new double[] { -30, 60 }, 3, new double[] { -30, 0, 30, 60 })]
    [InlineData(new double[] { 1, 10 }, 9, new double[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 })]
    public void Steps_have_round_limits_that_hold_every_value(double[] values, int count, double[] limits)
    {
        var steps = MapScale.Sequential(values, count).Steps;

        Assert.Equal(limits, steps.Select(s => s.From!.Value).Append(steps[^1].To!.Value));
    }

    [Fact]
    public void Steps_hold_the_values_of_any_data()
    {
        var random = new Random(24);
        for (var i = 0; i < 2000; i++)
        {
            var size = Math.Pow(10, random.Next(-3, 7));
            var values = Enumerable.Range(0, 5).Select(_ => (random.NextDouble() - 0.3) * size).ToList();
            var count = random.Next(2, 10);

            var steps = MapScale.Sequential(values, count).Steps;
            Assert.InRange(steps.Count, 1, count);
            var diverging = MapScale.Diverging(values, 0, count).Steps;
            Assert.InRange(diverging.Count, 2, count + 1);
            foreach (var scale in new[] { MapScale.Sequential(values, count), MapScale.Diverging(values, 0, count) })
            {
                Assert.All(values, v =>
                {
                    var step = scale.Steps[scale.IndexOf(v)];
                    Assert.InRange(v, step.From!.Value - size * 1e-9, step.To!.Value + size * 1e-9);
                });
            }
        }
    }

    [Fact]
    public void A_step_starts_at_its_lower_limit()
    {
        var scale = MapScale.Sequential([0, 100], 5);

        Assert.Equal([0, 0, 1, 4, 4], new double[] { 0, 19.9, 20, 80, 100 }.Select(scale.IndexOf));
        Assert.Single(MapScale.Sequential([7, 7], 5).Steps);
    }

    [Fact]
    public void A_diverging_scale_meets_at_its_midpoint()
    {
        var steps = MapScale.Diverging([40, 125], 100, 5).Steps;

        Assert.Equal([40, 60, 80, 100, 120, 140], steps.Select(s => s.From!.Value));
        Assert.All(steps.Take(3), s => Assert.Contains("--_low", s.Color));
        Assert.All(steps.Skip(3), s => Assert.Contains("--_high", s.Color));
        // As strong at the same distance from the midpoint.
        Assert.Equal(steps[0].Color.Replace("low", "high"), steps[5].Color);
    }

    [Fact]
    public void The_apps_own_limits_are_open_at_both_ends()
    {
        var scale = MapScale.FromLimits([500, 100], null);

        Assert.Equal([(null, 100d), (100d, 500d), (500d, null)], scale.Steps.Select(s => (s.From, s.To)));
        Assert.Equal([0, 1, 2, 2], new double[] { -5, 100, 500, 9000 }.Select(scale.IndexOf));
    }

    private static List<FlatPoint> Points(string path)
    {
        var points = new List<FlatPoint>();
        foreach (Match ring in Regex.Matches(path, "M([^l]+)l([^z]+)z"))
        {
            var start = Numbers(ring.Groups[1].Value);
            var (x, y) = (start[0], start[1]);
            points.Add(new(x, y));
            var steps = Numbers(ring.Groups[2].Value);
            for (var i = 0; i < steps.Count; i += 2) points.Add(new(x += steps[i], y += steps[i + 1]));
        }
        return points;

        static List<int> Numbers(string text) => [.. Regex.Matches(text, @"-?\d+").Select(m => int.Parse(m.Value))];
    }

    internal static bool Contains(string path, FlatPoint at) => Crossings(path, at) % 2 == 1;

    private static int Crossings(string path, FlatPoint at) => path.Split('z', StringSplitOptions.RemoveEmptyEntries).Sum(ring =>
    {
        var points = Points(ring + "z");
        return points.Select((a, i) => (a, b: points[(i + 1) % points.Count]))
            .Count(l => l.a.Y > at.Y != l.b.Y > at.Y && at.X < (l.b.X - l.a.X) * (at.Y - l.a.Y) / (l.b.Y - l.a.Y) + l.a.X);
    });
}
