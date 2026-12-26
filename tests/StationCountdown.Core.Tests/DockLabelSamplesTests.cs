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
    // 1/4 em 単位: 全角 4、数字・英字 2、空白・コロン・ピリオドなどの細い文字 1。
    [InlineData("", 0)]
    [InlineData("abc", 6)]
    [InlineData("あと3分", 14)]
    [InlineData("大阪梅田", 16)]
    [InlineData("12:34発 ／ 次", 23)]
    public void EstimateWidth_in_quarter_em(string text, int expected)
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

    [Fact]
    public void Longest_subtitle_does_not_overcount_spaces_and_colons()
    {
        // 「12:30発 ／ 次 12:40 普通」は空白 4 つとコロン 2 つを含み、見かけより狭い。
        // 全角 11 文字の駅名・方面（空白 1 つ）の方が実際には広いので、こちらを見本にする。
        var station = Station with { Name = "架空北架空北", DirectionLabel = "架空北方面" };
        var table = Table with
        {
            Services = new Dictionary<DayType, IReadOnlyList<Departure>> { [DayType.Weekday] = new[] { "12:30 普通 A", "12:40 普通 A" }.Select(Departure.ParseLine).ToArray() },
        };

        Assert.Equal("架空北架空北 架空北方面", DockLabelSamples.Longest(station, table, fetchFailed: false).Subtitle);
    }

    [Fact]
    public void LongestOf_picks_title_and_subtitle_separately()
    {
        var samples = DockLabelSamples.LongestOf(
        [
            new BandText("あと3分 12:30発", "北駅 北方面"),
            new BandText("表示する駅なし", "とても長い駅名 南方面"),
        ]);

        Assert.Equal(new BandText("あと3分 12:30発", "とても長い駅名 南方面"), samples);
    }

    [Fact]
    public void LongestOf_keeps_first_on_tie()
        => Assert.Equal(new BandText("北駅", "北方面"), DockLabelSamples.LongestOf([new BandText("北駅", "北方面"), new BandText("南駅", "南方面")]));

    [Fact]
    public void LongestOf_empty() => Assert.Equal(new BandText("", ""), DockLabelSamples.LongestOf([]));
}
