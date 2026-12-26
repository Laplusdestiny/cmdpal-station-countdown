namespace StationCountdown.Core.Model;

/// <summary>切り替えのバンドのルールが当てはまる曜日（#7）。祝日は休日として扱う。</summary>
[Flags]
public enum SwitchDays
{
    None = 0,
    Weekday = 1,
    Saturday = 2,
    Holiday = 4,
    All = Weekday | Saturday | Holiday,
}

/// <summary>
/// 切り替えのルール 1 つ。<see cref="From"/> から <see cref="To"/> の直前まで（JST）。
/// <see cref="From"/> が <see cref="To"/> より後なら日付をまたぎ、またいだ部分は始まった日の曜日で判定する。
/// </summary>
public sealed record SwitchRule(SwitchDays Days, TimeOnly From, TimeOnly To, string StationId);

/// <summary>
/// 時間帯で表示する駅・方面を切り替えるバンド（#7）。ルールを上から順に見て、最初に当てはまった駅を出す。
/// どれにも当てはまらなければ <see cref="Otherwise"/>（null なら「表示する駅なし」）。
/// </summary>
public sealed record SwitchBandConfig(string Id, string Name, IReadOnlyList<SwitchRule> Rules, string? Otherwise)
{
    public const string BandCommandIdPrefix = "com.laplusdestiny.stationcountdown.switch.";

    public string BandCommandId => BandCommandIdPrefix + Id;

    /// <summary>出しうる駅の ID（ルールの駅と <see cref="Otherwise"/>）。重複を除き、出てきた順。</summary>
    public IReadOnlyList<string> StationIds =>
        [.. Rules.Select(r => r.StationId).Append(Otherwise).OfType<string>().Distinct(StringComparer.Ordinal)];
}
