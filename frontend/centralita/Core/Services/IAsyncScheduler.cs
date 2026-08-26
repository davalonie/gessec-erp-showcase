using System;
using System.Threading;
using System.Threading.Tasks;

namespace centralita.Core.Services;

public interface IAsyncScheduler
{
    Task Delay(TimeSpan delay, CancellationToken cancellationToken);
}

public sealed class SystemAsyncScheduler : IAsyncScheduler
{
    public Task Delay(TimeSpan delay, CancellationToken cancellationToken) => Task.Delay(delay, cancellationToken);
}
