using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProvisionerApi.Auth;
using ProvisionerApi.Endpoints;
using ProvisionerApi.Relay;
using ProvisionerCore.Data;
using ProvisionerCore.Models;
using ProvisionerCore.Pelican;

namespace ProvisionerApi.Pairing;

/// <summary>
/// Device-code pairing. The host service (no account) starts a pairing and polls for its result; the PC's owner,
/// signed in, looks it up by user code and approves it. See docs/node-pairing.md.
/// </summary>
public static class PairingEndpoints
{
    static readonly TimeSpan PairingLifetime = TimeSpan.FromMinutes(15);
    const int PollIntervalSeconds = 5, MaxPorts = 50, MaxDiskMB = 30720, MinMemoryMB = 2048, VmOverheadMB = 1024;
    // The data disk holds what the owner shares plus room for ext4 metadata and wings' own files.
    const int DataDiskOverheadMB = 1024;
    public const string StartLimit = "pairing-start", OwnerLimit = "pairing-owner";

    /// <summary>Called by host services, which have no session: outside the cookie-authenticated /api group.</summary>
    public static void MapPairingDeviceEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/node-pairing").AllowAnonymous();
        g.MapPost("/", StartAsync).RequireRateLimiting(StartLimit);
        g.MapPost("/token", CollectAsync).RequireRateLimiting(StartLimit);
    }

    /// <summary>Called from the approval page by the signed-in owner.</summary>
    public static void MapPairingOwnerEndpoints(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/node-pairing").RequireRateLimiting(OwnerLimit);
        g.MapGet("/{userCode}", DetailsAsync);
        g.MapPost("/{userCode}/approve", ApproveAsync);
    }

    static async Task<IResult> StartAsync(PairingStartRequest req, AppDbContext db, CancellationToken ct)
    {
        if (!PairingSecrets.IsWireGuardKey(req.WireGuardPublicKey))
            return Results.BadRequest("wireGuardPublicKey must be a base64 32-byte key");
        if (req.Cpus < 1 || req.MemoryMB < MinMemoryMB || req.DiskMB < 1)
            return Results.BadRequest("cpus, memoryMB and diskMB must describe the PC");

        var now = DateTime.UtcNow;
        await db.NodePairings.Where(p => p.NodeId == null && p.ExpiresAt < now).ExecuteDeleteAsync(ct);

        var deviceCode = PairingSecrets.NewToken();
        var pairing = new NodePairing
        {
            DeviceCodeHash = PairingSecrets.Hash(deviceCode),
            UserCode = PairingSecrets.NewUserCode(),
            WireGuardPublicKey = req.WireGuardPublicKey,
            Hostname = new string(req.Hostname.Where(c => char.IsAsciiLetterOrDigit(c) || c == '-').Take(63).ToArray()),
            Cpus = req.Cpus, MemoryMB = req.MemoryMB, DiskMB = req.DiskMB,
            ExpiresAt = now + PairingLifetime,
        };
        db.NodePairings.Add(pairing);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new PairingStartResponse(deviceCode, pairing.UserCode, (int)PairingLifetime.TotalSeconds, PollIntervalSeconds));
    }

    /// <summary>202 while waiting, 410 once expired, and the node's bundle exactly once after approval.</summary>
    static async Task<IResult> CollectAsync(
        PairingTokenRequest req, AppDbContext db, PelicanNodeClient pelican, IOptions<RelayOptions> relay, CancellationToken ct)
    {
        var hash = PairingSecrets.Hash(req.DeviceCode ?? "");
        var pairing = await db.NodePairings.Include(p => p.Node).FirstOrDefaultAsync(p => p.DeviceCodeHash == hash, ct);
        if (pairing is null) return Results.NotFound();
        if (pairing.Node is not { } node)
            return pairing.ExpiresAt < DateTime.UtcNow ? Results.StatusCode(StatusCodes.Status410Gone) : Results.Accepted();

        var agentToken = PairingSecrets.NewToken();
        var wingsConfig = await pelican.GetConfigurationAsync(node.PelicanNodeId!.Value, ct);
        node.AgentTokenHash = PairingSecrets.Hash(agentToken);
        db.NodePairings.Remove(pairing);
        await db.SaveChangesAsync(ct);

        var r = relay.Value;
        return Results.Ok(new NodeBundle(
            node.Id, agentToken, $"node-{node.Relay!.TunnelOctet}", node.CpuPercent / 100, node.MemoryMB + VmOverheadMB,
            node.DiskMB + DataDiskOverheadMB,
            $"{r.TunnelAddress(node.Relay.TunnelOctet)}/24", r.WireGuardPublicKey, r.Endpoint, wingsConfig));
    }

    static async Task<IResult> DetailsAsync(string userCode, AppDbContext db, CancellationToken ct)
    {
        var p = await FindAsync(userCode, db, ct);
        return p is null
            ? Results.NotFound()
            : Results.Ok(new PairingDetails(p.UserCode, p.Hostname, p.Cpus, p.MemoryMB, p.DiskMB, p.ExpiresAt, p.NodeId is not null));
    }

    static async Task<IResult> ApproveAsync(
        string userCode, PairingApproveRequest req, ClaimsPrincipal user, AppDbContext db, PairedNodeFactory nodes,
        CancellationToken ct)
    {
        var p = await FindAsync(userCode, db, ct);
        if (p is null || p.ExpiresAt < DateTime.UtcNow) return Results.NotFound();
        if (p.NodeId is not null) return Results.Conflict("This PC is already approved.");
        if (Validate(req, p) is { } problem) return Results.BadRequest(problem);

        try
        {
            var node = await nodes.CreateAsync(p, req, user.GetSubject(), ct);
            return Results.Ok(node.ToDto());
        }
        catch (PairingException e)
        {
            return Results.Conflict(e.Message);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict("Another PC was approved at the same moment; approve again.");
        }
    }

    static string? Validate(PairingApproveRequest req, NodePairing p) =>
        string.IsNullOrWhiteSpace(req.Name) || req.Name.Length > 120 ? "Give the PC a name (up to 120 characters)."
        : req.Cpus < 1 || req.Cpus > p.Cpus ? $"Share between 1 and {p.Cpus} CPU cores."
        : req.MemoryMB < MinMemoryMB || req.MemoryMB > p.MemoryMB - MinMemoryMB
            ? $"Share between {MinMemoryMB} and {p.MemoryMB - MinMemoryMB} MB of memory; the PC keeps the rest."
        : req.DiskMB < 1024 || req.DiskMB > Math.Min(MaxDiskMB, p.DiskMB) ? $"Share between 1024 and {Math.Min(MaxDiskMB, p.DiskMB)} MB of disk."
        : req.PortCount < 1 || req.PortCount > MaxPorts ? $"Share between 1 and {MaxPorts} ports."
        : null;

    static Task<NodePairing?> FindAsync(string userCode, AppDbContext db, CancellationToken ct)
    {
        var code = PairingSecrets.NormalizeUserCode(userCode);
        return db.NodePairings.FirstOrDefaultAsync(p => p.UserCode == code, ct);
    }
}
