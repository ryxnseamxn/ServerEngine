using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NodeHost.Egress;

// Windows Filtering Platform declarations (fwpmtypes.h / fwpmu.h), x64 layouts only.
internal static class WfpNative
{
    public static readonly Guid LayerAleConnectV4 = new("c38d57d1-05a7-4c33-904f-7fbceee60e82");
    public static readonly Guid LayerAleConnectV6 = new("4a72393b-319f-44bc-84c3-ba54dcb3b6b4");
    public static readonly Guid ConditionAppId = new("d78e1e87-8644-4ea5-9437-d809ecefc971");
    public static readonly Guid ConditionRemoteAddress = new("b235ae9a-1d64-49b8-a44c-5ff3d9095045");
    public static readonly Guid ConditionProtocol = new("3971ef2b-623e-4f9a-8cb1-6e79b806b9a7");
    public static readonly Guid ConditionRemotePort = new("c35a604d-d22b-4e1a-91b4-68f674ee674b");

    public const uint TypeUint8 = 1, TypeUint16 = 2, TypeUint32 = 3, TypeByteBlob = 12;
    public const uint ActionBlock = 0x1001, ActionPermit = 0x1002;
    public const uint FilterPersistent = 0x1, FilterClearActionRight = 0x8, SubLayerPersistent = 0x1;
    public const int ErrorFilterNotFound = unchecked((int)0x80320003), ErrorSubLayerNotFound = unchecked((int)0x80320007);
    const uint RpcAuthnWinNT = 10;

    [StructLayout(LayoutKind.Explicit, Size = 72)]
    public struct SubLayer
    {
        [FieldOffset(0)] public Guid Key;
        [FieldOffset(16)] public IntPtr Name;
        [FieldOffset(32)] public uint Flags;
        [FieldOffset(64)] public ushort Weight;
    }

    [StructLayout(LayoutKind.Explicit, Size = 40)]
    public struct Condition
    {
        [FieldOffset(0)] public Guid Field;
        [FieldOffset(16)] public uint Match;
        [FieldOffset(24)] public uint Type;
        [FieldOffset(32)] public ulong Value;
    }

    [StructLayout(LayoutKind.Explicit, Size = 200)]
    public struct Filter
    {
        [FieldOffset(0)] public Guid Key;
        [FieldOffset(16)] public IntPtr Name;
        [FieldOffset(32)] public uint Flags;
        [FieldOffset(64)] public Guid Layer;
        [FieldOffset(80)] public Guid SubLayer;
        [FieldOffset(96)] public uint WeightType;
        [FieldOffset(104)] public ulong WeightValue;
        [FieldOffset(112)] public uint ConditionCount;
        [FieldOffset(120)] public IntPtr Conditions;
        [FieldOffset(128)] public uint Action;
    }

    [DllImport("fwpuclnt.dll", CharSet = CharSet.Unicode)]
    static extern int FwpmEngineOpen0(string? server, uint authn, IntPtr identity, IntPtr session, out IntPtr engine);
    [DllImport("fwpuclnt.dll")] public static extern int FwpmEngineClose0(IntPtr engine);
    [DllImport("fwpuclnt.dll")] public static extern int FwpmSubLayerAdd0(IntPtr engine, ref SubLayer s, IntPtr sd);
    [DllImport("fwpuclnt.dll")] public static extern int FwpmSubLayerDeleteByKey0(IntPtr engine, ref Guid key);
    [DllImport("fwpuclnt.dll")] public static extern int FwpmFilterAdd0(IntPtr engine, ref Filter f, IntPtr sd, out ulong id);
    [DllImport("fwpuclnt.dll")] public static extern int FwpmFilterDeleteByKey0(IntPtr engine, ref Guid key);
    [DllImport("fwpuclnt.dll", CharSet = CharSet.Unicode)]
    public static extern int FwpmGetAppIdFromFileName0(string file, out IntPtr appId);
    [DllImport("fwpuclnt.dll")] public static extern void FwpmFreeMemory0(ref IntPtr p);

    public static IntPtr OpenEngine()
    {
        Check(FwpmEngineOpen0(null, RpcAuthnWinNT, IntPtr.Zero, IntPtr.Zero, out var engine));
        return engine;
    }

    public static void Check(int result, params int[] ignored)
    {
        if (result != 0 && !ignored.Contains(result)) throw new Win32Exception(result);
    }
}
