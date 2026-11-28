namespace ProvisionerCore.Models;

public enum RentalStatus
{
    Queued = 0,
    Provisioning = 1,
    Running = 2,
    Stopped = 3,
    Error = 4,
    Deleting = 5,
    Deleted = 6,
}