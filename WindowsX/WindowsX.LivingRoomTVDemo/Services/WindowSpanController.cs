using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace WindowsX.LivingRoomTVDemo.Services
{
    internal sealed class WindowSpanController
    {
        private readonly Window _window;
        private Rect _restoreBounds;
        private WindowState _windowState;
        private WindowStyle _windowStyle;
        private ResizeMode _resizeMode;
        private bool _topmost;


        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter,
            int x, int y, int width, int height, uint flags);


        public WindowSpanController(Window window)
        {
            _window = window;
        }

        public bool IsActive { get; private set; }

        public void Enter()
        {
            if (IsActive)
            {
                return;
            }

            _restoreBounds = _window.RestoreBounds;
            _windowState = _window.WindowState;
            _windowStyle = _window.WindowStyle;
            _resizeMode = _window.ResizeMode;
            _topmost = _window.Topmost;
            IsActive = true;

            try
            {
                _window.WindowState = WindowState.Normal;
                _window.WindowStyle = WindowStyle.None;
                _window.ResizeMode = ResizeMode.NoResize;
                _window.Topmost = true;

                // 使用同一坐标体系中的虚拟桌面位置和尺寸，包含左侧、上方的负坐标显示器。
                const int smXVirtualScreen = 76;
                const int smYVirtualScreen = 77;
                const int smCxVirtualScreen = 78;
                const int smCyVirtualScreen = 79;
                const uint swpNoZOrder = 0x0004;
                const uint swpNoActivate = 0x0010;
                if (!SetWindowPos(new WindowInteropHelper(_window).Handle, IntPtr.Zero,
                    GetSystemMetrics(smXVirtualScreen), GetSystemMetrics(smYVirtualScreen),
                    GetSystemMetrics(smCxVirtualScreen), GetSystemMetrics(smCyVirtualScreen),
                    swpNoZOrder | swpNoActivate))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
            }
            catch
            {
                Exit();
                throw;
            }
        }

        public void Exit()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            _window.WindowState = WindowState.Normal;
            _window.WindowStyle = _windowStyle;
            _window.ResizeMode = _resizeMode;
            _window.Topmost = _topmost;
            _window.Left = _restoreBounds.Left;
            _window.Top = _restoreBounds.Top;
            _window.Width = _restoreBounds.Width;
            _window.Height = _restoreBounds.Height;
            _window.WindowState = _windowState;
        }

        public Rect GetPrimaryScreenBounds()
        {
            const int smCxScreen = 0;
            const int smCyScreen = 1;
            Point topLeft = _window.PointFromScreen(new Point(0, 0));
            Point bottomRight = _window.PointFromScreen(new Point(
                GetSystemMetrics(smCxScreen), GetSystemMetrics(smCyScreen)));
            return new Rect(topLeft, bottomRight);
        }
    }
}
