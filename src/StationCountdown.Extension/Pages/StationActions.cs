using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using StationCountdown.Core.Model;
using StationCountdown.Core.Timetables;
using StationCountdown.Extension.Pages.Forms;
using StationCountdown.Extension.Services;
#if !NO_IMPORTERS
using StationCountdown.Importers.Hankyu;
#endif

namespace StationCountdown.Extension.Pages;

/// <summary>駅の右クリックのメニューと、駅一覧の末尾に置くコマンド（spec §6.1、§6.2）。</summary>
internal sealed class StationActions
{
    private const string FolderGlyph = "";   // FolderOpen
    private const string LogGlyph = "";      // ReportDocument
    private const string CopyGlyph = "\uE8C8";   // Copy
    private const string InfoGlyph = "\uE946";   // Info

    // 駅を指定しない版。駅を追加する前でも使えるように、駅一覧の末尾に置く（中身は変わらないので 1 回だけ作る）。
    private static readonly string GenericAiPrompt = AiTimetablePrompt.Build(null);

    private readonly StationStore _store;
    private readonly AddFileStationPage _addFile;
#if !NO_IMPORTERS
    private readonly RefreshScheduler _scheduler;
    private readonly AddHankyuStationPage _addHankyu;

    public StationActions(StationStore store, HankyuImporter importer, RefreshScheduler scheduler)
    {
        _store = store;
        _scheduler = scheduler;
        _addFile = new AddFileStationPage(store);
        _addHankyu = new AddHankyuStationPage(store, importer, scheduler);
    }
#else
    public StationActions(StationStore store)
    {
        _store = store;
        _addFile = new AddFileStationPage(store);
    }
#endif

    /// <summary>駅一覧の行の右クリックのメニュー（編集・削除・再取得・時刻表の要約・AI 用のプロンプト）。</summary>
    public IContextItem[] ForStation(StationConfig station) =>
    [
        new CommandContextItem(new EditStationPage(station.Id, _store)),
        new CommandContextItem(new DeleteStationCommand(station, _store)) { IsCritical = true },
        .. Refresh(station),
        .. OpenTimetable(station),
        .. Summary(station),
        .. CopyAiPrompt(station),
        OpenSettingsFolder(),
    ];

    /// <summary>Dock のバンドの右クリックのメニュー（再取得・編集・設定フォルダを開く）。</summary>
    public IContextItem[] ForBand(StationConfig station) =>
    [
        .. Refresh(station),
        new CommandContextItem(new EditStationPage(station.Id, _store)),
        OpenSettingsFolder(),
    ];

    /// <summary>駅一覧の末尾に並べるコマンド。</summary>
    public IListItem[] Footer() =>
    [
#if !NO_IMPORTERS
        new ListItem(_addHankyu) { Title = "＋ 阪急の駅を追加", Subtitle = "公式サイトの駅ページから時刻表を取り込む", Icon = new IconInfo("") },
#endif
        new ListItem(_addFile) { Title = "＋ ファイルで駅を追加", Subtitle = "自分で用意した時刻表の YAML ファイルを使う", Icon = new IconInfo("") },
        new ListItem(new CopyTextCommand(GenericAiPrompt) { Name = "コピー" })
        {
            Title = "AI 用のプロンプトをコピー",
            Subtitle = "PDF やウェブページの時刻表から、AI で時刻表ファイルを作る（クリップボードに写すだけ）",
            Icon = new IconInfo(CopyGlyph),
        },
        new ListItem(new OpenUrlCommand(AppPaths.Root) { Name = "開く" })
        {
            Title = "設定フォルダを開く",
            Subtitle = AppPaths.Root,
            Icon = new IconInfo(FolderGlyph),
        },
        new ListItem(new OpenUrlCommand(AppPaths.LogsDir) { Name = "開く" })
        {
            Title = "ログフォルダを開く",
            Subtitle = AppPaths.LogsDir,
            Icon = new IconInfo(LogGlyph),
        },
        new ListItem(new CopyTextCommand(AppVersion.Text) { Name = "コピー" })
        {
            Title = $"バージョン {AppVersion.Text}",
            Subtitle = "選ぶとバージョンをコピーします",
            Icon = new IconInfo(InfoGlyph),
        },
    ];

#if !NO_IMPORTERS
    private IEnumerable<IContextItem> Refresh(StationConfig station)
    {
        if (_scheduler.CanRefresh(station))
            yield return new CommandContextItem(new RefreshTimetableCommand(station, _scheduler));
    }
#else
    // インポーターを外したビルドでは、再取得のコマンドを出さない。
    private static IEnumerable<IContextItem> Refresh(StationConfig station)
    {
        _ = station;
        yield break;
    }
#endif

    /// <summary>時刻表ファイルがあれば「時刻表ファイルを開く」（file 型の駅で、手で直すとき用）。</summary>
    private IEnumerable<IContextItem> OpenTimetable(StationConfig station)
    {
        if (_store.GetTimetable(station.Id) is not null || _store.GetTimetableErrors(station.Id).Count > 0)
            yield return new CommandContextItem(new OpenUrlCommand(AppPaths.TimetablePath(station.Id)) { Name = "時刻表ファイルを開く" });
    }

    /// <summary>時刻表が読めていれば「時刻表の要約」（元の時刻表と見比べる用）。</summary>
    private IEnumerable<IContextItem> Summary(StationConfig station)
    {
        if (_store.GetTimetable(station.Id) is not null)
            yield return new CommandContextItem(new TimetableSummaryPage(station.Id, _store));
    }

    /// <summary>
    /// file 型の駅だけ「AI 用のプロンプトをコピー」。クリップボードに写すだけで、AI のサービスへは何も送らない。
    /// 時刻表を AI に渡すかどうかは、利用者が判断する。
    /// </summary>
    private static IEnumerable<IContextItem> CopyAiPrompt(StationConfig station)
    {
        if (station.Source.Type == SourceType.File)
            yield return new CommandContextItem(new CopyTextCommand(AiTimetablePrompt.Build(station)) { Name = "AI 用のプロンプトをコピー" });
    }

    private static CommandContextItem OpenSettingsFolder()
        => new(new OpenUrlCommand(AppPaths.Root) { Name = "設定フォルダを開く", Icon = new IconInfo(FolderGlyph) });
}
