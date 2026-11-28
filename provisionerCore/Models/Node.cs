namespace ProvisionerCore.Models;

public class Node
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Pool { get; set; } = "bare-metal";
    public int? PelicanNodeId { get; set; }
    public string State { get; set; } = "available";
    public int MemoryMB { get; set; }
    public int DiskMB { get; set; }
    public int CpuPercent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}