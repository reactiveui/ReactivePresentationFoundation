// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks how a commit replaces the container file: the sharing mode, the permissions and a symbolic link to the file.</summary>
public sealed class CompoundFileCommitReplacementTests
{
    /// <summary>The name of the container file.</summary>
    private const string ContainerFileName = "container.cfb";

    /// <summary>The name of the stream that the tests add.</summary>
    private const string AddedName = "Added";

    /// <summary>The permissions that differ from the default of a new file.</summary>
    private const UnixFileMode RestrictedMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead;

    /// <summary>The sector size of the test containers.</summary>
    private const int SectorSize = 512;

    /// <summary>The committed file is exclusive from before the rename until the container is closed, so no other opener fits in between.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExclusiveShareIsHeldWhileTheImageReplacesTheFile()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var directory = Directory.CreateTempSubdirectory();
        var path = Path.Combine(directory.FullName, ContainerFileName);
        var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize);
        try
        {
            var intruders = 0;
            container.ContainerFileReplacer = (source, destination) =>
            {
                File.Move(source, destination, overwrite: true);

                // Another opener tries the new file the moment the rename has happened.
                try
                {
                    using var intruder = new FileStream(destination, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                    intruders++;
                }
                catch (IOException)
                {
                    // The container still holds the file exclusively.
                }
            };
            _ = container.Root.CreateStream(AddedName);
            container.Flush();

            await Assert.That(intruders).IsEqualTo(0);
            await Assert.That(() => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)).ThrowsExactly<IOException>();
            await Assert.That(container.Root.StreamExists(AddedName)).IsTrue();
        }
        finally
        {
            container.Close();
            directory.Delete(recursive: true);
        }
    }

    /// <summary>The sequence that closes the old handle and reopens the file stays available and still replaces the file.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReopenSequenceStillReplacesTheFile()
    {
        var directory = Directory.CreateTempSubdirectory();
        var path = Path.Combine(directory.FullName, ContainerFileName);
        var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize);
        try
        {
            container.KeepsImageHandle = false;
            var opens = 0;
            container.ContainerFileOpener = (containerPath, share) =>
            {
                opens++;
                return new FileStream(containerPath, FileMode.Open, FileAccess.ReadWrite, share);
            };
            _ = container.Root.CreateStream(AddedName);
            container.Flush();

            await Assert.That(opens).IsEqualTo(1);
            await Assert.That(container.Root.StreamExists(AddedName)).IsTrue();
        }
        finally
        {
            container.Close();
            directory.Delete(recursive: true);
        }

    }

    /// <summary>A commit gives the new file the permissions of the file it replaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementKeepsThePermissionsOfTheFile()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var directory = Directory.CreateTempSubdirectory();
        var path = Path.Combine(directory.FullName, ContainerFileName);
        var container = CompoundFileContainerFactory.Open(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize);
        try
        {
            File.SetUnixFileMode(path, RestrictedMode);
            _ = container.Root.CreateStream(AddedName);
            container.Flush();
            await Assert.That(File.GetUnixFileMode(path)).IsEqualTo(RestrictedMode);

            container.Close();
            await Assert.That(File.GetUnixFileMode(path)).IsEqualTo(RestrictedMode);
        }
        finally
        {
            container.Close();
            directory.Delete(recursive: true);
        }
    }

    /// <summary>A container opened through a symbolic link changes the file the link points to and keeps the link.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementFollowsASymbolicLink()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var directory = Directory.CreateTempSubdirectory();
        var target = Path.Combine(directory.FullName, ContainerFileName);
        var link = Path.Combine(directory.FullName, "link.cfb");
        try
        {
            CompoundFileContainerFactory.Open(target, FileMode.Create, FileAccess.ReadWrite, FileShare.None, SectorSize).Close();
            _ = File.CreateSymbolicLink(link, target);

            var container = CompoundFileContainerFactory.Open(link, FileMode.Open, FileAccess.ReadWrite, FileShare.None, SectorSize);
            _ = container.Root.CreateStream(AddedName);
            container.Close();

            await Assert.That(new FileInfo(link).LinkTarget).IsEqualTo(target);
            var reopened = CompoundFileContainerFactory.Open(target, FileMode.Open, FileAccess.Read, FileShare.Read, SectorSize);
            try
            {
                await Assert.That(reopened.Root.StreamExists(AddedName)).IsTrue();
            }
            finally
            {
                reopened.Close();
            }

            await Assert.That(Directory.GetFiles(directory.FullName, ".*", SearchOption.TopDirectoryOnly).Length).IsEqualTo(0);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
