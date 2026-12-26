using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public class CenterApp : NativeWindow {
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern uint RegisterWindowMessage(string lpString);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);
    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    private const int HOTKEY_ID = 1;
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_ALT = 0x0001;
    private const uint VK_C = 0x43;

    private uint taskbarCreatedMsg;
    private NotifyIcon trayIcon;
    private Icon trayIconHandle;
    private bool hotkeyRegistered;

    public void SetupApp() {
        CreateHandle(new CreateParams());
        taskbarCreatedMsg = RegisterWindowMessage("TaskbarCreated");
        hotkeyRegistered = RegisterHotKey(this.Handle, HOTKEY_ID, MOD_ALT, VK_C);

        ContextMenu trayMenu = new ContextMenu();
        trayMenu.MenuItems.Add("Center Active Window (Alt+C)", (s, e) => CenterActive());
        trayMenu.MenuItems.Add("-");
        trayMenu.MenuItems.Add("Exit", (s, e) => ExitApp());

        trayIconHandle = LoadTrayIcon();

        trayIcon = new NotifyIcon {
            Text = "Window Centerer",
            ContextMenu = trayMenu,
            Icon = trayIconHandle,
            Visible = true
        };
        trayIcon.DoubleClick += (s, e) => CenterActive();
    }

    private Icon LoadTrayIcon() {
        // 1. Try embedded resource first
        try {
            var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico");
            if (stream != null) {
                using (stream) {
                    return new Icon(stream);
                }
            }
        } catch { }

        // 2. Fall back to app.ico beside the .exe (not CWD / System32)
        string iconPath = Path.Combine(AppContext.BaseDirectory, "app.ico");
        if (File.Exists(iconPath)) {
            try {
                return new Icon(iconPath);
            } catch { }
        }

        // 3. Default system icon
        return SystemIcons.Application;
    }

    private void ExitApp() {
        if (hotkeyRegistered) {
            UnregisterHotKey(this.Handle, HOTKEY_ID);
            hotkeyRegistered = false;
        }

        if (trayIcon != null) {
            trayIcon.Visible = false;
            trayIcon.Dispose();
            trayIcon = null;
        }

        if (trayIconHandle != null && trayIconHandle != SystemIcons.Application) {
            trayIconHandle.Dispose();
            trayIconHandle = null;
        }

        DestroyHandle();
        Application.ExitThread();
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID) {
            CenterActive();
        } else if (m.Msg == taskbarCreatedMsg && trayIcon != null) {
            trayIcon.Visible = false;
            trayIcon.Visible = true;
        }
        base.WndProc(ref m);
    }

    private void CenterActive() {
        IntPtr hwnd = GetForegroundWindow();
        if (hwnd == IntPtr.Zero) return;

        RECT rc;
        if (!GetWindowRect(hwnd, out rc)) return;

        int width = rc.Right - rc.Left;
        int height = rc.Bottom - rc.Top;

        IntPtr hMonitor = MonitorFromWindow(hwnd, 2);
        MONITORINFO mi = new MONITORINFO();
        mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
        if (GetMonitorInfo(hMonitor, ref mi)) {
            int monWidth = mi.rcWork.Right - mi.rcWork.Left;
            int monHeight = mi.rcWork.Bottom - mi.rcWork.Top;

            int x = mi.rcWork.Left + (monWidth - width) / 2;
            int y = mi.rcWork.Top + (monHeight - height) / 2;

            SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0004 | 0x0010);
        }
    }

    [STAThread]
    static void Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        CenterApp app = new CenterApp();
        app.SetupApp();
        Application.Run();
    }
}