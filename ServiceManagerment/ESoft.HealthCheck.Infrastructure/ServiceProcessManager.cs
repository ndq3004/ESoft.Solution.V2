using System.Collections.Concurrent;
using System.Diagnostics;
using ESoft.HealthCheck.Application;
using ESoft.HealthCheck.Domain;

namespace ESoft.HealthCheck.Infrastructure;

public sealed class ServiceProcessManager : IServiceProcessManager
{
    private sealed class OwnedProcess(Process process)
    {
        public Process Process { get; } = process;
        public ProcessState State { get; set; } = ProcessState.Starting;
    }

    private readonly ConcurrentDictionary<string, OwnedProcess> _owned = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentQueue<ProcessLogEntry> _logs = new();
    private const int MaximumLogEntries = 2_000;

    public event EventHandler<ProcessSnapshot>? StateChanged;
    public event EventHandler<ProcessLogEntry>? LogReceived;

    public IReadOnlyList<ProcessLogEntry> GetLogs() => _logs.ToArray();

    public ProcessSnapshot GetSnapshot(string serviceId) => _owned.TryGetValue(serviceId, out var owned)
        ? new(serviceId, owned.State, SafeId(owned.Process), null)
        : new(serviceId, ProcessState.NotRunning, null, null);

    public async Task<ProcessSnapshot> StartAsync(ServiceDefinition service, HealthCheckSettings settings, CancellationToken cancellationToken)
    {
        var gate = _locks.GetOrAdd(service.Id, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            PublishLog(service.Id, ProcessLogLevel.Information, ProcessLogSource.Lifecycle, $"Start requested for {service.DisplayLabel}.");
            if (_owned.TryGetValue(service.Id, out var existing) && !existing.Process.HasExited)
            {
                PublishLog(service.Id, ProcessLogLevel.Warning, ProcessLogSource.Lifecycle, "Start skipped because an owned process is already active.", existing.Process.Id);
                return Publish(service.Id, existing.State, existing.Process.Id, "The service is already owned by this application.");
            }
            if (string.IsNullOrWhiteSpace(service.Executable))
            {
                PublishLog(service.Id, ProcessLogLevel.Error, ProcessLogSource.Lifecycle, "Start failed: no executable is configured.");
                return Publish(service.Id, ProcessState.Failed, null, "No executable is configured.");
            }
            if (!string.IsNullOrWhiteSpace(service.WorkingDirectory) && !Directory.Exists(service.WorkingDirectory))
            {
                PublishLog(service.Id, ProcessLogLevel.Error, ProcessLogSource.Lifecycle, $"Start failed: working directory does not exist: {service.WorkingDirectory}");
                return Publish(service.Id, ProcessState.Failed, null, "The working directory does not exist.");
            }

            var info = new ProcessStartInfo
            {
                FileName = service.Executable,
                WorkingDirectory = string.IsNullOrWhiteSpace(service.WorkingDirectory) ? Environment.CurrentDirectory : service.WorkingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (var argument in service.Arguments) info.ArgumentList.Add(argument);
            foreach (var variable in service.EnvironmentVariables) info.Environment[variable.Key] = variable.Value;
            var process = new Process { StartInfo = info, EnableRaisingEvents = true };
            if (!process.Start()) return Publish(service.Id, ProcessState.Failed, null, "The process could not be started.");
            PublishLog(service.Id, ProcessLogLevel.Information, ProcessLogSource.Lifecycle, $"Process created: {service.Executable} {string.Join(' ', service.Arguments)}", process.Id);

            var owned = new OwnedProcess(process);
            if (!_owned.TryAdd(service.Id, owned))
            {
                process.Kill(true);
                process.Dispose();
                return Publish(service.Id, ProcessState.Failed, null, "A start operation is already active.");
            }
            process.Exited += (_, _) => HandleExit(service.Id, owned);
            _ = DrainAsync(service.Id, process.Id, process.StandardOutput, ProcessLogSource.StandardOutput);
            _ = DrainAsync(service.Id, process.Id, process.StandardError, ProcessLogSource.StandardError);
            Publish(service.Id, ProcessState.Starting, process.Id, "Waiting for readiness.");
            PublishLog(service.Id, ProcessLogLevel.Information, ProcessLogSource.Lifecycle, "Process is running; waiting for the startup stability check.", process.Id);

            using var startup = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            startup.CancelAfter(TimeSpan.FromSeconds(settings.StartupTimeoutSeconds));
            try
            {
                while (!startup.IsCancellationRequested && !process.HasExited)
                {
                    await Task.Delay(250, startup.Token);
                    if (DateTimeOffset.Now - process.StartTime.ToUniversalTime() > TimeSpan.FromSeconds(1))
                    {
                        owned.State = ProcessState.Running;
                        PublishLog(service.Id, ProcessLogLevel.Information, ProcessLogSource.Lifecycle, "Startup stability check completed. Health is monitored independently.", process.Id);
                        return Publish(service.Id, ProcessState.Running, process.Id, "Process started. Health is reported independently.");
                    }
                }
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
            if (process.HasExited)
            {
                PublishLog(service.Id, ProcessLogLevel.Error, ProcessLogSource.Lifecycle, $"Process exited during startup with code {process.ExitCode}.", process.Id);
                return Publish(service.Id, ProcessState.Failed, process.Id, $"Process exited with code {process.ExitCode}.");
            }
            owned.State = ProcessState.Failed;
            PublishLog(service.Id, ProcessLogLevel.Error, ProcessLogSource.Lifecycle, "Startup timed out.", process.Id);
            return Publish(service.Id, ProcessState.Failed, process.Id, "Startup timed out.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            PublishLog(service.Id, ProcessLogLevel.Error, ProcessLogSource.Lifecycle, $"Start failed: {exception.Message}");
            return Publish(service.Id, ProcessState.Failed, null, exception.Message);
        }
        finally { gate.Release(); }
    }

    public async Task<ProcessSnapshot> StopAsync(string serviceId, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var gate = _locks.GetOrAdd(serviceId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            PublishLog(serviceId, ProcessLogLevel.Information, ProcessLogSource.Lifecycle, "Stop requested.");
            if (!_owned.TryGetValue(serviceId, out var owned))
            {
                PublishLog(serviceId, ProcessLogLevel.Warning, ProcessLogSource.Lifecycle, "Stop skipped because there is no process owned by this application.");
                return Publish(serviceId, ProcessState.NotRunning, null, "No process owned by this application is running.");
            }
            owned.State = ProcessState.Stopping;
            Publish(serviceId, ProcessState.Stopping, SafeId(owned.Process), null);
            PublishLog(serviceId, ProcessLogLevel.Information, ProcessLogSource.Lifecycle, "Attempting graceful termination.", SafeId(owned.Process));
            if (!owned.Process.HasExited)
            {
                try { owned.Process.CloseMainWindow(); } catch (InvalidOperationException) { }
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                wait.CancelAfter(timeout);
                try { await owned.Process.WaitForExitAsync(wait.Token); }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    if (!owned.Process.HasExited)
                    {
                        PublishLog(serviceId, ProcessLogLevel.Warning, ProcessLogSource.Lifecycle, "Graceful termination timed out; killing the owned process tree.", SafeId(owned.Process));
                        owned.Process.Kill(true);
                    }
                    await owned.Process.WaitForExitAsync(cancellationToken);
                }
            }
            Cleanup(serviceId, owned);
            PublishLog(serviceId, ProcessLogLevel.Information, ProcessLogSource.Lifecycle, "Process stopped and its owned handle was released.");
            return Publish(serviceId, ProcessState.NotRunning, null, "Process stopped.");
        }
        finally { gate.Release(); }
    }

    public async Task StopAllAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        foreach (var id in _owned.Keys.ToArray())
        {
            try { await StopAsync(id, timeout, cancellationToken); }
            catch { /* Continue cleaning other owned processes. */ }
        }
    }

    public async ValueTask DisposeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await StopAllAsync(TimeSpan.FromSeconds(5), timeout.Token);
        foreach (var gate in _locks.Values) gate.Dispose();
    }

    private void HandleExit(string serviceId, OwnedProcess owned)
    {
        owned.State = ProcessState.Exited;
        int? exitCode = null;
        try { exitCode = owned.Process.ExitCode; } catch { }
        PublishLog(serviceId, exitCode == 0 ? ProcessLogLevel.Information : ProcessLogLevel.Warning, ProcessLogSource.Lifecycle, $"Process exited with code {exitCode?.ToString() ?? "unknown"}.", SafeId(owned.Process));
        Publish(serviceId, ProcessState.Exited, SafeId(owned.Process), "Process exited.");
        Cleanup(serviceId, owned);
    }

    private void Cleanup(string serviceId, OwnedProcess owned)
    {
        if (_owned.TryRemove(new KeyValuePair<string, OwnedProcess>(serviceId, owned))) owned.Process.Dispose();
    }

    private ProcessSnapshot Publish(string serviceId, ProcessState state, int? processId, string? message)
    {
        var snapshot = new ProcessSnapshot(serviceId, state, processId, message);
        StateChanged?.Invoke(this, snapshot);
        return snapshot;
    }

    private async Task DrainAsync(string serviceId, int processId, StreamReader reader, ProcessLogSource source)
    {
        try
        {
            while (await reader.ReadLineAsync() is { } line)
                PublishLog(serviceId, source == ProcessLogSource.StandardError ? ProcessLogLevel.Error : ProcessLogLevel.Information, source, line, processId);
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    private void PublishLog(string serviceId, ProcessLogLevel level, ProcessLogSource source, string message, int? processId = null)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        var entry = new ProcessLogEntry(DateTimeOffset.Now, serviceId, level, source, message, processId);
        _logs.Enqueue(entry);
        while (_logs.Count > MaximumLogEntries) _logs.TryDequeue(out _);
        LogReceived?.Invoke(this, entry);
    }

    private static int? SafeId(Process process) { try { return process.Id; } catch { return null; } }
}
