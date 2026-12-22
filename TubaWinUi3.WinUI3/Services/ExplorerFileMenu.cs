using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TubaWinUi3.Services;

internal static class ExplorerFileMenu
{
    internal static void Select(string path)
    {
        if (!Path.Exists(path)) throw new FileNotFoundException(null, path);
        Process.Start(new ProcessStartInfo
        {
            FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"),
            Arguments = $"/select,\"{path}\"",
            UseShellExecute = true
        })?.Dispose();
    }

    // Run on the owning XAML STA. SFUIObject binds to the item itself, including
    // .lnk files, without navigating Explorer or changing its selection.
    internal static void Show(nint owner, string path, int x, int y)
    {
        if (!Path.Exists(path)) throw new FileNotFoundException(null, path);
        Guid itemId = typeof(IShellItem).GUID;
        Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(path, 0, ref itemId, out var item));
        IContextMenu? context = null;
        nint menu = 0;
        try
        {
            var handler = new Guid("3981E225-F559-11D3-8E3A-00C04F6837D5");
            Guid menuId = typeof(IContextMenu).GUID;
            Marshal.ThrowExceptionForHR(item.BindToHandler(0, ref handler, ref menuId, out var pointer));
            try { context = (IContextMenu)Marshal.GetObjectForIUnknown(pointer); }
            finally { Marshal.Release(pointer); }
            menu = CreatePopupMenu();
            if (menu == 0) throw new Win32Exception();
            const uint first = 1;
            Marshal.ThrowExceptionForHR(context.QueryContextMenu(menu, 0, first, 0x7fff, 0));
            uint command = Track(owner, menu, context, x, y);
            if (command == 0) return;
            var info = new CommandInfo
            {
                Size = Marshal.SizeOf<CommandInfo>(), Owner = owner, Mask = 0x100, // CMIC_MASK_NOASYNC
                Verb = (nint)(command - first), Show = 1
            };
            Marshal.ThrowExceptionForHR(context.InvokeCommand(ref info));
        }
        finally
        {
            if (menu != 0) DestroyMenu(menu);
            if (context != null) Marshal.ReleaseComObject(context);
            Marshal.ReleaseComObject(item);
        }
    }

    private static uint Track(nint owner, nint menu, IContextMenu context, int x, int y)
    {
        // Dynamic submenus and owner-drawn entries need the menu window messages.
        var third = context as IContextMenu3;
        var second = context as IContextMenu2;
        nint Forward(nint hwnd, uint message, nuint w, nint l, nuint id, nuint data)
        {
            if (message is 0x0117 or 0x0120 || (w == 0 && message is 0x002B or 0x002C))
            {
                try
                {
                    if (third != null && third.HandleMenuMsg2(message, w, l, out var result) == 0) return result;
                    if (third == null && message != 0x0120 && second?.HandleMenuMsg(message, w, l) == 0)
                        return message == 0x0117 ? 0 : 1;
                }
                catch (Exception ex) { Debug.WriteLine(ex); }
            }
            return DefSubclassProc(hwnd, message, w, l);
        }

        SubclassProc callback = Forward;
        bool installed = (third != null || second != null) && SetWindowSubclass(owner, callback, (nuint)menu, 0);
        try
        {
            return TrackPopupMenuEx(menu, 0x0100 | 0x0002, x, y, owner, 0); // RETURNCMD | RIGHTBUTTON
        }
        finally
        {
            if (installed) RemoveWindowSubclass(owner, callback, (nuint)menu);
            GC.KeepAlive(callback);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CommandInfo
    {
        public int Size, Mask;
        public nint Owner, Verb, Parameters, Directory;
        public int Show, HotKey;
        public nint Icon;
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        [PreserveSig] int BindToHandler(nint bind, ref Guid handler, ref Guid iid, out nint result);
    }

    [ComImport, Guid("000214E4-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu
    {
        [PreserveSig] int QueryContextMenu(nint menu, uint position, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(ref CommandInfo command);
    }

    // COM interop requires the inherited slots to precede each extension method.
    [ComImport, Guid("000214F4-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu2
    {
        void QueryContextMenu();
        void InvokeCommand();
        void GetCommandString();
        [PreserveSig] int HandleMenuMsg(uint message, nuint w, nint l);
    }

    [ComImport, Guid("BCFCE0A0-EC17-11D0-8D10-00A0C90F2719"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IContextMenu3
    {
        void QueryContextMenu();
        void InvokeCommand();
        void GetCommandString();
        void HandleMenuMsg();
        [PreserveSig] int HandleMenuMsg2(uint message, nuint w, nint l, out nint result);
    }

    private delegate nint SubclassProc(nint hwnd, uint message, nuint w, nint l, nuint id, nuint data);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int SHCreateItemFromParsingName(string path, nint bind, ref Guid iid, out IShellItem item);
    [DllImport("user32.dll", SetLastError = true)] private static extern nint CreatePopupMenu();
    [DllImport("user32.dll")] private static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll")] private static extern uint TrackPopupMenuEx(nint menu, uint flags, int x, int y, nint owner, nint parameters);
    [DllImport("comctl32.dll")] private static extern bool SetWindowSubclass(nint hwnd, SubclassProc callback, nuint id, nuint data);
    [DllImport("comctl32.dll")] private static extern bool RemoveWindowSubclass(nint hwnd, SubclassProc callback, nuint id);
    [DllImport("comctl32.dll")] private static extern nint DefSubclassProc(nint hwnd, uint message, nuint w, nint l);
}
