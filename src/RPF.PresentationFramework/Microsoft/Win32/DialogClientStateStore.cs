// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Persists a directory for each explicit dialog client and application.</summary>
internal sealed partial class DialogClientStateStore
{
    /// <summary>Maximum encoded directory length.</summary>
    private const int MaximumBytes = 16_384;

    /// <summary>Linux read-only open flags: nonblocking, no controlling terminal, close on exec.</summary>
    private const int LinuxReadFlags = 0x800 | 0x100 | 0x80000;

    /// <summary>Darwin read-only open flags: nonblocking, no controlling terminal, close on exec.</summary>
    private const int DarwinReadFlags = 0x4 | 0x20000 | 0x1000000;

    /// <summary>Unix error number for an interrupted system call.</summary>
    private const int InterruptedSystemCall = 4;

    /// <summary>Permissions for created directories.</summary>
    private const UnixFileMode PrivateDirectory = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    /// <summary>Permissions for created state files.</summary>
    private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>Rejects malformed UTF-8 and invalid input characters.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Serializes fallback reconciliation and operation registration.</summary>
    private readonly Lock _gate = new();

    /// <summary>Failed writes and the first valid disk value observed after each failure.</summary>
    private readonly Dictionary<Guid, (string Directory, string? Baseline)> _fallback = new();

    /// <summary>Configured storage root.</summary>
    private readonly string? _storageRoot;

    /// <summary>Identity used to isolate applications.</summary>
    private readonly string _applicationIdentity;

    /// <summary>Reads persistent state outside the reconciliation gate.</summary>
    private readonly Func<Guid, string?>? _read;

    /// <summary>Opens a state stream for an isolated reader, when supplied.</summary>
    private readonly Func<string, Stream>? _openRead;

    /// <summary>Writes persistent state outside the reconciliation gate.</summary>
    private readonly Func<Guid, string, bool> _write;

    /// <summary>Tracks sample versions and write gates only for clients with operations in flight.</summary>
    private readonly Dictionary<Guid, ActiveOperationState> _activeOperations = new();

    /// <summary>Initializes a new instance of the <see cref="DialogClientStateStore"/> class.</summary>
    /// <param name="storageRoot">Root directory, or null for the platform default.</param>
    /// <param name="applicationIdentity">Identity, or null for the entry application.</param>
    internal DialogClientStateStore(string? storageRoot = null, string? applicationIdentity = null)
        : this(storageRoot, applicationIdentity, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DialogClientStateStore"/> class.</summary>
    /// <param name="storageRoot">Root directory, or null for the platform default.</param>
    /// <param name="applicationIdentity">Identity, or null for the entry application.</param>
    /// <param name="read">An optional persistent-state reader.</param>
    /// <param name="write">An optional persistent-state writer.</param>
    /// <param name="openRead">An optional state-stream opener for testing.</param>
    internal DialogClientStateStore(string? storageRoot, string? applicationIdentity, Func<Guid, string?>? read, Func<Guid, string, bool>? write, Func<string, Stream>? openRead = null)
    {
        _storageRoot = storageRoot ?? GetDefaultRoot();
        _applicationIdentity = applicationIdentity ?? GetDefaultApplicationIdentity();
        _read = read;
        _write = write ?? WriteCore;
        _openRead = openRead;
    }

    /// <summary>Reads a remembered absolute directory, or null when none is available.</summary>
    /// <param name="clientGuid">Explicit client identifier, or null.</param>
    /// <param name="isCancelled">A nonblocking check for whether the requesting dialog has abandoned the read.</param>
    /// <returns>The remembered directory, if available.</returns>
    internal string? Read(Guid? clientGuid, Func<bool>? isCancelled = null)
    {
        if (clientGuid is not Guid client || isCancelled?.Invoke() == true)
        {
            return null;
        }

        var (state, version, initialFallback) = BeginRead(client);
        try
        {
            var current = _read is null ? ReadCore(client, isCancelled) : _read(client);
            lock (_gate)
            {
                return isCancelled?.Invoke() == true ? null : ReconcileRead(client, state, version, initialFallback, current);
            }
        }
        finally
        {
            EndOperation(client, state);
        }
    }

    /// <summary>Atomically replaces the remembered directory for an explicit client.</summary>
    /// <param name="clientGuid">Explicit client identifier, or null.</param>
    /// <param name="directory">Directory to remember.</param>
    internal void Write(Guid? clientGuid, string? directory)
    {
        if (clientGuid is not Guid client || directory is null || !IsValidDirectory(directory))
        {
            return;
        }

        try
        {
            if (StrictUtf8.GetByteCount(directory) > MaximumBytes)
            {
                return;
            }
        }
        catch (EncoderFallbackException)
        {
            return;
        }

        var state = BeginWrite(client);
        try
        {
            lock (state.WriteGate)
            {
                // Invalidate samples begun before this write without holding the shared gate during I/O.
                lock (_gate)
                {
                    state.Version++;
                }

                try
                {
                    var succeeded = _write(client, directory);
                    lock (_gate)
                    {
                        if (succeeded)
                        {
                            _ = _fallback.Remove(client);
                        }
                        else
                        {
                            _fallback[client] = (directory, null);
                        }

                        // Samples taken during the write must not reconcile against its result.
                        state.Version++;
                    }
                }
                catch
                {
                    lock (_gate)
                    {
                        state.Version++;
                    }

                    throw;
                }
            }
        }
        finally
        {
            EndOperation(client, state);
        }
    }

    /// <summary>Retains a fallback visible while a stale disk read was in flight.</summary>
    /// <param name="current">The sampled disk value.</param>
    /// <param name="latestFallback">The latest pending fallback, if any.</param>
    /// <param name="initialFallback">The fallback captured before the disk read, if any.</param>
    /// <returns>The best value without mutating recovery state.</returns>
    private static string? ResolveStaleRead(string? current, string? latestFallback, string? initialFallback) =>
        latestFallback ?? initialFallback ?? current;

    /// <summary>Finds a stable identity that distinguishes application locations.</summary>
    /// <returns>The application identity.</returns>
    private static string GetDefaultApplicationIdentity()
    {
        var assembly = System.Reflection.Assembly.GetEntryAssembly();
        var name = assembly?.GetName().Name ?? AppDomain.CurrentDomain.FriendlyName;
        return Path.Combine(AppContext.BaseDirectory, name);
    }

    /// <summary>Finds the platform's per-user state root.</summary>
    /// <returns>The root, when available.</returns>
    private static string? GetDefaultRoot()
    {
        if (OperatingSystem.IsLinux())
        {
            var xdg = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
            if (!string.IsNullOrEmpty(xdg) && Path.IsPathFullyQualified(xdg))
            {
                return xdg;
            }
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS())
        {
            return string.IsNullOrEmpty(home) ? null : Path.Combine(home, "Library", "Application Support");
        }

        if (OperatingSystem.IsLinux())
        {
            return string.IsNullOrEmpty(home) ? null : Path.Combine(home, ".local", "state");
        }

        return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    }

    /// <summary>Checks whether a path can represent an absolute directory.</summary>
    /// <param name="directory">Candidate path.</param>
    /// <returns>Whether the path is suitable.</returns>
    private static bool IsValidDirectory(string? directory) =>
        !string.IsNullOrWhiteSpace(directory) && directory.IndexOf('\0') < 0 && Path.IsPathFullyQualified(directory);

    /// <summary>Checks whether an exception is an expected storage failure.</summary>
    /// <param name="ex">Exception to inspect.</param>
    /// <returns>Whether the exception can be handled as a cache miss.</returns>
    private static bool IsStorageException(Exception ex) => ex is IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException;

    /// <summary>Reads history without waiting for a FIFO writer on supported Unix platforms.</summary>
    /// <param name="path">The history pathname.</param>
    /// <param name="isCancelled">Checks whether the requesting dialog has closed.</param>
    /// <returns>The remembered directory, or null if it cannot be read immediately.</returns>
    private static unsafe string? ReadUnixHistory(string path, Func<bool>? isCancelled)
    {
        var descriptor = NativeMethods.Open(path, OperatingSystem.IsMacOS() ? DarwinReadFlags : LinuxReadFlags);
        if (descriptor < 0)
        {
            return null;
        }

        try
        {
            var bytes = new byte[MaximumBytes + 1];
            var count = 0;
            fixed (byte* buffer = bytes)
            {
                while (count < bytes.Length && isCancelled?.Invoke() != true)
                {
                    // FileStream on .NET 11 waits for readiness after EAGAIN, even for O_NONBLOCK.
                    var read = NativeMethods.Read(descriptor, buffer + count, (nuint)(bytes.Length - count));
                    if (read < 0)
                    {
                        if (Marshal.GetLastPInvokeError() == InterruptedSystemCall)
                        {
                            continue;
                        }

                        return null;
                    }

                    if (read == 0)
                    {
                        break;
                    }

                    count += (int)read;
                }
            }

            return DecodeHistory(bytes, count, isCancelled);
        }
        finally
        {
            _ = NativeMethods.Close(descriptor);
        }
    }

    /// <summary>Reads bounded state while stopping between potentially blocking stream operations.</summary>
    /// <param name="stream">The already opened state stream.</param>
    /// <param name="isCancelled">Checks whether the requesting dialog has closed.</param>
    /// <returns>The remembered directory, if valid and still needed.</returns>
    private static string? ReadStream(Stream stream, Func<bool>? isCancelled)
    {
        var bytes = new byte[MaximumBytes + 1];
        var count = 0;
        while (count < bytes.Length && isCancelled?.Invoke() != true)
        {
            var read = stream.Read(bytes, count, bytes.Length - count);
            if (read == 0)
            {
                break;
            }

            count += read;
        }

        return DecodeHistory(bytes, count, isCancelled);
    }

    /// <summary>Decodes a complete bounded history value.</summary>
    /// <param name="bytes">The bytes read from storage.</param>
    /// <param name="count">The number of bytes read.</param>
    /// <param name="isCancelled">Checks whether the requesting dialog has closed.</param>
    /// <returns>The remembered directory, if valid and still needed.</returns>
    private static string? DecodeHistory(byte[] bytes, int count, Func<bool>? isCancelled)
    {
        if (isCancelled?.Invoke() == true || count == 0 || count > MaximumBytes)
        {
            return null;
        }

        var directory = StrictUtf8.GetString(bytes, 0, count);
        return IsValidDirectory(directory) ? directory : null;
    }

    /// <summary>Registers an in-flight read and captures its recovery state.</summary>
    /// <param name="client">The client identifier.</param>
    /// <returns>The shared read state, its version and any initial fallback.</returns>
    private (ActiveOperationState State, ulong Version, string? InitialFallback) BeginRead(Guid client)
    {
        lock (_gate)
        {
            ref var entry = ref CollectionsMarshal.GetValueRefOrAddDefault(_activeOperations, client, out _);
            var state = entry ??= new();
            state.Active++;
            var initialFallback = _fallback.TryGetValue(client, out var pending) ? pending.Directory : null;
            return (state, state.Version, initialFallback);
        }
    }

    /// <summary>Retains a client's write gate while a write is queued or in flight.</summary>
    /// <param name="client">The client identifier.</param>
    /// <returns>The shared operation state.</returns>
    private ActiveOperationState BeginWrite(Guid client)
    {
        lock (_gate)
        {
            ref var entry = ref CollectionsMarshal.GetValueRefOrAddDefault(_activeOperations, client, out _);
            var state = entry ??= new();
            state.Active++;
            return state;
        }
    }

    /// <summary>Reconciles a disk sample while holding the state gate.</summary>
    /// <param name="client">The client identifier.</param>
    /// <param name="state">The active read state.</param>
    /// <param name="version">The version captured before disk I/O.</param>
    /// <param name="initialFallback">The fallback visible when the read began.</param>
    /// <param name="current">The sampled disk value.</param>
    /// <returns>The remembered directory.</returns>
    private string? ReconcileRead(Guid client, ActiveOperationState state, ulong version, string? initialFallback, string? current)
    {
        var hasPending = _fallback.TryGetValue(client, out var pending);
        if (version != state.Version)
        {
            return ResolveStaleRead(current, hasPending ? pending.Directory : null, initialFallback);
        }

        if (!hasPending)
        {
            return current;
        }

        if (current is null)
        {
            return pending.Directory;
        }

        if (pending.Baseline is null)
        {
            // A restored value may predate the failed write; observe it before accepting a change.
            _fallback[client] = (pending.Directory, current);
            state.Version++;
            return pending.Directory;
        }

        if (string.Equals(current, pending.Baseline, StringComparison.Ordinal))
        {
            return pending.Directory;
        }

        _ = _fallback.Remove(client);
        state.Version++;
        return current;
    }

    /// <summary>Releases an in-flight operation and removes idle per-client state.</summary>
    /// <param name="client">The client identifier.</param>
    /// <param name="state">The registered active operation state.</param>
    private void EndOperation(Guid client, ActiveOperationState state)
    {
        lock (_gate)
        {
            state.Active--;
            if (state.Active == 0)
            {
                _ = _activeOperations.Remove(client);
            }
        }
    }

    /// <summary>Reads one bounded state file.</summary>
    /// <param name="client">Client identifier.</param>
    /// <param name="isCancelled">Checks whether the requesting dialog has closed.</param>
    /// <returns>The remembered directory, if valid.</returns>
    private string? ReadCore(Guid client, Func<bool>? isCancelled)
    {
        try
        {
            var path = GetPath(client);
            if (path is null)
            {
                return null;
            }

            if (isCancelled?.Invoke() == true)
            {
                return null;
            }

            if (_openRead is null && (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()))
            {
                return ReadUnixHistory(path, isCancelled);
            }

            using var stream = _openRead is null ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete) : _openRead(path);
            return ReadStream(stream, isCancelled);
        }
        catch (Exception ex) when (IsStorageException(ex))
        {
            return null;
        }
    }

    /// <summary>Attempts to persist the directory.</summary>
    /// <param name="client">Client identifier.</param>
    /// <param name="directory">Absolute directory.</param>
    /// <returns>Whether the write succeeded.</returns>
    private bool WriteCore(Guid client, string directory)
    {
        string? temporaryPath = null;
        try
        {
            var path = GetPath(client);
            if (path is null)
            {
                return false;
            }

            var parent = Path.GetDirectoryName(path)!;
            if (OperatingSystem.IsWindows())
            {
                _ = Directory.CreateDirectory(parent);
            }
            else
            {
                _ = Directory.CreateDirectory(parent, PrivateDirectory);
            }

            temporaryPath = Path.Combine(parent, $".{Guid.NewGuid():N}.tmp");
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Share = FileShare.None };
            if (!OperatingSystem.IsWindows())
            {
                options.UnixCreateMode = PrivateFile;
            }

            using (var stream = new FileStream(temporaryPath, options))
            {
                var bytes = StrictUtf8.GetBytes(directory);
                stream.Write(bytes);
                stream.Flush();
            }

            File.Move(temporaryPath, path, overwrite: true);
            temporaryPath = null;
            return true;
        }
        catch (Exception ex) when (IsStorageException(ex))
        {
            // Remembering a directory must never prevent a dialog from completing.
            return false;
        }
        finally
        {
            if (temporaryPath is not null)
            {
                try
                {
                    File.Delete(temporaryPath);
                }
                catch (Exception ex) when (IsStorageException(ex))
                {
                    // Best effort cleanup after a failed write.
                }
            }
        }
    }

    /// <summary>Builds the application and client-specific file path.</summary>
    /// <param name="client">Client identifier.</param>
    /// <returns>The path, or null if the root is unavailable.</returns>
    private string? GetPath(Guid client)
    {
        if (string.IsNullOrWhiteSpace(_storageRoot) || !Path.IsPathFullyQualified(_storageRoot))
        {
            return null;
        }

        var identity = Convert.ToHexString(SHA256.HashData(StrictUtf8.GetBytes(_applicationIdentity)));
        return Path.Combine(_storageRoot, "RPF", "dialog-state", identity, $"{client:N}.txt");
    }

    /// <summary>Unix history file operations.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Opens a read-only file descriptor.</summary>
        /// <param name="path">The file pathname.</param>
        /// <param name="flags">Platform-specific open flags.</param>
        /// <returns>The file descriptor, or -1 on failure.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "open", StringMarshalling = StringMarshalling.Utf8, SetLastError = true)]
        internal static partial int Open(string path, int flags);

        /// <summary>Reads bytes from a Unix descriptor.</summary>
        /// <param name="descriptor">The descriptor to read.</param>
        /// <param name="buffer">The destination buffer.</param>
        /// <param name="length">The buffer length.</param>
        /// <returns>The number of bytes read, or -1 on failure.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "read", SetLastError = true)]
        internal static unsafe partial nint Read(int descriptor, byte* buffer, nuint length);

        /// <summary>Closes a descriptor.</summary>
        /// <param name="descriptor">The descriptor to close.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc", EntryPoint = "close", SetLastError = true)]
        internal static partial int Close(int descriptor);
    }

    /// <summary>Shares invalidation and write serialization state for one client.</summary>
    private sealed class ActiveOperationState
    {
        /// <summary>Gets or sets the number of operations in flight.</summary>
        internal int Active { get; set; }

        /// <summary>Gets or sets the version of the client's reconciliation state.</summary>
        internal ulong Version { get; set; }

        /// <summary>Gets the per-client write serialization gate.</summary>
        internal Lock WriteGate { get; } = new();
    }
}
