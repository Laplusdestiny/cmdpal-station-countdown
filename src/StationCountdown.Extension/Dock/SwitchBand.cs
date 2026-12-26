using StationCountdown.Core.Countdown;
using StationCountdown.Core.Model;
using StationCountdown.Extension.Pages;
using StationCountdown.Extension.Services;

namespace StationCountdown.Extension.Dock;

/// <summary>
/// 時間帯で表示する駅・方面を切り替えるバンド（#7）。毎分の更新で、ルールに当てはまる駅を決め、駅のバンドと同じ表示にする。
/// クリックすると、そのとき出している駅の発車一覧が開く。
/// </summary>
internal sealed partial class SwitchBand : DockBandItem
{
    private readonly StationStore _store;
    private readonly HolidayService _holidays;
    private readonly TimeProvider _time;
    private readonly StationActions _actions;
    private string? _menuStationId;
    private bool _menuSet;

    public SwitchBand(string switchBandId, StationStore store, HolidayService holidays, TimeProvider time, StationActions actions)
        : base(StationDeparturesPage.ForSwitchBand(switchBandId, store, holidays, time))
    {
        SwitchBandId = switchBandId;
        _store = store;
        _holidays = holidays;
        _time = time;
        _actions = actions;
        Refresh();
    }

    public string SwitchBandId { get; }

    public override void Refresh()
    {
        var band = _store.FindSwitchBand(SwitchBandId);
        if (band is null)
            return;

        var now = _time.GetUtcNow();
        var station = StationContext.ActiveStation(band, _store, _holidays, now);
        SetText(station is null
            ? CountdownFormatter.NoActiveStation(band)
            : StationContext.FormatBand(station, _store, _holidays, now));

        // 右クリックのメニューは、出している駅が変わったときだけ入れ替える。
        if (!_menuSet || _menuStationId != station?.Id)
        {
            MoreCommands = station is null ? [] : _actions.ForBand(station);
            _menuStationId = station?.Id;
            _menuSet = true;
        }

        // 出しうる駅すべての見本から選ぶので、駅が切り替わっても幅が変わらない。
        UpdateLabelWidth(DockLabelSamples.LongestOf(
            band.StationIds
                .Select(_store.FindStation)
                .OfType<StationConfig>()
                .Select(s => StationContext.LabelSamples(s, _store))
                .Append(CountdownFormatter.NoActiveStation(band))));
    }
}
