using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ProvisionerApi.Auth;
using ProvisionerApi.Provisioning;
using ProvisionerCore.Data;
using ProvisionerCore.Models;

namespace ProvisionerApi.Endpoints;

public static class RentalEndpoints
{
    public static void MapRentalEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/rentals");

        g.MapPost("/", async (
            RentalCreateRequest req, ClaimsPrincipal user, AppDbContext db, JobSignal signal, CancellationToken ct) =>
        {
            var template = await db.Templates.FindAsync([req.TemplateId], ct);
            if (template is null || !template.IsActive)
                return Results.NotFound($"Template {req.TemplateId} not found or inactive");
            if (template.RequiresEula && !req.AcceptEula)
                return Results.BadRequest("Accept the EULA to rent this server.");
            if (user.GetVerifiedEmail() is not { } email)
                return Results.BadRequest(
                    "Your server's control panel needs a verified email. Verify your email, then sign out and in again.");

            var node = await db.Nodes.UsableBy(user.GetSubject()).FirstOrDefaultAsync(n => n.Id == req.NodeId, ct);
            if (node is null)
                return Results.NotFound($"Node {req.NodeId} not found");
            if (!node.IsOnline(DateTime.UtcNow))
                return Results.Conflict($"{node.Name} is offline. Make sure the PC is on and OwnBase is running, then try again.");

            var rental = new Rental
            {
                Tenant = user.GetSubject(),
                TenantEmail = email,
                Template = template,
                Node = node,
                Status = RentalStatus.Queued,
                EulaAcceptedAt = template.RequiresEula ? DateTime.UtcNow : null,
            };
            db.Rentals.Add(rental);
            db.RentalJobs.Add(new RentalJob { Rental = rental, Action = RentalAction.Provision });
            await db.SaveChangesAsync(ct);
            signal.Notify();

            return Results.Accepted($"/api/rentals/{rental.Id}", rental.ToDto());
        });

        g.MapGet("/", async (ClaimsPrincipal user, AppDbContext db, CancellationToken ct) =>
            Results.Ok(await RentalsOwnedBy(user, db)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => r.ToDto())
                .ToListAsync(ct)));

        g.MapGet("/{id:int}", async (int id, ClaimsPrincipal user, AppDbContext db, CancellationToken ct) =>
        {
            var r = await RentalsOwnedBy(user, db).FirstOrDefaultAsync(r => r.Id == id, ct);
            return r is null ? Results.NotFound() : Results.Ok(r.ToDto());
        });

        g.MapPost("/{id:int}/actions", async (
            int id, RentalActionRequest req, ClaimsPrincipal user, AppDbContext db, JobSignal signal,
            CancellationToken ct) =>
        {
            if (!TryParseControlAction(req.Action, out var action))
                return Results.BadRequest($"Unknown action '{req.Action}'");

            var rental = await RentalsOwnedBy(user, db).FirstOrDefaultAsync(r => r.Id == id, ct);
            if (rental is null) return Results.NotFound();

            db.RentalJobs.Add(new RentalJob { RentalId = rental.Id, Action = action });
            await db.SaveChangesAsync(ct);
            signal.Notify();

            return Results.Accepted($"/api/rentals/{rental.Id}", rental.ToDto());
        });
    }

    private static IQueryable<Rental> RentalsOwnedBy(ClaimsPrincipal user, AppDbContext db)
    {
        var tenant = user.GetSubject();
        return db.Rentals.AsNoTracking()
            .Include(r => r.Template)
            .Include(r => r.Node)
            .Where(r => r.Tenant == tenant);
    }

    // Provision is only ever queued by rental creation, never requested by a client.
    private static bool TryParseControlAction(string value, out RentalAction action) =>
        Enum.TryParse(value, ignoreCase: true, out action)
        && Enum.IsDefined(action)
        && action != RentalAction.Provision;
}
