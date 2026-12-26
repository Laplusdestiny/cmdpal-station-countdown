using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using StationCountdown.Extension.Dock;
using StationCountdown.Extension.Pages;
using StationCountdown.Extension.Services;
#if !NO_IMPORTERS
using StationCountdown.Importers;
using StationCountdown.Importers.Hankyu;
#endif

namespace StationCountdown.Extension;

public sealed partial class StationCountdownCommandsProvider : CommandProvider
{
    public const string ProviderId = "com.laplusdestiny.stationcountdown";

    private static readonly TimeSpan HolidayCheckInterval = TimeSpan.FromHours(6);

    private readonly TimeProvider _time = TimeProvider.System;
    private readonly TickService _tick;
    private readonly StationStore _store;
    private readonly HolidayService _holidays = new();
    private readonly HttpClient _http = AppHttp.Create();
    private readonly ITimer _holidayTimer;
    private readonly CancellationTokenSource _shutdown = new();
    private readonly StationActions _actions;
    private readonly ICommandItem[] _commands;
#if !NO_IMPORTERS
    private readonly HttpClient _importerHttp = ImporterHttp.Create(AppHttp.Version);
    private readonly RefreshScheduler _scheduler;
#endif

    private readonly Lock _bandsGate = new();
    private ICommandItem[] _bands = [];
    private DockBandItem[] _bandItems = [];
    private string _bandsKey = "";

    public StationCountdownCommandsProvider()
    {
        Id = ProviderId;
        DisplayName = "Station Countdown";
        Icon = new IconInfo(DockBandItem.TrainGlyph);

        _tick = new TickService(_time);
        _holidays.LoadLocal();
        _store = new StationStore(_time);
#if !NO_IMPORTERS
        var hankyu = new HankyuImporter(_importerHttp, _time);
        _scheduler = new RefreshScheduler(_store, [hankyu], _time);
        _actions = new StationActions(_store, hankyu, _scheduler);
#else
        _actions = new StationActions(_store);
#endif

        _commands =
        [
            new CommandItem(new StationsPage(_store, _holidays, _time, _actions))
            {
                Title = "駅カウントダウン",
                Subtitle = "登録した駅と方面の、家を出るまでの時間",
            },
        ];

        RebuildBands(force: true);
        _store.Changed += OnDataChanged;
        _holidays.Changed += OnDataChanged;

        // 祝日データは起動時と、その後 6 時間ごとに確かめる（取りに行くのは足りないときだけ、1 日 1 回まで）。
        _holidayTimer = _time.CreateTimer(_ => CheckHolidays(), null, TimeSpan.FromSeconds(10), HolidayCheckInterval);
    }

    public override ICommandItem[] TopLevelCommands() => _commands;

    public override ICommandItem[]? GetDockBands()
    {
        lock (_bandsGate)
            return _bands;
    }

    internal void Shutdown()
    {
        _shutdown.Cancel();
#if !NO_IMPORTERS
        _scheduler.Dispose();
        _importerHttp.Dispose();
#endif
        _holidayTimer.Dispose();
        _store.Dispose();
        _tick.Dispose();
        _http.Dispose();
    }

    private void OnDataChanged() => RebuildBands(force: false);

    /// <summary>
    /// 駅の顔ぶれ（ID・表示名・方面）か、切り替えのバンド（#7）の顔ぶれ（ID・名前）が変わったときだけバンドを作り直し、
    /// Command Palette に知らせる。変わっていなければ、今のバンドの表示を更新するだけにする（ピン留めや表示中の状態を保つため）。
    /// 切り替えのルールだけが変わったときは作り直さず、更新で新しいルールに従う。
    /// </summary>
    private void RebuildBands(bool force)
    {
        var doc = _store.Current;
        var key = string.Join('\n',
            doc.Stations.Select(s => $"{s.Id}\t{s.Name}\t{s.DirectionLabel}")
                .Concat(doc.SwitchBands.Select(b => $"switch\t{b.Id}\t{b.Name}")));

        DockBandItem[] toRefresh;
        DockBandItem[] removed = [];
        var rebuilt = false;
        lock (_bandsGate)
        {
            if (force || key != _bandsKey)
            {
                removed = _bandItems;

                // 駅ごとのバンドのあとに、切り替えのバンドを switchBands の順で並べる。
                var bands = doc.Stations
                    .Select(s => (Id: s.BandCommandId, Title: $"{s.Name} {s.DirectionLabel}",
                        Item: (DockBandItem)new DepartureBand(s.Id, _store, _holidays, _time, _actions)))
                    .Concat(doc.SwitchBands.Select(b => (Id: b.BandCommandId, Title: b.Name,
                        Item: (DockBandItem)new SwitchBand(b.Id, _store, _holidays, _time, _actions))))
                    .ToArray();

                _bands = bands.Select(b => (ICommandItem)new OnLoadBandItem(
                    [b.Item],
                    b.Id,
                    b.Title,
                    onLoaded: () =>
                    {
                        Log.Info("band loaded: " + b.Id);
                        _tick.Subscribe(b.Item, b.Item.Refresh);
                        b.Item.Refresh();
                    },
                    onUnloaded: () =>
                    {
                        Log.Info("band unloaded: " + b.Id);
                        _tick.Unsubscribe(b.Item);
                    })).ToArray();
                _bandItems = bands.Select(b => b.Item).ToArray();
                _bandsKey = key;
                rebuilt = true;
            }
            toRefresh = _bandItems;
        }

        foreach (var band in removed)
            _tick.Unsubscribe(band);

        if (rebuilt)
        {
            Log.Info($"dock bands rebuilt ({toRefresh.Length})");
            if (!force)
                RaiseItemsChanged();
        }
        else
        {
            foreach (var band in toRefresh)
                band.Refresh();
        }
    }

    private void CheckHolidays()
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await _holidays.EnsureCurrentAsync(_http, _time, _shutdown.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
#pragma warning disable CA1031 // タイマーの処理で拡張機能のプロセスを落とさない（spec §8）
            catch (Exception ex)
#pragma warning restore CA1031
            {
                Log.Error("holiday check failed", ex);
            }
        });
    }
}
