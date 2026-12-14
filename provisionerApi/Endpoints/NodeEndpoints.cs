using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ProvisionerApi.Auth;
using ProvisionerCore.Data;
using ProvisionerCore.Models;
using ProvisionerCore.Pelican;

namespace ProvisionerApi.Endpoints;

public static class NodeEndpoints
{
    const string Unpaired = "unpaired";

    public static void MapNodeEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/nodes");
        // Catalog edits are operator-only; any signed-in user can read it to rent from it.
        var admin = g.MapGroup("").RequireAuthorization(AdminRole.Name);

        g.MapGet("/", async (ClaimsPrincipal user, AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Nodes.AsNoTracking()
                .UsableBy(user.GetSubject())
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

        // The owner unpairs their PC: its Pelican node goes and the relay agent drops its peer and ports. The row stays
        // (rental history points at it), marked unpaired.
        g.MapDelete("/{id:int}/pairing", async (
            int id, ClaimsPrincipal user, AppDbContext db, PelicanNodeClient pelican, CancellationToken ct) =>
        {
            var subject = user.GetSubject();
            var n = await db.Nodes.FirstOrDefaultAsync(n => n.Id == id && n.OwnerSubject == subject && n.Relay != null, ct);
            if (n is null) return Results.NotFound();
            if (await db.Rentals.AnyAsync(r => r.NodeId == id && r.Status != RentalStatus.Deleted, ct))
                return Results.Conflict("Delete the servers on this PC first.");
            if (n.PelicanNodeId is { } pelicanId) await pelican.DeleteNodeAsync(pelicanId, ct);
            n.PelicanNodeId = null;
            n.Relay = null;
            n.AgentTokenHash = null;
            n.State = Unpaired;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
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

    /// <summary>Operator nodes are open to everyone; a paired PC only to its owner.</summary>
    public static IQueryable<Node> UsableBy(this IQueryable<Node> nodes, string subject) =>
        nodes.Where(n => n.State != Unpaired && (n.OwnerSubject == null || n.OwnerSubject == subject));
}
