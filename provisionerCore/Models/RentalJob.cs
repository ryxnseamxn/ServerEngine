namespace ProvisionerCore.Models;

/// <summary>
/// A unit of work for the job processor. Rows are the queue: written in the
/// same transaction as the rental change, claimed with FOR UPDATE SKIP LOCKED.
/// </summary>
public class RentalJob
{
    public int Id { get; set; }
    public int RentalId { get; set; }
    public Rental Rental { get; set; } = null!;
    public RentalAction Action { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    /// <summary>Not claimed before this time: a provision waiting for its node to come online.</summary>
    public DateTime? NotBefore { get; set; }
}
