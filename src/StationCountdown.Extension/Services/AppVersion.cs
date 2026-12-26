using System.Globalization;
using Windows.ApplicationModel;

namespace StationCountdown.Extension.Services;

/// <summary>
/// 入っている拡張機能のバージョン。駅一覧の末尾に出す（どのビルドを入れたかを見分けるため）。
/// MSIX のバージョンの 3 つ目まで（1.2.3）を出す。4 つ目は PR の確認用パッケージの実行番号で、入れ直せるようにするためだけに使う。
/// </summary>
internal static class AppVersion
{
    public static string Text { get; } = Read();

    private static string Read()
    {
        try
        {
            var v = Package.Current.Id.Version;
            return string.Create(CultureInfo.InvariantCulture, $"{v.Major}.{v.Minor}.{v.Build}");
        }
        catch (InvalidOperationException)
        {
            // MSIX として入れずに動かしたとき（パッケージ ID がない）。
            return typeof(AppVersion).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        }
    }
}
