// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Security;
using System.Security.Cryptography;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Persists a directory for each explicit dialog client and application.</summary>
internal sealed class DialogClientStateStore
{
    /// <summary>Maximum encoded directory length.</summary>
    private const int MaximumBytes = 16_384;

    /// <summary>Permissions for created directories.</summary>
    private const UnixFileMode PrivateDirectory = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    /// <summary>Permissions for created state files.</summary>
    private const UnixFileMode PrivateFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    /// <summary>Rejects malformed UTF-8 and invalid input characters.</summary>
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Serializes access to the fallback cache and disk.</summary>
    private readonly Lock _gate = new();

    /// <summary>Failed writes and the first valid disk value observed after each failure.</summary>
    private readonly Dictionary<Guid, (string Directory, string? Baseline)> _fallback = new();

    /// <summary>Configured storage root.</summary>
    private readonly string? _storageRoot;

    /// <summary>Identity used to isolate applications.</summary>
    private readonly string _applicationIdentity;

    /// <summary>Initializes a new instance of the <see cref="DialogClientStateStore"/> class.</summary>
    /// <param name="storageRoot">Root directory, or null for the platform default.</param>
    /// <param name="applicationIdentity">Identity, or null for the entry application.</param>
    internal DialogClientStateStore(string? storageRoot = null, string? applicationIdentity = null)
    {
        _storageRoot = storageRoot ?? GetDefaultRoot();
        _applicationIdentity = applicationIdentity ?? GetDefaultApplicationIdentity();
    }

    /// <summary>Reads a remembered absolute directory, or null when none is available.</summary>
    /// <param name="clientGuid">Explicit client identifier, or null.</param>
    /// <returns>The remembered directory, if available.</returns>
    internal string? Read(Guid? clientGuid)
    {
        if (clientGuid is not Guid client)
        {
            return null;
        }

        lock (_gate)
        {
            if (!_fallback.TryGetValue(client, out var pending))
            {
                return ReadCore(client);
            }

            var current = ReadCore(client);
            if (current is null)
            {
                return pending.Directory;
            }

            if (pending.Baseline is null)
            {
                // A restored value may predate the failed write; observe it before accepting a change.
                _fallback[client] = (pending.Directory, current);
                return pending.Directory;
            }

            if (string.Equals(current, pending.Baseline, StringComparison.Ordinal))
            {
                return pending.Directory;
            }

            _ = _fallback.Remove(client);
            return current;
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

        lock (_gate)
        {
            if (WriteCore(client, directory))
            {
                _ = _fallback.Remove(client);
            }
            else
            {
                _fallback[client] = (directory, null);
            }
        }
    }

    /// <summary>Finds a stable identity that distinguishes application locations.</summary>
    /// <returns>The application identity.</returns>
    private static string GetDefaultApplicationIdentity()
    {
        var assembly = Assembly.GetEntryAssembly();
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

    /// <summary>Reads one bounded state file.</summary>
    /// <param name="client">Client identifier.</param>
    /// <returns>The remembered directory, if valid.</returns>
    private string? ReadCore(Guid client)
    {
        try
        {
            var path = GetPath(client);
            if (path is null)
            {
                return null;
            }

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var bytes = new byte[MaximumBytes + 1];
            var count = 0;
            while (count < bytes.Length)
            {
                var read = stream.Read(bytes, count, bytes.Length - count);
                if (read == 0)
                {
                    break;
                }

                count += read;
            }

            if (count == 0 || count > MaximumBytes)
            {
                return null;
            }

            var directory = StrictUtf8.GetString(bytes, 0, count);
            return IsValidDirectory(directory) ? directory : null;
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
}
