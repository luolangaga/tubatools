using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using TubaWinUi3.PluginSdk;
using Windows.Graphics;
using WinRT.Interop;

namespace Tubatools.Whiteboard.Board;

/// <summary>白板独立全屏窗口：点开工具即进入，按 Esc 或右上角关闭退出。</summary>
internal sealed class BoardWindow
{
    private static BoardWindow? _current;

    private readonly Window _window;
    private readonly BoardView _view;
    private bool _windowed;
    private bool _topMost;

    public BoardWindow(IPluginServices services)
    {
        _window = new Window
        {
            Title = Loc.T("白板", "Whiteboard")
        };

        _view = new BoardView(services, GetWindowHandle, Close);
        _window.Content = _view.Root;

        // 窗口模式使用系统原生标题栏：最小化/最大化/关闭由 Windows 绘制，
        // 白板自己的标题、保存状态和置顶/设置放到内容区顶部工具带里。
        // 全屏呈现器下系统标题栏不会出现，也不会占用画布。
        // 以前 ExtendsContentIntoTitleBar + 右对齐自定义胶囊会让系统捕获按钮压在胶囊上，
        // 小窗口下看起来像被裁掉一截，所以不再扩展内容进标题栏。
        _window.Title = Loc.T("白板", "Whiteboard");
        _view.WindowModeToggleRequested += (_, _) => ToggleWindowMode();
        _view.AlwaysOnTopToggleRequested += (_, _) => ToggleAlwaysOnTop();
        _view.UpdateWindowState(false, false);

        try
        {
            _window.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
        }
        catch
        {
            // 极老版本宿主不支持全屏呈现器时仍以普通窗口打开，功能不受影响。
        }

        _window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_current, this)) _current = null;
            _view.Dispose();
        };
    }

    /// <summary>
    /// 插件工具入口：如果没有窗口就创建一个全屏白板；已经打开则直接激活，避免重复开窗。
    /// 不经过插件落地页，点击工具卡片即全屏。
    /// </summary>
    public static async Task OpenOrActivateAsync(IPluginServices services, Func<string, string, Task> showMessage)
    {
        if (_current is not null)
        {
            _current.Activate();
            return;
        }

        try
        {
            var window = new BoardWindow(services);
            _current = window;
            window.Show();
        }
        catch (Exception ex)
        {
            _current = null;
            try
            {
                await showMessage(Loc.T("白板打不开", "Whiteboard failed to open"), ex.Message);
            }
            catch
            {
                // 对话框本身不可用时不再抛出，避免把插件加载流程打断。
            }
        }
    }

    private void ToggleWindowMode()
    {
        try
        {
            if (!_windowed)
            {
                _window.AppWindow.SetPresenter(AppWindowPresenterKind.Overlapped);
                var area = DisplayArea.GetFromWindowId(_window.AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
                int width = Math.Min(1280, Math.Max(720, area.Width - 80));
                int height = Math.Min(820, Math.Max(520, area.Height - 80));
                _window.AppWindow.Resize(new SizeInt32(width, height));
                _window.AppWindow.Move(new PointInt32(
                    area.X + Math.Max(0, (area.Width - width) / 2),
                    area.Y + Math.Max(0, (area.Height - height) / 2)));
                _windowed = true;
            }
            else
            {
                _window.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
                _windowed = false;
                _topMost = false;
                ApplyTopMost(false);
            }

            _view.UpdateWindowState(_windowed, _topMost);
            _window.Activate();
        }
        catch
        {
            // 宿主窗口呈现器不支持时保持当前模式。
        }
    }

    private void ToggleAlwaysOnTop()
    {
        if (!_windowed) return;
        _topMost = !_topMost;
        ApplyTopMost(_topMost);
        _view.UpdateWindowState(_windowed, _topMost);
    }

    private void ApplyTopMost(bool topMost)
    {
        try
        {
            SetWindowPos(WindowNative.GetWindowHandle(_window),
                topMost ? HwndTopMost : HwndNoTopMost,
                0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
        }
        catch
        {
            // 置顶失败不影响窗口本身。
        }
    }

    private const int SwpNoSize = 0x0001;
    private const int SwpNoMove = 0x0002;
    private const int SwpNoActivate = 0x0010;
    private static readonly IntPtr HwndTopMost = new(-1);
    private static readonly IntPtr HwndNoTopMost = new(-2);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    public Window Window => _window;

    public BoardView View => _view;

    public void Show()
    {
        _window.Activate();
        _view.FocusBoard();
    }

    public void Activate()
    {
        try
        {
            if (_window.AppWindow.Presenter.Kind != AppWindowPresenterKind.FullScreen)
                _window.AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);
        }
        catch
        {
            // 保持当前呈现器。
        }
        _window.Activate();
        _view.FocusBoard();
    }

    public void Close()
    {
        try
        {
            _window.Close();
        }
        catch
        {
            // 窗口已经关闭。
        }
    }

    private IntPtr GetWindowHandle() => WindowNative.GetWindowHandle(_window);
}
