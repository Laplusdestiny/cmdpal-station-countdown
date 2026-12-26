using StationCountdown.Core.Model;

namespace StationCountdown.Core.Countdown;

/// <summary>
/// Dock のラベルの幅を決める見本の文字列（#18）。バンドに出うる Title・Subtitle のうち、見かけの幅が一番大きいものを選ぶ。
/// Dock はこの見本をフォントで測った幅に固定するので、省略されず、分や電車が変わっても幅が揺れない。
/// </summary>
public static class DockLabelSamples
{
    // 始発までの待ちは 100 分を超えることがあるので、3 桁で見積もる。
    private const int RemainSample = 999;

    public static BandText Longest(StationConfig station, Timetable? timetable, bool fetchFailed)
    {
        var candidates = new List<BandState> { new BandState.NoTimetable() };
        if (station.TrainTypes.Count > 0)
            candidates.Add(new BandState.NoMatchingTrains());

        foreach (var all in timetable?.Services.Values ?? [])
        {
            var departures = NextDepartureCalculator.Filter(all, station);
            for (var i = 0; i < departures.Count; i++)
                candidates.Add(new BandState.Upcoming(departures[i], RemainSample, i + 1 < departures.Count ? departures[i + 1] : null));
            if (departures.Count > 0)
                candidates.Add(new BandState.EndOfService(departures[0]));
        }

        return LongestOf(candidates.Select(c => CountdownFormatter.FormatBand(c, station, fetchFailed)));
    }

    /// <summary>
    /// 見本の候補のうち、Title と Subtitle それぞれで見かけの幅が一番大きいもの（同じ幅なら先の候補）。
    /// 切り替えのバンド（#7）では、出しうる駅すべての見本から選び、駅が切り替わっても幅が変わらないようにする。
    /// </summary>
    public static BandText LongestOf(IEnumerable<BandText> samples)
    {
        var list = samples as IReadOnlyCollection<BandText> ?? samples.ToList();
        return new BandText(Widest(list.Select(t => t.Title)), Widest(list.Select(t => t.Subtitle)));
    }

    /// <summary>
    /// 見かけの幅（1/4 em 単位）。全角（漢字・かな・全角記号など）を 4、数字・英字などを 2、空白・コロン・ピリオドなどの細い文字を 1 と数える。
    /// 空白やコロンを多く含む表示（「12:30発 ／ 次 12:40 普通」など）を広く見積もりすぎないようにする。
    /// </summary>
    public static int EstimateWidth(string text) => text.Sum(c => IsWide(c) ? 4 : IsNarrow(c) ? 1 : 2);

    // 同じ幅なら先の候補を残す。
    private static string Widest(IEnumerable<string> texts)
        => texts.Aggregate("", (best, t) => EstimateWidth(t) > EstimateWidth(best) ? t : best);

    private static bool IsNarrow(char c) => c is ' ' or ':' or '.' or ',' or ';' or '\'' or '!' or '|' or 'i' or 'l' or 'I' or 'j';

    private static bool IsWide(char c)
        => c is (>= 'ᄀ' and <= 'ᅟ') or (>= '⺀' and <= '꓏') or (>= '가' and <= '힣')
            or (>= '豈' and <= '﫿') or (>= '︰' and <= '﹏') or (>= '＀' and <= '｠')
            or (>= '￠' and <= '￦');
}
