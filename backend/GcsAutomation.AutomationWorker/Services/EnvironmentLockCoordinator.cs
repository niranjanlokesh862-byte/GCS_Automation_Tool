namespace GcsAutomation.AutomationWorker.Services;

using System.Collections.Concurrent;

/// <summary>
/// Enforces single-active-job-per-Studio-environment safety unless concurrency is explicitly approved.
/// </summary>
public sealed class EnvironmentLockCoordinator
{
    private readonly ConcurrentDictionary<Guid, Guid> _activeLocks = new();

    public bool TryAcquire(Guid customerEnvironmentId, Guid updateJobId, bool allowConcurrent)
    {
        if (allowConcurrent)
        {
            return true;
        }

        return _activeLocks.TryAdd(customerEnvironmentId, updateJobId);
    }

    public void Release(Guid customerEnvironmentId, Guid updateJobId)
    {
        if (_activeLocks.TryGetValue(customerEnvironmentId, out var owner) && owner == updateJobId)
        {
            _activeLocks.TryRemove(customerEnvironmentId, out _);
        }
    }
}
