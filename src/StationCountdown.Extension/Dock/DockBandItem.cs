using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using StationCountdown.Core.Countdown;

namespace StationCountdown.Extension.Dock;

/// <summary>
/// Dock のバンドに出す 1 行の共通部分。駅のバンド（<see cref="DepartureBand"/>）と、時間帯で駅を切り替えるバンド
/// （<see cref="SwitchBand"/>、#7）が使う。毎分の更新は <see cref="Refresh"/> で受ける。
/// </summary>
internal abstract partial class DockBandItem : ListItem
{
    public const string TrainGlyph = "\uE7C0";   // Segoe Fluent Icons: Train

    // Dock のラベルの幅の拡張属性（PowerToys 0.102 以降が読む。SDK 0.12 には定数と補助メソッドがないので直接書く）。
    private const string DockTitleWidthKey = "Microsoft.CommandPalette.Dock.TitleWidth";
    private const string DockSubtitleWidthKey = "Microsoft.CommandPalette.Dock.SubtitleWidth";
    private const string DockLabelWidthPropertyName = "DockLabelWidth";

    private BandText? _labelSamples;

    protected DockBandItem(ICommand command)
        : base(command)
    {
        Icon = new IconInfo(TrainGlyph);
    }

    public abstract void Refresh();

    /// <summary>値が変わったときだけ設定する（毎分の更新で、変化のない通知を Command Palette に送らない）。</summary>
    protected void SetText(BandText text)
    {
        if (Title != text.Title)
            Title = text.Title;
        if (Subtitle != text.Subtitle)
            Subtitle = text.Subtitle;
    }

    /// <summary>
    /// 出うる一番長い表示を見本にしてラベルの幅を固定する（#18）。
    /// Dock は見本を各行のフォントで測った幅を確保するので、省略されず、分や電車が変わっても幅が揺れない。
    /// </summary>
    protected void UpdateLabelWidth(BandText samples)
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
