using TubaWinUi3.PluginSdk;
using Tubatools.Onboarding;
using Tubatools.Whiteboard.Board;

namespace Tubatools.Whiteboard;

/// <summary>「白板」插件入口：注册一个直接打开独立全屏窗口的无限画布白板。</summary>
public sealed class WhiteboardPlugin : ITubaPlugin
{
    public void Register(IPluginHost host)
    {
        Loc.Initialize(host.Language);

        host.RegisterTool(new PluginToolDefinition
        {
            Id = "whiteboard",
            Name = Loc.T("白板", "Whiteboard"),
            Category = "其他工具",
            Description = Loc.T(
                "近乎无限的全屏教学画布，五种常用笔刷、触控与压感、多页、缩放平移、函数图像、便签、几何图形与直尺、撤销重做和自动保存。",
                "An almost infinite full-screen teaching canvas with five core brushes, touch and pen pressure, pages, zoom/pan, function plots, sticky notes, geometry cards, a ruler, undo/redo and autosave."),
            Glyph = "\uE70F",
            IconPath = "assets/icon.png",
            Tags = ["白板", "whiteboard", "板书", "手写", "ink", "pen", "teaching", "canvas", "无限画布"],
            // 不创建插件落地页：点击工具/「打开」直接进入全屏白板窗口。
            ExecuteAsync = context => BoardWindow.OpenOrActivateAsync(context.Services, context.ShowMessageAsync)
        });

        // 宿主是 SDK 2.2+ 时给插件页一个绿色「打开」按钮，直接进入全屏白板。
        PluginOpenCompat.RegisterToolEntry(host, "whiteboard");
    }
}
