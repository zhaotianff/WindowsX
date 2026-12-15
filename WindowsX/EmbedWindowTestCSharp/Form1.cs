using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EmbedWindowTestCSharp
{
    public partial class Form1 : Form
    {
        private IntPtr workerW, progman, shellDLL_DefView, original_WorkerW;
        private bool isRaisedDesktopWithLayeredShellView;

        private Process process;

        public Form1()
        {
            InitializeComponent();
        }

        private void InitializeEmbedHwndLayer()
        {
            Logger($"Initializing WorkerW");

            progman = DesktopUtil.GetProgman();
            isRaisedDesktopWithLayeredShellView = WindowUtil.HasExtendedStyle(progman, NativeMethods.WindowStyles.WS_EX_NOREDIRECTIONBITMAP);

            if (isRaisedDesktopWithLayeredShellView)
            {
                Logger("Windows OS Version >= 24H2");
            }
            else
            {
                Logger("Windows OS Version < 24H2");
            }

            Logger("Send 0x052c message to create layered hwnd");
            NativeMethods.SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(0x1), NativeMethods.SendMessageTimeoutFlags.SMTO_NORMAL, 1000, out _);

            NativeMethods.EnumWindows(new NativeMethods.EnumWindowsProc((tophandle, topparamhandle) =>
            {
                IntPtr p = NativeMethods.FindWindowEx(tophandle,
                                            IntPtr.Zero,
                                            "SHELLDLL_DefView",
                                            IntPtr.Zero);

                if (p != IntPtr.Zero)
                {
                    // Gets the WorkerW Window after the current one.
                    workerW = NativeMethods.FindWindowEx(IntPtr.Zero,
                                                    tophandle,
                                                    "WorkerW",
                                                    IntPtr.Zero);
                    shellDLL_DefView = p;

                    Logger("OS version < 24H2 Find WorkerW Hwnd");
                }

                return true;
            }), IntPtr.Zero);

            if (isRaisedDesktopWithLayeredShellView)
            {
                workerW = NativeMethods.FindWindowEx(progman, IntPtr.Zero, "WorkerW", IntPtr.Zero);
                Logger("OS version >= 24H2 Find WorkerW Hwnd");
            }

            Logger("Ignore Windows 7");

            original_WorkerW = DesktopUtil.GetDesktopWorkerW();
            Logger("Get desktop WorkerW Hwnd");
        }

        private void EmbedWindow(IntPtr handle)
        {
            var prct = new NativeMethods.RECT();

            if (!NativeMethods.SetWindowPos(handle, 1, 0, 0, 1920, 1080, (int)NativeMethods.SetWindowPosFlags.SWP_NOACTIVATE))
            {
                Logger("Set Window Pos failed");
            }
            else
            {
                Logger("Set Window Pos Success.X=0,Y=0,Width=1920,Height=1080");
            }

            NativeMethods.MapWindowPoints(handle, workerW, ref prct, 2);

            var success = TryAttachToDesktop(handle);
            Logger($"Attatch to Desktop {(success ? "success" : "fail")}");

            if (!NativeMethods.SetWindowPos(handle, 1, prct.Left, prct.Top, 1920, 1080, (int)(NativeMethods.SetWindowPosFlags.SWP_NOACTIVATE | NativeMethods.SetWindowPosFlags.SWP_NOZORDER)))
            {
                Logger("Failed to set perscreen wallpaper(2)");
            }

            RefreshDesktop();
            Logger("Refresh desktop hwnd");
        }

        private bool TryAttachToDesktop(IntPtr hwnd)
        {
            if (isRaisedDesktopWithLayeredShellView)
            {
                Logger("Attatch to desktop OS Version >= 24H2");

                WindowUtil.SetWindowTransparency(hwnd, 255);

                if (!WindowUtil.TrySetParent(hwnd, progman))
                {
                    Logger("Set parent hwnd failed");
                    return false;
                }

                var windowFlags = (int)(NativeMethods.SetWindowPosFlags.SWP_NOMOVE
                        | NativeMethods.SetWindowPosFlags.SWP_NOSIZE
                        | NativeMethods.SetWindowPosFlags.SWP_NOACTIVATE);

                NativeMethods.SetWindowPos(hwnd, (int)shellDLL_DefView, 0, 0, 0, 0, windowFlags);

                EnsureWorkerWZOrder();
            }
            else
            {
                if (!WindowUtil.TrySetParent(hwnd, workerW))
                {
                    Logger("OS Version < 24H2 Set parent hwnd failed");
                    return false;
                }
            }

            return true;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            process?.CloseMainWindow();
            System.Threading.Thread.Sleep(500);
            RefreshDesktop();
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
            InitializeEmbedHwndLayer();

            var parameters =  "\"\" " + "\"" + Environment.CurrentDirectory + "\\res\\dynamic wallpaper\\default\\default.mp4\"";
            var dynamicDesktopProgram = Environment.CurrentDirectory + "\\WindowsX.DynamicDesktop.exe";
            process = System.Diagnostics.Process.Start(dynamicDesktopProgram, parameters);
            System.Threading.Thread.Sleep(1000);
            EmbedWindow(process.MainWindowHandle);
        }

        private void EnsureWorkerWZOrder()
        {
            if (!isRaisedDesktopWithLayeredShellView)
                return;

            if (WindowUtil.GetLastChildWindow(progman) != workerW)
            {
                Logger("Unexpected WorkerW Z-order.");

                var windowFlags = (int)(NativeMethods.SetWindowPosFlags.SWP_NOMOVE
                    | NativeMethods.SetWindowPosFlags.SWP_NOSIZE
                    | NativeMethods.SetWindowPosFlags.SWP_NOACTIVATE);

                NativeMethods.SetWindowPos(workerW, (int)NativeMethods.HWNDInsertAfter.HWND_BOTTOM, 0, 0, 0, 0, windowFlags);
            }
        }

        public void RefreshDesktop()
        {
            // Otherwise will destroy the current WorkerW
            if (isRaisedDesktopWithLayeredShellView)
                return;

            NativeMethods.SystemParametersInfo(NativeMethods.SPI_SETDESKWALLPAPER, 0, null, NativeMethods.SPIF_UPDATEINIFILE);
        }

        private void Logger(string msg)
        {
            this.listBox1.Items.Add(msg);
            this.listBox1.SelectedItem = msg;
        }
    }
}
