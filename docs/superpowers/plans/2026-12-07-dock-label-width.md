# Dock のバンドの幅の固定（#18）Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 駅ごとに、出うる一番長い表示に合わせて Dock のラベル幅を固定する。

**Architecture:** Core の `DockLabelSamples` が Title・Subtitle の見本の文字列を選び、Extension の `DepartureBand` が拡張属性 `Microsoft.CommandPalette.Dock.TitleWidth` / `SubtitleWidth` に `"text:" + 見本` を書いて `DockLabelWidth` を通知する。

**Tech Stack:** C# / .NET 10、xUnit v3、Command Palette SDK 0.12

**Spec:** `docs/superpowers/specs/2026-12-07-dock-label-width-design.md`

## Global Constraints

- 属性のキー: `Microsoft.CommandPalette.Dock.TitleWidth`、`Microsoft.CommandPalette.Dock.SubtitleWidth`。値は `"text:" + 見本`。通知するプロパティ名は `DockLabelWidth`。
- 見かけの幅: 全角（U+1100–U+115F、U+2E80–U+A4CF、U+AC00–U+D7A3、U+F900–U+FAFF、U+FE30–U+FE4F、U+FF00–U+FF60、U+FFE0–U+FFE6）＝ 2、それ以外 ＝ 1。同じ幅なら先に作った候補。
- 残り分数の見本は `999`。
- テスト: `dotnet test --project tests/StationCountdown.Core.Tests`（`PATH=$HOME/.dotnet:$PATH`）。Extension は Linux で C# のコンパイルだけ確認する（`dotnet build src/StationCountdown.Extension -p:EnableWindowsTargeting=true -p:Platform=x64 -p:CsWinRTEnabled=false -p:CsWinRTGenerateProjection=false` で `error CS` / `warning CS` が 0）。

## Review Focus

1. 行先が長い電車が一部の時間帯だけにある → その駅の幅はその電車に合わせる。→ Task 1 のテスト。
2. 表示する種別で絞り込んでいる → 絞り込みで出ない電車は幅に入れない。`表示する種別の電車なし` は候補に入る。→ Task 1 のテスト。
3. 時刻表がない駅 → `時刻表未取得` と駅名・方面で幅を決める。→ Task 1 のテスト。
4. 取得に失敗している → Subtitle の見本に ` ／ 取得失敗` が付く。→ Task 1 のテスト。
5. 毎分の更新 → 見本が変わらなければ属性を書かず、通知もしない。→ Task 2（Windows で確認）。

---

### Task 1: 見本の文字列（Core）

**Files:**
- Create: `src/StationCountdown.Core/Countdown/DockLabelSamples.cs`
- Modify: `src/StationCountdown.Core/Countdown/NextDepartureCalculator.cs`（`Filter` を `internal` にする）
- Test: `tests/StationCountdown.Core.Tests/DockLabelSamplesTests.cs`

**Interfaces:**
- Produces: `public static class DockLabelSamples`
  - `public static BandText Longest(StationConfig station, Timetable? timetable, bool fetchFailed)`
  - `public static int EstimateWidth(string text)`

- [ ] **Step 1: 失敗するテストを書く**
  - `EstimateWidth` の Theory: `""`→0、`"abc"`→3、`"あと3分"`→7、`"大阪梅田"`→8、`"12:34発 ／ 次"`→12（`／` は全角）。
  - `Longest_title_uses_longest_destination`: weekday `05:00 普通 A` `06:00 通勤特急 大阪梅田` → Title `通勤特急 大阪梅田 あと999分`。
  - `Longest_subtitle_considers_first_train`: 同じ時刻表 → Subtitle `始発 6:00 通勤特急 大阪梅田`。
  - `Longest_respects_train_type_filter`: 同じ時刻表、`TrainTypes = ["普通"]` → Title `表示する種別の電車なし`（候補に `通勤特急` が入らない）。`TrainTypes = []` なら `NoMatchingTrains` の文言は候補にならない（Title が `通勤特急 大阪梅田 あと999分`）。
  - `Longest_without_timetable`: Title `時刻表未取得`、Subtitle `{name} {directionLabel}`。
  - `Longest_with_fetch_failed_marks_subtitle`: Subtitle が ` ／ 取得失敗` で終わる。
- [ ] **Step 2: 失敗を確認する**（コンパイルエラー → スタブで振る舞いの失敗）
- [ ] **Step 3: 実装する**
- [ ] **Step 4: 通ることを確認する**（全テスト）
- [ ] **Step 5: コミット** `feat(core): pick the longest band text as the dock label width sample (#18)`

### Task 2: Dock に幅を伝える（Extension）とドキュメント

**Files:**
- Modify: `src/StationCountdown.Extension/Dock/DepartureBand.cs`
- Modify: `src/StationCountdown.Extension/Services/StationContext.cs`（`LabelSamples(StationConfig, StationStore)`）
- Modify: `README.md`（既知の制限・使い方に一文）、元の設計書 §6.1

- [ ] **Step 1: `StationContext.LabelSamples` を足す**（`Create` と同じ時刻表の取り方、`store.IsFetchFailed`）
- [ ] **Step 2: `DepartureBand.Refresh` で、見本が前回と違うときだけ `GetProperties()` に 2 つのキーを書き、`OnPropertyChanged("DockLabelWidth")` を呼ぶ**
- [ ] **Step 3: ドキュメントを更新する**（README: バンドの幅は駅ごとに一番長い表示に合わせて固定、PowerToys 0.102 以降。設計書 §6.1 に同じ内容）
- [ ] **Step 4: Core のテストと Extension のコンパイルを確認する**
- [ ] **Step 5: コミット** `feat(extension): fix each dock band's label width to its longest text (#18)`

**Windows での確認項目:** 長い行先の駅でラベルが省略されない／分が変わっても幅が変わらない／PowerToys 0.101 以前では今と同じ表示
