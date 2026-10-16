using System.Diagnostics;
using System.Runtime.ExceptionServices;

internal sealed class PrivateBus : IAsyncDisposable
{
    private readonly Process daemon;
    private readonly string socketPath;
    private readonly Task<string> stderr;
    private bool disposed;
    private PrivateBus(Process daemon, string socketPath)
    { this.daemon = daemon; this.socketPath = socketPath; stderr = daemon.StandardError.ReadToEndAsync(); }
    public string Address { get; private set; } = "";
    public int Pid => daemon.Id;
    public string StandardError { get; private set; } = "";
    public string ProcessDescription => "Owned private dbus-daemon only; no real session/system bus connection.";

    public static async Task<PrivateBus> StartAsync(string ownedDirectory, CancellationToken cancellationToken = default)
    {
        var root = Path.GetFullPath(ownedDirectory);
        if (!root.StartsWith("/dev/shm/rpf-dbus-", StringComparison.Ordinal)) throw new ArgumentException("Private daemon socket must be in an owned SHM D-Bus test directory.", nameof(ownedDirectory));
        Directory.CreateDirectory(root);
        var socket = Path.Combine(root, "bus-" + Guid.NewGuid().ToString("N"));
        var info = new ProcessStartInfo("/usr/bin/dbus-daemon") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in new[] { "--session", "--nofork", "--nopidfile", "--print-address=1", "--print-pid=1", "--address=unix:path=" + socket }) info.ArgumentList.Add(argument);
        var process = Process.Start(info) ?? throw new IOException("Could not launch owned private daemon.");
        var owned = new PrivateBus(process, socket);
        try
        {
            var address = await process.StandardOutput.ReadLineAsync(cancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(5), cancellationToken).ConfigureAwait(false);
            var pidText = await process.StandardOutput.ReadLineAsync(cancellationToken).AsTask().WaitAsync(TimeSpan.FromSeconds(5), cancellationToken).ConfigureAwait(false);
            if (address is null || !address.StartsWith("unix:path=" + socket + ",guid=", StringComparison.Ordinal) || !int.TryParse(pidText, out var pid) || pid != process.Id || process.HasExited)
                throw new IOException("Owned daemon returned an unexpected address/PID or exited.");
            owned.Address = address;
            return owned;
        }
        catch (Exception initial)
        {
            try { await owned.DisposeAsync().ConfigureAwait(false); }
            catch (Exception cleanup) { initial.Data["OwnedDaemonCleanupFailure"] = cleanup.ToString(); }
            throw; // Preserve the original startup failure, including its stack, rather than replace it with cleanup.
        }
    }

    public async Task TerminateAsync()
    {
        if (disposed) return;
        if (!daemon.HasExited)
        {
            try { daemon.Kill(); } // Only the Process that this helper launched; never a searched/user PID.
            catch (InvalidOperationException) when (daemon.HasExited) { } // Owned process exited between the check and Kill.
        }
        await daemon.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        if (disposed) return;
        Exception? first = null;
        var exited = false;
        try { await TerminateAsync().ConfigureAwait(false); }
        catch (Exception failure) { first = failure; }
        try { exited = daemon.HasExited; if (exited) StandardError = await stderr.WaitAsync(TimeSpan.FromSeconds(1)).ConfigureAwait(false); }
        catch (Exception failure) { Record(failure); }
        try { daemon.Dispose(); }
        catch (Exception failure) { Record(failure); }
        disposed = true;
        // Remove only our exact random socket, and only after our process has demonstrably exited.
        if (exited) try { if (File.Exists(socketPath)) File.Delete(socketPath); }
            catch (Exception failure) { Record(failure); }
        if (first is not null) ExceptionDispatchInfo.Capture(first).Throw();
        void Record(Exception failure)
        {
            if (first is null) first = failure;
            else first.Data["AdditionalOwnedDaemonCleanupFailure:" + first.Data.Count] = failure.ToString();
        }
    }
}
