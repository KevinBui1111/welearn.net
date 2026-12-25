using Microsoft.Extensions.Hosting;

namespace welearn.net.learn.AsyncParallel;

public sealed class ShutdownLifecycleService : BackgroundService
{
  private readonly Func<CancellationToken, Task>? _cleanupAction;
  private readonly TaskCompletionSource<bool> _started =
    new(TaskCreationOptions.RunContinuationsAsynchronously);
  private readonly TaskCompletionSource<bool> _stopped =
    new(TaskCreationOptions.RunContinuationsAsynchronously);

  public ShutdownLifecycleService(Func<CancellationToken, Task>? cleanupAction = null)
  {
    _cleanupAction = cleanupAction;
  }

  public Task Started => _started.Task;
  public Task Stopped => _stopped.Task;
  public bool IsRunning => _started.Task.IsCompleted && !_stopped.Task.IsCompleted;
  public bool ShutdownSignalReceived { get; private set; }

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    _started.TrySetResult(true);

    try
    {
      await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken).ConfigureAwait(false);
    }
    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
    {
      ShutdownSignalReceived = true;
    }
    finally
    {
      // Cleanup intentionally uses CancellationToken.None: application
      // shutdown should not cancel cleanup that has already begun.
      if (_cleanupAction != null)
      {
        await _cleanupAction(CancellationToken.None).ConfigureAwait(false);
      }

      _stopped.TrySetResult(true);
    }
  }

  public Task ExcuteAsync(CancellationToken stoppingToken)
  {
    return ExecuteAsync(stoppingToken);
  }
}
