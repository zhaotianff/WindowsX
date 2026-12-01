using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EmbedWindowTestCSharp
{
    public static class WindowClassExclusions
    {
        public static HashSet<string> DesktopClasses => new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // Desktop
            "WorkerW",
            "Progman",
            // Startmeu, taskview (win10), action center etc
            "Windows.UI.Core.CoreWindow",
            // Alt+tab screen (win10)
            "MultitaskingViewFrame",
            // Taskview (win11)
            "XamlExplorerHostIslandWindow",
            // Widget window (win11)
            "WindowsDashboard",
            // Taskbar(s)
            "Shell_TrayWnd",
            "Shell_SecondaryTrayWnd",
            // Systray notifyicon expanded popup
            "NotifyIconOverflowWindow",
            // Rainmeter widgets
            "RainmeterMeterWindow",
            // Coodesker, ref: https://github.com/rocksdanister/lively/issues/760
            "_cls_desk_"
        };
    }
}
