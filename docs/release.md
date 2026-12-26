# 配布（リリース）の手順

拡張機能は、署名した MSIX をインストール用のスクリプトと一緒に zip にまとめ、GitHub Release で配布します。
ビルドと署名は GitHub Actions（`.github/workflows/release.yml`）で行います。

## しくみ

- Command Palette は、MSIX パッケージとして入っている拡張機能だけを見つけます（`AppExtensionCatalog`）。そのため、配布物は MSIX です
- MSIX を開発者モードなしで入れるには、PC が信頼する証明書での署名が必要です。費用をかけないため、**自己署名の証明書**で署名し、利用者には初回だけ証明書を信頼してもらいます（`install.cmd` が管理者の確認付きで行います）
- 証明書の Subject は `Package.appxmanifest` の Publisher（`CN=Laplusdestiny`）と同じにします。同じ Subject なら、証明書を作り直しても、同じパッケージとして更新できます

| ファイル | 役割 |
| --- | --- |
| `.github/workflows/release.yml` | Release の公開で起動し、テスト → x64 / ARM64 の MSIX のビルドと署名 → zip をその Release に添付 |
| `.github/workflows/pr-package.yml` | PR の作成・push で起動し、試しに入れるためのパッケージを作って PR にコメント（「PR を試す」） |
| `tools/windows/New-ReleasePackage.ps1` | MSIX のビルド・署名と zip の作成（手元でも動く） |
| `tools/windows/New-SigningCertificate.ps1` | 署名用の自己署名証明書を作る |
| `tools/installer/` | zip に入れるもの（`install.cmd`、`uninstall.cmd`、`README.txt` など） |
| `.github/release-notes.md` | Release の説明文の先頭に入れるインストール手順（先頭の目印のコメントで、入れ済みかを見分ける） |

zip の中身:

```
StationCountdown_1.2.3_x64.msix
StationCountdown_1.2.3_arm64.msix
StationCountdown.cer      公開用の証明書（秘密鍵は含まない）
install.cmd / install.ps1
uninstall.cmd / uninstall.ps1
README.txt
```

## 最初に 1 回だけ: 署名の証明書を用意する

Windows の PowerShell で、リポジトリのフォルダーから実行します（WSL から使っている場合は、`tools/windows/build-from-wsl.sh` が写した `%USERPROFILE%\dev\cmdpal-station-countdown` で実行します）。

```powershell
.\tools\windows\New-SigningCertificate.ps1
```

`%USERPROFILE%\StationCountdown-signing` に `signing.pfx`（秘密鍵）・`signing.pfx.base64.txt`・`password.txt`・`StationCountdown.cer` ができます。
証明書ストアからは秘密鍵ごと消すので、秘密鍵は `signing.pfx` にだけ残ります。

GitHub Secrets に登録します（`gh auth login` 済みの PowerShell で）:

```powershell
gh secret set SIGNING_CERT_PFX_BASE64 --repo Laplusdestiny/cmdpal-station-countdown --body (Get-Content -Raw "$env:USERPROFILE\StationCountdown-signing\signing.pfx.base64.txt")
gh secret set SIGNING_CERT_PASSWORD --repo Laplusdestiny/cmdpal-station-countdown --body (Get-Content -Raw "$env:USERPROFILE\StationCountdown-signing\password.txt")
```

登録したら、`signing.pfx`・`signing.pfx.base64.txt`・`password.txt` はパスワード マネージャーなどの安全な場所に保管するか、削除します（Secrets からは取り出せないので、作り直すときは新しく作ります）。

## リリースする

1. `main` にマージした状態で、GitHub の「Releases」→「Draft a new release」を開く
2. 「Choose a tag」で `v0.1.0` の形の新しいタグを入力し（「Create new tag: v0.1.0 on publish」）、Target は `main` のままにする
3. タイトルと説明文を書いて（「Generate release notes」で変更点を入れてもよい）、「Publish release」を押す
4. Actions の「Release」が起動し、数分で `StationCountdown-0.1.0.zip` と `.sha256` がその Release の Assets に付く。説明文の先頭にはインストール手順（`.github/release-notes.md`）が入る

注意:

- ワークフローは Release の**公開**で起動します。下書き（Draft）のまま保存しても起動せず、下書きを公開したときに起動します
- 公開してから zip が付くまでの数分は、Assets に zip がありません
- タグを push するだけでは起動しません（Release を作るとタグも作られるので、両方で起動すると 2 回ビルドが走るため）。コマンドで作る場合は `gh release create v0.1.0 --target main --title "Station Countdown 0.1.0" --generate-notes` のように Release ごと作ります
- タグが `v1.2.3` の形でないと、ワークフローは失敗します
- 失敗したら、原因を直してから Actions でその実行を「Re-run jobs」します。zip は置き換えられ、インストール手順は二重には入りません。ただし再実行で使われるのはタグの時点のワークフローなので、ワークフロー自体を直した場合は Release とタグを消して作り直します

Release を作らずに試す場合は、Actions の「Release」→「Run workflow」でバージョンを入れて実行します（`main` にあるワークフローだけが選べます）。Release には触らず、zip を Artifacts に残します。

手元で zip を作る場合:

```powershell
.\tools\windows\New-ReleasePackage.ps1 -Version 0.1.0 -CertificatePath "$env:USERPROFILE\StationCountdown-signing\signing.pfx" -CertificatePassword (Read-Host -AsSecureString)
```

## PR を試す

同じリポジトリのブランチから PR を作ったり push したりすると、Actions の「PR package」が、リリースと同じ手順（`New-ReleasePackage.ps1`）で
署名したパッケージを作ります。数分後、PR に「確認用のパッケージ」のコメントが付きます（push のたびに同じコメントを書き換えます）。

1. コメントのリンクから zip をダウンロードする（GitHub へのログインが必要。14 日で消えます）
2. すべて展開して `install.cmd` を実行し、Command Palette で「Reload」を実行する
3. リリース版に戻すときは、Release の zip の `install.cmd` を実行する（バージョンが下がっても入れ直せます）

注意:

- 表に出るバージョン（コメント、zip の名前、「駅カウントダウン」の一覧の末尾、`install.cmd` の最後の表示）は csproj の `<Version>` のまま（例 `0.3.0`）です。MSIX の中のバージョンだけ 4 つ目に実行番号を入れ（例 `0.3.0.123`）、同じ PR のビルドを何度でも入れ直せるようにしています。どのコミットのビルドかは、コメントのコミット（短い SHA）で見分けます
- フォークからの PR と Dependabot の PR では作りません（Secrets の署名の証明書が渡らないため）
- テストは CI（`ci.yml`）が行うので、このワークフローでは行いません

## バージョン

- Release のタグ `v1.2.3` → MSIX のバージョン `1.2.3.0`。ビルドの間だけ `Package.appxmanifest` の Identity の Version を書き換える
- PR の確認用パッケージは、MSIX の中だけ `1.2.3.{実行番号}`（`New-ReleasePackage.ps1 -Revision`）。表に出すのは `1.2.3`
- タグは必ず 3 つの数字（`v1.2.3`）。4 つ目は付けない
- 入っているバージョン（MSIX のバージョンの 3 つ目まで）は、Command Palette の「駅カウントダウン」の一覧の末尾に出る（選ぶとコピーできる）
- 更新は、利用者が新しい zip の `install.cmd` を実行するだけ（設定と時刻表は `%LOCALAPPDATA%\StationCountdown` にあり、消えない）

## 証明書の期限と作り直し

- `New-SigningCertificate.ps1` の既定の期限は 5 年です。期限が切れた証明書で署名した MSIX は、新しくはインストールできなくなります
- 作り直すときは、同じ手順で新しい証明書を作って Secrets を更新し、新しいバージョンをリリースします。利用者が新しい zip の `install.cmd` を実行すると、新しい証明書を信頼する手順（管理者の確認）がもう一度入ります
- 秘密鍵が漏れた場合も同じように作り直し、README と Release で古い証明書（拇印）を信頼しないよう案内します

## 制限

- 自己署名なので、利用者は初回に「信頼されたユーザー」へ証明書を登録する必要があります（管理者の確認が 1 回出る）。`install.cmd` 自体も署名されていないため、ダウンロードしたファイルを実行するときに Windows の警告が出ることがあります
- 有償のコード署名証明書や Microsoft Store（#4）に移ると、これらの手順はなくなります
