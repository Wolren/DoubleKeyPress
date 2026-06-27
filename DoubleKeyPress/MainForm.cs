using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace DoubleKeyPress
{
    public class MainForm : Form
    {
        // CONFIGURABLE: Change this VK code to set your base key
        // Examples: Right Alt = 0xA5, P = 0x50, Left Ctrl = 0xA2
        private static readonly int BaseKeyVK = 0xBA;  // Default: Right Alt (RMenu)

        const int WH_KEYBOARD_LL = 13;
        const int WM_KEYDOWN = 0x0100;
        const int WM_KEYUP = 0x0101;
        const int WM_SYSKEYDOWN = 0x0104;
        const int WM_SYSKEYUP = 0x0105;
        const int LLKHF_INJECTED = 0x10;
        const int LLKHF_EXTENDED = 0x01;

        static LowLevelKeyboardProc _proc = HookCallback;
        static IntPtr _hookID = IntPtr.Zero;
        static bool _baseKeyPressed = false;
        static bool _suppressNextUp = false;

        public MainForm()
        {
            this.Text = $"Double Key Press - Base Key {BaseKeyVK:X2} Active";
            this.Size = new System.Drawing.Size(300, 100);
            this.WindowState = FormWindowState.Minimized;
            this.ShowInTaskbar = false;
            this.Load += MainForm_Load;
            this.FormClosing += MainForm_FormClosing;

            _hookID = SetHook(_proc);
        }

        private void MainForm_Load(object? sender, EventArgs e) { }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            UnhookWindowsHookEx(_hookID);
        }

        private static IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (Process curProcess = Process.GetCurrentProcess())
            {
                ProcessModule? curModule = curProcess.MainModule;
                if (curModule is null)
                    return IntPtr.Zero;

                return SetWindowsHookEx(WH_KEYBOARD_LL, proc,
                    GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int vkCode = Marshal.ReadInt32(lParam);

                int flags = Marshal.ReadInt32(lParam + 8);
                bool isInjected = (flags & LLKHF_INJECTED) != 0;
                bool isExtended = (flags & LLKHF_EXTENDED) != 0;

                if (isInjected)
                {
                    return CallNextHookEx(_hookID, nCode, wParam, lParam);
                }

                bool isDown = (wParam == (IntPtr)WM_KEYDOWN || wParam == (IntPtr)WM_SYSKEYDOWN);
                bool isUp = (wParam == (IntPtr)WM_KEYUP || wParam == (IntPtr)WM_SYSKEYUP);

                // Get scan code for OEM key support
                int scanCode = Marshal.ReadInt32(lParam + 4) & 0xFF;

                // Base key detection (configurable VK code)
                if (vkCode == BaseKeyVK)
                {
                    // For right-side modifiers (extended keys), check the extended flag
                    bool isBaseKeyExtended = isExtended;  // Assume extended for right modifiers; adjust if needed
                    if ((BaseKeyVK >= 0xA0 && BaseKeyVK <= 0xA5) || BaseKeyVK == 0x5B || BaseKeyVK == 0x5C)  // Modifiers/arrows
                    {
                        isBaseKeyExtended = isExtended;
                    }

                    if (isDown && (isBaseKeyExtended ? isExtended : true))
                    {
                        _baseKeyPressed = true;
                        _suppressNextUp = false;
                        return (IntPtr)1;  // Suppress base key down
                    }
                    else if (isUp && (isBaseKeyExtended ? isExtended : true))
                    {
                        _baseKeyPressed = false;
                        if (_suppressNextUp)
                        {
                            _suppressNextUp = false;
                            return (IntPtr)1;  // Suppress base key up if double press occurred
                        }
                        return (IntPtr)0;
                    }
                }

                // If base key is held and another key is pressed down
                if (_baseKeyPressed && isDown && vkCode != BaseKeyVK)
                {
                    _suppressNextUp = true;

                    // Send the key twice using scan code for OEM compatibility
                    SendKeyViaScanCode(vkCode, scanCode);
                    Thread.Sleep(30);  // Delay between double presses
                    SendKeyViaScanCode(vkCode, scanCode);

                    return (IntPtr)1;  // Suppress original down
                }

                // Suppress the corresponding key up if we handled the down
                if (_suppressNextUp && isUp && vkCode != BaseKeyVK)
                {
                    _suppressNextUp = false;
                    return (IntPtr)1;  // Suppress original up
                }
            }

            return CallNextHookEx(_hookID, nCode, wParam, lParam);
        }

        private static void SendKeyViaScanCode(int vkCode, int scanCode)
        {
            // Key down with scan code (for OEM keys)
            keybd_event((byte)vkCode, (byte)scanCode, KEYEVENTF_SCANCODE, IntPtr.Zero);
            Thread.Sleep(10);  // Brief hold
            // Key up with scan code
            keybd_event((byte)vkCode, (byte)scanCode, KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP, IntPtr.Zero);
        }

        #region WinAPI Imports

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook,
            LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode,
            IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, IntPtr dwExtraInfo);

        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_SCANCODE = 0x0008;  // Use scan code for OEM keys

        #endregion
    }
}
