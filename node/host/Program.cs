using NodeHost;
using NodeHost.Egress;
using NodeHost.Pairing;
using NodeHost.Setup;

// The installer runs the setup commands elevated; with no command, this is the service.
switch (args)
{
    case ["check"]:
        var readiness = Prerequisites.Check();
        Console.WriteLine(Prerequisites.Describe(readiness));
        return (int)readiness;
    case ["install"]:
        ServiceSetup.Install(SetupOptions());
        return 0;
    case ["stop"]:
        ServiceSetup.Stop();
        return 0;
    case ["uninstall", .. var flags]:
        ServiceSetup.Uninstall(SetupOptions(), deleteData: flags.Contains("--delete-data"));
        return 0;
    case ["remove-filters"]:
        EgressFilter.Remove();
        return 0;
}

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(o => o.ServiceName = ServiceSetup.ServiceName);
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
return 0;

static NodeHostOptions SetupOptions() =>
    new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "appsettings.json"), optional: true)
        .Build()
        .GetSection(NodeHostOptions.Section).Get<NodeHostOptions>() ?? new NodeHostOptions();
