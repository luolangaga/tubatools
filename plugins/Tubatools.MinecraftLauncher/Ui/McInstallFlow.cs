using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using TubaWinUi3.Models;
using Tubatools.MinecraftLauncher.Services;

namespace Tubatools.MinecraftLauncher.Ui;

/// <summary>资源安装统一入口：依赖检查 → 用户确认 → 加入安装队列（多文件编排）。</summary>
internal static class McInstallFlow
{
    public static string KindLabel(string type) => type switch
    {
        "mod" => "模组",
        "shader" => "光影",
        "resourcepack" => "资源包",
        "modpack" => "整合包",
        _ => "资源"
    };

    /// <returns>true 表示已成功入队；false 表示用户取消或重复任务。</returns>
    public static async Task<bool> EnqueueResourceAsync(McLauncherView shell, string type, string title,
        string? iconUrl, McResourceFile file, string projectId, string folder,
        string? gameVersion, IReadOnlyList<string> loaders, XamlRoot? root, Action? onCompleted = null)
    {
        if (type == "mod" && loaders.Count > 0 && file.Loaders.Count > 0 &&
            !McLoaderCompat.FileMatches(file, loaders))
        {
            var fileLoader = string.Join(" / ", file.Loaders.Select(McLoaderCompat.LoaderName));
            var instanceLoader = string.Join(" · ", loaders.Select(McLoaderCompat.LoaderName));
            shell.Notify($"《{title}》是 {fileLoader} 模组，当前实例只加载 {instanceLoader}；" +
                         "没有 Sinytra Connector 时装了也不会生效。", InfoBarSeverity.Error, "加载器不匹配");
            return false;
        }

        if (shell.Queue.HasActiveProject(projectId, folder))
        {
            shell.Notify($"《{title}》已在下载队列中。", InfoBarSeverity.Informational, "重复任务");
            return false;
        }

        Directory.CreateDirectory(folder);
        var dependencies = new List<McDependencyEntry>();

        if (type == "mod")
        {
            McDependencyPlan? plan = null;
            try
            {
                shell.Notify($"正在检查《{title}》的前置依赖…", InfoBarSeverity.Informational);
                plan = await McDependencyResolver.BuildPlanAsync(McHttp.Client, file, type,
                    gameVersion, McLoaderCompat.DependencyLoaders(file, loaders), folder, CancellationToken.None);
            }
            catch (Exception ex)
            {
                shell.AppendLog("[依赖] 检查失败，将仅安装本体：" + ex.Message);
                shell.Notify("依赖检查失败，将仅安装本体。", InfoBarSeverity.Warning);
            }

            if (plan is not null)
            {
                if (shell.Settings.ConfirmDependencies && plan.NeedsConfirmation && root is not null)
                {
                    var dialog = new McDependencyDialog(shell.Palette, root, title, file, plan,
                        shell.Settings.InstallOptionalDeps);
                    var choice = await dialog.ShowAsync();
                    if (choice.Cancelled) return false;
                    if (!choice.MainOnly) dependencies = choice.Selected;
                }
                else
                {
                    // 不弹确认框时，必装前置自动安装（对齐 HMCL / PCL 默认行为）。
                    dependencies = plan.PendingRequired.ToList();
                    if (shell.Settings.InstallOptionalDeps)
                        dependencies.AddRange(plan.Optional.Where(entry => !entry.Installed && entry.File is not null));
                }
            }
        }

        var files = new List<(McResourceFile File, string ProjectId, string Title)> { (file, projectId, title) };
        foreach (var entry in dependencies.Where(entry => entry.File is not null && !entry.Installed))
            files.Add((entry.File!, entry.ProjectId, entry.Title));

        var dependencyCount = files.Count - 1;
        shell.Queue.Enqueue(title, KindLabel(type), iconUrl, projectId, folder, async (progress, ct) =>
        {
            var index = McModIndex.Load(folder);
            for (var i = 0; i < files.Count; i++)
            {
                var (resource, pid, name) = files[i];
                ct.ThrowIfCancellationRequested();
                var fileName = Path.GetFileName(resource.FileName);
                if (string.IsNullOrWhiteSpace(fileName)) fileName = "resource.jar";
                var basePercent = i * 100.0 / files.Count;
                var label = files.Count > 1 ? $"下载 {fileName}（{i + 1}/{files.Count}）" : $"下载 {fileName}";
                progress.Report(new McJobProgress(basePercent, label, true));
                var itemProgress = new Progress<DownloadQueueProgress>(value =>
                    progress.Report(new McJobProgress(
                        basePercent + value.Percentage / files.Count, label, false,
                        McInstallQueue.FormatSpeed(value.SpeedMbps))));
                await McUnifiedDownloads.DownloadFileAsync($"Minecraft · {fileName}", resource.Url, folder,
                    fileName, resource.Size, ct, itemProgress);
                index.Set(pid, fileName, resource.Sha1, resource.VersionId, name);
            }

            index.Save();
            progress.Report(new McJobProgress(100,
                dependencyCount > 0 ? $"安装完成（含 {dependencyCount} 个依赖）" : "安装完成"));
        }, onCompleted: onCompleted);

        shell.Notify($"《{title}》已加入下载队列" +
                     (dependencyCount > 0 ? $"，含 {dependencyCount} 个前置依赖。" : "。"),
            InfoBarSeverity.Success, "已加入队列");
        shell.AppendLog($"[资源] 入队：{title} → {folder}（依赖 {dependencyCount} 个）");
        return true;
    }

    /// <summary>整合包：创建独立实例，自动安装 Minecraft / 加载器并下载全部内容。</summary>
    public static void EnqueueModpack(McLauncherView shell, string projectId, string slug, string title, string? iconUrl)
    {
        if (shell.Queue.HasActiveProject(projectId, shell.Settings.GameDirectory))
        {
            shell.Notify($"整合包《{title}》已在下载队列中。", InfoBarSeverity.Informational);
            return;
        }

        string? installedId = null;
        shell.Queue.Enqueue(title, "整合包", iconUrl, projectId, shell.Settings.GameDirectory,
            async (progress, ct) =>
            {
                await shell.EnsureJavaAsync(true);
                var settings = shell.Settings;
                if (!settings.VersionIsolation)
                {
                    settings.VersionIsolation = true;
                    settings.Save();
                }

                var file = await McModrinth.ResolveFileAsync(McHttp.Client, projectId, "modpack", null, null, ct)
                           ?? throw new InvalidOperationException($"没有找到 {title} 的整合包文件。");
                var installProgress = new Progress<McInstallProgress>(value =>
                    progress.Report(new McJobProgress(
                        value.Total > 0 ? value.Done * 100.0 / value.Total : 0,
                        $"{value.Stage} {value.Done}/{value.Total}", value.Total <= 0)));
                var result = await McModpackInstaller.InstallAsync(McHttp.Client, file, title, slug,
                    settings.GameDirectory, Path.Combine(shell.DataDirectory, "cache"), settings.Mirror,
                    shell.Javas, settings.JavaPath, settings.GameLanguage, installProgress,
                    line => shell.AppendLog(line), ct);
                installedId = result.VersionId;
                progress.Report(new McJobProgress(100, $"整合包已安装：{result.Name}（{result.Files} 个文件）"));
            },
            onCompleted: () =>
            {
                _ = shell.RefreshVersionsAsync(true);
                if (installedId is not null)
                {
                    var installed = shell.Versions.FirstOrDefault(candidate =>
                        string.Equals(candidate.Id, installedId, StringComparison.OrdinalIgnoreCase));
                    if (installed is not null) shell.SelectVersion(installed);
                }

                shell.Notify($"整合包《{title}》已安装为独立实例。", InfoBarSeverity.Success, "安装完成");
            });
        shell.Notify($"整合包《{title}》已加入下载队列。", InfoBarSeverity.Success, "已加入队列");
    }
}