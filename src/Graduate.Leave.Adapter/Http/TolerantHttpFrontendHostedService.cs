using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Graduate.Leave.Adapter.Http;

/// <summary>托管 <see cref="TolerantHttpFrontend"/> 的生命周期，与 WebApplication 同时启停。</summary>
public sealed class TolerantHttpFrontendHostedService(
    TolerantFrontendOptions options,
    ILogger<TolerantHttpFrontend> logger) : IHostedService
{
    private CancellationTokenSource? _cts;
    private Task? _running;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var frontend = new TolerantHttpFrontend(options.Public, options.Internal, logger);
        _running = Task.Run(() => frontend.RunAsync(_cts.Token), _cts.Token);
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_cts is not null) await _cts.CancelAsync();
        if (_running is not null)
        {
            try
            {
                await _running.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
            }
        }

        _cts?.Dispose();
    }
}
