using StationCountdown.Core.Countdown;
using StationCountdown.Core.Model;
using StationCountdown.Core.Switching;

namespace StationCountdown.Extension.Services;

/// <summary>バンドや一覧ページが、駅ごとの計算の入力（<see cref="CalcContext"/>）を作るための共通処理。</summary>
internal static class StationContext
{
#if NO_IMPORTERS
    public const bool ImportersEnabled = false;
#else
    public const bool ImportersEnabled = true;
#endif

    public static CalcContext Create(StationConfig station, StationStore store, HolidayService holidays)
        => new(station, TimetableFor(station, store), store.Current.DayTypeOverrides, holidays.Calendar);

    public static BandText FormatBand(StationConfig station, StationStore store, HolidayService holidays, DateTimeOffset now)
    {
        var state = NextDepartureCalculator.ComputeBand(now, Create(station, store, holidays));
        return CountdownFormatter.FormatBand(state, station, store.IsFetchFailed(station.Id));
    }

    /// <summary>切り替えのバンド（#7）が今出す駅。当てはまる駅がなければ null。</summary>
    public static StationConfig? ActiveStation(SwitchBandConfig band, StationStore store, HolidayService holidays, DateTimeOffset now)
        => SwitchBandResolver.ActiveStationId(band, now, store.Current.DayTypeOverrides, holidays.Calendar) is { } id
            ? store.FindStation(id)
            : null;

    /// <summary>Dock のラベルの幅を決める見本（#18）。バンドに出うる一番長い Title・Subtitle。</summary>
    public static BandText LabelSamples(StationConfig station, StationStore store)
        => DockLabelSamples.Longest(station, TimetableFor(station, store), store.IsFetchFailed(station.Id));

    // インポーターを外したビルドでは、hankyu 型の駅は「時刻表未取得」と表示する（spec §3、Task 16）。
    private static Timetable? TimetableFor(StationConfig station, StationStore store)
        => ImportersEnabled || station.Source.Type != SourceType.Hankyu ? store.GetTimetable(station.Id) : null;
}
