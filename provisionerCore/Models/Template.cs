namespace ProvisionerCore.Models;

public class Template
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Game { get; set; } = "";
    public int PelicanEggId { get; set; }
    public string DockerImage { get; set; } = "";
    public string? Startup { get; set; }
    public string EnvVarsJson { get; set; } = "{}";
    public int MemoryMB { get; set; } = 2048;
    public int DiskMB { get; set; } = 10240;
    public int CpuPercent { get; set; } = 100;
    public bool IsActive { get; set; } = true;
    /// <summary>Renters must accept the game's EULA (e.g. Minecraft's) before a server is created.</summary>
    public bool RequiresEula { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}