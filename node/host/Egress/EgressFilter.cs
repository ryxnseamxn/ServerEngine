using System.Net;
using System.Runtime.InteropServices;
using static NodeHost.Egress.WfpNative;

namespace NodeHost.Egress;

/// <summary>
/// Lets QEMU send only WireGuard UDP to the relay. These are WFP filters rather than Windows Firewall rules because
/// QEMU's user networking turns every guest connection into a QEMU connection, and Windows Firewall doesn't filter a
/// program's connections to its own machine: with firewall rules alone the VM reached the host's SMB, RPC and SSH.
/// The filters live in their own sublayer at the highest weight with the hard-action flag, so other rules can't
/// override them, and they persist across reboots.
/// </summary>
public static class EgressFilter
{
    static readonly Guid SubLayerKey = new("6f0d6a52-3a51-4c49-9b8e-0b5f2a7c1d01");
    static readonly Guid PermitRelayKey = new("6f0d6a52-3a51-4c49-9b8e-0b5f2a7c1d02");
    static readonly Guid BlockV4Key = new("6f0d6a52-3a51-4c49-9b8e-0b5f2a7c1d03");
    static readonly Guid BlockV6Key = new("6f0d6a52-3a51-4c49-9b8e-0b5f2a7c1d04");
    const byte UdpProtocol = 17;

    public static void Install(string program, IPEndPoint relay)
    {
        Remove();
        var engine = OpenEngine();
        Check(FwpmGetAppIdFromFileName0(program, out var appId));
        var subLayerName = Marshal.StringToHGlobalUni("OwnBase node VM");
        try
        {
            var subLayer = new SubLayer
            {
                Key = SubLayerKey, Name = subLayerName, Flags = SubLayerPersistent, Weight = ushort.MaxValue,
            };
            Check(FwpmSubLayerAdd0(engine, ref subLayer, IntPtr.Zero));

            var app = new Condition { Field = ConditionAppId, Type = TypeByteBlob, Value = (ulong)appId };
            AddFilter(engine, PermitRelayKey, LayerAleConnectV4, ActionPermit, 15, "OwnBase VM: WireGuard to relay",
                app,
                new Condition { Field = ConditionRemoteAddress, Type = TypeUint32, Value = HostOrder(relay.Address) },
                new Condition { Field = ConditionProtocol, Type = TypeUint8, Value = UdpProtocol },
                new Condition { Field = ConditionRemotePort, Type = TypeUint16, Value = (ulong)relay.Port });
            AddFilter(engine, BlockV4Key, LayerAleConnectV4, ActionBlock, 1, "OwnBase VM: block other IPv4", app);
            AddFilter(engine, BlockV6Key, LayerAleConnectV6, ActionBlock, 1, "OwnBase VM: block IPv6", app);
        }
        finally
        {
            Marshal.FreeHGlobal(subLayerName);
            FwpmFreeMemory0(ref appId);
            FwpmEngineClose0(engine);
        }
    }

    public static void Remove()
    {
        var engine = OpenEngine();
        try
        {
            foreach (var filterKey in new[] { PermitRelayKey, BlockV4Key, BlockV6Key })
            {
                var key = filterKey;
                Check(FwpmFilterDeleteByKey0(engine, ref key), ErrorFilterNotFound);
            }
            var subLayerKey = SubLayerKey;
            Check(FwpmSubLayerDeleteByKey0(engine, ref subLayerKey), ErrorSubLayerNotFound);
        }
        finally
        {
            FwpmEngineClose0(engine);
        }
    }

    static void AddFilter(IntPtr engine, Guid key, Guid layer, uint action, byte weight, string name, params Condition[] conditions)
    {
        int size = Marshal.SizeOf<Condition>();
        var array = Marshal.AllocHGlobal(size * conditions.Length);
        var namePtr = Marshal.StringToHGlobalUni(name);
        try
        {
            for (int i = 0; i < conditions.Length; i++) Marshal.StructureToPtr(conditions[i], array + i * size, false);
            var filter = new Filter
            {
                Key = key, Name = namePtr, Flags = FilterPersistent | FilterClearActionRight,
                Layer = layer, SubLayer = SubLayerKey, WeightType = TypeUint8, WeightValue = weight,
                ConditionCount = (uint)conditions.Length, Conditions = array, Action = action,
            };
            Check(FwpmFilterAdd0(engine, ref filter, IntPtr.Zero, out _));
        }
        finally
        {
            Marshal.FreeHGlobal(array);
            Marshal.FreeHGlobal(namePtr);
        }
    }

    static ulong HostOrder(IPAddress ipv4)
    {
        var b = ipv4.GetAddressBytes();
        return (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]);
    }
}
