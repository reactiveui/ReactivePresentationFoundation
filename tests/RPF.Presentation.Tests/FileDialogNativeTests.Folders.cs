// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The unavailable directory name used by hint tests.</summary>
    private const string MissingDirectoryName = "missing";

    /// <summary>Exercises actual GTK folder selection, cancellation, multi-selection and veto on the GTK owner thread.</summary>
    /// <returns>The assertion task, which may be awaited after the GTK thread exits.</returns>
    private static async Task VerifyFolderDialogs()
    {
        var root = Directory.CreateTempSubdirectory("rpf-native-folder-dialog-");
        try
        {
            var selectedChooserOverWindow = RunOnGtkWorker(ObserveChooserWindowFilter);
            var rootStarts = ObserveRootStarts(root.FullName);
            var first = Directory.CreateDirectory(Path.Combine(root.FullName, "one 日本語 100%")).FullName;
            var second = Directory.CreateDirectory(Path.Combine(root.FullName, "two folders")).FullName;
            var client = Guid.NewGuid();
            var single = SelectSingleFolder(root.FullName, first, client);
            var rememberedAfterAccept = RememberedFolder(client);
            var missing = Path.Combine(root.FullName, MissingDirectoryName);
            var fallback = InitialFolder(new OpenFolderDialog { InitialDirectory = missing, DefaultDirectory = second, AddToRecent = false });
            var rememberedFallback = InitialFolder(new OpenFolderDialog { InitialDirectory = missing, DefaultDirectory = second, ClientGuid = client, AddToRecent = false });
            var multiple = SelectMultipleFolders(root.FullName, SecondFilter);
            var link = CreateFolderLink(root.FullName, first);
            var dereferenced = SelectLinkedFolder(root.FullName, link, true);
            var retainedLink = SelectLinkedFolder(root.FullName, link, false);
            var linkedMultiple = SelectMultipleFolders(root.FullName, expectedCount: 4);
            var veto = VetoFolderSelection(root.FullName, second, first, client);
            var rememberedAfterVeto = RememberedFolder(client);
            var clientMutation = ExerciseClientMutation(root.FullName, first);
            var navigation = ExerciseFolderRootScenarios(root.FullName);
            var replacement = ExerciseFolderRootTreeReplacement(root.FullName);
            var recent = RunOnGtkWorker(() => ObserveRecentSettings(root.FullName));
            var history = ExerciseSharedHistory(root.FullName, first, second);
            await VerifyAllFolderPaths(root.FullName, first, second);
            await VerifySingleFolder(single, first);
            await VerifyRootStarts(rootStarts, root.FullName);
            await Assert.That(rememberedAfterAccept).IsEqualTo(first);
            await Assert.That(fallback).IsEqualTo(second);
            await Assert.That(rememberedFallback).IsEqualTo(first);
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
            await Assert.That(selectedChooserOverWindow).IsTrue();
            await VerifyVetoFolder(veto, second, first);
            await Assert.That(rememberedAfterVeto).IsEqualTo(first);
            await VerifyClientMutation(clientMutation, first);
            await VerifyRootResults(navigation.Root, root.FullName, navigation.Tree, navigation.Sync, navigation.Refresh);
            await VerifyFolderRootTreeReplacement(replacement);
            await VerifyRecentObservations(recent);
            await VerifySharedHistory(history, first, second);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Creates a two-hop symbolic link for folder selection.</summary>
    /// <param name="root">The temporary directory.</param>
    /// <param name="target">The final target.</param>
    /// <returns>The outer symbolic-link path.</returns>
    private static string CreateFolderLink(string root, string target)
    {
        var intermediate = Path.Combine(root, "intermediate link");
        var link = Path.Combine(root, "folder link");
        _ = Directory.CreateSymbolicLink(intermediate, target);
        _ = Directory.CreateSymbolicLink(link, intermediate);
        return link;
    }

    /// <summary>Selects a folder whose raw Unix path cannot be represented by a managed path.</summary>
    /// <returns>The observed native selection, failure, and public dialog state.</returns>
    private static (bool RawNameSelected, Exception? Failure, string FolderName, string[] FolderNames, string Previous, int FolderOkCount) ExerciseInvalidNativeFolderName()
    {
        var root = Directory.CreateTempSubdirectory("rpf-invalid-folder-");
        var previous = Directory.CreateDirectory(Path.Combine(root.FullName, "previous")).FullName;
        var prefix = Encoding.UTF8.GetBytes(Path.Combine(root.FullName, "invalid-"));
        const int InvalidByteAndTerminatorLength = 2;
        var rawPath = new byte[prefix.Length + InvalidByteAndTerminatorLength];
        prefix.CopyTo(rawPath, 0);
        rawPath[prefix.Length] = 0xff;
        var nativePath = Marshal.AllocHGlobal(rawPath.Length);
        Marshal.Copy(rawPath, 0, nativePath, rawPath.Length);
        try
        {
            if (NativeMethods.MakeDirectory(nativePath, 0x1c0) != 0)
            {
                throw new IOException("Could not create the raw-byte test directory.");
            }

            var dialog = new OpenFolderDialog { FolderName = previous, InitialDirectory = root.FullName, Multiselect = true, AddToRecent = false };
            var folderOkCount = 0;
            dialog.FolderOk += (_, _) => folderOkCount++;
            var navigated = false;
            var selected = false;
            Exception? failure = null;
            try
            {
                _ = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
                {
                    if (tick < SelectionTick)
                    {
                        return;
                    }

                    if (!navigated)
                    {
                        navigated = NativeMethods.SetCurrentFolder(window, root.FullName) != 0;
                        return;
                    }

                    NativeMethods.SelectAll(window);
                    selected = HasSelectedRawPath(window, rawPath.AsSpan(0, rawPath.Length - 1));
                    if (!selected)
                    {
                        return;
                    }

                    NativeMethods.Respond(window, Accept);
                });
            }
            catch (Exception exception)
            {
                failure = exception;
            }

            return (selected, failure, dialog.FolderName, dialog.FolderNames, previous, folderOkCount);
        }
        finally
        {
            _ = NativeMethods.RemoveDirectory(nativePath);
            Marshal.FreeHGlobal(nativePath);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks the native filename bytes without decoding or replacing invalid sequences.</summary>
    /// <param name="chooser">The GTK chooser.</param>
    /// <param name="expected">The expected bytes without a terminator.</param>
    /// <returns>Whether GTK selected the exact raw path.</returns>
    private static bool HasSelectedRawPath(nint chooser, ReadOnlySpan<byte> expected)
    {
        var list = (nint)Call("GetFileNames", chooser)!;
        var matched = false;
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                var value = Marshal.ReadIntPtr(node);
                var length = 0;
                while (Marshal.ReadByte(value, length) != 0)
                {
                    length++;
                }

                if (length != expected.Length)
                {
                    continue;
                }

                var bytes = new byte[length];
                Marshal.Copy(value, bytes, 0, length);
                matched |= expected.SequenceEqual(bytes);
            }
        }
        finally
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                _ = Call("Free", Marshal.ReadIntPtr(node));
            }

            _ = Call("FreeList", list);
        }

        return matched;
    }

    /// <summary>Checks that a non-representable native selection leaves the public state unchanged.</summary>
    /// <param name="result">The native and public observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyInvalidNativeFolderName((bool RawNameSelected, Exception? Failure, string FolderName, string[] FolderNames, string Previous, int FolderOkCount) result)
    {
        await Assert.That(result.RawNameSelected).IsTrue();
        await Assert.That(result.Failure).IsTypeOf<IOException>();
        await Assert.That(result.FolderName).IsEqualTo(result.Previous);
        await Assert.That(result.FolderNames.SequenceEqual(new[] { result.Previous })).IsTrue();
        await Assert.That(result.FolderOkCount).IsEqualTo(0);
    }

    /// <summary>Checks the selected folder and its published safe name.</summary>
    /// <param name="result">The observed selection.</param>
    /// <param name="folder">The expected folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifySingleFolder((bool? Result, string Name, string SafeName, string? Observed) result, string folder)
    {
        await Assert.That(result.Result).IsTrue();
        await Assert.That(result.Name).IsEqualTo(folder);
        await Assert.That(result.SafeName).IsEqualTo(Path.GetFileName(folder));
        await Assert.That(result.Observed).IsEqualTo(folder);
    }

    /// <summary>Checks one vetoed native acceptance and subsequent cancellation without changing selection.</summary>
    /// <param name="result">The veto and native response observations.</param>
    /// <param name="candidate">The folder observed by the handler.</param>
    /// <param name="previous">The folder restored after the veto.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyVetoFolder((bool? Result, int Count, string? Observed, string Restored, int Submissions, int Responses) result, string candidate, string previous)
    {
        await Assert.That(result.Result).IsFalse();
        await Assert.That(result.Count).IsEqualTo(1);
        await Assert.That(result.Submissions).IsEqualTo(1);
        await Assert.That(result.Responses).IsEqualTo(1);
        await Assert.That(result.Observed).IsEqualTo(candidate);
        await Assert.That(result.Restored).IsEqualTo(previous);
    }

    /// <summary>Exercises the veto driver without unrelated folder scenarios.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFocusedFolderVeto()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-veto-");
        try
        {
            var previous = Directory.CreateDirectory(Path.Combine(root.FullName, "previous")).FullName;
            var candidate = Directory.CreateDirectory(Path.Combine(root.FullName, "candidate")).FullName;
            var result = VetoFolderSelection(root.FullName, candidate, previous, Guid.NewGuid());
            await VerifyVetoFolder(result, candidate, previous);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks parent navigation and the folder root tree.</summary>
    /// <param name="navigation">The folder-dialog observations.</param>
    /// <param name="parent">The selected parent path.</param>
    /// <param name="tree">The rooted tree navigation observations.</param>
    /// <param name="sync">The chooser-to-tree synchronization observations.</param>
    /// <param name="refresh">The live tree refresh observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootResults(
        (bool? Result, bool StartedAtRoot, bool ParentRequestAccepted, bool VisitedParent, string Name, string? Observed, string InitialHint) navigation,
        string parent,
        (bool? Result, bool Initial, bool Child, bool Grandchild, string Actual, string Expected) tree,
        (bool? Result, bool InitialDeep, bool Root, bool Deep, bool Outside, bool Hidden, bool TreeNavigation) sync,
        (bool? Result, bool Created, bool Renamed, bool Deleted, bool Preserved) refresh)
    {
        await VerifyNavigationRoot(navigation, parent);
        await VerifyFolderRootTree(tree);
        await VerifyFolderRootTreeSync(sync);
        await VerifyFolderRootTreeRefresh(refresh);
    }

    /// <summary>Checks navigation above the supplied root and acceptance of the parent.</summary>
    /// <param name="navigation">The native navigation observations.</param>
    /// <param name="parent">The expected selected parent.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyNavigationRoot(
        (bool? Result, bool StartedAtRoot, bool ParentRequestAccepted, bool VisitedParent, string Name, string? Observed, string InitialHint) navigation,
        string parent)
    {
        await Assert.That(navigation.Result).IsTrue();
        await Assert.That(navigation.StartedAtRoot).IsTrue();
        await Assert.That(navigation.ParentRequestAccepted).IsTrue();
        await Assert.That(navigation.VisitedParent).IsTrue();
        await Assert.That(navigation.Name).IsEqualTo(parent);
        await Assert.That(navigation.Observed).IsEqualTo(parent);
        await Assert.That(navigation.InitialHint).IsEqualTo(parent);
    }

    /// <summary>Runs the unchanged navigation assertions without unrelated native scenarios.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFocusedNavigationRoot()
    {
        var parent = Directory.CreateTempSubdirectory("rpf-navigation-root-");
        try
        {
            var result = ExerciseNavigationRoot(parent.FullName);
            await VerifyNavigationRoot(result, parent.FullName);
        }
        finally
        {
            parent.Delete(recursive: true);
        }
    }

    /// <summary>Selects one folder and records what the acceptance event observed.</summary>
    /// <param name="root">The parent directory.</param>
    /// <param name="first">The folder to select.</param>
    /// <param name="client">The identifier for remembered state.</param>
    /// <param name="replacementClient">A client identifier to assign in the acceptance event.</param>
    /// <returns>The result and observed folder names.</returns>
    private static (bool? Result, string Name, string SafeName, string? Observed) SelectSingleFolder(string root, string first, Guid client, Guid? replacementClient = null)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false, ClientGuid = client };
        string? observed = null;
        dialog.FolderOk += (_, _) =>
        {
            observed = dialog.FolderName;
            dialog.ClientGuid = replacementClient ?? dialog.ClientGuid;
        };
        var driver = new FolderAcceptanceDriver(first, repeat: false);
        var result = Drive(() => dialog.ShowDialog(), driver.Step);
        GC.KeepAlive(driver);
        return (result, dialog.FolderName, dialog.SafeFolderName, observed);
    }

    /// <summary>Changes the client in FolderOk and reads the history of both clients.</summary>
    /// <param name="root">The parent directory.</param>
    /// <param name="folder">The accepted folder.</param>
    /// <returns>The result and the original and replacement client histories.</returns>
    private static (bool? Result, string Original, string Replacement) ExerciseClientMutation(string root, string folder)
    {
        var original = Guid.NewGuid();
        var replacement = Guid.NewGuid();
        var result = SelectSingleFolder(root, folder, original, replacement);
        return (result.Result, RememberedFolder(original), RememberedFolder(replacement));
    }

    /// <summary>Checks that FolderOk mutation does not redirect the saved selection.</summary>
    /// <param name="result">The observed dialog result and histories.</param>
    /// <param name="folder">The expected accepted folder.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyClientMutation((bool? Result, string Original, string Replacement) result, string folder)
    {
        await Assert.That(result.Result).IsTrue();
        await Assert.That(result.Original).IsEqualTo(folder);
        await Assert.That(result.Replacement).IsEqualTo(string.Empty);
    }

    /// <summary>Selects both folders in the parent directory.</summary>
    /// <param name="root">The parent directory.</param>
    /// <param name="expectedCount">The number of folders expected in the chooser.</param>
    /// <returns>The result and selected folder names.</returns>
    private static (bool? Result, string[] Names) SelectMultipleFolders(string root, int expectedCount)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, Multiselect = true, AddToRecent = false };
        var submitted = false;
        var result = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
        {
            if (submitted || tick < SelectionTick)
            {
                return;
            }

            NativeMethods.SelectAll(window);
            if (SelectedNames(window).Length != expectedCount)
            {
                return;
            }

            submitted = true;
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
        var driver = new FolderAcceptanceDriver(link, repeat: false);
        var result = Drive(() => dialog.ShowDialog(), driver.Step);
        GC.KeepAlive(driver);
        return (result, dialog.FolderName, observed);
    }

    /// <summary>Vetoes a selection and then cancels the chooser.</summary>
    /// <param name="root">The parent directory.</param>
    /// <param name="candidate">The folder to select.</param>
    /// <param name="previous">The initial folder to restore.</param>
    /// <param name="client">The identifier for remembered state.</param>
    /// <returns>The result, veto count, and observed and restored names.</returns>
    private static (bool? Result, int Count, string? Observed, string Restored, int Submissions, int Responses) VetoFolderSelection(string root, string candidate, string previous, Guid client)
    {
        var dialog = new OpenFolderDialog { FolderName = previous, InitialDirectory = root, AddToRecent = false, ClientGuid = client };
        var vetoes = 0;
        string? observed = null;
        dialog.FolderOk += (_, args) =>
        {
            _ = Interlocked.Increment(ref vetoes);
            observed = dialog.FolderName;
            args.Cancel = true;
        };
        var driver = new FolderAcceptanceDriver(candidate, Environment.GetEnvironmentVariable("RPF_FOLDER_VETO_REPEAT_ACCEPT") == "1");
        var cancelled = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (Volatile.Read(ref vetoes) == 0)
            {
                driver.Step(window, message, tick);
                return;
            }

            if (cancelled)
            {
                return;
            }

            cancelled = true;
            NativeMethods.Respond(window, Cancel);
        });
        GC.KeepAlive(driver);
        LogActiveShutdown($"folder-veto repeat={driver.Repeats} submissions={driver.Submissions} responses={driver.Responses} callbacks={Volatile.Read(ref vetoes)}");
        return (result, Volatile.Read(ref vetoes), observed, dialog.FolderName, driver.Submissions, driver.Responses);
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
        return RunOnGtkWorker(() =>
        {
            using var backend = CreateBackend(dialog);
            return (string)InvokeBackend(backend, "ChooseFolderDirectory")!;
        });
    }

    /// <summary>Observes rootless and root-only choosers without navigating them.</summary>
    /// <param name="root">The navigation root hint.</param>
    /// <returns>The two initial chooser states.</returns>
    private static ((bool? Result, string? Folder) Rootless, (bool? Result, string? Folder) RootOnly, string MissingHint) ObserveRootStarts(string root) =>
        (ObserveInitialFolder(new OpenFolderDialog { ClientGuid = Guid.NewGuid(), AddToRecent = false }),
         ObserveInitialFolder(new OpenFolderDialog { RootDirectory = root, ClientGuid = Guid.NewGuid(), AddToRecent = false }),
         InitialFolder(new OpenFolderDialog
         {
             InitialDirectory = Path.Combine(root, MissingDirectoryName),
             DefaultDirectory = Path.Combine(root, MissingDirectoryName),
             RootDirectory = root,
             ClientGuid = Guid.NewGuid(),
             AddToRecent = false,
         }));

    /// <summary>Verifies that a root hint does not force a different initial folder.</summary>
    /// <param name="starts">The initial chooser states.</param>
    /// <param name="root">The navigation root hint.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRootStarts(((bool? Result, string? Folder) Rootless, (bool? Result, string? Folder) RootOnly, string MissingHint) starts, string root)
    {
        await Assert.That(starts.Rootless.Result).IsFalse();
        await Assert.That(starts.RootOnly.Result).IsFalse();
        await Assert.That(starts.RootOnly.Folder).IsEqualTo(starts.Rootless.Folder);
        await Assert.That(starts.RootOnly.Folder).IsNotEqualTo(root);
        await Assert.That(starts.MissingHint).IsEmpty();
    }

    /// <summary>Observes the chooser's initial folder without navigating it.</summary>
    /// <param name="dialog">The folder dialog to show.</param>
    /// <returns>The cancellation result and initially displayed folder, if GTK reports one.</returns>
    private static (bool? Result, string? Folder) ObserveInitialFolder(OpenFolderDialog dialog)
    {
        string? folder = null;
        var result = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
        {
            if (tick < SelectionTick)
            {
                return;
            }

            folder = CurrentFolder(window);
            NativeMethods.Respond(window, Cancel);
        });
        return (result, folder);
    }

    /// <summary>Checks navigation above the root and acceptance of its parent in a real GTK chooser.</summary>
    /// <param name="parent">An owned temporary parent directory.</param>
    /// <returns>The observed navigation and selected path.</returns>
    private static (bool? Result, bool StartedAtRoot, bool ParentRequestAccepted, bool VisitedParent, string Name, string? Observed, string InitialHint) ExerciseNavigationRoot(string parent)
    {
        const int ReadyToSelect = 2;
        var root = Directory.CreateDirectory(Path.Combine(parent, "limited")).FullName;
        var initialHint = InitialFolder(new OpenFolderDialog { RootDirectory = root, InitialDirectory = parent, AddToRecent = false });
        var dialog = new OpenFolderDialog { RootDirectory = root, InitialDirectory = root, AddToRecent = false };
        string? observed = null;
        dialog.FolderOk += (_, _) => observed = dialog.FolderName;
        var stage = 0;
        var started = false;
        var visited = false;
        var attempted = false;
        var acceptance = new FolderAcceptanceDriver(parent, repeat: false);
        var result = Drive(() => dialog.ShowDialog(), (window, _, tick) =>
        {
            var current = CurrentFolder(window);
            if (stage == 0 && tick >= SelectionTick && current == root)
            {
                started = true;
                attempted = (int)Call(nameof(CurrentFolder), window, parent)! != 0;
                stage = 1;
            }
            else if (stage == 1 && current == parent)
            {
                visited = true;
                stage = ReadyToSelect;
            }
            else if (stage == ReadyToSelect)
            {
                acceptance.Step(window, message: false, tick);
            }
        });
        GC.KeepAlive(acceptance);
        return (result, started, attempted, visited, dialog.FolderName, observed, initialHint);
    }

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
