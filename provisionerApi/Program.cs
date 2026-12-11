using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using ProvisionerApi.Auth;
using ProvisionerApi.Endpoints;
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
builder.Services.AddSingleton<RentalProcessor>();
builder.Services.AddSingleton<JobSignal>();
builder.Services.AddHostedService<JobProcessor>();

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

app.MapHealthChecks("/health").AllowAnonymous();
app.MapAuthEndpoints();

var api = app.MapGroup("/api")
    .RequireAuthorization()
    .AddEndpointFilter<CsrfHeaderFilter>();
api.MapTemplateEndpoints();
api.MapNodeEndpoints();
api.MapRentalEndpoints();
api.MapSystemEndpoints();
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
