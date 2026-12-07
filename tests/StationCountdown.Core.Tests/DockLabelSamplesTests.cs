using StationCountdown.Core.Countdown;
using StationCountdown.Core.Model;

namespace StationCountdown.Core.Tests;

public class DockLabelSamplesTests
{
    private static readonly StationConfig Station =
        new("kakuu-kita", "架空北", "北方面", WalkMinutes: 8, new StationSource(SourceType.File));

    // weekday: 05:00 通勤特急 大阪梅田 / 06:00 普通 A
    private static readonly Timetable Table = new("kakuu-kita", null, [], new Dictionary<DayType, IReadOnlyList<Departure>>
    {
        [DayType.Weekday] = new[] { "05:00 通勤特急 大阪梅田", "06:00 普通 A" }.Select(Departure.ParseLine).ToArray(),
    });

    [Theory]
    [InlineData("", 0)]
    [InlineData("abc", 3)]
    [InlineData("あと3分", 7)]
    [InlineData("大阪梅田", 8)]
    [InlineData("12:34発 ／ 次", 13)]
    public void EstimateWidth_counts_full_width_as_two(string text, int expected)
        => Assert.Equal(expected, DockLabelSamples.EstimateWidth(text));

    [Fact]
    public void Longest_title_uses_longest_destination()
        => Assert.Equal("通勤特急 大阪梅田 あと999分", DockLabelSamples.Longest(Station, Table, fetchFailed: false).Title);

    [Fact]
    public void Longest_subtitle_considers_first_train()
        => Assert.Equal("始発 5:00 通勤特急 大阪梅田", DockLabelSamples.Longest(Station, Table, fetchFailed: false).Subtitle);

    [Fact]
    public void Longest_respects_train_type_filter()
    {
        Assert.Equal("表示する種別の電車なし", DockLabelSamples.Longest(Station with { TrainTypes = ["普通"] }, Table, fetchFailed: false).Title);
        Assert.Equal("通勤特急 大阪梅田 あと999分", DockLabelSamples.Longest(Station with { TrainTypes = [] }, Table, fetchFailed: false).Title);
    }

    [Fact]
    public void Longest_without_timetable()
        => Assert.Equal(new BandText("時刻表未取得", "架空北 北方面"), DockLabelSamples.Longest(Station, null, fetchFailed: false));

    [Fact]
    public void Longest_with_fetch_failed_marks_subtitle()
        => Assert.EndsWith(" ／ 取得失敗", DockLabelSamples.Longest(Station, Table, fetchFailed: true).Subtitle);
}
