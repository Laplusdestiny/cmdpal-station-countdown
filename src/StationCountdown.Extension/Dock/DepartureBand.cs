using StationCountdown.Extension.Pages;
using StationCountdown.Extension.Services;

namespace StationCountdown.Extension.Dock;

/// <summary>
/// Dock のバンドに出す 1 行（spec §6.1）。計算と文言は Core に任せ、ここでは結果を Title と Subtitle とラベルの幅（#18）に入れるだけ。
/// クリックすると、Command Palette がその駅の発車一覧（<see cref="StationDeparturesPage"/>）で開く。
/// </summary>
internal sealed partial class DepartureBand : DockBandItem
{
    private readonly StationStore _store;
    private readonly HolidayService _holidays;
    private readonly TimeProvider _time;

    public DepartureBand(string stationId, StationStore store, HolidayService holidays, TimeProvider time, StationActions actions)
        : base(new StationDeparturesPage(stationId, store, holidays, time))
    {
        StationId = stationId;
        _store = store;
        _holidays = holidays;
        _time = time;
        if (store.FindStation(stationId) is { } station)
            MoreCommands = actions.ForBand(station);
        Refresh();
    }

    public string StationId { get; }

    public override void Refresh()
    {
        var station = _store.FindStation(StationId);
        if (station is null)
            return;

        SetText(StationContext.FormatBand(station, _store, _holidays, _time.GetUtcNow()));
        UpdateLabelWidth(StationContext.LabelSamples(station, _store));
    }
}
