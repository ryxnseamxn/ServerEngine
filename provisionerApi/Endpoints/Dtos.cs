using System.Text.Json;
using ProvisionerCore.Models;

namespace ProvisionerApi.Endpoints;

public record TemplateDto(
    int Id, string Name, string Game, int PelicanEggId, string DockerImage,
    string? Startup, Dictionary<string, string> Env,
    int MemoryMB, int DiskMB, int CpuPercent, bool IsActive, bool RequiresEula);

public record TemplateWriteRequest(
    string Name, string Game, int PelicanEggId, string DockerImage,
    string? Startup, Dictionary<string, string>? Env,
    int? MemoryMB, int? DiskMB, int? CpuPercent, bool? IsActive, bool? RequiresEula);

/// <summary>
/// IsPaired: a PC paired by its owner. The node list only ever holds the caller's own paired PCs. IsOnline: the
/// heartbeat reached it recently (operator nodes always count as online).
/// </summary>
public record NodeDto(
    int Id, string Name, string Pool, int? PelicanNodeId, string State,
    int MemoryMB, int DiskMB, int CpuPercent, bool IsPaired, bool IsOnline, DateTime? LastSeenAt);

public record NodeWriteRequest(
    string Name, string? Pool, int? PelicanNodeId, string? State,
    int? MemoryMB, int? DiskMB, int? CpuPercent);

public record RentalDto(
    int Id, string Tenant, TemplateDto Template, NodeDto Node, string Status,
    int? PelicanServerId, string? Address, string? Error,
    DateTime CreatedAt, DateTime UpdatedAt);

public record RentalCreateRequest(int TemplateId, int NodeId, bool AcceptEula = false);

public record RentalActionRequest(string Action);

public static class Mapping
{
    public static TemplateDto ToDto(this Template t) => new(
        t.Id, t.Name, t.Game, t.PelicanEggId, t.DockerImage, t.Startup,
        string.IsNullOrWhiteSpace(t.EnvVarsJson)
            ? new Dictionary<string, string>()
            : JsonSerializer.Deserialize<Dictionary<string, string>>(t.EnvVarsJson)
              ?? new Dictionary<string, string>(),
        t.MemoryMB, t.DiskMB, t.CpuPercent, t.IsActive, t.RequiresEula);

    public static NodeDto ToDto(this Node n) => new(
        n.Id, n.Name, n.Pool, n.PelicanNodeId, n.State,
        n.MemoryMB, n.DiskMB, n.CpuPercent, n.OwnerSubject != null, n.IsOnline(DateTime.UtcNow), n.LastSeenAt);

    public static RentalDto ToDto(this Rental r) => new(
        r.Id, r.Tenant, r.Template.ToDto(), r.Node.ToDto(), r.Status.ToString(),
        r.PelicanServerId, r.Address, r.Error, r.CreatedAt, r.UpdatedAt);
}

internal static class DtoHelpers
{
    public static string EnvToJson(Dictionary<string, string>? env) =>
        JsonSerializer.Serialize(env ?? new Dictionary<string, string>());

    public static RentalStatus ParseStatus(string s) =>
        Enum.TryParse<RentalStatus>(s, ignoreCase: true, out var parsed)
            ? parsed
            : throw new BadHttpRequestException($"Unknown rental status '{s}'");
}