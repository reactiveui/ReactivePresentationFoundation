// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Platform.Tests;

/// <summary>Checks portable dialog state persistence in isolated temporary directories.</summary>
public sealed class DialogClientStateStoreTests
{
    /// <summary>Application identity used in isolated tests.</summary>
    private const string ApplicationIdentity = "application";

    /// <summary>A length above the maximum stored directory size.</summary>
    private const int OversizedLength = 16_385;

    /// <summary>A path which is not absolute.</summary>
    private const string RelativePath = "relative";

    /// <summary>New Unix state files and directories are private to the current user.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnixStateFilesArePrivate()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        using var root = new TestRoot();
        var store = new DialogClientStateStore(root.Path, "permissions-test");
        store.Write(Guid.NewGuid(), root.Path);
        var files = Directory.GetFiles(root.Path, "*.txt", SearchOption.AllDirectories);
        await Assert.That(files.Length).IsEqualTo(1);
        const UnixFileMode otherAccess = UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute;
        await Assert.That(File.GetUnixFileMode(files[0]) & otherAccess).IsEqualTo(UnixFileMode.None);
        await Assert.That(File.GetUnixFileMode(Path.GetDirectoryName(files[0])!) & otherAccess).IsEqualTo(UnixFileMode.None);
    }

    /// <summary>State survives store instances and is isolated by application and client.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StatePersistsAndIsIsolated()
    {
        using var root = new TestRoot();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var original = Path.Combine(root.Path, "first-æ");
        var replacement = Path.Combine(root.Path, "second");
        var writer = new DialogClientStateStore(root.Path, "application-a");
        writer.Write(first, original);
        writer.Write(second, replacement);

        var reader = new DialogClientStateStore(root.Path, "application-a");
        await Assert.That(reader.Read(first)).IsEqualTo(original);
        await Assert.That(reader.Read(second)).IsEqualTo(replacement);
        await Assert.That(new DialogClientStateStore(root.Path, "application-b").Read(first)).IsNull();
        writer.Write(first, replacement);
        await Assert.That(reader.Read(first)).IsEqualTo(replacement);
    }

    /// <summary>Only explicitly provided client identifiers are stored, including the empty GUID.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullClientDoesNotPersistButEmptyGuidDoes()
    {
        using var root = new TestRoot();
        var store = new DialogClientStateStore(root.Path, ApplicationIdentity);
        store.Write(null, root.Path);
        await Assert.That(store.Read(null)).IsNull();
        await Assert.That(Directory.GetFileSystemEntries(root.Path).Length).IsEqualTo(0);
        store.Write(Guid.Empty, root.Path);
        await Assert.That(new DialogClientStateStore(root.Path, ApplicationIdentity).Read(Guid.Empty)).IsEqualTo(root.Path);
    }

    /// <summary>Malformed, oversized, and relative paths do not replace valid state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidWritesLeaveExistingStateIntact()
    {
        using var root = new TestRoot();
        var client = Guid.NewGuid();
        var store = new DialogClientStateStore(root.Path, ApplicationIdentity);
        store.Write(client, root.Path);
        store.Write(client, null);
        store.Write(client, RelativePath);
        store.Write(client, $"{root.Path}\0invalid");
        store.Write(client, root.Path + new string('x', OversizedLength));
        store.Write(client, $"{root.Path}\ud800");
        await Assert.That(store.Read(client)).IsEqualTo(root.Path);
    }

    /// <summary>Corrupted and oversized state files are ignored.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidFilesAreIgnored()
    {
        using var root = new TestRoot();
        var client = Guid.NewGuid();
        var store = new DialogClientStateStore(root.Path, ApplicationIdentity);
        store.Write(client, root.Path);
        var file = Directory.GetFiles(root.Path, "*.txt", SearchOption.AllDirectories)[0];

        await File.WriteAllBytesAsync(file, [0xff]);
        await Assert.That(store.Read(client)).IsNull();
        await File.WriteAllTextAsync(file, RelativePath);
        await Assert.That(store.Read(client)).IsNull();
        await File.WriteAllBytesAsync(file, new byte[OversizedLength]);
        await Assert.That(store.Read(client)).IsNull();
    }

    /// <summary>Unavailable storage is a harmless cache miss.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StorageFailureIsHarmless()
    {
        using var root = new TestRoot();
        var blocked = Path.Combine(root.Path, "file");
        await File.WriteAllTextAsync(blocked, "not a directory");
        var store = new DialogClientStateStore(blocked, ApplicationIdentity);
        var client = Guid.NewGuid();
        store.Write(client, root.Path);
        store.Write(client, null);
        store.Write(client, RelativePath);
        store.Write(client, $"{root.Path}\ud800");
        await Assert.That(store.Read(client)).IsEqualTo(root.Path);
        await Assert.That(new DialogClientStateStore(blocked, ApplicationIdentity).Read(client)).IsNull();
    }

    /// <summary>Failed writes take precedence over stale disk state until a later successful write.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedWriteOverridesStaleDiskState()
    {
        using var root = new TestRoot();
        var location = Path.Combine(root.Path, "state");
        var backup = Path.Combine(root.Path, "backup");
        var client = Guid.NewGuid();
        var store = new DialogClientStateStore(location, ApplicationIdentity);
        store.Write(client, root.Path);
        Directory.Move(location, backup);
        await File.WriteAllTextAsync(location, "blocked");
        var fallback = Path.Combine(root.Path, "fallback");
        store.Write(client, fallback);
        File.Delete(location);
        Directory.Move(backup, location);

        await Assert.That(store.Read(client)).IsEqualTo(fallback);
        await Assert.That(new DialogClientStateStore(location, ApplicationIdentity).Read(client)).IsEqualTo(root.Path);
        var replacement = Path.Combine(root.Path, "replacement");
        store.Write(client, replacement);
        await Assert.That(store.Read(client)).IsEqualTo(replacement);
        await Assert.That(new DialogClientStateStore(location, ApplicationIdentity).Read(client)).IsEqualTo(replacement);
    }

    /// <summary>Owns a temporary root for one test.</summary>
    private sealed class TestRoot : IDisposable
    {
        /// <summary>Gets the temporary path.</summary>
        public string Path { get; } = Directory.CreateTempSubdirectory("rpf-dialog-state-").FullName;

        /// <inheritdoc />
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
