using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace NodeHost.Vm;

/// <summary>A Windows job object that kills its processes when the host exits, so a crashed host can't orphan QEMU.</summary>
public sealed class KillOnCloseJob : IDisposable
{
    const int ExtendedLimitInformation = 9;
    const uint LimitKillOnJobClose = 0x2000;

    [StructLayout(LayoutKind.Explicit, Size = 144)]
    struct ExtendedLimits
    {
        [FieldOffset(16)] public uint LimitFlags;
    }

    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateJobObject(IntPtr attributes, string? name);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref ExtendedLimits info, int size);
    [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

    readonly IntPtr _handle;

    public KillOnCloseJob()
    {
        _handle = CreateJobObject(IntPtr.Zero, null);
        if (_handle == IntPtr.Zero) throw new Win32Exception();
        var limits = new ExtendedLimits { LimitFlags = LimitKillOnJobClose };
        if (!SetInformationJobObject(_handle, ExtendedLimitInformation, ref limits, Marshal.SizeOf<ExtendedLimits>()))
            throw new Win32Exception();
    }

    public void Add(Process process)
    {
        if (!AssignProcessToJobObject(_handle, process.Handle)) throw new Win32Exception();
    }

    public void Dispose() => CloseHandle(_handle);
}
