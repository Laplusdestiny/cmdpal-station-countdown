# cmdpal-station-countdown

PowerToys Command Palette の **Dock** に、登録した駅・方面ごとに「**家を出るまであと何分か**」を常に表示する拡張機能です。
徒歩の時間を差し引き、間に合わない電車は Dock に出しません。

```
急行 宝塚 あと3分
12:34発 ／ 次 12:40 普通
```

- 設計書: [`docs/superpowers/specs/2026-11-09-station-countdown-design.md`](docs/superpowers/specs/2026-11-09-station-countdown-design.md)
- 将来の機能: [Issues（`future` ラベル）](https://github.com/Laplusdestiny/cmdpal-station-countdown/issues?q=label%3Afuture)

## インストール

必要なもの: Windows 10 2004（19041）以降（x64 / ARM64）、PowerToys 0.98 以降（Command Palette の Dock を有効にする）。

1. [Releases](https://github.com/Laplusdestiny/cmdpal-station-countdown/releases) から `StationCountdown-<バージョン>.zip` をダウンロードし、すべて展開する
2. `install.cmd` をダブルクリックする
   - 初回だけ、署名の証明書（`CN=Laplusdestiny`、自己署名）を「信頼されたユーザー」に登録するため、管理者の確認が表示されます
3. Command Palette で `Reload`（拡張機能の再読み込み）を実行する

更新も同じ手順です。アンインストールは `uninstall.cmd` です（設定と時刻表は残ります）。配布の仕組みと手順は [`docs/release.md`](docs/release.md) にあります。

## 使い方

### 駅を追加する

Command Palette で「駅カウントダウン」を開き、末尾のコマンドから追加します。

| コマンド | 時刻表の取得元 |
| --- | --- |
| ＋ 阪急の駅を追加 | 阪急公式サイトの駅ページの URL（例: `https://www.hankyu.co.jp/station/okamachi.html`）を入れると、路線・方面を選べます。保存すると、この PC 上で時刻表を取得します（以降は 7 日ごとに自動で再取得） |
| ＋ ファイルで駅を追加 | 自分で用意した時刻表の YAML ファイルを使います。保存すると、書き方の例を置いたフォルダが開きます |
| AI 用のプロンプトをコピー | 時刻表ファイルを AI で作るためのプロンプトを、クリップボードに写します（下の「AI で時刻表を作る」） |

追加した駅は、Dock の編集モードでバンドとしてピン留めできます。バンドをクリックすると、その駅の発車一覧が開きます。
バンドの幅は、駅ごとにその駅で出うる一番長い表示（例「通勤特急 大阪梅田 あと999分」）に合わせて固定します。行先が長くても省略されず、分が変わっても幅は揺れません（PowerToys 0.102 以降。それより前の版では、長い表示は末尾から「…」で省略されます）。
右クリックで「時刻表を再取得」（阪急の駅）・「駅を編集」・「時刻表の要約」・「設定フォルダを開く」ができます。
「駅を編集」では、表示する種別を選べます（時刻表を取得したあとに、時刻表に出てくる種別から選びます。何も選ばないとすべて表示）。降りる駅に止まらない種別を出さないときに使います。

### AI で時刻表を作る

阪急以外の駅は、PDF やウェブページの時刻表を AI（チャットの AI や、Claude Code などのエージェント）に渡して、時刻表ファイルを作れます。

> **注意:** 時刻表の著作権は、鉄道事業者などにあります。取得元によっては、時刻表の複製・変換や、AI のサービスへの送信を、規約で禁じています。使う前に、取得元の規約を確認してください。時刻表を AI に渡すかどうかは、利用者の判断です。この拡張機能が、時刻表を AI のサービスへ送ることはありません。

1. 「＋ ファイルで駅を追加」で駅を追加する
2. プロンプトをコピーする。「駅カウントダウン」の末尾の「AI 用のプロンプトをコピー」は駅を指定しない版で、駅の ID は AI が確認します。駅一覧で駅を右クリックして「AI 用のプロンプトをコピー」を選ぶと、その駅の ID・名前・方面が入った版が写ります
3. AI にプロンプトを貼り、時刻表（PDF、ウェブページのスクリーンショットか本文）を渡す。日付を選んで表示する時刻表では、平日と日曜・祝日の日付の画面を 1 つずつ渡し、どの日付かを書き添える
4. 出てきた YAML を `timetables\{ID}.yaml` に保存する
5. AI が出した「時間帯ごとの本数」の表を、元の時刻表と見比べる。駅を右クリックして「時刻表の要約」を開くと、読み込んだ時刻表の本数も確かめられます

誤りが疑われる行（0〜2 時台の時刻、並び順の崩れ、同じ行の重複）があると、「駅カウントダウン」の先頭に「時刻表の警告」が出ます（読み込みは止まりません）。

- 拡張機能を入れていなくても、[`docs/ai-timetable-prompt.md`](docs/ai-timetable-prompt.md)（駅を指定しない版）をそのまま AI に渡して使えます
- コマンドを実行できる AI エージェントには、このリポジトリで `dotnet run --project tools/TimetableCheck -- check <ファイル>` を実行させると、エラーと警告がなくなるまで自分で直させられます（終了コード: 0 = 問題なし、1 = エラー、2 = 警告だけ）

### 設定ファイル

設定と時刻表は `%LOCALAPPDATA%\StationCountdown\` にあり、エディタで直接編集できます（保存すると数秒で反映されます）。
`schemas\` の JSON Schema を使うと、VS Code（YAML 拡張機能）で補完とチェックが効きます。
`stations.yaml` に書けるキーの一覧と決まりは [`docs/stations-yaml.md`](docs/stations-yaml.md) にまとめています。

`stations.yaml` の例（駅名・URL は架空のものです）:

```yaml
# yaml-language-server: $schema=./schemas/stations.schema.json
schemaVersion: 1
settings:
  refreshIntervalDays: 7     # 時刻表を自動で再取得する間隔（日、1〜30）
  departuresListLimit: 30    # 発車一覧の最大件数（5〜100）
stations:
  - id: kakuu-kita           # 半角英小文字・数字と -。64 文字以内
    name: 架空北
    directionLabel: 北方面
    walkMinutes: 8           # 家から駅までの徒歩の分数（0〜120）
    trainTypes: [普通, 準急]   # 書いた種別だけ表示する（省略するとすべて表示）
    source:
      type: hankyu
      stationPageUrl: https://www.hankyu.co.jp/station/kakuu.html
      line: 架空線             # 駅ページの表記と同じにする
      direction: 北方面
  - id: kakuu-minami
    name: 架空南
    directionLabel: 南方面
    walkMinutes: 10
    source:
      type: file             # timetables/kakuu-minami.yaml を読む
switchBands:                 # 時間帯で駅・方面を切り替えるバンド（省略可）。駅ごとのバンドのあとに並ぶ
  - id: commute              # 駅の id と同じ形
    name: 通勤               # どれにも当てはまらず otherwise もないときに出る名前
    rules:                   # 上から順に見て、最初に当てはまった駅を出す
      - { days: [weekday], from: "05:00", to: "11:00", station: kakuu-kita }
      - { days: [weekday], from: "16:00", to: "23:30", station: kakuu-minami }
    otherwise: kakuu-kita    # どれにも当てはまらないとき（省略すると「表示する駅なし」）
dayTypeOverrides:            # 特定の日のダイヤを上書きする（年末年始など）
  - { date: 2026-12-31, dayType: saturdayHoliday }
```

時刻表 `timetables\{id}.yaml` の例（架空のデータです）:

```yaml
# yaml-language-server: $schema=../schemas/timetable.schema.json
schemaVersion: 1
stationId: kakuu-minami
services:
  weekday:                   # weekday / saturday / holiday / saturdayHoliday
    - 05:00 普通 架空台        # 1 本を 1 行で「HH:MM 種別 行先」（半角スペース区切り）
    - 05:20 急行 架空台
    - 24:10 普通 架空町        # 0 時台以降は 24 時以降で書く（29:59 まで）
  saturdayHoliday:
    - 05:30 普通 架空台
```

- 営業日の区切りは 3:00 です。ダイヤの種別は、上書き → 日曜・祝日 → 土曜 → 平日の順に決まります
- 切り替えのバンド（`switchBands`）: `days` は `weekday`（平日）・`saturday`（土曜）・`holiday`（日曜・祝日）で、省略すると毎日です。時刻は日本時間で、`from` から `to` の直前までです。`from` が `to` より後なら日付をまたぎ（例 `"22:00"`〜`"02:00"`）、0 時を過ぎた部分は始まった日の曜日で判定します。切り替えのバンドで使っている駅は、フォームから削除できません
- `stations.yaml` に誤りがあっても、最後に正しく読めた設定で動き続け、「駅カウントダウン」の先頭に行番号付きでエラーを出します
- フォームで保存すると、`stations.yaml` 内のコメントは消えます（直前の内容は `stations.yaml.bak` に残ります）

## ビルドと配置

| 対象 | 方法 |
| --- | --- |
| Core / Importers のテスト（Windows・Linux） | `dotnet test --project tests/StationCountdown.Core.Tests`（Importers も同様）。.NET 10 SDK が必要 |
| 時刻表ファイルの検証（Windows・Linux） | `dotnet run --project tools/TimetableCheck -- check <ファイル>`。`-- prompt --out docs/ai-timetable-prompt.md` で、AI 用のプロンプトの写しを作り直す（`AiTimetablePrompt.cs` を変えたとき。テストで食い違いを検出します） |
| GitHub Codespaces / Dev Container | [`.devcontainer/devcontainer.json`](.devcontainer/devcontainer.json) で開くと .NET 10 SDK 入りの Linux 環境になり、上の 2 つ（テスト・時刻表の検証）ができる。拡張機能は Windows 専用なのでビルドできない（C# Dev Kit は拡張機能を除いた `StationCountdown.CrossPlatform.slnf` を読み込む） |
| 拡張機能（Windows） | VS Code のタスク「Extension: ビルドして Command Palette に登録」、または `tools\windows\Build-Extension.ps1 -Register`。Visual Studio と Windows SDK は不要で、.NET 10 SDK と Windows の開発者モードが必要 |
| 拡張機能（WSL から） | `bash tools/windows/build-from-wsl.sh -Register`（Windows のローカルフォルダーに写してから上の ps1 を実行する） |
| 拡張機能（Visual Studio） | `StationCountdown.sln` を開き、`x64` で `StationCountdown.Extension` を「配置」 |
| 配布用の zip（Windows） | `tools\windows\New-ReleasePackage.ps1`。通常は GitHub で `v1.2.3` のタグの Release を公開すると GitHub Actions が作って添付する（[`docs/release.md`](docs/release.md)） |

配置したあと、Command Palette で `Reload` を実行すると読み込まれます。詳しい手順と実機での確認項目は [`docs/verification/2026-11-10-dock-prototype-gate.md`](docs/verification/2026-11-10-dock-prototype-gate.md) にあります。

`-p:IncludeImporters=false` を付けてビルドすると、阪急のインポーターを含めない版になります（一般公開に向けた切り替え。阪急の駅は「時刻表未取得」と表示します）。

## 既知の制限

- 長時間の放置・画面ロック・スリープからの復帰のあとも更新が続くか（設計書 §10 の V1〜V3）と、ピン留めを外すと更新が止まるか（V6）は、まだ実機で確認できていません。止まる場合は、PowerToys の既知の問題（[PowerToys#50367](https://github.com/microsoft/PowerToys/issues/50367)）の影響が考えられます
- リアルタイムの遅延情報・運行情報には対応していません（#5）
- 阪急の駅ページには、過去のダイヤ改正版の表示が残っていることがあります。拡張機能は現行ダイヤだけを使います

## データの取り扱い

- **時刻表**: 時刻表の著作権は各事業者に帰属します。取得したデータは私的利用の範囲でお使いください。このリポジトリには鉄道事業者の時刻表データを含めません（テストのデータはすべて架空のものです）。阪急の時刻表は、利用者の PC 上で取得して `%LOCALAPPDATA%\StationCountdown\timetables\` に保存するだけで、ほかへは送りません
- **祝日**: 出典：内閣府『国民の祝日について』（公共データ利用規約 第1.0版）。`src/StationCountdown.Extension/Assets/syukujitsu.csv` に同梱し、足りなくなったら内閣府のサイトから取得します

## ライセンス

[MIT](LICENSE)

一部のコードは [Microsoft PowerToys](https://github.com/microsoft/PowerToys)（MIT License）をもとにしています。

- `src/StationCountdown.Extension/`（Command Palette 拡張機能のテンプレート `src/modules/cmdpal/ExtensionTemplate`）
- `src/StationCountdown.Extension/Dock/OnLoadBandPage.cs`・`OnLoadBandItem.cs`（TimeDate 拡張の `OnLoadDynamicListPage` / `OnLoadDockBandItem`）
- `src/StationCountdown.Extension/Dock/SafeEvents.cs`（Toolkit の `EventHelpers`）

```
Copyright (c) Microsoft Corporation
The MIT License (MIT)
```
