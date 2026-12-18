using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

public class StartupManagerToolTests
{
    [Fact]
    public void Enabled_NotifiesStatusAndImpactOnlyWhenChanged()
    {
        var entry = new StartupManagerTool.StartupEntry();
        var names = new List<string>();
        entry.PropertyChanged += (_, args) => names.Add(args.PropertyName!);
        Assert.True(entry.Enabled);
        entry.Enabled = false;
        entry.Enabled = false;
        Assert.False(entry.Enabled);
        Assert.Equal(new[] { "Enabled", "StatusText", "ImpactText" }, names);
    }

    [Fact]
    public void OnlyPackageTasksAreUwp()
    {
        foreach (var kind in Enum.GetValues<StartupManagerTool.StartupKind>())
        {
            var entry = new StartupManagerTool.StartupEntry { Kind = kind };
            Assert.Equal(kind == StartupManagerTool.StartupKind.UwpStartupTask, entry.IsUwp);
        }
    }
}
[Collection("BuiltinToolRegistry")]
public class StartupManagerRegistrationTests
{
    private static void ClearRegistry()
    {
        var list = (List<IBuiltinTool>)typeof(BuiltinToolRegistry)
            .GetField("_tools", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .GetValue(null)!;
        list.Clear();
    }

    [Fact]
    public void RegisterDefaults_ContainsStartupManager()
    {
        ClearRegistry();
        BuiltinToolRegistry.RegisterDefaults();
        var tool = BuiltinToolRegistry.GetById("startup-manager");
        Assert.NotNull(tool);
        Assert.Equal("启动项管理", tool.Name);
        Assert.Equal("系统", tool.Category);
        Assert.Equal(BuiltinToolKind.Dialog, tool.Kind);
    }
}
