using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Lamina.Runtime;

// Switches the static context API on before any other hosted service starts, so a worker that captures or restores context
// at start-up sees the runtime enabled.
internal sealed class LaminaRuntimeActivator(ILoggerFactory loggers) : IHostedLifecycleService
{
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        LaminaRuntimeState.Enable(loggers);
        return Task.CompletedTask;
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken)
    {
        LaminaRuntimeState.Disable(loggers);
        return Task.CompletedTask;
    }
}
