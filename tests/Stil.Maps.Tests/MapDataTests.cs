using System.Globalization;
using Stil.Maps.Internal;

namespace Stil.Maps.Tests;

/// <summary>
/// The shapes and names that ship in the package. The places are known cities, so a region that
/// has the wrong key, or a border in the wrong place, fails here.
/// </summary>
public class MapDataTests
{
    public static TheoryData<string> Files => ["world", "countries", "nordics", "nordics-detailed"];

    private static IReadOnlyList<MapRegion> File(string name) => name switch
    {
        "world" => MapShapes.World,
        "countries" => MapShapes.Countries,
        "nordics" => MapShapes.Nordics,
        _ => MapShapes.NordicsDetailed
    };

    [Theory]
    [MemberData(nameof(Files))]
    public void Every_region_has_a_shape_and_a_key_of_its_own(string file)
    {
        var regions = File(file);

        Assert.Equal(regions.Count, regions.Select(r => r.Id).Distinct().Count());
        Assert.All(regions, region =>
        {
            Assert.NotEmpty(region.Polygons);
            Assert.All(region.Polygons.SelectMany(p => p), ring =>
            {
                Assert.True(ring.Count >= 4, $"{region.Id} has a ring with {ring.Count} points.");
                Assert.Equal(ring[0], ring[^1]);
                Assert.All(ring, p => Assert.True(Math.Abs(p.Longitude) <= 180.001 && Math.Abs(p.Latitude) <= 90.001));
            });
        });
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void Every_region_has_a_name(string file) =>
        Assert.All(File(file), region => Assert.Contains(region.Id, MapNames.Keys));

    [Fact]
    public void The_levels_of_detail_have_the_same_regions()
    {
        Assert.Equal(MapShapes.World.Select(r => r.Id), MapShapes.Countries.Select(r => r.Id));
        Assert.Equal(MapShapes.Nordics.Select(r => r.Id), MapShapes.NordicsDetailed.Select(r => r.Id));
        Assert.True(Points(MapShapes.Countries) > Points(MapShapes.World));
        Assert.True(Points(MapShapes.NordicsDetailed) > Points(MapShapes.Nordics));

        static int Points(IReadOnlyList<MapRegion> regions) => regions.Sum(r => r.Polygons.Sum(p => p.Sum(ring => ring.Count)));
    }

    [Theory]
    [InlineData("SE", 21)]
    [InlineData("NO", 15)]
    [InlineData("DK", 4)]
    [InlineData("FI", 19)]
    [InlineData("IS", 8)]
    public void Each_Nordic_country_has_its_regions(string country, int count) =>
        Assert.Equal(count, MapShapes.Nordics.Count(r => r.Id.StartsWith(country + "-", StringComparison.Ordinal)));

    [Theory]
    [InlineData(17.9, 59.4, "SE-AB")]  // Stockholm
    [InlineData(18.4, 57.4, "SE-I")]   // Gotland
    [InlineData(20.2, 67.9, "SE-BD")]  // Kiruna
    [InlineData(13.5, 55.9, "SE-M")]   // Hörby
    [InlineData(10.8, 59.95, "NO-03")] // Oslo
    [InlineData(11.1, 60.8, "NO-34")]  // Hamar, in Hedmark before
    [InlineData(10.4, 61.15, "NO-34")] // Lillehammer, in Oppland before
    [InlineData(6.4, 60.6, "NO-46")]   // Voss, in Hordaland before
    [InlineData(10.5, 63.3, "NO-50")]  // Trondheim
    [InlineData(25.0, 69.5, "NO-56")]  // Karasjok
    [InlineData(12.3, 55.75, "DK-OST")] // Near Copenhagen, in Hovedstaden before
    [InlineData(11.7, 55.45, "DK-OST")] // Sorø, in Sjælland before
    [InlineData(9.2, 56.2, "DK-82")]   // Near Herning
    [InlineData(24.9, 60.3, "FI-18")]  // Vantaa
    [InlineData(26.5, 67.4, "FI-10")]  // Sodankylä
    [InlineData(20.0, 60.2, "FI-01")]  // Åland
    [InlineData(-21.8, 64.1, "IS-1")]  // Reykjavík
    public void A_place_in_the_Nordics_is_in_its_region(double longitude, double latitude, string expected)
    {
        Assert.Equal([expected], RegionsAt(MapShapes.Nordics, longitude, latitude));
        Assert.Equal([expected], RegionsAt(MapShapes.NordicsDetailed, longitude, latitude));
    }

    [Theory]
    [InlineData(15, 62, "SE")]
    [InlineData(-100, 40, "US")]
    [InlineData(-53, -10, "BR")]
    [InlineData(134, -25, "AU")]
    [InlineData(28.2, -29.5, "LS")]   // A country inside another: a hole in South Africa
    [InlineData(34.2, 45.3, "UA")]    // Crimea
    [InlineData(45, 9.5, "SO")]       // Somaliland
    [InlineData(33.4, 35.25, "CY")]   // Northern Cyprus
    [InlineData(21, 42.6, "XK")]
    [InlineData(-13, 24.5, "EH")]    // Western Sahara, the part that Morocco controls
    [InlineData(-10, 25, "MR")]
    [InlineData(-9, 29, "MA")]
    public void A_place_in_the_world_is_in_its_country(double longitude, double latitude, string expected)
    {
        Assert.Equal([expected], RegionsAt(MapShapes.World, longitude, latitude));
        Assert.Equal([expected], RegionsAt(MapShapes.Countries, longitude, latitude));
    }

    [Theory]
    [InlineData("VA", 12.45, 41.9)]
    [InlineData("MC", 7.41, 43.74)]
    [InlineData("CX", 105.63, -10.49)]
    [InlineData("CC", 96.85, -12.17)]
    public void The_smallest_countries_keep_a_shape(string key, double longitude, double latitude)
    {
        foreach (var regions in new[] { MapShapes.World, MapShapes.Countries })
        {
            var ring = Assert.Single(regions, r => r.Id == key).Polygons[^1][0];

            Assert.True(ring.Distinct().Count() >= 3);
            Assert.InRange(ring.Average(p => p.Longitude), longitude - 0.1, longitude + 0.1);
            Assert.InRange(ring.Average(p => p.Latitude), latitude - 0.1, latitude + 0.1);
        }
    }

    [Theory]
    [InlineData("sv-SE", "SE-AB", "Stockholm")]
    [InlineData("fi-FI", "SE-AB", "Tukholma")]
    [InlineData("sv-SE", "FI-18", "Nyland")]
    [InlineData("en-US", "FI-18", "Uusimaa")]
    [InlineData("nb-NO", "DE", "Tyskland")]
    [InlineData("nn-NO", "SE", "Sverige")]
    [InlineData("da-DK", "DK-OST", "Østdanmark")]
    [InlineData("de-DE", "SE", "Sweden")] // Other languages get the English name
    [InlineData("sv-SE", "se-ab", "Stockholm")]
    [InlineData("sv-SE", "XX-1", "XX-1")]
    public void A_region_is_named_in_the_culture(string culture, string key, string expected) =>
        Assert.Equal(expected, MapNames.Get(key, CultureInfo.GetCultureInfo(culture)));

    private static IEnumerable<string> RegionsAt(IReadOnlyList<MapRegion> regions, double x, double y) =>
        regions.Where(r => r.Polygons.Any(p => p.Count(ring => Contains(ring, x, y)) % 2 == 1)).Select(r => r.Id);

    private static bool Contains(IReadOnlyList<MapPoint> ring, double x, double y)
    {
        var inside = false;
        for (var i = 1; i < ring.Count; i++)
        {
            var (a, b) = (ring[i - 1], ring[i]);
            if (a.Latitude > y != b.Latitude > y
                && x < (b.Longitude - a.Longitude) * (y - a.Latitude) / (b.Latitude - a.Latitude) + a.Longitude)
            {
                inside = !inside;
            }
        }
        return inside;
    }
}
