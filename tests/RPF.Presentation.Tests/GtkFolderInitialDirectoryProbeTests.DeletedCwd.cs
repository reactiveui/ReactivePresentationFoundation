// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks startup hint behavior when the process directory is unavailable.</summary>
public sealed partial class GtkFolderInitialDirectoryProbeTests
{
    /// <summary>An absolute hint remains usable when the actual current directory has been deleted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeletedWorkingDirectoryDoesNotRejectAbsoluteHint()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        var backend = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFileDialog", throwOnError: true)!;
        var capture = backend.GetMethod("CaptureCurrentDirectory", BindingFlags.Static | BindingFlags.NonPublic)!;
        _ = capture.Invoke(null, null);
        var previous = Environment.CurrentDirectory;
        var directory = Directory.CreateTempSubdirectory("rpf-deleted-cwd-");
        (string Directory, ExceptionDispatchInfo? Error) captured;
        try
        {
            Environment.CurrentDirectory = directory.FullName;
            directory.Delete();
            captured = ((string, ExceptionDispatchInfo?))capture.Invoke(null, null)!;
        }
        finally
        {
            Environment.CurrentDirectory = previous;
        }

        await Assert.That(captured.Error?.SourceException).IsTypeOf<FileNotFoundException>();
        var absolute = Path.GetTempPath();
        using var probe = new GtkFolderInitialDirectoryProbe(absolute, string.Empty, null, captured.Directory, currentDirectoryError: captured.Error);
        await Assert.That(await TakeAsync(probe)).IsEqualTo(Path.GetFullPath(absolute));
    }
}
