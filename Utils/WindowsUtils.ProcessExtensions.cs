

using System.Diagnostics;
using System.Management;
using System.Numerics;
using System.Runtime.InteropServices;

namespace YuumiBot
{
    public static partial class WindowsUtils
    {

        #region DllImports
        private const int SW_SHOWNORMAL = 1;

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool ShowWindow(IntPtr hwnd, int nCmdShow);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr GetForegroundWindow();
        #endregion

        /// <summary>
        /// Focuses process's main window
        /// </summary>
        public static Process BringToFront(this Process p)
        {
            if (p == default(Process))
            {
                throw new NullReferenceException("Process cannot be null");
            }
            ShowWindow(p.MainWindowHandle, SW_SHOWNORMAL);
            SetForegroundWindow(p.MainWindowHandle); //inconsistent, can run later. cuz not same thread.
            while (GetForegroundWindow() != p.MainWindowHandle) // so we freeze this thread
            {
                Thread.Sleep(10);
            }
            return p;
        }


        #region DllImports
        /// <summary>
        /// Helper class containing User32 API functions
        /// </summary>
        private class User32
        {
            [StructLayout(LayoutKind.Sequential)]
            public struct RECT
            {
                public int Left;
                public int Top;
                public int Right;
                public int Bottom;
            }

            [DllImport("user32.dll")]
            public static extern IntPtr GetDesktopWindow();
            [DllImport("user32.dll")]
            public static extern IntPtr GetWindowDC(IntPtr hWnd);
            [DllImport("user32.dll")]
            public static extern IntPtr ReleaseDC(IntPtr hWnd, IntPtr hDC);
            [DllImport("user32.dll")]
            public static extern IntPtr GetWindowRect(IntPtr hWnd, ref RECT rect);
        }
        #endregion

        // NOT HANDLE but mainWindowHandle
        // CAREFUL, minimized windows will return wrong values (x = -32000, y = -32000) etc...
        public static Vector4 GetBounds(this Process process)
        {
            var rect = new User32.RECT();
            User32.GetWindowRect(process.MainWindowHandle, ref rect);
            var bounds = new Vector4(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top);
            return bounds;
        }


        // from http://intellitect.com/enumerating-process-getprocesses-fails-on-vista/
        private static Process[] GetAccessibleProcesses() //cuz system process will deny acess
        {
            Process[] processes = Process.GetProcesses().Where(p =>
            {
                bool hasException = false;
                try { IntPtr x = p.Handle; }
                catch { hasException = true; }
                return !hasException;
            }).ToArray();
            return processes;
        }
        public static Process GetMainWindow(this Process p)
        {
            if (p.MainWindowHandle == IntPtr.Zero)
                throw new Exception("Process " + p.ProcessName + " has no main window.");

            return GetAccessibleProcesses().Single(x => x.MainWindowHandle == p.MainWindowHandle);
        }
        public static Process GetGUIWindow(this Process p)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Finds process by EXACT name
        /// Dont confuse "Name" with "Title"
        /// PS : to know "Name" in windows, go to task_manager => details. dont include format (".exe")
        /// </summary>
        public static Process[] GetProcessesByName(string name)
        {
            var process = Process.GetProcessesByName(name);
            return process;
        }
        public static Process GetProcessByName(string name)
        {
            var p = GetProcessesByName(name).FirstOrDefault();
            if (p is null)
                throw new Exception("No running process called " + name + ".");
            return p;
        }
        /// <summary>
        /// Finds process by name (or closest name)
        /// </summary>
        // example : FindProcessesByName("League of Legends").FirstOrDefault();
        // Dont confuse "Name" with "Title"
        public static Process[] FindProcessesByName(string title)
        {
            var match = new List<Process>();
            var allProcesses = Process.GetProcesses();
            foreach (var process in allProcesses)
            {
                var contains = process.ProcessName.Contains(title);
                if (contains)
                {
                    match.Add(process);
                }
            }
            return match.ToArray();
        }

        public static IList<Process> GetChildProcesses(this Process process)
        {
            return new ManagementObjectSearcher(
                    $"Select * From Win32_Process Where ParentProcessID={process.Id}")
                .Get()
                .Cast<ManagementObject>()
                .Select(mo =>
                    Process.GetProcessById(Convert.ToInt32(mo["ProcessID"])))
                .ToList();
        }

        // from https://stackoverflow.com/a/2336322
        #region FindParentProcess
        /*private static string FindIndexedProcessName(int pid)
        {
            var processName = Process.GetProcessById(pid).ProcessName;
            var processesByName = Process.GetProcessesByName(processName);
            string processIndexdName = null;

            for (var index = 0; index < processesByName.Length; index++)
            {
                processIndexdName = index == 0 ? processName : processName + "#" + index;
                var processId = new PerformanceCounter("Process", "ID Process", processIndexdName);
                if ((int)processId.NextValue() == pid)
                {
                    return processIndexdName;
                }
            }

            return processIndexdName;
        }

        private static Process FindPidFromIndexedProcessName(string indexedProcessName)
        {
            var parentId = new PerformanceCounter("Process", "Creating Process ID", indexedProcessName);
            return Process.GetProcessById((int)parentId.NextValue());
        }

        public static Process Parent(this Process process)
        {
            return FindPidFromIndexedProcessName(FindIndexedProcessName(process.Id));
        }*/
        #endregion

    }
}
