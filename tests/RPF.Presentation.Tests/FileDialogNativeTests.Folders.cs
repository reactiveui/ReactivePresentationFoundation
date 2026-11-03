// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Exercises actual GTK folder selection, cancellation, multi-selection and veto on the GTK owner thread.</summary>
    /// <returns>The assertion task, which may be awaited after the GTK thread exits.</returns>
    private static async Task VerifyFolderDialogs()
    {
        var root = Directory.CreateTempSubdirectory("rpf-native-folder-dialog-");
        try
        {
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "one 日本語 100%")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "two folders")).FullName;
            var client = Guid.NewGuid();
            var single = SelectSingleFolder(root.FullName, first, client);
            var rememberedAfterAccept = RememberedFolder(client);
            var missing = Path.Combine(root.FullName, "missing");
            var fallback = InitialFolder(new OpenFolderDialog { InitialDirectory = missing, DefaultDirectory = second, AddToRecent = false });
            var rememberedFallback = InitialFolder(new OpenFolderDialog { InitialDirectory = missing, DefaultDirectory = second, ClientGuid = client, AddToRecent = false });
            var rootFallback = InitialFolder(new OpenFolderDialog { InitialDirectory = missing, DefaultDirectory = missing, RootDirectory = second, AddToRecent = false });
            var multiple = SelectMultipleFolders(root.FullName, SecondFilter);
            var intermediate = Path.Combine(root.FullName, "intermediate link");
            var link = Path.Combine(root.FullName, "folder link");
            _ = Directory.CreateSymbolicLink(intermediate, first);
            _ = Directory.CreateSymbolicLink(link, intermediate);
            var dereferenced = SelectLinkedFolder(root.FullName, link, true);
            var retainedLink = SelectLinkedFolder(root.FullName, link, false);
            var linkedMultiple = SelectMultipleFolders(root.FullName, expectedCount: 4);
            var veto = VetoFolderSelection(root.FullName, second, first, client);
            var rememberedAfterVeto = RememberedFolder(client);
            var navigation = ExerciseNavigationRoot(root.FullName);
            var boundary = CheckRootSelections(root.FullName);
            var recent = ObserveRecentSettings(root.FullName);

            await Assert.That(single.Result).IsTrue();
            await Assert.That(single.Name).IsEqualTo(first);
            await Assert.That(single.SafeName).IsEqualTo(Path.GetFileName(first));
            await Assert.That(single.Observed).IsEqualTo(first);
            await Assert.That(rememberedAfterAccept).IsEqualTo(first);
            await Assert.That(fallback).IsEqualTo(second);
            await Assert.That(rememberedFallback).IsEqualTo(first);
            await Assert.That(rootFallback).IsEqualTo(second);
            await Assert.That(multiple.Result).IsTrue();
            await Assert.That(multiple.Names.Order(StringComparer.Ordinal).SequenceEqual(new[] { first, second }.Order(StringComparer.Ordinal))).IsTrue();
            await Assert.That(dereferenced.Result).IsTrue();
            await Assert.That(dereferenced.Name).IsEqualTo(first);
            await Assert.That(dereferenced.Observed).IsEqualTo(first);
            await Assert.That(retainedLink.Result).IsTrue();
            await Assert.That(retainedLink.Name).IsEqualTo(link);
            await Assert.That(retainedLink.Observed).IsEqualTo(link);
            await Assert.That(linkedMultiple.Result).IsTrue();
            await Assert.That(linkedMultiple.Names.Order(StringComparer.Ordinal).SequenceEqual(new[] { first, first, first, second }.Order(StringComparer.Ordinal))).IsTrue();
            await Assert.That(veto.Result).IsFalse();
            await Assert.That(veto.Count).IsEqualTo(1);
            await Assert.That(veto.Observed).IsEqualTo(second);
            await Assert.That(veto.Restored).IsEqualTo(first);
            await Assert.That(rememberedAfterVeto).IsEqualTo(first);
            await VerifyRootResults(navigation, boundary);
            await VerifyRecentObservations(recent);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the native navigation and selection-boundary observations.</summary>
    /// <param name="navigation">The native navigation observations.</param>
    /// <param name="boundary">The path-batch validation observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootResults(
        (bool? Result, bool StartedAtRoot, bool VisitedChild, bool OutsideRequestAccepted, bool ReturnedToChild, string Name, string Child) navigation,
        (bool Root, bool Child, bool Sibling, bool Mixed, bool Unrestricted, bool OpenFile, bool SaveFile) boundary)
    {
        await Assert.That(navigation.Result).IsTrue();
        await Assert.That(navigation.StartedAtRoot).IsTrue();
        await Assert.That(navigation.VisitedChild).IsTrue();
        await Assert.That(navigation.OutsideRequestAccepted).IsTrue();
        await Assert.That(navigation.ReturnedToChild).IsTrue();
        await Assert.That(navigation.Name).IsEqualTo(navigation.Child);
        await Assert.That(boundary.Root).IsTrue();
        await Assert.That(boundary.Child).IsTrue();
        await Assert.That(boundary.Sibling).IsFalse();
        await Assert.That(boundary.Mixed).IsFalse();
        await Assert.That(boundary.Unrestricted).IsTrue();
        await Assert.That(boundary.OpenFile).IsTrue();
        await Assert.That(boundary.SaveFile).IsTrue();
    }

    /// <summary>Selects one folder and records what the acceptance event observed.</summary>
    /// <param name="root">The parent directory.</param>
    /// <param name="first">The folder to select.</param>
    /// <param name="client">The identifier for remembered state.</param>
    /// <returns>The result and observed folder names.</returns>
    private static (bool? Result, string Name, string SafeName, string? Observed) SelectSingleFolder(string root, string first, Guid client)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false, ClientGuid = client };
        string? observed = null;
        dialog.FolderOk += (_, _) => observed = dialog.FolderName;
        var result = Drive(() => dialog.ShowDialog(), (window, _, tick) => SelectFolderWhenLoaded(window, tick, first));
        return (result, dialog.FolderName, dialog.SafeFolderName, observed);
    }

    /// <summary>Selects both folders in the parent directory.</summary>
    /// <param name="root">The parent directory.</param>
    /// <param name="expectedCount">The number of folders expected in the chooser.</param>
    /// <returns>The result and selected folder names.</returns>
    private static (bool? Result, string[] Names) SelectMultipleFolders(string root, int expectedCount)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, Multiselect = true, AddToRecent = false };
        var result = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
        {
            if (tick < SelectionTick)
            {
                return;
            }

            NativeMethods.SelectAll(window);
            if (SelectedNames(window).Length != expectedCount)
            {
                return;
            }

            NativeMethods.Respond(window, Accept);
        });
        return (result, dialog.FolderNames);
    }

    /// <summary>Selects a symbolic link with the requested dereferencing option.</summary>
    /// <param name="root">The containing directory.</param>
    /// <param name="link">The directory link to select.</param>
    /// <param name="dereference">Whether the target should be returned.</param>
    /// <returns>The dialog result, selected path, and path observed during acceptance.</returns>
    private static (bool? Result, string Name, string? Observed) SelectLinkedFolder(string root, string link, bool dereference)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, DereferenceLinks = dereference, AddToRecent = false };
        string? observed = null;
        dialog.FolderOk += (_, _) => observed = dialog.FolderName;
        var result = Drive(() => dialog.ShowDialog(), (window, _, tick) => SelectFolderWhenLoaded(window, tick, link));
        return (result, dialog.FolderName, observed);
    }

    /// <summary>Vetoes a selection and then cancels the chooser.</summary>
    /// <param name="root">The parent directory.</param>
    /// <param name="candidate">The folder to select.</param>
    /// <param name="previous">The initial folder to restore.</param>
    /// <param name="client">The identifier for remembered state.</param>
    /// <returns>The result, veto count, and observed and restored names.</returns>
    private static (bool? Result, int Count, string? Observed, string Restored) VetoFolderSelection(string root, string candidate, string previous, Guid client)
    {
        var dialog = new OpenFolderDialog { FolderName = previous, InitialDirectory = root, AddToRecent = false, ClientGuid = client };
        var vetoes = 0;
        string? observed = null;
        dialog.FolderOk += (_, args) =>
        {
            vetoes++;
            observed = dialog.FolderName;
            args.Cancel = true;
        };
        var result = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
        {
            if (vetoes > 0)
            {
                NativeMethods.Respond(window, Cancel);
            }
            else
            {
                SelectFolderWhenLoaded(window, tick, candidate);
            }
        });
        return (result, vetoes, observed, dialog.FolderName);
    }

    /// <summary>Reads the initial folder chosen for an existing client identifier.</summary>
    /// <param name="client">The identifier for remembered state.</param>
    /// <returns>The remembered folder.</returns>
    private static string RememberedFolder(Guid client)
    {
        return InitialFolder(new OpenFolderDialog { ClientGuid = client, AddToRecent = false });
    }

    /// <summary>Reads the directory selected from the dialog's available hints.</summary>
    /// <param name="dialog">The folder dialog options.</param>
    /// <returns>The selected directory hint.</returns>
    private static string InitialFolder(OpenFolderDialog dialog)
    {
        using var backend = CreateBackend(dialog);
        return (string)InvokeBackend(backend, "ChooseDirectory")!;
    }

    /// <summary>Exercises root navigation and a sibling-prefix escape attempt in a real GTK chooser.</summary>
    /// <param name="parent">An owned temporary parent directory.</param>
    /// <returns>The observed navigation and selected path.</returns>
    private static (bool? Result, bool StartedAtRoot, bool VisitedChild, bool OutsideRequestAccepted, bool ReturnedToChild, string Name, string Child) ExerciseNavigationRoot(string parent)
    {
        const int SettleTicks = 8;
        const int EscapeAttempted = 2;
        const int ReadyToSelect = 3;
        var root = Directory.CreateDirectory(Path.Combine(parent, "limited")).FullName;
        var child = Directory.CreateDirectory(Path.Combine(root, "child")).FullName;
        var outside = Directory.CreateDirectory(Path.Combine(parent, "limited-sibling")).FullName;
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = outside, FolderName = outside, AddToRecent = false };
        var stage = 0;
        var attemptTick = 0;
        var started = false;
        var visited = false;
        var attempted = false;
        var returned = false;
        var result = Drive(() => dialog.ShowDialog(), (window, isMessage, tick) =>
        {
            var current = CurrentFolder(window);
            if (stage == 0 && tick >= SelectionTick && current == root)
            {
                started = true;
                _ = Call(nameof(CurrentFolder), window, child);
                stage = 1;
            }
            else if (stage == 1 && current == child)
            {
                visited = true;
                attempted = (int)Call(nameof(CurrentFolder), window, outside)! != 0;
                attemptTick = tick;
                stage = EscapeAttempted;
            }
            else if (stage == EscapeAttempted && tick >= attemptTick + SettleTicks)
            {
                returned = current == child;
                stage = ReadyToSelect;
            }
            else if (stage == ReadyToSelect)
            {
                SelectFolderWhenLoaded(window, tick, child);
            }
        });
        return (result, started, visited, attempted, returned, dialog.FolderName, child);
    }

    /// <summary>Checks single and multiple selections against the root boundary.</summary>
    /// <param name="parent">An owned temporary parent directory.</param>
    /// <returns>The boundary decisions for the selected paths.</returns>
    private static (bool Root, bool Child, bool Sibling, bool Mixed, bool Unrestricted, bool OpenFile, bool SaveFile) CheckRootSelections(string parent)
    {
        var root = Path.Combine(parent, "limited");
        var child = Path.Combine(root, "child");
        var sibling = Path.Combine(parent, "limited-sibling");
        using var constrained = CreateBackend(new OpenFolderDialog { RootDirectory = root, AddToRecent = false });
        using var unrestricted = CreateBackend(new OpenFolderDialog { AddToRecent = false });
        using var open = CreateBackend(new OpenFileDialog { RootDirectory = root, AddToRecent = false });
        using var save = CreateBackend(new SaveFileDialog { RootDirectory = root, AddToRecent = false });
        var insideFile = Path.Combine(child, "file.txt");
        var outsideFile = Path.Combine(sibling, "file.txt");
        return (Allowed(constrained, [root]), Allowed(constrained, [child]), Allowed(constrained, [sibling]), Allowed(constrained, [child, sibling]), Allowed(unrestricted, [sibling]),
            Allowed(open, [insideFile]) && !Allowed(open, [outsideFile]), Allowed(save, [insideFile]) && !Allowed(save, [outsideFile]));
    }

    /// <summary>Asks the backend to validate a batch of selected paths.</summary>
    /// <param name="backend">The GTK backend.</param>
    /// <param name="paths">The proposed selections.</param>
    /// <returns>Whether the batch is within the configured boundary.</returns>
    private static bool Allowed(IDisposable backend, string[] paths) => (bool)InvokeBackend(backend, "SelectionWithinRoot", (object)paths)!;

    /// <summary>Reads the chooser's current folder and frees its native filename.</summary>
    /// <param name="window">The GTK chooser.</param>
    /// <returns>The current path, or null during navigation.</returns>
    private static string? CurrentFolder(nint window)
    {
        var value = (nint)Call("GetCurrentFolder", window)!;
        if (value == 0)
        {
            return null;
        }

        try
        {
            return System.Runtime.InteropServices.Marshal.PtrToStringUTF8(value);
        }
        finally
        {
            _ = Call("Free", value);
        }
    }

    /// <summary>Selects and accepts a folder once GTK has loaded the chooser.</summary>
    /// <param name="window">The chooser window.</param>
    /// <param name="tick">The current automation tick.</param>
    /// <param name="folder">The folder to select.</param>
    private static void SelectFolderWhenLoaded(nint window, int tick, string folder)
    {
        if (tick < SelectionTick)
        {
            return;
        }

        _ = Call("SetFileName", window, folder);
        if (!SelectedNames(window).Contains(folder, StringComparer.Ordinal))
        {
            return;
        }

        NativeMethods.Respond(window, Accept);
    }
}
