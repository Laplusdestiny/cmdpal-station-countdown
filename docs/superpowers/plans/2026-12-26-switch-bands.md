# 時間帯で駅・方面を切り替えるバンド（#7）実装計画

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `stations.yaml` の `switchBands` に書いたルール（曜日と時間帯）で、1 本のバンドが表示する駅・方面を切り替える。

**Architecture:** 設定の型・読み書き・ルールの判定・ラベルの見本は Core に置き、xUnit で確かめる。Extension は、判定した駅を今の駅のバンドと同じ計算（`StationContext.FormatBand`）で表示するバンドと発車一覧を足すだけにする。

**Tech Stack:** C# / .NET 10、YamlDotNet（RepresentationModel）、xUnit、PowerToys Command Palette SDK 0.12

**Spec:** `docs/superpowers/specs/2026-12-26-switch-bands-design.md`

## Global Constraints

- `days` の値は `weekday` / `saturday` / `holiday`。省略すると毎日。
- 時刻は `HH:MM`（00:00〜23:59）、JST。`from` から `to` の直前まで。`from` が `to` より後なら日付をまたぎ、またいだ部分は始まった日の曜日で判定する。
- 上書き（`dayTypeOverrides`）の `saturdayHoliday` は `saturday` と `holiday` の両方に当てはまる。
- 当てはまらず `otherwise` もないとき: Title `表示する駅なし`、Subtitle はバンドの `name`。発車一覧は `表示する駅なし` / `今の時間帯に当てはまる駅がありません。`
- バンドのコマンド ID: `com.laplusdestiny.stationcountdown.switch.{id}`。駅のバンドのあとに `switchBands` の順で並べる。
- 切り替えのバンドが使っている駅は、フォームから削除できない: `切り替えのバンド「{name}」で使っているので削除できません。先に stations.yaml の switchBands を直してください。`（複数なら `「通勤」「帰宅」` のように並べる）
- 書き戻しでは時刻をダブルクォートで書く。`days` が毎日なら書かない。`otherwise` がなければ書かない。
- dotnet は `PATH=$HOME/.dotnet:$PATH` で使う。Extension は Linux では `dotnet build src/StationCountdown.Extension -p:EnableWindowsTargeting=true -p:Platform=x64 -p:CsWinRTEnabled=false -p:CsWinRTGenerateProjection=false` で C# のコンパイルまで確かめる（`error CS` / `warning CS` / `warning CA` が 0）。

## Review Focus

1. 0:00〜2:59 の夜中 → 日付をまたぐ枠は前の日の曜日で判定する。時刻表の営業日（3 時の区切り）とは別。→ Task 2 のテスト。
2. 祝日の平日 → `weekday` の枠に当てはまらない。→ Task 2 のテスト。
3. フォームで駅を編集・追加して保存 → `switchBands` が消えずに残る。→ Task 1 の書き戻しのテスト。
4. 切り替えのバンドが使っている駅をフォームで削除 → 削除せず理由を出す（`stations.yaml` を壊さない）。→ Task 2 の `UsedBy` のテスト、Task 4（Windows で確認）。
5. 駅が切り替わる → ラベルの幅が変わらない（出しうる駅すべての見本の最大）。→ Task 3 のテスト。

---

### Task 1: 設定の型と読み書き（Core）

**Files:**
- Create: `src/StationCountdown.Core/Model/SwitchBandConfig.cs`
- Modify: `src/StationCountdown.Core/Model/StationsDocument.cs`、`src/StationCountdown.Core/Config/StationsFile.cs`、`src/StationCountdown.Core/Config/StationRules.cs`、`schemas/stations.schema.json`
- Test: `tests/StationCountdown.Core.Tests/StationsFileSwitchBandsTests.cs`

**Interfaces:**
- Produces:
  - `[Flags] public enum SwitchDays { None = 0, Weekday = 1, Saturday = 2, Holiday = 4, All = Weekday | Saturday | Holiday }`
  - `public sealed record SwitchRule(SwitchDays Days, TimeOnly From, TimeOnly To, string StationId)`
  - `public sealed record SwitchBandConfig(string Id, string Name, IReadOnlyList<SwitchRule> Rules, string? Otherwise)`
    - `public const string BandCommandIdPrefix = "com.laplusdestiny.stationcountdown.switch.";`
    - `public string BandCommandId => BandCommandIdPrefix + Id;`
    - `public IReadOnlyList<string> StationIds { get; }`: ルールの駅と `otherwise` を、重複を除いて出てきた順に。
  - `StationsDocument` に `public IReadOnlyList<SwitchBandConfig> SwitchBands { get; init; } = [];`（コンストラクタは変えない。フォームの `with` で引き継がれる）

- [ ] **Step 1: 失敗するテストを書く**（`StationsFileSwitchBandsTests`。YAML は `StationsFileTests.Valid` に `switchBands` を足したものを使う）
  - `Parse_switch_bands`: spec の例（`commute` / `通勤`、2 ルール、`otherwise: kakuu-kita`。駅は `kakuu-kita` と `kakuu-minami`）を読み、`Rules[0] == new SwitchRule(SwitchDays.Weekday, new(5, 0), new(11, 0), "kakuu-kita")`、`Otherwise == "kakuu-kita"`、`BandCommandId == "com.laplusdestiny.stationcountdown.switch.commute"`、`StationIds == ["kakuu-kita", "kakuu-minami"]`。
  - `Parse_days_omitted_means_every_day`: `days` なし → `SwitchDays.All`。`days: [saturday, holiday]` → `Saturday | Holiday`。
  - `Parse_errors`（Theory。1 か所だけ壊した YAML と、期待するメッセージの一部と行番号）:
    - ルールの駅がない → `rules の station（nowhere）が stations にありません`
    - `otherwise` の駅がない → `otherwise（nowhere）が stations にありません`
    - `days: [sunday]` → `days は weekday / saturday / holiday のいずれかにしてください: sunday`
    - `days: []` → `days が空です。省略すると毎日になります。`
    - `days: [weekday, weekday]` → `days に同じ値が複数あります: weekday`
    - `from: "25:00"`、`from: "5:0"` → `from は 05:00 の形（00:00〜23:59）で書いてください`
    - `from: "08:00"`、`to: "08:00"` → `from と to が同じ時刻です: 08:00`
    - `rules: []` → `rules が空です。`
    - 同じ `id` の切り替えのバンドが 2 つ → `switchBands の id が重複しています: commute`
    - ルールに知らないキー → 今の `RejectUnknownKeys` のメッセージ
  - `Serialize_round_trips_switch_bands`: `Parse(Serialize(doc))` で同じ `Id`・`Name`・`Rules`（`SequenceEqual`）・`Otherwise` に戻る。出力に `from: "05:00"` を含み、毎日のルールには `days` を含まない。
  - `Serialize_keeps_switch_bands_after_station_edit`: 読んだ文書に `WithStationReplaced`（名前だけ変えた駅）をしてから書き戻しても、`switchBands` が残る。
  - `Validate_reports_missing_station`: `doc with { SwitchBands = [...ない駅を指すルール...] }` → `Validate` が `rules の station（nowhere）が stations にありません` を返す。

- [ ] **Step 2: 失敗を確かめる**
  Run: `dotnet test --project tests/StationCountdown.Core.Tests --filter-class "*StationsFileSwitchBandsTests"`
  Expected: コンパイルエラー（`SwitchBandConfig` がない）

- [ ] **Step 3: 型と読み書きを実装する**
  - `StationsFile.Parse`: トップレベルのキーに `switchBands` を足す。`stations` のあとに読み、駅の参照は `stations` に書かれた `id`（その駅にほかの誤りがあっても）と照らす。ルールのキーは `days`・`from`・`to`・`station`、バンドのキーは `id`・`name`・`rules`・`otherwise`。`id` は `StationRules.CheckId`、`name` は `CheckNotBlank`。
  - 時刻・曜日・参照のチェックは `StationRules` に置き、`Validate`（行番号 0）と共有する。時刻は `^([01]\d|2[0-3]):[0-5]\d$`。
  - `Serialize`: `stations` のあと、`dayTypeOverrides` の前に `switchBands`。ルールはフロー形式（`{ days: [weekday], from: "05:00", to: "11:00", station: kakuu-kita }`）。
  - JSON Schema に `switchBands` を足す（`$defs` に `switchBand` と `switchRule`。時刻は `pattern`、`days` は `enum` の配列で `minItems: 1`・`uniqueItems: true`）。

- [ ] **Step 4: 通ることを確かめる**
  Run: `dotnet test --project tests/StationCountdown.Core.Tests`
  Expected: すべて成功

- [ ] **Step 5: コミット** `feat(core): read and write switchBands in stations.yaml (#7)`

### Task 2: ルールの判定（Core）

**Files:**
- Create: `src/StationCountdown.Core/Switching/SwitchBandResolver.cs`
- Test: `tests/StationCountdown.Core.Tests/SwitchBandResolverTests.cs`

**Interfaces:**
- Consumes: Task 1 の `SwitchBandConfig`、`SwitchRule`、`SwitchDays`、`StationsDocument.SwitchBands`
- Produces: `public static class SwitchBandResolver`
  - `public static SwitchDays DaysOf(DateOnly date, IReadOnlyList<DayTypeOverride> overrides, HolidayCalendar holidays)`
  - `public static string? ActiveStationId(SwitchBandConfig band, DateTimeOffset now, IReadOnlyList<DayTypeOverride> overrides, HolidayCalendar holidays)`: 上から順に見て最初に当てはまったルールの駅。なければ `Otherwise`。
  - `public static IReadOnlyList<string> UsedBy(StationsDocument doc, string stationId)`: その駅を使っている切り替えのバンドの `Name`（`switchBands` の順）。

- [ ] **Step 1: 失敗するテストを書く**（祝日は `ServiceDayResolverTests.Holidays2026`（11/3・11/23）。時刻は `new DateTimeOffset(..., TimeSpan.FromHours(9))`。バンドは spec の例: 平日 05:00〜11:00 → `home`、平日 16:00〜23:30 → `office`、`otherwise: home`）
  - `Weekday_morning_picks_first_rule`: 2026-11-04（水）07:00 → `home`
  - `Weekday_evening_picks_second_rule`: 2026-11-04 17:00 → `office`
  - `To_is_exclusive`: 2026-11-04 11:00 → `otherwise`（`home`）、10:59 → `home`。`otherwise` を `null` にしたバンドで 11:00 → `null`
  - `First_match_wins_when_rules_overlap`: 2 つのルールがどちらも当てはまる時刻 → 上のルールの駅
  - `Saturday_does_not_match_weekday_rule`: 2026-11-07（土）17:00、`otherwise: null` → `null`
  - `Holiday_on_weekday_does_not_match_weekday_rule`: 2026-11-03（火・祝）17:00、`otherwise: null` → `null`
  - `Overnight_rule_belongs_to_the_day_it_starts`: 平日 22:00〜02:00 → 2026-11-06（金）23:00 は当てはまる、11-07（土）01:00 は当てはまる（金曜の枠）、11-07 23:00 は当てはまらない、11-09（月）01:00 は当てはまらない（日曜の枠）
  - `Override_saturday_holiday_matches_both`: 2026-12-31（木）を `saturdayHoliday` に上書き → `DaysOf == Saturday | Holiday`。`days: [weekday]` のルールに当てはまらず、`[saturday]` と `[holiday]` には当てはまる
  - `Sunday_is_holiday`: 2026-11-08 → `DaysOf == SwitchDays.Holiday`
  - `Utc_input_is_judged_in_jst`: 2026-11-03T22:00Z（JST 11-04 07:00）→ `home`
  - `UsedBy_lists_band_names`: 2 つの切り替えのバンドのうち、片方だけが `office` を使う → `["通勤"]`。使っていない駅 → 空

- [ ] **Step 2: 失敗を確かめる**
  Run: `dotnet test --project tests/StationCountdown.Core.Tests --filter-class "*SwitchBandResolverTests"`
  Expected: コンパイルエラー（`SwitchBandResolver` がない）

- [ ] **Step 3: 実装する**
  - `DaysOf`: 上書きがあればそれ（`Weekday` → `Weekday`、`Saturday` → `Saturday`、`Holiday` → `Holiday`、`SaturdayHoliday` → `Saturday | Holiday`）。なければ日曜・祝日 → `Holiday`、土曜 → `Saturday`、ほか → `Weekday`。
  - ルールの判定（`now` を JST にして、日付 `d` と時刻 `t`）:
    ```
    From < To: (DaysOf(d) & Days) != 0 && From <= t && t < To
    From > To: (t >= From && (DaysOf(d) & Days) != 0) || (t < To && (DaysOf(d - 1) & Days) != 0)
    ```

- [ ] **Step 4: 通ることを確かめる**
  Run: `dotnet test --project tests/StationCountdown.Core.Tests`
  Expected: すべて成功

- [ ] **Step 5: コミット** `feat(core): resolve which station a switch band shows (#7)`

### Task 3: 表示とラベルの見本（Core）

**Files:**
- Modify: `src/StationCountdown.Core/Countdown/CountdownFormatter.cs`、`src/StationCountdown.Core/Countdown/DockLabelSamples.cs`
- Test: `tests/StationCountdown.Core.Tests/DockLabelSamplesTests.cs`、`tests/StationCountdown.Core.Tests/CountdownFormatterTests.cs`

**Interfaces:**
- Consumes: Task 1 の `SwitchBandConfig`
- Produces:
  - `public static BandText CountdownFormatter.NoActiveStation(SwitchBandConfig band)` → `new BandText("表示する駅なし", band.Name)`
  - `public static BandText DockLabelSamples.LongestOf(IEnumerable<BandText> samples)`: Title と Subtitle を別々に、`EstimateWidth` が一番大きいものを選ぶ（同じ幅なら先のもの）。空なら `new BandText("", "")`

- [ ] **Step 1: 失敗するテストを書く**
  - `NoActiveStation_shows_band_name`: `name: 通勤` → `("表示する駅なし", "通勤")`
  - `LongestOf_picks_title_and_subtitle_separately`: `[("あと3分 12:30発", "北駅 北方面"), ("表示する駅なし", "とても長い駅名 南方面")]` → Title は 1 つ目、Subtitle は 2 つ目
  - `LongestOf_keeps_first_on_tie`: 同じ幅の 2 つ → 1 つ目

- [ ] **Step 2: 失敗を確かめる**
  Run: `dotnet test --project tests/StationCountdown.Core.Tests`
  Expected: コンパイルエラー（`NoActiveStation` / `LongestOf` がない）

- [ ] **Step 3: 実装する**（`Longest` の中の今の `Widest` を `LongestOf` からも使う）

- [ ] **Step 4: 通ることを確かめる**
  Run: `dotnet test --project tests/StationCountdown.Core.Tests`
  Expected: すべて成功

- [ ] **Step 5: コミット** `feat(core): label text and width samples for switch bands (#7)`

### Task 4: 切り替えのバンドと発車一覧（Extension）、ドキュメント

**Files:**
- Create: `src/StationCountdown.Extension/Dock/SwitchBand.cs`
- Modify: `src/StationCountdown.Extension/Dock/DepartureBand.cs`、`src/StationCountdown.Extension/Pages/StationDeparturesPage.cs`、`src/StationCountdown.Extension/Pages/StationCommands.cs`、`src/StationCountdown.Extension/Services/StationContext.cs`、`src/StationCountdown.Extension/Services/StationStore.cs`、`src/StationCountdown.Extension/StationCountdownCommandsProvider.cs`、`README.md`、`docs/superpowers/specs/2026-11-09-station-countdown-design.md`

**Interfaces:**
- Consumes: Task 2 の `SwitchBandResolver.ActiveStationId` / `UsedBy`、Task 3 の `CountdownFormatter.NoActiveStation` / `DockLabelSamples.LongestOf`
- Produces:
  - `internal interface IDockBand { void Refresh(); }`（`DepartureBand` と `SwitchBand` が実装する。`RebuildBands` が両方を同じに扱う）
  - `StationStore.FindSwitchBand(string id) -> SwitchBandConfig?`
  - `StationContext.ActiveStation(SwitchBandConfig band, StationStore store, HolidayService holidays, DateTimeOffset now) -> StationConfig?`
  - `StationDeparturesPage`: 表示する駅を `Func<StationConfig?>` で受け取る形にし、`StationDeparturesPage.ForSwitchBand(string switchBandId, StationStore store, HolidayService holidays, TimeProvider time)` を足す（ID は `{BandCommandId}.departures`、駅がなければ `表示する駅なし` / `今の時間帯に当てはまる駅がありません。`）。今の駅のコンストラクタの動きは変えない。

- [ ] **Step 1: `SwitchBand` を作る**
  - コマンドは `StationDeparturesPage.ForSwitchBand`。`Refresh()` で、駅があれば `StationContext.FormatBand`、なければ `NoActiveStation`。Title・Subtitle は変わったときだけ設定する（`DepartureBand` と同じ）。
  - 右クリックのメニュー: 出している駅が変わったときだけ `MoreCommands` を `StationActions.ForBand(駅)` に入れ替える（駅がなければ空）。
  - ラベルの幅: `LongestOf`（`StationIds` の各駅の `StationContext.LabelSamples` と `NoActiveStation`）を、`DepartureBand.UpdateLabelWidth` と同じ属性に書く（共通の処理にまとめる）。
- [ ] **Step 2: `RebuildBands` に足す**: キーに `switch\t{id}\t{name}` を加え、駅のバンドのあとに `OnLoadBandItem([band], band.BandCommandId, name, ...)` を並べる。`_bandItems` は `IDockBand[]` にする。
- [ ] **Step 3: 削除を止める**: `DeleteStationCommand.Invoke` の最初で `SwitchBandResolver.UsedBy` が空でなければ、確認を出さずに Global Constraints のメッセージをトーストで出す。
- [ ] **Step 4: ドキュメント**: README の `stations.yaml` の例に spec の `switchBands` を足し（コメントで `days`・時刻・`otherwise` を説明）、元の設計書の §4.2（設定）と §6.1（バンド）に切り替えのバンドを追記する。
- [ ] **Step 5: コンパイルを確かめる**
  Run: Global Constraints の Linux 向けの `dotnet build`（Release ではなく既定の構成）、`-p:IncludeImporters=false` を付けたものも
  Expected: `error CS` / `warning CS` / `warning CA` が 0
- [ ] **Step 6: テストを流す**
  Run: `dotnet test --project tests/StationCountdown.Core.Tests` と `dotnet test --project tests/StationCountdown.Importers.Tests`
  Expected: すべて成功
- [ ] **Step 7: コミット** `feat(extension): add dock bands that switch stations by time (#7)`

PR の Windows での確認項目:
- 時間帯に合わせてバンドの駅が切り替わる（境目の時刻の次の分で）
- クリックで、そのとき出している駅の発車一覧が開く
- 右クリックのメニューが、出している駅のものに切り替わる
- 駅が切り替わってもラベルの幅が変わらない
- 切り替えのバンドが使っている駅を削除しようとすると、理由が出て削除されない
