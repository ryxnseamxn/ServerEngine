using NodeHost;
using NodeHost.Egress;
using NodeHost.Pairing;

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
    .Validate(o => Uri.TryCreate(o.ApiUrl, UriKind.Absolute, out var u) && u.Scheme == "https", "NodeHost:ApiUrl must be the app's https URL")
    .ValidateOnStart();
builder.Services.AddHttpClient<PairingClient>((sp, http) =>
    http.BaseAddress = new Uri(sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<NodeHostOptions>>().Value.ApiUrl));
builder.Services.AddSingleton<Pairer>();
builder.Services.AddHostedService<VmSupervisor>();
builder.Build().Run();
