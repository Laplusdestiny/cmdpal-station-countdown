# PR ごとの確認用パッケージ 実装計画

Spec: `docs/superpowers/specs/2026-12-07-pr-package-design.md`

1. `tools/windows/New-ReleasePackage.ps1` に `-Revision` を足す（`$packageVersion = "$Version.$Revision"`）。
2. `.github/workflows/pr-package.yml` を作る。
   - 同じリポジトリの PR だけ（`head.repo.full_name == github.repository`、Dependabot を除く）。
   - csproj から版を読み、`-Revision ${{ github.run_number }}` でビルド・署名。証明書は `if: always()` で消す。
   - `out/release/StationCountdown-{版}/` を `upload-artifact@v6`（14 日）でアップロード。
   - `artifact-url` を使い、目印付きのコメントを作るか書き換える（`gh api`）。
3. `docs/release.md` に PR で試す手順を書く。
4. この PR 自体でワークフローを動かし、成果物・コメント・注釈なしを確かめる（Windows のランナーでしか動かないため、検証は Actions で行う）。
