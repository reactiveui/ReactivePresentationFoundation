// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Chooses the focused managed-path check or the existing native scenarios.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExecuteFolderPathProbeOrRoot() =>
        Environment.GetEnvironmentVariable("RPF_FOLDER_MANAGED_PATH_FOCUSED_TESTS") == "1"
            ? VerifyFocusedManagedFolderPaths()
            : ExecuteRootProbeOrFolderSelection();

    /// <summary>Runs managed-path chooser cases independently of the full native scenario.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFocusedManagedFolderPaths()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-managed-paths-");
        try
        {
            await VerifyPathScenarios(root.FullName);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Matches WPF's displayed prefix for an initial name containing a null.</summary>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyNullFolderName()
    {
        const string original = "before\0\uD800";
        var dialog = new OpenFolderDialog { FolderName = original, AddToRecent = false };
        string? displayed = null;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            var entry = FindFolderNameEntry(window);
            if (entry == 0)
            {
                return;
            }

            displayed = EntryText(entry);
            NativeMethods.Respond(window, Cancel);
        });

        var (invalidPrefix, _) = ShowFolderWithPath(0, "\uD800\0ignored");
        var accepted = AcceptNullNamePrefix();
        var hints = ObserveNullDirectoryHints();

        await Assert.That(displayed).IsEqualTo("before");
        await Assert.That(result).IsFalse();
        await Assert.That(dialog.FolderName).IsEqualTo(original);
        await Assert.That(invalidPrefix).IsTypeOf<IOException>();
        await Assert.That(accepted.Result).IsTrue();
        await Assert.That(accepted.Name).IsEqualTo(accepted.Expected);
        await Assert.That(accepted.Calls).IsEqualTo(1);
        await Assert.That(hints).IsTrue();
    }

    /// <summary>Checks both startup directory options using the real GTK chooser.</summary>
    /// <returns>Whether both dialogs displayed the expected folder and retained their options.</returns>
    private static bool ObserveNullDirectoryHints()
    {
        var root = Directory.CreateTempSubdirectory("rpf-null-hint-");
        try
        {
            var hint = $"{root.FullName}\0\uD800";
            foreach (var initial in new[] { true, false })
            {
                var dialog = new OpenFolderDialog { AddToRecent = false };
                dialog.InitialDirectory = initial ? hint : string.Empty;
                dialog.DefaultDirectory = initial ? string.Empty : hint;
                var displayed = false;
                var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
                {
                    if (message || tick < SelectionTick || CurrentFolder(window) != root.FullName)
                    {
                        return;
                    }

                    displayed = true;
                    NativeMethods.Respond(window, Cancel);
                });
                if (result != false || !displayed || (initial ? dialog.InitialDirectory : dialog.DefaultDirectory) != hint)
                {
                    return false;
                }
            }

            return true;
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Selects an existing initial prefix through the native chooser.</summary>
    /// <returns>The accepted name and callback count.</returns>
    private static (bool? Result, string Name, string Expected, int Calls) AcceptNullNamePrefix()
    {
        var root = Directory.CreateTempSubdirectory("rpf-null-folder-");
        try
        {
            var expected = Directory.CreateDirectory(Path.Combine(root.FullName, "before")).FullName;
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, FolderName = "before\0\uD800", AddToRecent = false };
            var calls = 0;
            var submitted = false;
            dialog.FolderOk += (_, _) => calls++;
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (submitted || message || tick < SelectionTick || !FolderChooserReady(window) || FindFolderNameEntry(window) == 0)
                {
                    return;
                }

                submitted = true;
                ClickFolderSelect(window);
            });
            return (result, dialog.FolderName, expected, calls);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Runs native path scenarios before awaiting their assertions.</summary>
    /// <param name="root">An isolated test directory.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyPathScenarios(string root)
    {
        var managed = ExerciseManagedFolderPaths(root);
        var native = ExerciseInvalidNativeFolderName();
        var nullName = VerifyNullFolderName();
        await VerifyManagedFolderPaths(managed);
        await VerifyInvalidNativeFolderName(native);
        await nullName;
    }

    /// <summary>Exercises malformed and valid managed paths through the public GTK dialog.</summary>
    /// <param name="root">An isolated test directory.</param>
    /// <returns>The filesystem and dialog observations.</returns>
    private static (bool[] Exists, Exception?[] InvalidFailures, bool?[] InvalidResults, Exception?[] ValidFailures, bool?[] ValidResults) ExerciseManagedFolderPaths(string root)
    {
        var replacement = Directory.CreateDirectory(Path.Combine(root, "path-\uFFFD")).FullName;
        var supplementary = Directory.CreateDirectory(Path.Combine(root, "path-\U0001F600")).FullName;
        var invalidPaths = new[] { Path.Combine(root, "path-\uD800"), Path.Combine(root, "path-\uDC00") };
        var exists = Array.ConvertAll(invalidPaths, Directory.Exists);
        var invalidFailures = new List<Exception?>();
        var invalidResults = new List<bool?>();
        var validFailures = new List<Exception?>();
        var validResults = new List<bool?>();

        const int PathPropertyCount = 5;
        foreach (var path in invalidPaths)
        {
            for (var property = 0; property < PathPropertyCount; property++)
            {
                var (failure, result) = ShowFolderWithPath(property, path);
                invalidFailures.Add(failure);
                invalidResults.Add(result);
            }
        }

        foreach (var path in new[] { replacement, supplementary })
        {
            for (var property = 0; property < PathPropertyCount; property++)
            {
                var (failure, result) = ShowFolderWithPath(property, path);
                validFailures.Add(failure);
                validResults.Add(result);
            }
        }

        return (exists, [.. invalidFailures], [.. invalidResults], [.. validFailures], [.. validResults]);
    }

    /// <summary>Shows and cancels a chooser with one path-bearing property set.</summary>
    /// <param name="property">The property index.</param>
    /// <param name="path">The path to assign.</param>
    /// <returns>The failure, if any, and dialog result.</returns>
    private static (Exception? Failure, bool? Result) ShowFolderWithPath(int property, string path)
    {
        var dialog = new OpenFolderDialog { AddToRecent = false };
        const int DefaultDirectoryIndex = 2;
        const int RootDirectoryIndex = 3;
        const int CustomPlacesIndex = 4;
        if (property == 0)
        {
            dialog.FolderName = path;
        }
        else if (property == 1)
        {
            dialog.InitialDirectory = path;
        }
        else if (property == DefaultDirectoryIndex)
        {
            dialog.DefaultDirectory = path;
        }
        else if (property == RootDirectoryIndex)
        {
            dialog.RootDirectory = path;
        }
        else if (property == CustomPlacesIndex)
        {
            dialog.CustomPlaces.Add(new(path));
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(property));
        }

        try
        {
            return (null, Drive(() => dialog.ShowDialog(), static (window, _, tick) => RespondWhenLoaded(window, tick, Cancel)));
        }
        catch (Exception exception)
        {
            return (exception, null);
        }
    }

    /// <summary>Checks that used lossy paths are rejected and valid Unicode remains usable.</summary>
    /// <param name="observations">The filesystem and dialog observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyManagedFolderPaths((bool[] Exists, Exception?[] InvalidFailures, bool?[] InvalidResults, Exception?[] ValidFailures, bool?[] ValidResults) observations)
    {
        foreach (var exists in observations.Exists)
        {
            await Assert.That(exists).IsTrue();
        }

        const int PathPropertyCount = 5;
        const int RootDirectoryIndex = 3;
        const int CustomPlacesIndex = 4;
        for (var index = 0U; index < observations.InvalidFailures.Length; index++)
        {
            var property = index % PathPropertyCount;
            if (property is RootDirectoryIndex or CustomPlacesIndex)
            {
                await Assert.That(observations.InvalidFailures[index]).IsNull();
                await Assert.That(observations.InvalidResults[index]).IsFalse();
            }
            else
            {
                await Assert.That(observations.InvalidFailures[index]).IsTypeOf<IOException>()
                    .Because(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Invalid path case {index} must reject a lossy path."));
            }
        }

        foreach (var failure in observations.ValidFailures)
        {
            await Assert.That(failure).IsNull();
        }

        foreach (var result in observations.ValidResults)
        {
            await Assert.That(result).IsFalse();
        }
    }
}
