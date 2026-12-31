using TubaWinUi3.Services;

namespace TubaWinUi3.Tests;

/// <summary>
/// UI 回调护栏的回归：XAML 事件处理器 / 绑定 getter / 布局回调里的异常一旦逃到
/// ABI 边界就是 stowed exception（0xc000027b，进程直接终止），所以这些入口必须吞异常。
/// </summary>
public class UiGuardTests
{
    [Fact]
    public void UsersView_SkipsSessionsMissingFromWtsSnapshot()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Services", "BuiltinTools", "TaskManagerUsersServicesView.cs"));
        Assert.DoesNotContain("_sessions.GetValueOrDefault(g.Key)", source);
        Assert.Contains("if (!_sessions.TryGetValue(g.Key, out var info)) continue;", source);
    }

    [Fact]
    public void ToolHeader_HostLookupDoesNotReadClosedWindowContent()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Services", "BuiltinToolWindow.cs"));
        Assert.DoesNotMatch(@"App\.MainWindow\??\.Content", source);
        Assert.Contains("ReferenceEquals(w._frame.XamlRoot, root)", source);
    }

    [Fact]
    public void Run_SwallowsException_SoAbiBoundaryNeverSeesIt()
    {
        var ran = false;

        // 不抛异常，测试会因异常逃逸而失败。
        UiGuard.Run("测试动作", () =>
        {
            ran = true;
            throw new InvalidOperationException("渲染失败");
        });

        Assert.True(ran);
    }

    [Fact]
    public void Run_WithResult_ReturnsFallbackOnException()
    {
        var value = UiGuard.Run<int>("测试取值", () => throw new InvalidOperationException("绑定失败"), -1);

        Assert.Equal(-1, value);
    }

    [Fact]
    public void Run_WithResult_ReturnsValueWhenSuccessful()
    {
        var value = UiGuard.Run("测试取值", () => 42, -1);

        Assert.Equal(42, value);
    }

    /// <summary>硬件详情页的所有系统回调入口都必须过护栏，不能把异常抛回 XAML。</summary>
    [Fact]
    public void HardwareDetailPage_AbiCallbacks_AreGuarded()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Pages", "HardwareDetailPage.xaml.cs"));

        // 构造函数里的图表初始化（Frame.Navigate 期间抛异常 = 直接闪退）
        Assert.Contains("UiGuard.Run(\"硬件详情图表初始化\"", source);
        // Loaded 初始化
        Assert.Contains("UiGuard.Run(\"硬件详情页初始化\"", source);
        // 卡片整批渲染
        Assert.Contains("UiGuard.Run(\"硬件详情卡片渲染\"", source);
        // 主题切换重渲染
        Assert.Contains("UiGuard.Run(\"硬件详情主题切换\"", source);
        // 实时监控初始化（LiveCharts / SkiaSharp 原生库）
        Assert.Contains("UiGuard.Run(\"硬件详情实时监控初始化\"", source);
        // 加载成功/失败收尾
        Assert.Contains("UiGuard.Run(\"硬件详情加载收尾\"", source);
        Assert.Contains("UiGuard.Run(\"硬件详情读取失败提示\"", source);
    }

    /// <summary>概览页同样由 XAML 直接驱动，初始化和整页渲染也必须过护栏。</summary>
    [Fact]
    public void HardwarePage_AbiCallbacks_AreGuarded()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Pages", "HardwarePage.xaml.cs"));

        Assert.Contains("UiGuard.Run(\"硬件信息页初始化\"", source);
        Assert.Contains("UiGuard.Run(\"硬件信息页渲染\"", source);
    }

    /// <summary>
    /// 图标是 XAML 绑定 getter：按具体硬件的标签取图，抛异常会在 ABI 边界 fail-fast。
    /// </summary>
    [Fact]
    public void HardwareInfoItem_IconBinding_NeverThrows()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Models", "HardwareInfoItem.cs"));

        var getterStart = source.IndexOf("public Microsoft.UI.Xaml.Media.ImageSource? IconSource", StringComparison.Ordinal);
        Assert.True(getterStart > 0, "未找到 IconSource 绑定属性");

        var getterBody = source[getterStart..];
        Assert.Contains("try", getterBody);
        Assert.Contains("catch", getterBody);
    }

    /// <summary>
    /// DXGI 只能走 IDXGIFactory1：IDXGIFactory（无 EnumAdapters1）的 vtable 第 12 项
    /// 是表外内存，取到的函数指针调用即访问违例 —— 这正是「某些显卡才闪退」的成因。
    /// </summary>
    [Fact]
    public void DxgiEnumeration_DoesNotUseFactoryWithoutEnumAdapters1()
    {
        var source = File.ReadAllText(Path.Combine(TestPaths.AppRoot, "Services", "HardwareInfoService.cs"));

        Assert.DoesNotContain("CreateDXGIFactory(ref iidFactory", source);
        Assert.Contains("EnumAdapters1Slot", source);
    }
}
