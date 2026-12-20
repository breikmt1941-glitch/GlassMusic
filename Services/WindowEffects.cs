using System.Runtime.InteropServices;
using System.Windows;

namespace GlassMusic.Services;
internal static class WindowEffects
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int ACCENT_ENABLE_ACRYLICBLURBEHIND = 4;
    [StructLayout(LayoutKind.Sequential)] private struct AccentPolicy { public int AccentState; public int AccentFlags; public int GradientColor; public int AnimationId; }
    [StructLayout(LayoutKind.Sequential)] private struct WindowCompositionAttributeData { public int Attribute; public IntPtr Data; public int SizeOfData; }
    [DllImport("user32.dll")] private static extern int SetWindowCompositionAttribute(IntPtr hwnd, ref WindowCompositionAttributeData data);
    [DllImport("user32.dll", EntryPoint = "GetWindowLong")] private static extern int GetWindowLong32(IntPtr hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLong")] private static extern int SetWindowLong32(IntPtr hwnd, int index, int value);
    public static void EnableAcrylic(Window window)
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        try
        {
            var accent = new AccentPolicy { AccentState = ACCENT_ENABLE_ACRYLICBLURBEHIND, AccentFlags = 2, GradientColor = unchecked((int)0xCC101014) };
            var size = Marshal.SizeOf<AccentPolicy>(); var ptr = Marshal.AllocHGlobal(size);
            try { Marshal.StructureToPtr(accent, ptr, false); var data = new WindowCompositionAttributeData { Attribute = 19, Data = ptr, SizeOfData = size }; SetWindowCompositionAttribute(hwnd, ref data); }
            finally { Marshal.FreeHGlobal(ptr); }
            var ex = GetWindowLong32(hwnd, GWL_EXSTYLE); SetWindowLong32(hwnd, GWL_EXSTYLE, ex | WS_EX_TOOLWINDOW);
        }
        catch { /* Keep the dark translucent fallback surface. */ }
    }
}
