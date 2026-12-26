using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using StationCountdown.Core.Countdown;
using StationCountdown.Core.Model;
using StationCountdown.Extension.Dock;
using StationCountdown.Extension.Services;

namespace StationCountdown.Extension.Pages;

/// <summary>
/// 1 つの駅・方面の発車一覧（spec §5.5、§6.2）。まだ発車していない電車を並べ、間に合わないものには印を付ける。
/// 件数が上限に届かなければ、「翌日」の区切りのあとに翌営業日の始発から続ける。
/// </summary>
internal sealed partial class StationDeparturesPage : ListPage
{
    private readonly Func<StationConfig?> _resolve;
    private readonly (string Title, string Subtitle) _noStation;
    private readonly StationStore _store;
    private readonly HolidayService _holidays;
    private readonly TimeProvider _time;

    public StationDeparturesPage(string stationId, StationStore store, HolidayService holidays, TimeProvider time)
        : this(StationConfig.BandCommandIdPrefix + stationId + ".departures", () => store.FindStation(stationId),
            ("駅が見つかりません", $"stations.yaml に {stationId} がありません。"), store, holidays, time)
    {
        Title = store.FindStation(stationId) is { } s ? $"{s.Name} {s.DirectionLabel}" : stationId;
    }

    private StationDeparturesPage(
        string id, Func<StationConfig?> resolve, (string Title, string Subtitle) noStation,
        StationStore store, HolidayService holidays, TimeProvider time)
    {
        _resolve = resolve;
        _noStation = noStation;
        _store = store;
        _holidays = holidays;
        _time = time;

        Id = id;
        Name = "発車一覧を開く";
        Icon = new IconInfo(DockBandItem.TrainGlyph);
    }

    /// <summary>切り替えのバンド（#7）の発車一覧。開いたときに出している駅の一覧を出す。</summary>
    public static StationDeparturesPage ForSwitchBand(string switchBandId, StationStore store, HolidayService holidays, TimeProvider time)
        => new(SwitchBandConfig.BandCommandIdPrefix + switchBandId + ".departures",
            () => store.FindSwitchBand(switchBandId) is { } band ? StationContext.ActiveStation(band, store, holidays, time.GetUtcNow()) : null,
            ("表示する駅なし", "今の時間帯に当てはまる駅がありません。"), store, holidays, time)
        {
            Title = store.FindSwitchBand(switchBandId)?.Name ?? switchBandId,
        };

    public override IListItem[] GetItems()
    {
        var station = _resolve();
        if (station is null)
            return [Message(_noStation.Title, _noStation.Subtitle)];

        Title = $"{station.Name} {station.DirectionLabel}";

        var ctx = StationContext.Create(station, _store, _holidays);
        var now = _time.GetUtcNow();
        var limit = _store.Current.Settings.DeparturesListLimit;
        var entries = NextDepartureCalculator.ComputeList(now, ctx, limit);
        if (entries.Count == 0)
        {
            var errors = _store.GetTimetableErrors(station.Id);
            if (errors.Count > 0)
                return [Message("時刻表を読めません", string.Join(" / ", errors))];
            if (NextDepartureCalculator.IsListHiddenByTrainTypes(now, ctx, limit))
                return [Message("表示する種別の電車がありません", "「駅を編集」で表示する種別を見直してください。")];
            return [Message("時刻表未取得", ctx.Timetable is null
                ? $"timetables\\{station.Id}.yaml がありません。"
                : "今日と翌日のダイヤが見つかりません。")];
        }

        var items = new List<IListItem>(entries.Count + 1);
        var separatorAdded = false;
        foreach (var entry in entries)
        {
            if (entry.IsNextServiceDay && !separatorAdded)
            {
                items.Add(new Separator(CountdownFormatter.NextDaySeparatorTitle));
                separatorAdded = true;
            }

            var text = CountdownFormatter.FormatListEntry(entry);
            var catchable = entry.RemainMinutes is not null;
            items.Add(new ListItem(new NoOpCommand())
            {
                Title = text.Title,
                Subtitle = text.Subtitle,
                // 間に合わない電車はアイコンを外して目立たなくし、タグで示す。
                Icon = catchable ? new IconInfo(DockBandItem.TrainGlyph) : new IconInfo(string.Empty),
                Tags = catchable ? [] : [new Tag("間に合わない")],
            });
        }
        return [.. items];
    }

    private static ListItem Message(string title, string subtitle)
        => new(new NoOpCommand()) { Title = title, Subtitle = subtitle, Icon = new IconInfo("\uE7BA") };
}
