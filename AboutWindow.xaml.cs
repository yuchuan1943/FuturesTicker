using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;

namespace FuturesTicker;

/// <summary>
/// 「关于」窗口：展示应用信息、GitHub 地址与微信 / 支付宝打赏二维码。
/// </summary>
public partial class AboutWindow : Window
{
    /// <summary>当前版本号，与 installer.iss 的 MyAppVersion 保持同步。</summary>
    public const string AppVersion = "1.0.6";

    public AboutWindow()
    {
        InitializeComponent();
        VersionText.Text = $"版本 v{AppVersion}";
    }

    /// <summary>打开「关于」窗口（模态，一次只允许一个）。owner 可为空（托盘入口）。</summary>
    public static void ShowAbout(Window? owner = null)
    {
        var w = new AboutWindow();
        if (owner != null)
        {
            w.Owner = owner;
            w.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        w.ShowDialog();
    }

    private void Github_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        OpenUrl(e.Uri.AbsoluteUri);
        e.Handled = true;
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // 浏览器打开失败时静默忽略，不影响窗口使用。
        }
    }
}
