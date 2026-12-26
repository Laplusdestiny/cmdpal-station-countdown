using StationCountdown.Core.Config;
using StationCountdown.Core.Model;

namespace StationCountdown.Core.Tests;

public class StationsFileSwitchBandsTests
{
    // StationsFileTests.Valid（23 行）のあとに足す。行番号はテストで使う。
    private const string SwitchBands =
        "switchBands:\n"                                                                          // 24
      + "  - id: commute\n"                                                                       // 25
      + "    name: 通勤\n"                                                                         // 26
      + "    rules:\n"                                                                            // 27
      + "      - { days: [weekday], from: \"05:00\", to: \"11:00\", station: kakuu-kita }\n"      // 28
      + "      - { days: [weekday], from: \"16:00\", to: \"23:30\", station: kakuu-minami }\n"    // 29
      + "    otherwise: kakuu-kita\n";                                                            // 30

    private const string Valid = StationsFileTests.Valid + SwitchBands;

    private static StationsDocument ParseOk(string yaml)
    {
        var r = StationsFile.Parse(yaml);
        Assert.True(r.Ok, string.Join("\n", r.Errors));
        return r.Value!;
    }

    [Fact]
    public void Parse_switch_bands()
    {
        var band = Assert.Single(ParseOk(Valid).SwitchBands);

        Assert.Equal("commute", band.Id);
        Assert.Equal("通勤", band.Name);
        Assert.Equal(
            [
                new SwitchRule(SwitchDays.Weekday, new TimeOnly(5, 0), new TimeOnly(11, 0), "kakuu-kita"),
                new SwitchRule(SwitchDays.Weekday, new TimeOnly(16, 0), new TimeOnly(23, 30), "kakuu-minami"),
            ],
            band.Rules);
        Assert.Equal("kakuu-kita", band.Otherwise);
        Assert.Equal("com.laplusdestiny.stationcountdown.switch.commute", band.BandCommandId);
        Assert.Equal(["kakuu-kita", "kakuu-minami"], band.StationIds);
    }

    [Fact]
    public void Parse_without_switch_bands_is_empty()
        => Assert.Empty(ParseOk(StationsFileTests.Valid).SwitchBands);

    [Theory]
    [InlineData("{ from: \"05:00\", to: \"11:00\", station: kakuu-kita }", SwitchDays.All)]
    [InlineData("{ days: [saturday, holiday], from: \"05:00\", to: \"11:00\", station: kakuu-kita }", SwitchDays.Saturday | SwitchDays.Holiday)]
    public void Parse_days(string rule, SwitchDays expected)
    {
        var yaml = Valid.Replace("{ days: [weekday], from: \"05:00\", to: \"11:00\", station: kakuu-kita }", rule, StringComparison.Ordinal);
        Assert.Equal(expected, ParseOk(yaml).SwitchBands[0].Rules[0].Days);
    }

    [Theory]
    [InlineData("station: kakuu-kita }", "station: nowhere }", 28, "rules の station（nowhere）が stations にありません")]
    [InlineData("otherwise: kakuu-kita", "otherwise: nowhere", 30, "otherwise（nowhere）が stations にありません")]
    [InlineData("days: [weekday], from: \"05:00\"", "days: [sunday], from: \"05:00\"", 28, "days は weekday / saturday / holiday のいずれかにしてください: sunday")]
    [InlineData("days: [weekday], from: \"05:00\"", "days: [], from: \"05:00\"", 28, "days が空です。省略すると毎日になります。")]
    [InlineData("days: [weekday], from: \"05:00\"", "days: [weekday, weekday], from: \"05:00\"", 28, "days に同じ値が複数あります: weekday")]
    [InlineData("from: \"05:00\"", "from: \"25:00\"", 28, "from は 05:00 の形（00:00〜23:59）で書いてください: 25:00")]
    [InlineData("from: \"05:00\"", "from: \"5:0\"", 28, "from は 05:00 の形（00:00〜23:59）で書いてください: 5:0")]
    [InlineData("to: \"11:00\"", "to: \"05:00\"", 28, "from と to が同じ時刻です: 05:00")]
    [InlineData("station: kakuu-kita }", "station: kakuu-kita, via: x }", 28, "via")]
    public void Parse_rule_errors(string find, string replace, int line, string message)
    {
        var yaml = ReplaceFirst(Valid, find, replace);
        var r = StationsFile.Parse(yaml);

        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Line == line && e.Message.Contains(message, StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_empty_rules_is_error()
    {
        var yaml = StationsFileTests.Valid + "switchBands:\n  - id: commute\n    name: 通勤\n    rules: []\n";
        var r = StationsFile.Parse(yaml);

        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Line == 27 && e.Message.Contains("rules が空です。", StringComparison.Ordinal));
    }

    [Fact]
    public void Parse_duplicate_band_id_is_error()
    {
        var yaml = Valid + SwitchBands["switchBands:\n".Length..];
        var r = StationsFile.Parse(yaml);

        Assert.False(r.Ok);
        Assert.Contains(r.Errors, e => e.Line == 31 && e.Message.Contains("switchBands の id が重複しています: commute", StringComparison.Ordinal));
    }

    [Fact]
    public void Serialize_round_trips_switch_bands()
    {
        var doc = ParseOk(Valid.Replace("days: [weekday], from: \"16:00\"", "from: \"16:00\"", StringComparison.Ordinal));

        var yaml = StationsFile.Serialize(doc);
        var back = Assert.Single(ParseOk(yaml).SwitchBands);

        var band = doc.SwitchBands[0];
        Assert.Equal(band.Id, back.Id);
        Assert.Equal(band.Name, back.Name);
        Assert.Equal(band.Rules, back.Rules);
        Assert.Equal(band.Otherwise, back.Otherwise);
        Assert.Contains("from: \"05:00\"", yaml, StringComparison.Ordinal);
        Assert.True(yaml.Contains("{from: \"16:00\"", StringComparison.Ordinal), yaml);   // 毎日のルールには days を書かない

    }

    [Fact]
    public void Serialize_omits_missing_otherwise()
    {
        var doc = ParseOk(Valid.Replace("    otherwise: kakuu-kita\n", "", StringComparison.Ordinal));

        var yaml = StationsFile.Serialize(doc);

        Assert.DoesNotContain("otherwise", yaml, StringComparison.Ordinal);
        Assert.Null(ParseOk(yaml).SwitchBands[0].Otherwise);
    }

    [Fact]
    public void Serialize_keeps_switch_bands_after_station_edit()
    {
        var doc = ParseOk(Valid);
        var edited = doc.WithStationReplaced(doc.Stations[0] with { Name = "架空北２" });

        var back = ParseOk(StationsFile.Serialize(edited));

        Assert.Equal("架空北２", back.Stations[0].Name);
        Assert.Equal(doc.SwitchBands[0].Rules, back.SwitchBands[0].Rules);
    }

    [Fact]
    public void Validate_reports_missing_station()
    {
        var doc = ParseOk(StationsFileTests.Valid) with
        {
            SwitchBands =
            [
                new SwitchBandConfig("commute", "通勤",
                    [new SwitchRule(SwitchDays.Weekday, new TimeOnly(5, 0), new TimeOnly(11, 0), "nowhere")], null),
            ],
        };

        var errors = StationsFile.Validate(doc);

        Assert.Contains(errors, e => e.Message.Contains("rules の station（nowhere）が stations にありません", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_reports_same_from_and_to()
    {
        var doc = ParseOk(StationsFileTests.Valid) with
        {
            SwitchBands =
            [
                new SwitchBandConfig("commute", "通勤",
                    [new SwitchRule(SwitchDays.All, new TimeOnly(8, 0), new TimeOnly(8, 0), "kakuu-kita")], null),
            ],
        };

        Assert.Contains(StationsFile.Validate(doc), e => e.Message.Contains("from と to が同じ時刻です: 08:00", StringComparison.Ordinal));
    }

    private static string ReplaceFirst(string text, string find, string replace)
    {
        var start = text.IndexOf(find, text.IndexOf("switchBands:", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.True(start >= 0, $"見つかりません: {find}");
        return string.Concat(text.AsSpan(0, start), replace, text.AsSpan(start + find.Length));
    }
}
