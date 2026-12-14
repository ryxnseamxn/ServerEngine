using NodeHost;
using NodeHost.Egress;

// `ownbase-node-host remove-filters` takes the egress filters out (for uninstall); otherwise run as the service.
if (args is ["remove-filters"])
{
    EgressFilter.Remove();
    return;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(o => o.ServiceName = "OwnBaseNode");
builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(45));
builder.Services.AddOptions<NodeHostOptions>()
    .Bind(builder.Configuration.GetSection(NodeHostOptions.Section))
    .Validate(o => System.Net.IPEndPoint.TryParse(o.RelayEndpoint, out _), "NodeHost:RelayEndpoint must be IP:port")
    .ValidateOnStart();
builder.Services.AddHostedService<VmSupervisor>();
builder.Build().Run();
