using Microsoft.EntityFrameworkCore;
using ProvisionerApi.Auth;
using ProvisionerCore.Data;
using ProvisionerCore.Models;

namespace ProvisionerApi.Endpoints;

public static class NodeEndpoints
{
    public static void MapNodeEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/nodes");
        // Catalog edits are operator-only; any signed-in user can read it to rent from it.
        var admin = g.MapGroup("").RequireAuthorization(AdminRole.Name);

        g.MapGet("/", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Nodes.AsNoTracking()
                .OrderBy(n => n.CreatedAt)
                .Select(n => n.ToDto())
                .ToListAsync(ct)));

        admin.MapPost("/", async (NodeWriteRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var node = new Node
            {
                Name = req.Name,
                Pool = req.Pool ?? "bare-metal",
                PelicanNodeId = req.PelicanNodeId,
                State = req.State ?? "available",
                MemoryMB = req.MemoryMB ?? 8192,
                DiskMB = req.DiskMB ?? 102400,
                CpuPercent = req.CpuPercent ?? 100,
            };
            db.Nodes.Add(node);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/nodes/{node.Id}", node.ToDto());
        });

        admin.MapPatch("/{id:int}", async (int id, NodeWriteRequest req, AppDbContext db, CancellationToken ct) =>
        {
            var n = await db.Nodes.FindAsync([id], ct);
            if (n is null) return Results.NotFound();

            if (req.Name is not null) n.Name = req.Name;
            if (req.Pool is not null) n.Pool = req.Pool;
            if (req.PelicanNodeId.HasValue) n.PelicanNodeId = req.PelicanNodeId;
            if (req.State is not null) n.State = req.State;
            if (req.MemoryMB is not null) n.MemoryMB = req.MemoryMB.Value;
            if (req.DiskMB is not null) n.DiskMB = req.DiskMB.Value;
            if (req.CpuPercent is not null) n.CpuPercent = req.CpuPercent.Value;

            await db.SaveChangesAsync(ct);
            return Results.Ok(n.ToDto());
        });

        admin.MapDelete("/{id:int}", async (int id, AppDbContext db, CancellationToken ct) =>
        {
            var n = await db.Nodes.FindAsync([id], ct);
            if (n is null) return Results.NotFound();
            if (await db.Rentals.AnyAsync(r => r.NodeId == id, ct))
                return Results.Conflict("Rentals still reference it; change its state instead.");
            db.Nodes.Remove(n);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });
    }
}