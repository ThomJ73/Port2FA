using System;
using System.Runtime.InteropServices;

namespace Port2FA.Client
{
    /// <summary>P/Invoke-Funktionen.</summary>
    internal static class NativeMethods
    {
        /// <summary>Haengt den Prozess an die Konsole des Elternprozesses an (-1 = ATTACH_PARENT_PROCESS).</summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool AttachConsole(int dwProcessId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DestroyIcon(IntPtr hIcon);
    }
}
