using StationCountdown.Core.Calendar;
using StationCountdown.Core.Model;

namespace StationCountdown.Core.Switching;

/// <summary>切り替えのバンド（#7）が、今どの駅を出すかを決める。</summary>
public static class SwitchBandResolver
{
    /// <summary>
    /// <paramref name="date"/>（暦の日付）の曜日。上書き（<c>dayTypeOverrides</c>）があればそれに従い、<c>saturdayHoliday</c> は土曜と休日の両方。
    /// なければ日曜・祝日は休日、土曜は土曜、ほかは平日。
    /// </summary>
    public static SwitchDays DaysOf(DateOnly date, IReadOnlyList<DayTypeOverride> overrides, HolidayCalendar holidays)
    {
        foreach (var o in overrides)
        {
            if (o.Date == date)
            {
                return o.DayType switch
                {
                    DayType.Weekday => SwitchDays.Weekday,
                    DayType.Saturday => SwitchDays.Saturday,
                    DayType.Holiday => SwitchDays.Holiday,
                    DayType.SaturdayHoliday => SwitchDays.Saturday | SwitchDays.Holiday,
                    _ => throw new ArgumentOutOfRangeException(nameof(overrides), o.DayType, null),
                };
            }
        }

        if (date.DayOfWeek == DayOfWeek.Sunday || holidays.IsHoliday(date))
            return SwitchDays.Holiday;
        return date.DayOfWeek == DayOfWeek.Saturday ? SwitchDays.Saturday : SwitchDays.Weekday;
    }

    /// <summary>
    /// ルールを上から順に見て、最初に当てはまった駅の ID。どれにも当てはまらなければ <see cref="SwitchBandConfig.Otherwise"/>。
    /// 時刻表と同じく JST で判定する（入力のオフセットには依存しない）。時刻表の営業日（3 時の区切り）は使わない。
    /// </summary>
    public static string? ActiveStationId(
        SwitchBandConfig band, DateTimeOffset now, IReadOnlyList<DayTypeOverride> overrides, HolidayCalendar holidays)
    {
        var jst = now.ToOffset(ServiceDayResolver.Jst);
        var date = DateOnly.FromDateTime(jst.DateTime);
        var time = TimeOnly.FromDateTime(jst.DateTime);
        var today = DaysOf(date, overrides, holidays);
        SwitchDays? yesterday = null;   // 日付をまたぐルールがあるときだけ求める

        foreach (var rule in band.Rules)
        {
            if (rule.From < rule.To)
            {
                if ((today & rule.Days) != 0 && rule.From <= time && time < rule.To)
                    return rule.StationId;
                continue;
            }

            // 日付をまたぐ（例: 22:00〜02:00）。0 時を過ぎた部分は、始まった日（前の日）の曜日で判定する。
            if (time >= rule.From && (today & rule.Days) != 0)
                return rule.StationId;
            if (time < rule.To && ((yesterday ??= DaysOf(date.AddDays(-1), overrides, holidays)) & rule.Days) != 0)
                return rule.StationId;
        }
        return band.Otherwise;
    }

    /// <summary><paramref name="stationId"/> を使っている切り替えのバンドの名前（<c>switchBands</c> の順）。</summary>
    public static IReadOnlyList<string> UsedBy(StationsDocument doc, string stationId)
        => [.. doc.SwitchBands.Where(b => b.StationIds.Contains(stationId, StringComparer.Ordinal)).Select(b => b.Name)];
}
