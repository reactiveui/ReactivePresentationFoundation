// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>A missing folder is rejected before FolderOk regardless of ValidateNames.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingFolderIsRejectedWithEitherValidationSetting()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FOLDER_VALIDATE_MISSING_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display with RPF_FOLDER_VALIDATE_MISSING_TESTS=1.");
            return;
        }

        var data = Environment.GetEnvironmentVariable(DataHomeVariable);
        var state = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(data, Path.GetTempPath()) || !GlibUsesRecentDirectory(data!) ||
            !IsIsolatedRecentDirectory(state, Path.GetTempPath()) || string.Equals(data, state, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh rpf-dialog-test-* temporary directories.");
            return;
        }

        var root = Directory.CreateTempSubdirectory("rpf-missing-validation-");
        try
        {
            foreach (var validate in new[] { false, true })
            {
                Exception? failure = null;
                (bool? Result, bool MessageShown, string Name, string Path, int EventCount) observed = default;
                var thread = new Thread(() =>
                {
                    try
                    {
                        observed = ExerciseMissingFolderName(Path.Combine(root.FullName, "missing"), root.FullName, validate);
                    }
                    catch (Exception exception)
                    {
                        failure = exception;
                    }
                });
                thread.Start();
                thread.Join();
                if (failure is not null)
                {
                    ExceptionDispatchInfo.Capture(failure).Throw();
                }

                await Assert.That(observed.MessageShown).IsTrue();
                await Assert.That(observed.Result).IsFalse();
                await Assert.That(observed.Name).IsEqualTo(observed.Path);
                await Assert.That(observed.EventCount).IsEqualTo(0);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }
}
