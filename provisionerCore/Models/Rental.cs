namespace ProvisionerCore.Models;

public class Rental
{
    public int Id { get; set; }
    public string Tenant { get; set; } = "";
    public int TemplateId { get; set; }
    public Template Template { get; set; } = null!;
    public int NodeId { get; set; }
    public Node Node { get; set; } = null!;
    public RentalStatus Status { get; set; } = RentalStatus.Queued;
    public int? PelicanServerId { get; set; }
    public string? Address { get; set; }
    public string? Error { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}