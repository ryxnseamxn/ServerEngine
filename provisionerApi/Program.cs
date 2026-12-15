using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using ProvisionerApi.Auth;
using ProvisionerApi.Endpoints;
using ProvisionerApi.Pairing;
using ProvisionerApi.Relay;
using ProvisionerApi.Provisioning;
using ProvisionerCore;
using ProvisionerCore.Data;
using ProvisionerCore.Pelican;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connStr = builder.Configuration.GetConnectionString("Provisioner")
    ?? throw new InvalidOperationException("ConnectionStrings:Provisioner is not configured");

builder.Services.AddProvisionerData(connStr);
builder.Services.AddSingleton(builder.Configuration.GetSection("Pelican").Get<PelicanOptions>() ?? new PelicanOptions());
builder.Services.AddHttpClient<IPelicanClient, PelicanApplicationClient>();
builder.Services.AddHttpClient<PelicanPowerClient>();
builder.Services.AddHttpClient<PelicanUserClient>();
builder.Services.AddHttpClient<PelicanNodeClient>();
builder.Services.Configure<RelayOptions>(builder.Configuration.GetSection(RelayOptions.Section));
builder.Services.AddScoped<PairedNodeFactory>();
builder.Services.AddPairingRateLimits();
builder.Services.AddSingleton<RentalProcessor>();
builder.Services.AddSingleton<JobSignal>();
builder.Services.AddHostedService<JobProcessor>();
builder.Services.AddHttpClient(nameof(NodeHeartbeat));
builder.Services.AddHostedService<NodeHeartbeat>();

builder.Services.AddDataProtection().PersistKeysToDbContext<AppDbContext>();
builder.Services.AddZitadelAuth(builder.Configuration);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(o => o.WithTitle("Provisioner API").WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient));
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapAuthEndpoints();
app.MapPairingDeviceEndpoints();
app.MapRelayEndpoints();

var api = app.MapGroup("/api")
    .RequireAuthorization()
    .AddEndpointFilter<CsrfHeaderFilter>();
api.MapTemplateEndpoints();
api.MapNodeEndpoints();
api.MapRentalEndpoints();
api.MapSystemEndpoints();
api.MapPairingOwnerEndpoints();
api.MapFallback(() => Results.NotFound());

// Client-side routes load the SPA; real files and /api are matched first.
app.MapFallbackToFile("index.html");

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();

public partial class Program;
