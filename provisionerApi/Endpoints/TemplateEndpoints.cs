using Microsoft.EntityFrameworkCore;
using ProvisionerApi.Auth;
using ProvisionerCore.Data;
using ProvisionerCore.Models;

namespace ProvisionerApi.Endpoints;

public static class TemplateEndpoints
{
    public static void MapTemplateEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/templates");
        // Catalog edits are operator-only; any signed-in user can read it to rent from it.
        var admin = g.MapGroup("").RequireAuthorization(AdminRole.Name);

        g.MapGet("/", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Templates.AsNoTracking()
                .OrderByDescending(t => t.CreatedAt)
                .Select(t => t.ToDto())
                .ToListAsync(ct)));

        admin.MapPost("/", async (TemplateWriteRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var template = new Template
            {
                Name = req.Name,
                Game = req.Game,
                PelicanEggId = req.PelicanEggId,
                DockerImage = req.DockerImage,
                Startup = req.Startup,
                EnvVarsJson = DtoHelpers.EnvToJson(req.Env),
                MemoryMB = req.MemoryMB ?? 2048,
                DiskMB = req.DiskMB ?? 10240,
                CpuPercent = req.CpuPercent ?? 100,
                IsActive = req.IsActive ?? true,
                RequiresEula = req.RequiresEula ?? false,
            };
            db.Templates.Add(template);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/templates/{template.Id}", template.ToDto());
        });

        admin.MapPatch("/{id:int}", async (int id, TemplateWriteRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var t = await db.Templates.FindAsync([id], ct);
            if (t is null) return Results.NotFound();

            if (req.Name is not null) t.Name = req.Name;
            if (req.Game is not null) t.Game = req.Game;
            if (req.PelicanEggId != default) t.PelicanEggId = req.PelicanEggId;
            if (req.DockerImage is not null) t.DockerImage = req.DockerImage;
            if (req.Startup is not null) t.Startup = req.Startup;
            if (req.Env is not null) t.EnvVarsJson = DtoHelpers.EnvToJson(req.Env);
            if (req.MemoryMB is not null) t.MemoryMB = req.MemoryMB.Value;
            if (req.DiskMB is not null) t.DiskMB = req.DiskMB.Value;
            if (req.CpuPercent is not null) t.CpuPercent = req.CpuPercent.Value;
            if (req.IsActive is not null) t.IsActive = req.IsActive.Value;
            if (req.RequiresEula is not null) t.RequiresEula = req.RequiresEula.Value;

            await db.SaveChangesAsync(ct);
            return Results.Ok(t.ToDto());
        });

        admin.MapDelete("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var t = await db.Templates.FindAsync([id], ct);
            if (t is null) return Results.NotFound();
            if (await db.Rentals.AnyAsync(r => r.TemplateId == id, ct))
                return Results.Conflict("Rentals still reference it; deactivate it instead.");
            db.Templates.Remove(t);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}