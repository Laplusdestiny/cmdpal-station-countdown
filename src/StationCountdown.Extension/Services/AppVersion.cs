using System.Globalization;
using Windows.ApplicationModel;

namespace StationCountdown.Extension.Services;

/// <summary>
/// 入っている拡張機能のバージョン。駅一覧の末尾に出す（どのビルドを入れたかを見分けるため）。
/// MSIX のバージョン（1.2.3.4）をそのまま使う。PR の確認用パッケージでは 4 つ目が実行番号になるので、アセンブリのバージョン（1.2.3）では足りない。
/// </summary>
internal static class AppVersion
{
    public static string Text { get; } = Read();

    private static string Read()
    {
        try
        {
            var v = Package.Current.Id.Version;
            return string.Create(CultureInfo.InvariantCulture, $"{v.Major}.{v.Minor}.{v.Build}.{v.Revision}");
        }
        catch (InvalidOperationException)
        {
            // MSIX として入れずに動かしたとき（パッケージ ID がない）。
            return typeof(AppVersion).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";
        }
    }
}
