
using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace StickLab;

public static class Devices
{
    const int DIGCF_PRESENT = 0x02;
    const int DIGCF_DEVICEINTERFACE = 0x10;

    const uint GENERIC_READ = 0x80000000;

    const uint FILE_SHARE_READ = 0x01;
    const uint FILE_SHARE_WRITE = 0x02;

    const uint OPEN_EXISTING = 3;

    const uint FILE_FLAG_OVERLAPPED =
        0x40000000;

    [StructLayout(LayoutKind.Sequential)]
    struct InterfaceData
    {
        public int Size;
        public Guid Class;
        public int Flags;
        public IntPtr Reserved;
    }

    [DllImport("hid.dll")]
    static extern void HidD_GetHidGuid(
        out Guid guid
    );

    [DllImport(
        "setupapi.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    static extern IntPtr SetupDiGetClassDevs(
        ref Guid guid,
        string? enumerator,
        IntPtr hwnd,
        int flags
    );

    [DllImport(
        "setupapi.dll",
        SetLastError = true)]
    static extern bool SetupDiEnumDeviceInterfaces(
        IntPtr set,
        IntPtr dev,
        ref Guid guid,
        uint index,
        ref InterfaceData data
    );

    [DllImport(
        "setupapi.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    static extern bool SetupDiGetDeviceInterfaceDetail(
        IntPtr set,
        ref InterfaceData data,
        IntPtr detail,
        uint size,
        out uint required,
        IntPtr dev
    );

    [DllImport("setupapi.dll")]
    static extern bool SetupDiDestroyDeviceInfoList(
        IntPtr set
    );

    [DllImport(
        "kernel32.dll",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    static extern SafeFileHandle CreateFile(
        string path,
        uint access,
        uint share,
        IntPtr security,
        uint disposition,
        uint flags,
        IntPtr template
    );

    // ==========================================
    // OPEN DEVICE
    // ==========================================

    public static SafeFileHandle Open(string path)
    {
        return CreateFile(
            path,
            GENERIC_READ,
            FILE_SHARE_READ | FILE_SHARE_WRITE,
            IntPtr.Zero,
            OPEN_EXISTING,
            FILE_FLAG_OVERLAPPED,
            IntPtr.Zero
        );
    }

    // ==========================================
    // ENUMERATE HID DEVICES
    // ==========================================

    public static string[] Find()
    {
        var paths = new List<string>();
        var physical = HidHideManager.PhysicalDevices();

        var log = new List<string>
        {
            $"StickLab HID Scan: {DateTime.Now}",
            ""
        };

        HidD_GetHidGuid(out var guid);

        var set = SetupDiGetClassDevs(
            ref guid,
            null,
            IntPtr.Zero,
            DIGCF_PRESENT |
            DIGCF_DEVICEINTERFACE
        );

        if (set == new IntPtr(-1))
        {
            log.Add(
                "SetupDiGetClassDevs failed: " +
                Marshal.GetLastWin32Error()
            );

            SaveLog(log);

            return paths.ToArray();
        }

        try
        {
            for (uint i = 0; ; i++)
            {
                var data = new InterfaceData
                {
                    Size =
                        Marshal.SizeOf<InterfaceData>()
                };

                bool found =
                    SetupDiEnumDeviceInterfaces(
                        set,
                        IntPtr.Zero,
                        ref guid,
                        i,
                        ref data
                    );

                if (!found)
                {
                    int error =
                        Marshal.GetLastWin32Error();

                    if (error != 259)
                    {
                        log.Add(
                            $"Enumeration error: {error}"
                        );
                    }

                    break;
                }

                SetupDiGetDeviceInterfaceDetail(
                    set,
                    ref data,
                    IntPtr.Zero,
                    0,
                    out uint required,
                    IntPtr.Zero
                );

                if (required == 0)
                    continue;

                var buffer =
                    Marshal.AllocHGlobal(
                        (int)required
                    );

                try
                {
                    Marshal.WriteInt32(
                        buffer,
                        IntPtr.Size == 8 ? 8 : 6
                    );

                    bool success =
                        SetupDiGetDeviceInterfaceDetail(
                            set,
                            ref data,
                            buffer,
                            required,
                            out _,
                            IntPtr.Zero
                        );

                    if (!success)
                        continue;

                    string path =
                        Marshal.PtrToStringUni(
                            IntPtr.Add(buffer, 4)
                        ) ?? "";

                    string lower =
                        path.ToLowerInvariant();

                    log.Add($"HID: {path}");

                    bool sony =
                        lower.Contains("vid_054c");

                    bool ds4 =
                        lower.Contains("pid_05c4") ||
                        lower.Contains("pid_09cc");

                    bool bluetooth =
                        lower.Contains("bth");

                    if (!sony || !ds4 || bluetooth || !physical.ContainsKey(path))
                        continue;

                    log.Add("  DualShock 4 candidate");

                    using var handle = Open(path);

                    if (handle.IsInvalid)
                    {
                        int error =
                            Marshal.GetLastWin32Error();

                        log.Add(
                            $"  Open failed: {error}"
                        );

                        continue;
                    }

                    log.Add("  Open successful");

                    paths.Add(path);
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(set);
        }

        log.Add("");
        log.Add(
            $"Compatible devices: {paths.Count}"
        );

        SaveLog(log);

        return paths.ToArray();
    }

    static void SaveLog(List<string> log)
    {
        try
        {
            File.WriteAllLines(
                "devices.log",
                log
            );
        }
        catch
        {
            // Logging must not prevent device detection.
        }
    }
}
