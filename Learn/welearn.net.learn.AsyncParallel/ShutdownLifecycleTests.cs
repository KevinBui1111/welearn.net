using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace welearn.net.learn.AsyncParallel;

public class ShutdownLifecycleTests
{
  [Fact]
  public async Task IHost_StopAsyncCancelsBackgroundServiceAndWaitsForCleanup()
  {
    var cleanupStarted = new TaskCompletionSource<bool>(
      TaskCreationOptions.RunContinuationsAsynchronously);
    var releaseCleanup = new TaskCompletionSource<bool>(
      TaskCreationOptions.RunContinuationsAsynchronously);

    var service = new ShutdownLifecycleService(async _ =>
    {
      cleanupStarted.TrySetResult(true);
      await releaseCleanup.Task.WaitAsync(CancellationToken.None);
    });
    using var host = CreateHost(service);

    await host.StartAsync(CancellationToken.None);
    // Wait for the background service to signal that it has started.
    await service.Started.WaitAsync(TimeSpan.FromSeconds(1));

    Assert.True(service.IsRunning);

    Task stopTask = host.StopAsync(CancellationToken.None);
    // Wait for the background service to signal that cleanup has started.
    await cleanupStarted.Task.WaitAsync(TimeSpan.FromSeconds(1));

    Assert.True(service.ShutdownSignalReceived);
    // At this point, the host hasn't completed stopping because the cleanup is still in progress.
    Assert.False(stopTask.IsCompleted);
    // the background service hasn't finished stopping yet.
    // it was waiting for releaseCleanup to complete.
    Assert.False(service.Stopped.IsCompleted);

    // Release the cleanup so that the background service can finish stopping.
    releaseCleanup.TrySetResult(true);
    await stopTask.WaitAsync(TimeSpan.FromSeconds(1));

    Assert.True(service.Stopped.IsCompletedSuccessfully);
  }

  [Fact]
  public async Task ExcuteAsync_RespondsToDirectCancellationToken()
  {
    using var applicationStopping = new CancellationTokenSource();
    var service = new ShutdownLifecycleService();

    Task executionTask = service.ExcuteAsync(applicationStopping.Token);
    await service.Started.WaitAsync(TimeSpan.FromSeconds(1));

    // Cancel the token to simulate a direct shutdown request.
    applicationStopping.Cancel();
    // Wait for the background service to observe the cancellation.
    await executionTask.WaitAsync(TimeSpan.FromSeconds(1));

    Assert.True(service.ShutdownSignalReceived);
  }

  [Fact]
  public async Task IHost_StopAsyncWithNoCancellationTokenStopsWaitingAtShutdownTimeout()
  {
    var cleanupStarted = new TaskCompletionSource<bool>(
      TaskCreationOptions.RunContinuationsAsynchronously);
    var releaseCleanup = new TaskCompletionSource<bool>(
      TaskCreationOptions.RunContinuationsAsynchronously);

    var service = new ShutdownLifecycleService(async _ =>
    {
      cleanupStarted.TrySetResult(true);
      await releaseCleanup.Task;
    });

    var shutdownTimeout = 7;
    using var host = CreateHost(service, shutdownTimeout);

    await host.StartAsync(CancellationToken.None);
    await service.Started.WaitAsync(TimeSpan.FromSeconds(1));

    var stopWatch = Stopwatch.StartNew();
    await host.StopAsync(CancellationToken.None);
    stopWatch.Stop();
    // The elapsed time should be at least the shutdown timeout specified.
    Assert.True(stopWatch.Elapsed >= TimeSpan.FromSeconds(shutdownTimeout));
    // At this point, the host has completed its shutdown timeout, but the service cleanup may still be ongoing.
    await cleanupStarted.Task.WaitAsync(TimeSpan.FromSeconds(1));
    // The service should not be terminated by the host shutdown timeout.
    Assert.True(service.ShutdownSignalReceived);
    Assert.False(service.Stopped.IsCompleted);

    releaseCleanup.TrySetResult(true);
    await service.Stopped;
    Assert.False(service.IsRunning);
  }

  private static IHost CreateHost(ShutdownLifecycleService service, int? ShutdownTimeout = null)
  {
    // The concrete service instance is registered twice: once for direct
    // test assertions and once as the hosted service the real IHost starts.
    return Host.CreateDefaultBuilder()
      .ConfigureServices(services =>
      {
        services.Configure<HostOptions>(options =>
          options.ShutdownTimeout = TimeSpan.FromSeconds(ShutdownTimeout ?? 10));
        services.AddSingleton(service);
        services.AddHostedService(provider =>
          provider.GetRequiredService<ShutdownLifecycleService>());
      })
      .Build();
  }
}
