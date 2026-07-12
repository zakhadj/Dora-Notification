using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DoraIncidentNotification.ViewModels;

namespace DoraIncidentNotification.Views;

/// <summary>
/// Custom-chrome host window (spec section 10.1bis). All chrome mechanics (DWM corner
/// rounding, taskbar-respecting maximize) live here in code-behind since they are pure Win32
/// interop with no business-state dependency.
///
/// Start screen vs. workspace visibility is also driven from code-behind, not a XAML
/// Visibility binding: a binding on MainView using RelativeSource AncestorType=Window (needed
/// because MainView's own DataContext is the nested Main property, not AppShellViewModel
/// itself) silently failed to ever collapse MainView, defaulting to Visibility's own DP
/// default (Visible) regardless of IsWorkspaceActive - confirmed by temporarily binding a
/// visible TextBlock straight to IsWorkspaceActive, which correctly showed "False" while
/// MainView was still rendered on top of StartView. Root cause not fully isolated; switching
/// to an explicit PropertyChanged handler removes the ambiguity entirely.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        StateChanged += (_, _) => UpdateMaximizeIcon();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is AppShellViewModel oldShell)
        {
            oldShell.PropertyChanged -= OnShellPropertyChanged;
        }

        if (e.NewValue is AppShellViewModel newShell)
        {
            newShell.PropertyChanged += OnShellPropertyChanged;
            ApplyWorkspaceVisibility(newShell.IsWorkspaceActive);
        }
    }

    private void OnShellPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AppShellViewModel.IsWorkspaceActive) && sender is AppShellViewModel shell)
        {
            ApplyWorkspaceVisibility(shell.IsWorkspaceActive);
        }
    }

    private void ApplyWorkspaceVisibility(bool isWorkspaceActive)
    {
        StartViewElement.Visibility = isWorkspaceActive ? Visibility.Collapsed : Visibility.Visible;
        MainViewElement.Visibility = isWorkspaceActive ? Visibility.Visible : Visibility.Collapsed;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        var hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);

        const int DwmwaWindowCornerPreference = 33;
        const int DwmwcpRound = 2;
        var preference = DwmwcpRound;
        DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref preference, sizeof(int));
    }

    private void OnAboutClick(object sender, RoutedEventArgs e) => new AboutWindow { Owner = this }.ShowDialog();

    private void OnMinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void UpdateMaximizeIcon()
    {
        MaximizeIcon.Data = WindowState == WindowState.Maximized
            ? Geometry.Parse("M2,0 L9,0 L9,7 M0,2 L7,2 L7,9 L0,9 Z")
            : Geometry.Parse("M0,0 L9,0 L9,9 L0,9 Z");
        MaximizeButton.ToolTip = WindowState == WindowState.Maximized ? "Restaurer" : "Agrandir";
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (DataContext is not AppShellViewModel { IsWorkspaceActive: true } shell)
        {
            return;
        }

        if (!shell.Main.HasUnsavedWork() || !shell.Main.HasUnexportedChanges)
        {
            return;
        }

        var result = MessageBox.Show(
            this,
            "Un brouillon n'a pas été enregistré. Fermer quand même ?",
            "DORA Incident Notification",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        e.Cancel = result != MessageBoxResult.Yes;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WmGetMinMaxInfo = 0x0024;
        if (msg == WmGetMinMaxInfo)
        {
            ApplyWorkAreaToMinMaxInfo(hwnd, lParam);
            handled = true;
        }

        return IntPtr.Zero;
    }

    /// <summary>
    /// Without this, a maximized WPF+WindowChrome window on a multi-monitor setup (or even a
    /// single monitor) can overlap the taskbar or clip its edges: WPF's default maximize sizes
    /// to the full monitor rect, not the work area. We override ptMaxPosition/ptMaxSize with the
    /// actual monitor work area (spec section 10.1bis).
    /// </summary>
    private static void ApplyWorkAreaToMinMaxInfo(IntPtr hwnd, IntPtr lParam)
    {
        const int MonitorDefaultToNearest = 2;
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        if (monitor == IntPtr.Zero)
        {
            return;
        }

        var monitorInfo = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(monitor, ref monitorInfo))
        {
            return;
        }

        var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);

        mmi.ptMaxPosition.X = monitorInfo.rcWork.Left - monitorInfo.rcMonitor.Left;
        mmi.ptMaxPosition.Y = monitorInfo.rcWork.Top - monitorInfo.rcMonitor.Top;
        mmi.ptMaxSize.X = monitorInfo.rcWork.Right - monitorInfo.rcWork.Left;
        mmi.ptMaxSize.Y = monitorInfo.rcWork.Bottom - monitorInfo.rcWork.Top;

        Marshal.StructureToPtr(mmi, lParam, true);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, int flags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;
        public POINT ptMaxPosition;
        public POINT ptMinTrackSize;
        public POINT ptMaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public int dwFlags;
    }
}
