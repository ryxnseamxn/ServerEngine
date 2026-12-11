using System.Text.Json.Serialization;

namespace ProvisionerCore.Pelican;

public class PelicanOptions
{
    public string Url { get; set; } = "";
    public string? ApplicationKey { get; set; }
    public string? ClientKey { get; set; }
    public int? OwnerUserId { get; set; }
}

public class PelicanAllocation
{
    public int Id { get; set; }
    public string Ip { get; set; } = "";
    public int Port { get; set; }
    public int? ServerId { get; set; }
}

public class PelicanServerInfo
{
    public int Id { get; set; }
    public Guid Uuid { get; set; }
    public string Address { get; set; } = "";
    public string Status { get; set; } = "unknown";
}

public record PelicanEnvVar(string Key, string Value);

public class PelicanCreateServerRequest
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }
    [JsonPropertyName("user")]
    public required int User { get; init; }
    [JsonPropertyName("egg")]
    public required int Egg { get; init; }
    [JsonPropertyName("docker_image")]
    public required string DockerImage { get; init; }
    [JsonPropertyName("startup")]
    public string? Startup { get; init; }
    [JsonPropertyName("environment")]
    public Dictionary<string, object?> Environment { get; init; } = new();
    [JsonPropertyName("limits")]
    public required LimitsDto Limits { get; init; }
    [JsonPropertyName("feature_limits")]
    public required FeatureLimitsDto FeatureLimits { get; init; }
    [JsonPropertyName("allocation")]
    public required AllocationDto Allocation { get; init; }
    [JsonPropertyName("start_on_completion")]
    public bool StartOnCompletion { get; init; } = true;
    [JsonPropertyName("skip_scripts")]
    public bool SkipScripts { get; init; } = false;
}

public class LimitsDto
{
    [JsonPropertyName("memory")]
    public int Memory { get; init; }
    [JsonPropertyName("swap")]
    public int Swap { get; init; } = 0;
    [JsonPropertyName("disk")]
    public int Disk { get; init; }
    [JsonPropertyName("io")]
    public int Io { get; init; } = 500;
    [JsonPropertyName("cpu")]
    public int Cpu { get; init; }
    [JsonPropertyName("threads")]
    public int? Threads { get; init; }
}

public class FeatureLimitsDto
{
    [JsonPropertyName("databases")]
    public int Databases { get; init; } = 0;
    [JsonPropertyName("backups")]
    public int Backups { get; init; } = 0;
}

public class AllocationDto
{
    [JsonPropertyName("default")]
    public required int Default { get; init; }
    [JsonPropertyName("additional")]
    public int[] Additional { get; init; } = [];
}