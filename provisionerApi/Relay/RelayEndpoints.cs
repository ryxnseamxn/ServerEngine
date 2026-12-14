using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProvisionerCore.Data;

namespace ProvisionerApi.Relay;

public record RelayPeer(string PublicKey, string Address);

/// <summary>Public ports first..last, forwarded for TCP and UDP to the node at Address.</summary>
public record RelayForward(int First, int Last, string Address);

public record RelayDesiredState(IReadOnlyList<RelayPeer> Peers, IReadOnlyList<RelayForward> Forwards);

/// <summary>
/// The relay agent polls this and makes the relay match it, so the API never logs in to the relay. The answer is
/// every paired node: its WireGuard peer and its forwarded port block.
/// </summary>
public static class RelayEndpoints
{
    public static void MapRelayEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/relay/desired-state", DesiredStateAsync).AllowAnonymous();

    static async Task<IResult> DesiredStateAsync(
        HttpRequest request, AppDbContext db, IOptions<RelayOptions> options, CancellationToken ct)
    {
        var relay = options.Value;
        if (!IsAgent(request, relay.AgentToken)) return Results.Unauthorized();

        var links = await db.Nodes.AsNoTracking().Where(n => n.Relay != null).Select(n => n.Relay!).ToListAsync(ct);
        return Results.Ok(new RelayDesiredState(
            links.Select(l => new RelayPeer(l.WireGuardPublicKey, relay.TunnelAddress(l.TunnelOctet))).ToList(),
            links.Select(l => new RelayForward(l.PortStart, l.PortStart + l.PortCount - 1, relay.TunnelAddress(l.TunnelOctet))).ToList()));
    }

    static bool IsAgent(HttpRequest request, string token)
    {
        var header = request.Headers.Authorization.ToString();
        if (string.IsNullOrEmpty(token) || !header.StartsWith("Bearer ", StringComparison.Ordinal)) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(header[7..]), Encoding.UTF8.GetBytes(token));
    }
}
