namespace TubaWinUi3.Services.Plugins;

/// <summary>插件卡片/详情页右侧按钮的形态：安装/更新 = 强调色，打开 = 绿色，已安装 = 灰色不可点，重启后生效 = 强调色提示。</summary>
public enum PluginAction { Install, Update, Restart, Open, Installed }

/// <summary>
/// 插件动作决策（纯逻辑，可单测）。插件页的卡片按钮、详情页按钮和点击处理必须共用这一处判断：
/// 有更新时永远优先「更新」，不能被「打开」入口抢走——否则已安装且注册了打开入口的插件永远升不了级。
/// 安装记录已是新版本、但本次会话还在跑旧程序集时给「重启后生效」，避免更新成功后按钮直接变成「打开」。
/// </summary>
public static class PluginActionPlanner
{
    /// <param name="packageVersion">NuGet 索引里的最新版本。</param>
    /// <param name="installedVersion">本机安装记录里的版本；null 表示尚未安装。</param>
    /// <param name="canOpen">本次会话已加载且注册了「打开」入口。</param>
    /// <param name="loadedVersion">本次会话真正加载的程序集版本；没加载时为 null。</param>
    public static PluginAction Decide(string packageVersion, string? installedVersion, bool canOpen, string? loadedVersion = null)
    {
        if (installedVersion is null) return PluginAction.Install;
        if (CompareVersions(packageVersion, installedVersion) > 0) return PluginAction.Update;
        if (loadedVersion is not null && CompareVersions(packageVersion, loadedVersion) > 0) return PluginAction.Restart;
        return canOpen ? PluginAction.Open : PluginAction.Installed;
    }

    /// <summary>NuGet 版本比较：数字段逐段比较，正式版高于预发布版。</summary>
    public static int CompareVersions(string left, string right)
    {
        var (leftNumbers, leftPrerelease) = SplitVersion(left);
        var (rightNumbers, rightPrerelease) = SplitVersion(right);
        int count = Math.Max(leftNumbers.Length, rightNumbers.Length);
        for (int i = 0; i < count; i++)
        {
            int a = i < leftNumbers.Length ? leftNumbers[i] : 0;
            int b = i < rightNumbers.Length ? rightNumbers[i] : 0;
            if (a != b) return a.CompareTo(b);
        }
        if (leftPrerelease.Length == 0 && rightPrerelease.Length > 0) return 1;
        if (leftPrerelease.Length > 0 && rightPrerelease.Length == 0) return -1;
        return string.Compare(leftPrerelease, rightPrerelease, StringComparison.OrdinalIgnoreCase);
    }

    private static (int[] Numbers, string Prerelease) SplitVersion(string version)
    {
        var core = version.Split('+')[0];
        int dash = core.IndexOf('-');
        var numbers = dash >= 0 ? core[..dash] : core;
        var prerelease = dash >= 0 ? core[(dash + 1)..] : "";
        var parts = numbers.Split('.', StringSplitOptions.RemoveEmptyEntries)
            .Select(p => int.TryParse(p, out var n) ? n : 0).ToArray();
        return (parts, prerelease);
    }
}
