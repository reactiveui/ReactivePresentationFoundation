using System.Diagnostics;

namespace ViewportDesktopCapture;

internal sealed class BoundedProcess : IAsyncDisposable
{
    internal const int DrainMilliseconds = 5_000;
    private readonly Process _process;
    private readonly StreamWriter _stdout;
    private readonly StreamWriter _stderr;
    private readonly CancellationTokenSource _drainCancellation = new();
    private readonly Task _copy;

    internal BoundedProcess(ProcessStartInfo start, string stdoutPath, string stderrPath)
    {
        _stdout = new(new FileStream(stdoutPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
        try
        {
            _stderr = new(new FileStream(stderrPath, FileMode.CreateNew, FileAccess.Write, FileShare.Read));
            _stdout.AutoFlush = true;
            _stderr.AutoFlush = true;
            _process = new() { StartInfo = start };
            try
            {
                if (!_process.Start())
                {
                    throw new InvalidOperationException($"Could not start {start.FileName}.");
                }
                _copy = Task.WhenAll(CopyAsync(_process.StandardOutput, _stdout), CopyAsync(_process.StandardError, _stderr));
            }
            catch
            {
                _process.Dispose();
                _stderr.Dispose();
                throw;
            }
        }
        catch
        {
            _stdout.Dispose();
            throw;
        }
    }

    internal int Id => _process.Id;
    internal bool HasExited => _process.HasExited;
    internal int? ExitCode => HasExited ? _process.ExitCode : null;
    internal int? FinalExitCode { get; private set; }

    internal async Task<int> WaitAsync(TimeSpan timeout, CancellationToken cancellation)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(timeout);
        try
        {
            await _process.WaitForExitAsync(deadline.Token);
            await _copy.WaitAsync(deadline.Token);
            return _process.ExitCode;
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw new TimeoutException($"{_process.StartInfo.FileName} exceeded {timeout.TotalSeconds} seconds.");
        }
    }

    public async ValueTask DisposeAsync()
    {
        Exception? failure = null;
        try
        {
            if (!_process.HasExited)
            {
                _process.Kill(entireProcessTree: true);
            }
            using var deadline = new CancellationTokenSource(DrainMilliseconds);
            await Task.WhenAll(_process.WaitForExitAsync(deadline.Token), _copy).WaitAsync(deadline.Token);
            FinalExitCode = _process.ExitCode;
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            if (_process.HasExited)
            {
                FinalExitCode = _process.ExitCode;
            }
            _ = _copy.ContinueWith(static task => { _ = task.Exception; }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            _drainCancellation.Cancel();
            _process.StandardOutput.Dispose();
            _process.StandardError.Dispose();
            _stdout.Dispose();
            _stderr.Dispose();
            _process.Dispose();
            _drainCancellation.Dispose();
        }
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private async Task CopyAsync(StreamReader input, StreamWriter output)
    {
        var buffer = new char[4096];
        while (true)
        {
            var read = await input.ReadAsync(buffer.AsMemory(), _drainCancellation.Token);
            if (read == 0)
            {
                break;
            }
            await output.WriteAsync(buffer.AsMemory(0, read), _drainCancellation.Token);
        }
    }
}
