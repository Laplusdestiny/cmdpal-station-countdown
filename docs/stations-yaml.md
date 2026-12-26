# `stations.yaml` の書き方

駅カウントダウンの設定ファイル `stations.yaml` に書けるキーの一覧です。どのキーに何を書けるか、省略するとどうなるか、どう動くかをまとめています。

- 場所: `%LOCALAPPDATA%\StationCountdown\stations.yaml`
- 文字コード: UTF-8
- 反映: 保存すると数秒で読み直します。拡張機能の再読み込みは要りません（新しいバンドを Dock に置くときだけ、Dock の編集が要ります。[Dock のバンド](#dock-のバンド)）
- 誤りがあるとき: ファイル全体を読み込まず、最後に正しく読めた設定のまま動きます。「駅カウントダウン」の一覧の先頭に、行番号付きでエラーが出ます
- 補完とチェック: 先頭の 1 行目（`# yaml-language-server: $schema=./schemas/stations.schema.json`）を残しておくと、VS Code（YAML 拡張機能）でキーの補完と誤りの表示が効きます

時刻表のファイル（`timetables\{id}.yaml`）の書き方は [README の時刻表の例](../README.md#設定ファイル) と [`ai-timetable-prompt.md`](ai-timetable-prompt.md) を見てください。

## 全体の例

```yaml
# yaml-language-server: $schema=./schemas/stations.schema.json
schemaVersion: 1
settings:
  refreshIntervalDays: 7
  departuresListLimit: 30
stations:
  - id: okamachi-umeda
    name: 岡町
    directionLabel: 大阪梅田方面
    walkMinutes: 15
    trainTypes: [普通, 準急]
    source:
      type: hankyu
      stationPageUrl: https://www.hankyu.co.jp/station/okamachi.html
      line: 宝塚線
      direction: 大阪梅田方面
  - id: umeda-takarazuka
    name: 大阪梅田
    directionLabel: 宝塚方面
    walkMinutes: 5
    source:
      type: hankyu
      stationPageUrl: https://www.hankyu.co.jp/station/umeda.html
      line: 宝塚線
      direction: 宝塚方面
switchBands:
  - id: commute
    name: 通勤
    rules:
      - { days: [weekday], from: "06:00", to: "11:00", station: okamachi-umeda }
      - { days: [weekday], from: "17:00", to: "23:00", station: umeda-takarazuka }
    otherwise: okamachi-umeda
dayTypeOverrides:
  - { date: 2026-12-31, dayType: saturdayHoliday }
```

## 最上位のキー

| キー | 型 | 必須 | 説明 |
| --- | --- | --- | --- |
| `schemaVersion` | 整数 | ○ | `1` だけ |
| `settings` | [settings](#settings) | | 全体の設定。省略すると既定値 |
| `stations` | [station](#stations) のリスト | | 駅と方面。省略すると駅なし |
| `switchBands` | [switchBand](#switchbands) のリスト | | 時間帯で駅を切り替えるバンド |
| `dayTypeOverrides` | [dayTypeOverride](#daytypeoverrides) のリスト | | 特定の日のダイヤを上書きする |

ここにないキーを書くと「不明なキーです」のエラーになります（どの階層でも同じです）。キーの大文字・小文字は区別します。

## `settings`

| キー | 型 | 既定 | 範囲 | 説明 |
| --- | --- | --- | --- | --- |
| `refreshIntervalDays` | 整数 | `7` | 1〜30 | 時刻表を自動で取り直す間隔（日）。`hankyu` 型の駅だけに効きます |
| `departuresListLimit` | 整数 | `30` | 5〜100 | バンドをクリックして開く発車一覧の最大件数。今日の電車で足りなければ、翌日の始発から続けて並べます |

## `stations`

駅と方面の組み合わせ 1 つが 1 要素です。1 要素ごとに Dock のバンドが 1 つできます。同じ駅でも方面が違えば別の要素にします。

| キー | 型 | 必須 | 範囲・形 | 説明 |
| --- | --- | --- | --- | --- |
| `id` | 文字列 | ○ | 半角英小文字・数字と、間に挟む `-`（`^[a-z0-9]+(-[a-z0-9]+)*$`）。64 文字以内。`stations` の中で重複不可 | 駅を見分ける名前。時刻表のファイル名（`timetables\{id}.yaml`）にもなります |
| `name` | 文字列 | ○ | 空は不可 | 駅名。バンドの名前や一覧に出ます |
| `directionLabel` | 文字列 | ○ | 空は不可 | 方面の表示名（例 `大阪梅田方面`） |
| `walkMinutes` | 整数 | ○ | 0〜120 | 家から駅までの徒歩の分数。発車時刻からこれを引いた時刻を「家を出る時刻」として数えます |
| `trainTypes` | 文字列のリスト | | 要素は空・空白（全角を含む）・カンマを含めない。重複不可 | 表示する種別。書いた種別の電車だけを出します（時刻表の種別と完全一致）。省略するか `[]` ならすべて出します |
| `source` | [source](#source) | ○ | | 時刻表をどこから得るか |

注意:

- `id` を変えると、別の駅として扱われます。Dock に置いたバンドは外れるので、置き直してください。時刻表も `timetables\{新しい id}.yaml` を読むようになります
- `trainTypes` に書いた種別の電車が今日のダイヤに 1 本もないと、バンドは `表示する種別の電車なし` になります

### `source`

`type` によって書けるキーが変わります。

**`type: hankyu`**（阪急公式サイトから時刻表を取得する）

| キー | 型 | 必須 | 説明 |
| --- | --- | --- | --- |
| `type` | 文字列 | ○ | `hankyu` |
| `stationPageUrl` | 文字列 | ○ | 駅ページの URL。`https://www.hankyu.co.jp/` で始まること |
| `line` | 文字列 | ○ | 路線名。駅ページの表記と同じにします（例 `宝塚線`） |
| `direction` | 文字列 | ○ | 方面。駅ページの表記と同じにします（例 `大阪梅田方面`） |

**`type: file`**（自分で用意した時刻表を使う）

| キー | 型 | 必須 | 説明 |
| --- | --- | --- | --- |
| `type` | 文字列 | ○ | `file`。時刻表は `timetables\{id}.yaml` を読みます。ほかのキーは書けません |

## `switchBands`

時間帯や曜日によって、出す駅を切り替えるバンドです（例: 朝は行きの駅、夜は帰りの駅）。1 要素ごとに Dock のバンドが 1 つできます。駅ごとのバンドとは別のバンドなので、Dock に置くと駅ごとのバンドと並べて使えます。

| キー | 型 | 必須 | 範囲・形 | 説明 |
| --- | --- | --- | --- | --- |
| `id` | 文字列 | ○ | 駅の `id` と同じ形。`switchBands` の中で重複不可（駅の `id` と同じでもよい） | バンドを見分ける名前 |
| `name` | 文字列 | ○ | 空は不可 | バンドの名前。Dock の編集画面の一覧に出ます |
| `rules` | [rule](#rules) のリスト | ○ | 1 つ以上 | どの時間帯にどの駅を出すか |
| `otherwise` | 文字列 | | `stations` にある `id` | どのルールにも当てはまらないときに出す駅。省略すると `表示する駅なし` と出ます |

### `rules`

| キー | 型 | 必須 | 範囲・形 | 説明 |
| --- | --- | --- | --- | --- |
| `days` | 文字列のリスト | | `weekday` / `saturday` / `holiday`。空・重複は不可 | 当てはめる曜日。省略すると毎日 |
| `from` | 文字列 | ○ | `HH:MM`（`00:00`〜`23:59`） | 始まりの時刻（この時刻を含む） |
| `to` | 文字列 | ○ | `HH:MM`（`00:00`〜`23:59`）。`from` と同じ時刻は不可 | 終わりの時刻（この時刻は含まない） |
| `station` | 文字列 | ○ | `stations` にある `id` | この時間帯に出す駅 |

決まり:

- ルールは上から順に見て、最初に当てはまったものを使います。時間帯が重なっていてもエラーにはなりません
- 時刻は日本時間です。`from` から `to` の直前までが対象です（`"06:00"`〜`"20:36"` なら 20:35 までで、20:36 からは次のルール）
- `from` が `to` より後なら、日付をまたぎます（例 `"22:00"`〜`"02:00"`）。0 時を過ぎた部分は、始まった日の曜日で判定します（金曜 22:00〜土曜 2:00 は、金曜の `weekday` のルール）
- 曜日: `weekday` は月〜金曜、`saturday` は土曜、`holiday` は日曜と祝日です。祝日の月〜金曜は `holiday` で、`weekday` には当たりません
- `dayTypeOverrides` で上書きした日は、上書きした曜日で判定します。`saturdayHoliday` に上書きした日は、`saturday` と `holiday` のどちらのルールにも当たります
- 時刻は引用符で囲んで書くのがおすすめです（`"06:00"`）。フォームで保存したときもこの形で書き出します
- 切り替えのバンドで使っている駅は、フォームからは削除できません。先に `switchBands` を直してください

## `dayTypeOverrides`

特定の日に、どのダイヤ（平日・土曜・休日）を使うかを上書きします。年末年始やお盆など、暦と違うダイヤで走る日に使います。

| キー | 型 | 必須 | 範囲・形 | 説明 |
| --- | --- | --- | --- | --- |
| `date` | 日付 | ○ | `2026-12-31` の形。同じ日付は 1 回だけ | 上書きする日 |
| `dayType` | 文字列 | ○ | `weekday` / `saturday` / `holiday` / `saturdayHoliday` | その日に使うダイヤ |

決まり:

- 時刻表のダイヤは、次の順に決まります: 上書き → 日曜・祝日 → 土曜 → 平日
  - 日曜・祝日は `holiday`、なければ `saturdayHoliday` を使います
  - 土曜は `saturday`、なければ `saturdayHoliday` を使います
  - 上書きしたダイヤが時刻表にないときは、上書きがないものとして決めます
- 営業日の区切りは 3:00 です。0:00〜2:59 は前の日のダイヤ（時刻表では 24:00〜26:59）として数えます
- `switchBands` の曜日の判定にも効きます（[`rules`](#rules) の決まり）。ただし切り替えのバンドは営業日の区切りを使わず、暦の日付で判定します

## Dock のバンド

- `stations` の要素ごとに 1 つ、`switchBands` の要素ごとに 1 つ、バンドができます。Dock の編集モードで、使いたいバンドを選んで置いてください
- 設定ファイルに書き足しただけでは、Dock に置いてあるバンドは変わりません。新しくできたバンドを置いてください。Dock の編集画面に新しいバンドが出てこないときは、Command Palette で「Reload」（拡張機能の再読み込み）をしてください
- `id` を変えると別のバンドになり、置いていたバンドは外れます。`name` や `directionLabel` は、変えても置いたままで表示だけ変わります

## エラーの例

エラーは「`18 行目: rules の station（nope）が stations にありません。`」のように、行番号付きで出ます。

| エラー | 原因 |
| --- | --- |
| `不明なキーです: xxx` | そのキーは書けません。つづりと階層（インデント）を確かめてください |
| `xxx がありません。` | 必須のキーがありません |
| `id には半角英小文字・数字と、間に挟む「-」だけが使えます` | `id` に大文字・`_`・日本語などが入っています |
| `id が重複しています` | 同じ `id` の駅が 2 つあります |
| `walkMinutes は 0〜120 の整数で書いてください` | 範囲外か、整数ではありません |
| `stationPageUrl は https://www.hankyu.co.jp/ で始まる URL にしてください` | `hankyu` 型の URL が違います |
| `file 型の駅（xxx）には stationPageUrl・line・direction を書けません。` | フォームで保存したときに出ます。ファイルに書いたときは `不明なキーです` になります |
| `rules の station（xxx）が stations にありません。` | `station` に書いた `id` の駅がありません |
| `otherwise（xxx）が stations にありません。` | `otherwise` に書いた `id` の駅がありません |
| `from は 05:00 の形（00:00〜23:59）で書いてください` | 時刻の形が違います（`5:00` や `24:00` は書けません） |
| `from と to が同じ時刻です` | `from` と `to` を違う時刻にしてください |
| `days は weekday / saturday / holiday のいずれかにしてください` | `days` に書けるのはこの 3 つです（`saturdayHoliday` は書けません） |
| `同じ日付の上書きが複数あります` | `dayTypeOverrides` に同じ日付が 2 つあります |

## フォームで保存したとき

「駅を追加」「駅を編集」などのフォームで保存すると、`stations.yaml` を書き直します。

- コメントは消えます。直前の内容は `stations.yaml.bak` に残ります
- `switchBands` と `dayTypeOverrides` は、そのまま残します
