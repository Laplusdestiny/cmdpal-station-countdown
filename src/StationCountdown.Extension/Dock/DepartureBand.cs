using Microsoft.CommandPalette.Extensions.Toolkit;
using StationCountdown.Core.Countdown;
using StationCountdown.Extension.Pages;
using StationCountdown.Extension.Services;

namespace StationCountdown.Extension.Dock;

/// <summary>
/// Dock のバンドに出す 1 行（spec §6.1）。計算と文言は Core に任せ、ここでは結果を Title と Subtitle とラベルの幅（#18）に入れるだけ。
/// クリックすると、Command Palette がその駅の発車一覧（<see cref="StationDeparturesPage"/>）で開く。
/// </summary>
internal sealed partial class DepartureBand : ListItem
{
    public const string TrainGlyph = "\uE7C0";   // Segoe Fluent Icons: Train

    // Dock のラベルの幅の拡張属性（PowerToys 0.102 以降が読む。SDK 0.12 には定数と補助メソッドがないので直接書く）。
    private const string DockTitleWidthKey = "Microsoft.CommandPalette.Dock.TitleWidth";
    private const string DockSubtitleWidthKey = "Microsoft.CommandPalette.Dock.SubtitleWidth";
    private const string DockLabelWidthPropertyName = "DockLabelWidth";

    private readonly StationStore _store;
    private readonly HolidayService _holidays;
    private readonly TimeProvider _time;
    private BandText? _labelSamples;

    public DepartureBand(string stationId, StationStore store, HolidayService holidays, TimeProvider time, StationActions actions)
        : base(new StationDeparturesPage(stationId, store, holidays, time))
    {
        StationId = stationId;
        _store = store;
        _holidays = holidays;
        _time = time;
        Icon = new IconInfo(TrainGlyph);
        if (store.FindStation(stationId) is { } station)
            MoreCommands = actions.ForBand(station);
        Refresh();
    }

    public string StationId { get; }

    public void Refresh()
    {
        var station = _store.FindStation(StationId);
        if (station is null)
            return;

        var text = StationContext.FormatBand(station, _store, _holidays, _time.GetUtcNow());

        // 値が変わったときだけ設定する（毎分の更新で、変化のない通知を Command Palette に送らない）。
        if (Title != text.Title)
            Title = text.Title;
        if (Subtitle != text.Subtitle)
            Subtitle = text.Subtitle;

        UpdateLabelWidth(StationContext.LabelSamples(station, _store));
    }

    /// <summary>
    /// 駅ごとに、出うる一番長い表示を見本にしてラベルの幅を固定する（#18）。
    /// Dock は見本を各行のフォントで測った幅を確保するので、省略されず、分や電車が変わっても幅が揺れない。
    /// </summary>
    private void UpdateLabelWidth(BandText samples)
    {
        if (samples == _labelSamples)
            return;

        _labelSamples = samples;
        var properties = GetProperties();
        properties[DockTitleWidthKey] = "text:" + samples.Title;
        properties[DockSubtitleWidthKey] = "text:" + samples.Subtitle;
        OnPropertyChanged(DockLabelWidthPropertyName);
    }
}
