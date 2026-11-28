using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace CampusNet
{
    // Per-user hidden top-level window receives only a request to show the app.
    // Created before MainForm so rapid repeat launches can queue a message.
    internal sealed class SingleInstanceWindow : NativeWindow, IDisposable
    {
        readonly int showMessage;
        internal Action OnShow;

        internal SingleInstanceWindow(string name)
        {
            showMessage = unchecked((int)RegisterWindowMessage(name + "-Show"));
            if (showMessage == 0) throw new InvalidOperationException("无法初始化窗口唤出接口。");
            CreateHandle(new CreateParams { Caption = name + "-Activation", Style = 0 });
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == showMessage)
            {
                var action = OnShow;
                if (action != null) action();
                return;
            }
            base.WndProc(ref message);
        }

        internal static bool RequestShow(string name)
        {
            uint message = RegisterWindowMessage(name + "-Show");
            if (message == 0) return false;
            for (int attempt = 0; attempt < 40; attempt++)
            {
                IntPtr receiver = FindWindow(null, name + "-Activation");
                if (receiver != IntPtr.Zero)
                {
                    uint processId;
                    GetWindowThreadProcessId(receiver, out processId);
                    // A shortcut launch can pass its foreground permission to the
                    // existing process. Do not grant it to unrelated processes.
                    if (processId != 0) AllowSetForegroundWindow(processId);
                    if (PostMessage(receiver, message, IntPtr.Zero, IntPtr.Zero)) return true;
                }
                Thread.Sleep(50);
            }
            return false;
        }

        internal static void Foreground(IntPtr window)
        {
            IntPtr popup = GetLastActivePopup(window);
            SetForegroundWindow(popup != IntPtr.Zero && IsWindowVisible(popup) ? popup : window);
        }

        public void Dispose() { OnShow = null; if (Handle != IntPtr.Zero) DestroyHandle(); }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string message);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string className, string windowName);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(uint processId);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetLastActivePopup(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    }
}
