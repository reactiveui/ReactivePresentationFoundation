// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Owns a temporary FUSE mount whose foreground server can be stopped and resumed.</summary>
    private sealed partial class FuseGate : IDisposable
    {
        /// <summary>The Linux stop signal.</summary>
        private const int StopSignal = 19;

        /// <summary>The Linux continue signal.</summary>
        private const int ContinueSignal = 18;

        /// <summary>The maximum wait for a process or mount operation.</summary>
        private const int OperationTimeoutMilliseconds = 5000;

        /// <summary>The maximum time for which the server may remain stopped.</summary>
        private const int WatchdogMilliseconds = 20_000;

        /// <summary>The lower directory name.</summary>
        private const string LowerDirectory = "lower";

        /// <summary>The mount directory name.</summary>
        private const string MountDirectory = "mount";

        /// <summary>Protects the process and watchdog state.</summary>
        private readonly object _sync = new();

        /// <summary>The owned fixture directory.</summary>
        private readonly string _directory;

        /// <summary>The unmount helper executable.</summary>
        private readonly string _unmountTool;

        /// <summary>The foreground filesystem server.</summary>
        private readonly Process _server;

        /// <summary>Releases blocked filesystem operations after the deadline.</summary>
        private readonly Timer _watchdog;

        /// <summary>The kernel counter for this mount's FUSE connection.</summary>
        private string? _waitingFile;

        /// <summary>Whether the fixture has been disposed.</summary>
        private bool _disposed;

        /// <summary>Whether the watchdog resumed the server.</summary>
        private bool _timedOut;

        /// <summary>Initializes a new instance of the <see cref="FuseGate"/> class.</summary>
        /// <param name="directory">The owned fixture directory.</param>
        /// <param name="unmountTool">The unmount helper executable.</param>
        /// <param name="server">The foreground filesystem server.</param>
        private FuseGate(string directory, string unmountTool, Process server)
        {
            _directory = directory;
            _unmountTool = unmountTool;
            _server = server;
            _watchdog = new(ResumeAfterTimeout, null, Timeout.Infinite, Timeout.Infinite);
        }

        /// <summary>Gets the underlying directory, in which fixtures can be prepared.</summary>
        public string LowerPath => Path.Combine(_directory, LowerDirectory);

        /// <summary>Gets the mounted directory to pass to the chooser.</summary>
        public string MountPath => Path.Combine(_directory, MountDirectory);

        /// <summary>Gets whether the watchdog had to resume the server.</summary>
        public bool TimedOut
        {
            get
            {
                lock (_sync)
                {
                    return _timedOut;
                }
            }
        }

        /// <summary>Gets the kernel's total waiting request count for this FUSE connection.</summary>
        public int WaitingRequests => int.Parse(File.ReadAllText(_waitingFile!), NumberStyles.Integer, CultureInfo.InvariantCulture);

        /// <summary>Attempts to create a usable mount, returning null when FUSE is unavailable.</summary>
        /// <param name="prepareLower">Prepares files before mounting the lower directory.</param>
        /// <returns>The owned mount, or null if prerequisites are unavailable.</returns>
        public static FuseGate? TryCreate(Action<string> prepareLower)
        {
            if (!OperatingSystem.IsLinux())
            {
                return null;
            }

            var overlay = FindExecutable("fuse-overlayfs");
            var unmount = FindExecutable("fusermount3");
            return overlay is null || unmount is null || !File.Exists("/dev/fuse")
                ? null
                : TryCreateGate(overlay, unmount, prepareLower);
        }

        /// <summary>Stops the owned server and arms a watchdog before returning.</summary>
        public void Pause()
        {
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (_server.HasExited || Kill(_server.Id, StopSignal) != 0)
                {
                    throw new InvalidOperationException("Could not stop the FUSE server.");
                }

                _ = _watchdog.Change(WatchdogMilliseconds, Timeout.Infinite);
                try
                {
                    if (!SpinWait.SpinUntil(IsStopped, OperationTimeoutMilliseconds))
                    {
                        throw new TimeoutException("The FUSE server did not stop.");
                    }
                }
                catch
                {
                    _ = ResumeCore();
                    throw;
                }
            }
        }

        /// <summary>Resumes the owned server and cancels the watchdog.</summary>
        public void Resume()
        {
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                if (!ResumeCore())
                {
                    throw new InvalidOperationException("Could not resume the FUSE server.");
                }
            }
        }

        /// <summary>Resumes and terminates this instance's server, then unmounts its mount.</summary>
        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    return;
                }

                _ = ResumeCore();
                _disposed = true;
                _watchdog.Dispose();
            }

            Cleanup(_directory, _unmountTool, _server);
        }

        /// <summary>Creates a mount after checking its prerequisites.</summary>
        /// <param name="overlay">The overlay executable.</param>
        /// <param name="unmount">The unmount executable.</param>
        /// <param name="prepareLower">Prepares files before mounting.</param>
        /// <returns>The owned mount, or null when it could not be created.</returns>
        private static FuseGate? TryCreateGate(string overlay, string unmount, Action<string> prepareLower)
        {
            var directory = Path.Combine(Path.GetTempPath(), $"rpf-fuse-gate-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(directory);
            Process? server = null;
            FuseGate? gate = null;
            var transferred = false;
            try
            {
                server = StartServer(directory, overlay, prepareLower);
                if (server is null)
                {
                    return null;
                }

                gate = new(directory, unmount, server);
                if (!gate.WaitForReady())
                {
                    return null;
                }

                var result = gate;
                gate = null;
                transferred = true;
                return result;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or FormatException)
            {
                return null;
            }
            finally
            {
                gate?.Dispose();
                if (gate is null && !transferred)
                {
                    CleanupFailedCreation(directory, unmount, server);
                }
            }
        }

        /// <summary>Prepares directories and starts the foreground server.</summary>
        /// <param name="directory">The fixture directory.</param>
        /// <param name="overlay">The overlay executable.</param>
        /// <param name="prepareLower">Prepares the lower directory.</param>
        /// <returns>The server, or null if it could not start.</returns>
        private static Process? StartServer(string directory, string overlay, Action<string> prepareLower)
        {
            foreach (var child in new[] { LowerDirectory, "upper", "work", MountDirectory })
            {
                _ = Directory.CreateDirectory(Path.Combine(directory, child));
            }

            prepareLower(Path.Combine(directory, LowerDirectory));
            ProcessStartInfo start = new(overlay) { UseShellExecute = false, CreateNoWindow = true };
            start.ArgumentList.Add("-f");
            start.ArgumentList.Add("-o");
            var lower = Path.Combine(directory, LowerDirectory);
            var upper = Path.Combine(directory, "upper");
            var work = Path.Combine(directory, "work");
            start.ArgumentList.Add($"lowerdir={lower},upperdir={upper},workdir={work}");
            start.ArgumentList.Add(Path.Combine(directory, MountDirectory));
            return Process.Start(start);
        }

        /// <summary>Cleans up a failed creation before ownership is transferred.</summary>
        /// <param name="directory">The fixture directory.</param>
        /// <param name="unmount">The unmount executable.</param>
        /// <param name="server">The started server, if any.</param>
        private static void CleanupFailedCreation(string directory, string unmount, Process? server)
        {
            if (server is null)
            {
                Directory.Delete(directory, recursive: true);
            }
            else
            {
                Cleanup(directory, unmount, server);
            }
        }

        /// <summary>Sends a signal to the owned foreground server.</summary>
        /// <param name="pid">The process identifier.</param>
        /// <param name="signal">The signal number.</param>
        /// <returns>Zero on success.</returns>
        [LibraryImport("libc", EntryPoint = "kill", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        private static partial int Kill(int pid, int signal);

        /// <summary>Finds a system executable without invoking a shell.</summary>
        /// <param name="name">The executable name.</param>
        /// <returns>The path, or null when absent.</returns>
        private static string? FindExecutable(string name)
        {
            foreach (var directory in new[] { "/usr/bin", "/usr/sbin", "/bin", "/sbin" })
            {
                var path = Path.Combine(directory, name);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        /// <summary>Decodes the escaped mount path in Linux mountinfo.</summary>
        /// <param name="path">The escaped path.</param>
        /// <returns>The original path.</returns>
        private static string UnescapeMountPath(string path) => path
            .Replace("\\040", " ", StringComparison.Ordinal)
            .Replace("\\011", "\t", StringComparison.Ordinal)
            .Replace("\\012", "\n", StringComparison.Ordinal)
            .Replace("\\134", "\\", StringComparison.Ordinal);

        /// <summary>Stops an owned server, unmounts its filesystem, and removes its fixture when safe.</summary>
        /// <param name="directory">The fixture directory.</param>
        /// <param name="unmountTool">The unmount helper executable.</param>
        /// <param name="server">The owned server.</param>
        private static void Cleanup(string directory, string unmountTool, Process server)
        {
            var mountPath = Path.Combine(directory, MountDirectory);
            try
            {
                // Wait for the server to exit before checking the mount. Otherwise it
                // could create the mount after the check and before termination.
                if (!server.HasExited)
                {
                    server.Kill();
                    if (!server.WaitForExit(OperationTimeoutMilliseconds))
                    {
                        throw new TimeoutException("The FUSE server did not exit during cleanup.");
                    }
                }
            }
            finally
            {
                server.Dispose();
            }

            if (HasMount(mountPath))
            {
                ProcessStartInfo start = new(unmountTool) { UseShellExecute = false, CreateNoWindow = true };
                start.ArgumentList.Add("-u");
                start.ArgumentList.Add("-z");
                start.ArgumentList.Add(mountPath);
                using var unmount = Process.Start(start) ?? throw new InvalidOperationException("Could not start the FUSE unmount helper.");
                if (!unmount.WaitForExit(OperationTimeoutMilliseconds))
                {
                    unmount.Kill();
                    if (!unmount.WaitForExit(OperationTimeoutMilliseconds))
                    {
                        throw new TimeoutException("The FUSE unmount helper did not exit after termination.");
                    }

                    throw new TimeoutException("The FUSE unmount helper timed out.");
                }

                EnsureUnmountSucceeded(unmount);
            }

            // Never traverse a still-mounted filesystem during cleanup.
            if (HasMount(mountPath))
            {
                throw new InvalidOperationException("The FUSE mount remains after cleanup.");
            }

            Directory.Delete(directory, recursive: true);
        }

        /// <summary>Checks that the unmount helper exited successfully.</summary>
        /// <param name="unmount">The exited unmount helper.</param>
        private static void EnsureUnmountSucceeded(Process unmount)
        {
#if NET11_0_OR_GREATER
            var status = unmount.WaitForExitStatus();
            if (!status.Canceled && status.Signal is null && status.ExitCode == 0)
            {
                return;
            }

            throw new InvalidOperationException($"The FUSE unmount helper failed: canceled={status.Canceled}, signal={status.Signal}, exit code={status.ExitCode}.");
#else
            if (unmount.ExitCode == 0)
            {
                return;
            }

            throw new InvalidOperationException($"The FUSE unmount helper exited with code {unmount.ExitCode}.");
#endif
        }

        /// <summary>Checks whether any filesystem is still mounted at the fixture path.</summary>
        /// <param name="mountPath">The fixture mount point.</param>
        /// <returns>Whether the mount point remains occupied.</returns>
        private static bool HasMount(string mountPath)
        {
            foreach (var line in File.ReadLines("/proc/self/mountinfo"))
            {
                var fields = line.Split(' ');
                if (fields.Length > 4 && UnescapeMountPath(fields[4]) == mountPath)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Waits for the server and its connection counter to become ready.</summary>
        /// <returns>Whether the mount is ready.</returns>
        private bool WaitForReady() =>
            SpinWait.SpinUntil(() => _server.HasExited || TryFindWaitingFile(), OperationTimeoutMilliseconds)
            && !_server.HasExited && _waitingFile is not null
            && SpinWait.SpinUntil(() => WaitingRequests == 0, OperationTimeoutMilliseconds);

        /// <summary>Finds the kernel counter associated with the mounted filesystem.</summary>
        /// <returns>Whether the counter is available.</returns>
        private bool TryFindWaitingFile()
        {
            var minor = FindMountMinor();
            if (minor is null)
            {
                return false;
            }

            var path = $"/sys/fs/fuse/connections/{minor}/waiting";
            if (!File.Exists(path))
            {
                return false;
            }

            _waitingFile = path;
            return true;
        }

        /// <summary>Finds the minor device number of this fixture's overlay mount.</summary>
        /// <returns>The minor number, or null when no matching mount exists.</returns>
        private string? FindMountMinor()
        {
            foreach (var line in File.ReadLines("/proc/self/mountinfo"))
            {
                var fields = line.Split(' ');
                var separator = Array.IndexOf(fields, "-");
                if (fields.Length > 5 && separator >= 0 && separator + 1 < fields.Length
                    && UnescapeMountPath(fields[4]) == MountPath
                    && fields[separator + 1] == "fuse.fuse-overlayfs")
                {
                    var device = fields[2].Split(':');
                    return device.Length == 2 && device[0] == "0" ? device[1] : null;
                }
            }

            return null;
        }

        /// <summary>Checks the server's Linux process state.</summary>
        /// <returns>Whether it is stopped.</returns>
        private bool IsStopped()
        {
            if (_server.HasExited)
            {
                return false;
            }

            foreach (var line in File.ReadLines($"/proc/{_server.Id}/status"))
            {
                if (line.StartsWith("State:\tT", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Cancels the watchdog and sends the continue signal.</summary>
        /// <returns>Whether the process resumed or had already exited.</returns>
        private bool ResumeCore()
        {
            _ = _watchdog.Change(Timeout.Infinite, Timeout.Infinite);
            return _server.HasExited || Kill(_server.Id, ContinueSignal) == 0;
        }

        /// <summary>Releases the server when a test exceeds the deadline.</summary>
        /// <param name="state">Unused timer state.</param>
        private void ResumeAfterTimeout(object? state)
        {
            lock (_sync)
            {
                if (!_disposed)
                {
                    _timedOut = true;
                    _ = ResumeCore();
                }
            }
        }
    }
}
