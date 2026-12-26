using StationCountdown.Core.Calendar;
using StationCountdown.Core.Model;
using StationCountdown.Core.Switching;

namespace StationCountdown.Core.Tests;

public class SwitchBandResolverTests
{
    private static readonly HolidayCalendar Holidays = ServiceDayResolverTests.Holidays2026;   // 11/3・11/23

    private static SwitchRule Rule(SwitchDays days, int fromH, int fromM, int toH, int toM, string station)
        => new(days, new TimeOnly(fromH, fromM), new TimeOnly(toH, toM), station);

    // spec の例: 平日 05:00〜11:00 → home、平日 16:00〜23:30 → office、どれにも当てはまらなければ home。
    private static SwitchBandConfig Commute(string? otherwise = "home") => new("commute", "通勤",
        [
            Rule(SwitchDays.Weekday, 5, 0, 11, 0, "home"),
            Rule(SwitchDays.Weekday, 16, 0, 23, 30, "office"),
        ],
        otherwise);

    private static DateTimeOffset Jst(int month, int day, int hour, int minute = 0)
        => new(2026, month, day, hour, minute, 0, TimeSpan.FromHours(9));

    private static string? Active(SwitchBandConfig band, DateTimeOffset now, IReadOnlyList<DayTypeOverride>? overrides = null)
        => SwitchBandResolver.ActiveStationId(band, now, overrides ?? [], Holidays);

    [Fact]
    public void Weekday_morning_picks_first_rule() => Assert.Equal("home", Active(Commute(otherwise: null), Jst(11, 4, 7)));

    [Fact]
    public void Weekday_evening_picks_second_rule() => Assert.Equal("office", Active(Commute(), Jst(11, 4, 17)));

    [Fact]
    public void To_is_exclusive()
    {
        Assert.Equal("home", Active(Commute(otherwise: null), Jst(11, 4, 10, 59)));
        Assert.Null(Active(Commute(otherwise: null), Jst(11, 4, 11)));
        Assert.Equal("home", Active(Commute(), Jst(11, 4, 11)));   // otherwise
    }

    [Fact]
    public void From_is_inclusive() => Assert.Equal("office", Active(Commute(otherwise: null), Jst(11, 4, 16)));

    [Fact]
    public void First_match_wins_when_rules_overlap()
    {
        var band = new SwitchBandConfig("b", "b",
            [Rule(SwitchDays.All, 6, 0, 12, 0, "first"), Rule(SwitchDays.All, 8, 0, 10, 0, "second")], null);
        Assert.Equal("first", Active(band, Jst(11, 4, 9)));
    }

    [Fact]
    public void Saturday_does_not_match_weekday_rule() => Assert.Null(Active(Commute(otherwise: null), Jst(11, 7, 17)));

    [Fact]
    public void Holiday_on_weekday_does_not_match_weekday_rule()
        => Assert.Null(Active(Commute(otherwise: null), Jst(11, 3, 17)));   // 11/3（火）は祝日

    [Fact]
    public void Overnight_rule_belongs_to_the_day_it_starts()
    {
        var band = new SwitchBandConfig("night", "夜", [Rule(SwitchDays.Weekday, 22, 0, 2, 0, "late")], null);

        Assert.Equal("late", Active(band, Jst(11, 6, 23)));   // 金曜 23:00
        Assert.Equal("late", Active(band, Jst(11, 7, 1)));    // 土曜 1:00 は金曜の枠
        Assert.Null(Active(band, Jst(11, 7, 2)));             // to は含まない
        Assert.Null(Active(band, Jst(11, 7, 23)));            // 土曜 23:00
        Assert.Null(Active(band, Jst(11, 9, 1)));             // 月曜 1:00 は日曜の枠
        Assert.Equal("late", Active(band, Jst(11, 10, 1)));   // 火曜 1:00 は月曜の枠
    }

    [Fact]
    public void Override_saturday_holiday_matches_both()
    {
        IReadOnlyList<DayTypeOverride> overrides = [new(new DateOnly(2026, 12, 31), DayType.SaturdayHoliday)];

        Assert.Equal(SwitchDays.Saturday | SwitchDays.Holiday,
            SwitchBandResolver.DaysOf(new DateOnly(2026, 12, 31), overrides, Holidays));

        Assert.Null(Active(Commute(otherwise: null), Jst(12, 31, 7), overrides));
        var saturday = new SwitchBandConfig("s", "s", [Rule(SwitchDays.Saturday, 5, 0, 11, 0, "sat")], null);
        var holiday = new SwitchBandConfig("h", "h", [Rule(SwitchDays.Holiday, 5, 0, 11, 0, "hol")], null);
        Assert.Equal("sat", Active(saturday, Jst(12, 31, 7), overrides));
        Assert.Equal("hol", Active(holiday, Jst(12, 31, 7), overrides));
    }

    [Theory]
    [InlineData(DayType.Weekday, SwitchDays.Weekday)]
    [InlineData(DayType.Saturday, SwitchDays.Saturday)]
    [InlineData(DayType.Holiday, SwitchDays.Holiday)]
    public void Override_day_types(DayType overridden, SwitchDays expected)
    {
        // 11/8（日）を上書きする
        IReadOnlyList<DayTypeOverride> overrides = [new(new DateOnly(2026, 11, 8), overridden)];
        Assert.Equal(expected, SwitchBandResolver.DaysOf(new DateOnly(2026, 11, 8), overrides, Holidays));
    }

    [Theory]
    [InlineData(11, 8, SwitchDays.Holiday)]    // 日曜
    [InlineData(11, 23, SwitchDays.Holiday)]   // 祝日（月）
    [InlineData(11, 7, SwitchDays.Saturday)]
    [InlineData(11, 4, SwitchDays.Weekday)]
    public void Days_of_calendar(int month, int day, SwitchDays expected)
        => Assert.Equal(expected, SwitchBandResolver.DaysOf(new DateOnly(2026, month, day), [], Holidays));

    [Fact]
    public void Utc_input_is_judged_in_jst()
        => Assert.Equal("home", Active(Commute(otherwise: null), new DateTimeOffset(2026, 11, 3, 22, 0, 0, TimeSpan.Zero)));   // JST 11/4 7:00

    [Fact]
    public void UsedBy_lists_band_names()
    {
        var doc = StationsDocument.Empty with
        {
            SwitchBands =
            [
                Commute(),
                new SwitchBandConfig("weekend", "休日", [Rule(SwitchDays.Holiday, 8, 0, 20, 0, "park")], "home"),
            ],
        };

        Assert.Equal(["通勤"], SwitchBandResolver.UsedBy(doc, "office"));
        Assert.Equal(["通勤", "休日"], SwitchBandResolver.UsedBy(doc, "home"));
        Assert.Empty(SwitchBandResolver.UsedBy(doc, "nowhere"));
    }
}
