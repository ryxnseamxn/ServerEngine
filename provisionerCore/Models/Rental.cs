namespace ProvisionerCore.Models;

public class Rental
{
    public int Id { get; set; }
    public string Tenant { get; set; } = "";
    /// <summary>The renter's verified email when they rented; their panel account is found or created by it.</summary>
    public string? TenantEmail { get; set; }
    public int TemplateId { get; set; }
    public Template Template { get; set; } = null!;
    public int NodeId { get; set; }
    public Node Node { get; set; } = null!;
    public RentalStatus Status { get; set; } = RentalStatus.Queued;
    public int? PelicanServerId { get; set; }
    public string? Address { get; set; }
    public string? Error { get; set; }
    /// <summary>When the renter accepted the template's EULA; null if the template doesn't require one.</summary>
    public DateTime? EulaAcceptedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}