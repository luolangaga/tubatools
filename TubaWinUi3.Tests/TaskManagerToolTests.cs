using System.Text.Json;
using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

/// <summary>「任务管理器」内置入口：注册、工具目录挂载与彩色图标。</summary>
[Collection("BuiltinToolRegistry")]
public sealed class TaskManagerToolTests
{
    private static IReadOnlyList<IBuiltinTool> RegisterDefaultsForTest()
    {
        var list = (List<IBuiltinTool>)typeof(BuiltinToolRegistry)
            .GetField("_tools", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .GetValue(null)!;
        list.Clear();
        BuiltinToolRegistry.RegisterDefaults();
        return list;
    }

    [Fact]
    public void RegisteredAsTaskManager_WithColorIcon()
    {
        var tool = Assert.Single(RegisterDefaultsForTest(), t => t.Id == "task-manager");

        Assert.Equal("任务管理器", tool.Name);
        Assert.Equal("系统工具", tool.Category);
        Assert.Equal(BuiltinToolKind.InstantAction, tool.Kind);
        Assert.False(string.IsNullOrWhiteSpace(tool.Description));
        Assert.NotNull(BuiltinIconService.ResolveSvgPath(tool.Id));
    }

    [Fact]
    public void ToolsJson_HasBuiltinMount()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Metadata", "tools.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var entry = doc.RootElement.GetProperty("tools").EnumerateArray()
            .FirstOrDefault(e => e.TryGetProperty("builtin", out var builtin) && builtin.GetString() == "task-manager");

        Assert.Equal(JsonValueKind.Object, entry.ValueKind);
        Assert.Equal("任务管理器", entry.GetProperty("match").GetString());
        var categories = entry.GetProperty("categories").EnumerateArray().Select(c => c.GetString()).ToList();
        Assert.Contains("其他工具", categories);
        Assert.Contains("系统工具", categories);
    }
}
