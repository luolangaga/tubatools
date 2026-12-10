using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Controls;

namespace TubaWinUi3.Controls;

/// <summary>
/// WinUI 3 的 ProtectedCursor 只能由控件自身设置；列头/改宽手柄用这两个
/// 极薄的子类把鼠标样式暴露给页面代码。
/// </summary>
public sealed class CursorGrid : Grid
{
    public InputCursor? Cursor
    {
        set => ProtectedCursor = value;
    }
}
