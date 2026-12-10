using System.Runtime.InteropServices;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

/// <summary>
/// ContentDialog 按钮 deferral 的收尾策略（Issue #290）：
/// 处理器里 Hide() 关闭对话框后，WinUI 会自行完成 deferral；再 Complete() 必然抛
/// “Deferral already completed”。该异常必须被吞掉，不能从 async void 处理器逃逸。
/// </summary>
public class ContentDialogDeferralTests
{
    private static readonly string AppRoot = TestPaths.AppRoot;

    [Fact]
    public void AlreadyCompletedComException_IsSwallowed()
    {
        var thrown = Record.Exception(() =>
            ContentDialogDeferral.TryComplete(() => throw new COMException("Deferral already completed.")));

        Assert.Null(thrown);
    }

    [Fact]
    public void UnexpectedCompletionFailure_IsNotHidden()
    {
        Assert.Throws<InvalidOperationException>(() =>
            ContentDialogDeferral.TryComplete(() => throw new InvalidOperationException("boom")));
    }

    [Fact]
    public void ContentDialogButtonHandlers_UseSafeCompletion()
    {
        var offenders = new List<string>();

        foreach (var root in new[] { "Pages", "Services", "Controls" })
        {
            var dir = Path.Combine(AppRoot, root);
            if (!Directory.Exists(dir)) continue;

            foreach (var file in Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories))
            {
                var text = File.ReadAllText(file);
                if (!text.Contains("GetDeferral(", StringComparison.Ordinal)) continue;
                if (!text.Contains("ContentDialogButtonClickEventArgs", StringComparison.Ordinal) &&
                    !text.Contains("PrimaryButtonClick", StringComparison.Ordinal)) continue;
                if (!text.Contains("ContentDialogDeferral.CompleteSafely", StringComparison.Ordinal))
                    offenders.Add(Path.GetRelativePath(AppRoot, file));
            }
        }

        Assert.True(offenders.Count == 0,
            "ContentDialog 按钮 deferral 必须通过 ContentDialogDeferral.CompleteSafely 收尾，" +
            "否则 Hide() 关闭对话框后会重复 Complete 并抛出 “Deferral already completed”：" +
            string.Join(", ", offenders));
    }
}
