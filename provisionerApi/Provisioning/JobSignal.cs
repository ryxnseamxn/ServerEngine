namespace ProvisionerApi.Provisioning;

/// <summary>
/// Wakes the job processor as soon as an endpoint commits a job, so it
/// doesn't wait for its next poll. Polling remains the fallback.
/// </summary>
public class JobSignal
{
    private readonly SemaphoreSlim _pending = new(0, 1);

    public void Notify()
    {
        // Already signalled: releasing again would exceed the max count of 1.
        try { _pending.Release(); }
        catch (SemaphoreFullException) { }
    }

    public Task WaitAsync(TimeSpan timeout, CancellationToken ct) => _pending.WaitAsync(timeout, ct);
}
