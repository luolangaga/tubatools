using System.Runtime.InteropServices;
using System.Text;
using TubaWinUi3.Models;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class DownloadQueueErrorTests
{
    [Fact]
    public void DescribeError_ReplacesRawEncryptionFailure_WithActionableHint()
    {
        var raw = Marshal.GetExceptionForHR(unchecked((int)0x80071770))!;

        var message = DownloadQueueService.DescribeError(raw);

        Assert.Contains("EFS", message);
        Assert.Contains("内存盘", message);
    }

    [Fact]
    public void DescribeError_KeepsFriendlyWrapperMessage_EvenWhenInnerIsEncryptionFailure()
    {
        var inner = Marshal.GetExceptionForHR(unchecked((int)0x80071770))!;
        var wrapper = new IOException("内核安装失败：目标文件夹带「加密」属性，但所在磁盘不支持文件加密（EFS）。", inner);

        Assert.Equal(wrapper.Message, DownloadQueueService.DescribeError(wrapper));
    }
}

/// <summary>
/// 取消 ≠ 暂停：取消要把队列项收敛到 Cancelled 并删掉未完成的侧车文件，
/// 否则工具目录里只剩 *.download 半成品，社区卡片会误判成「已安装 / 打开」。
/// </summary>
public class DownloadQueueCancelTests
{
    [Theory]
    [InlineData("tool.zip.download", true)]
    [InlineData("TOOL.ZIP.DOWNLOAD", true)]
    [InlineData("tool.zip.tubadl", true)]
    [InlineData("tool.zip", false)]
    [InlineData("download.exe", false)]
    public void IsPartialArtifact_RecognizesDownloadSidecars(string fileName, bool expected)
    {
        Assert.Equal(expected, DownloadQueueService.IsPartialArtifact(
            Path.Combine(Path.GetTempPath(), fileName)));
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "tubadl_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    private static DownloadItem CreateItem(string dir, string fileName = "tool.zip")
    {
        var item = DownloadItem.CreateDirect("tool", "https://example.invalid/" + fileName, dir);
        item.ResolvedFileName = fileName;
        return item;
    }

    [Fact]
    public void CancelDuringDownload_EndsAsCancelled_AndKeepsSidecarForResume()
    {
        var dir = CreateTempDir();
        try
        {
            var sidecar = Path.Combine(dir, "tool.zip.download");
            File.WriteAllText(sidecar, "partial");

            var item = CreateItem(dir);
            item.SetState(DownloadItemState.Downloading);
            item.CancelRequested = true;

            var pending = typeof(DownloadQueueService)
                .GetField("_pendingCount", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
            var previous = DownloadQueueService.PendingCount;
            pending.SetValue(null, previous + 1);
            try
            {
                DownloadQueueService.OnDownloadPaused(item);

                Assert.Equal(DownloadItemState.Cancelled, item.State);
                // 取消不丢进度：社区卡片据此显示「继续下载」，下次从断点续传。
                Assert.True(File.Exists(sidecar));
                Assert.Equal(previous, DownloadQueueService.PendingCount);
            }
            finally
            {
                pending.SetValue(null, previous);
            }
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void PauseDuringDownload_KeepsSidecarForResume()
    {
        var dir = CreateTempDir();
        try
        {
            var sidecar = Path.Combine(dir, "tool.zip.download");
            File.WriteAllText(sidecar, "partial");

            var item = CreateItem(dir);
            item.SetState(DownloadItemState.Downloading);

            var pending = typeof(DownloadQueueService)
                .GetField("_pendingCount", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
            var previous = DownloadQueueService.PendingCount;
            pending.SetValue(null, previous + 1);
            try
            {
                DownloadQueueService.OnDownloadPaused(item);

                Assert.Equal(DownloadItemState.Paused, item.State);
                Assert.True(File.Exists(sidecar));
                Assert.Equal(previous, DownloadQueueService.PendingCount);
            }
            finally
            {
                pending.SetValue(null, previous);
            }
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }

    [Fact]
    public void DeletePartialArtifacts_RemovesSidecarsButKeepsFinishedFile()
    {
        var dir = CreateTempDir();
        try
        {
            File.WriteAllBytes(Path.Combine(dir, "tool.zip"), Encoding.UTF8.GetBytes("complete"));
            File.WriteAllText(Path.Combine(dir, "tool.zip.download"), "partial");
            File.WriteAllText(Path.Combine(dir, "tool.zip.tubadl"), "legacy");

            var removed = DownloadQueueService.DeletePartialArtifacts(dir);

            Assert.Equal(2, removed);
            Assert.True(File.Exists(Path.Combine(dir, "tool.zip")));
            Assert.False(File.Exists(Path.Combine(dir, "tool.zip.download")));
            Assert.False(File.Exists(Path.Combine(dir, "tool.zip.tubadl")));
        }
        finally
        {
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
