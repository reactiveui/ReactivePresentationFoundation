// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
[NotInParallel]
public sealed partial class FileDialogNativeTests
{
    /// <summary>The X11 display environment variable.</summary>
    private const string XDisplayVariable = "DISPLAY";

    /// <summary>The Wayland display environment variable.</summary>
    private const string WaylandVariable = "WAYLAND_DISPLAY";

    /// <summary>The isolated data directory environment variable.</summary>
    private const string DataHomeVariable = "XDG_DATA_HOME";

    /// <summary>The original contents of the second test file.</summary>
    private const string SecondFileContents = "second";

    /// <summary>The native acceptance response.</summary>
    private const int Accept = -3;

    /// <summary>The native cancellation response.</summary>
    private const int Cancel = -6;

    /// <summary>The affirmative confirmation response.</summary>
    private const int Yes = -8;

    /// <summary>The negative confirmation response.</summary>
    private const int No = -9;

    /// <summary>The acknowledgement response.</summary>
    private const int Okay = -5;

    /// <summary>The UI automation timer period.</summary>
    private const int TickMilliseconds = 50;

    /// <summary>The last permitted tick before a diagnostic timeout.</summary>
    private const int MaximumTicks = 200;

    /// <summary>The GTK loading delay before selection.</summary>
    private const int SelectionTick = 4;

    /// <summary>The selected filter after a programmatic filter change.</summary>
    private const int SecondFilter = 2;

    /// <summary>The nonpublic GTK backend type.</summary>
    private static readonly Type Backend = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.GtkFileDialog", throwOnError: true)!;

    /// <summary>The source-owned thin native ABI declarations.</summary>
    private static readonly Type Abi = typeof(FileDialog).Assembly.GetType("Microsoft.Win32.NativeMethods", throwOnError: true)!;

    /// <summary>Native acceptance, cancellation, multi-selection and save confirmations operate on this host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeOpenAndSaveOperateCorrectly()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Run native file-dialog verification on an isolated Linux display with RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable);
        if (!IsIsolatedRecentDirectory(dataDirectory, Path.GetTempPath()) || !GlibUsesRecentDirectory(dataDirectory!))
        {
            Skip.Test("Set XDG_DATA_HOME to a fresh, empty rpf-dialog-test-* directory directly under the system temporary directory.");
            return;
        }

        var stateDirectory = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(stateDirectory, Path.GetTempPath()) || string.Equals(stateDirectory, dataDirectory, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_STATE_HOME to a separate fresh, empty rpf-dialog-test-* temporary directory.");
            return;
        }

        Exception? failure = null;
        Task? folderTests = null;
        var thread = new Thread(() =>
        {
            try
            {
                folderTests = Environment.GetEnvironmentVariable("RPF_ROOT_IMMEDIATE_ACCEPTANCE_FOCUSED_TESTS") == "1"
                    ? Task.WhenAll(
                        VerifyRootTreeImmediateAcceptance(),
                        VerifyRootTreeFailureAcceptance(),
                        VerifyRootTreeEditWhileNavigationPending(),
                        VerifyRootTreeExistingChildAcceptance(),
                        VerifyRootTreeStaleSelection(),
                        VerifyRootTreeSourceSelectionNotifications())
                    : ExecuteSelectedNativeScenarios();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        if (folderTests is not null)
        {
            await folderTests;
        }

        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Runs the selected native scenarios on the GTK owner thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExecuteSelectedNativeScenarios()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_STALE_SELECTION_FOCUSED_TESTS") == "1")
        {
            return Task.WhenAll(VerifyStaleFolderSelection(), VerifyStaleFolderSelectionControls(), VerifyStaleMultiselection());
        }

        if (Environment.GetEnvironmentVariable("RPF_ROOT_NETWORK_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedRootNetwork();
        }

        if (Environment.GetEnvironmentVariable("RPF_ROOT_HIDDEN_FILE_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedHiddenFile();
        }

        if (Environment.GetEnvironmentVariable("RPF_ROOT_REFRESH_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedRootRefresh();
        }

        if (Environment.GetEnvironmentVariable("RPF_TREE_REENTRANT_FOCUSED_TESTS") == "1")
        {
            return VerifyTreeReentrantSynchronization();
        }

        if (Environment.GetEnvironmentVariable("RPF_ROOT_SYNC_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedRootSync();
        }

        if (Environment.GetEnvironmentVariable("RPF_ROOT_TREE_FOCUSED_TESTS") == "1")
        {
            return ExecuteRootTreeScenario();
        }

        if (Environment.GetEnvironmentVariable("RPF_ROOT_CLEANUP_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedRootCleanup();
        }

        return Environment.GetEnvironmentVariable("RPF_ROOT_WATCH_FOCUSED_TESTS") == "1"
            ? VerifyFocusedRootWatch()
            : ExecuteStartupRaceScenarios();
    }

    /// <summary>Runs focused startup race scenarios or the remaining native scenarios.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExecuteStartupRaceScenarios()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_STARTUP_FUSE_FAILURE_TESTS") == "1")
        {
            return VerifyFailedStartupThenVisitInitialFolder();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_STARTUP_FUSE_TESTS") == "1")
        {
            return VerifyStartupEditWhileFolderRequestPending();
        }

        return Environment.GetEnvironmentVariable("RPF_FOLDER_DELAYED_STARTUP_SIGNAL_TESTS") == "1"
            ? VerifyDelayedStartupFolderSignal()
            : ExecuteRootProbeOrFolderScenarios();
    }

    /// <summary>Runs root discovery or the remaining folder scenarios.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExecuteRootProbeOrFolderScenarios()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_STARTUP_NAME_TESTS") == "1")
        {
            return VerifyStartupNameScenarios();
        }

        if (Environment.GetEnvironmentVariable("RPF_FILE_PLACES_INITIAL_NAME_TESTS") == "1")
        {
            return VerifyFilePlacesInitialName();
        }

        if (Environment.GetEnvironmentVariable("RPF_FILE_PLACES_PENDING_TESTS") == "1")
        {
            return VerifyFilePlacesPending();
        }

        if (Environment.GetEnvironmentVariable("RPF_FILE_INITIAL_PENDING_TESTS") == "1")
        {
            return VerifyFileInitialPending();
        }

        if (Environment.GetEnvironmentVariable("RPF_FILE_ROOT_HELD_KEY_TESTS") == "1")
        {
            return VerifyHeldFileReturn();
        }

        if (Environment.GetEnvironmentVariable("RPF_FILE_ROOT_PENDING_TESTS") == "1")
        {
            return VerifyPendingFileRoot();
        }

        if (Environment.GetEnvironmentVariable("RPF_FILE_ROOT_PARITY_TESTS") == "1")
        {
            return VerifyFileRootParity();
        }

        return Environment.GetEnvironmentVariable("RPF_FILE_HINT_TRAVERSAL_TESTS") == "1"
            ? VerifyFileHintTraversal()
            : ExecuteFolderStartupScenarios();
    }

    /// <summary>Runs folder startup scenarios after the focused file tests.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExecuteFolderStartupScenarios()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_CLEARED_NAME_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderClearedName(dataDirectory);
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_EMPTY_SELECTION_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderEmptySelection(dataDirectory);
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_CTRL_DESELECT_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderDeselection(dataDirectory);
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_MOUSE_MULTISELECT_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderMouseMultiselect(dataDirectory);
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_FILE_LIST_MULTISELECT_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderFileListMultiselect(dataDirectory);
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_FILE_LIST_INPUT_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderFileListInput(dataDirectory);
        }

        return ExecuteFolderPersistenceScenarios();
    }

    /// <summary>Runs folder history, startup and selection scenarios.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExecuteFolderPersistenceScenarios()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_RECENT_RESPONSE_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderRecentResponses(dataDirectory);
        }

        if (Environment.GetEnvironmentVariable("RPF_GTK_PLACE_MUTATION_TESTS") == "1")
        {
            return VerifyPlaceMutation();
        }

        if (Environment.GetEnvironmentVariable("RPF_GTK_PLACE_SHUTDOWN_TESTS") == "1")
        {
            return VerifyPlaceShutdown();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_RECENT_CANCELLED_CAPACITY_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderRecentCapacityReentrancy(dataDirectory, cancelBoundary: true);
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_RECENT_CAPACITY_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderRecentCapacityReentrancy(dataDirectory);
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_RECENT_RACE_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderRecentIdentityRace(dataDirectory);
        }

        return Environment.GetEnvironmentVariable("RPF_FOLDER_NULL_NAME_FOCUSED_TESTS") == "1"
            ? VerifyNullFolderName()
            : ExecuteRootProbeOrFolderSelection();
    }

    /// <summary>Runs root discovery or the folder selection scenarios.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExecuteRootProbeOrFolderSelection()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_ACCESSIBLE_EDIT_TESTS") == "1")
        {
            return VerifyAccessibleFolderNameEdit();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_ESCAPED_MOUSE_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedEscapedFolderMouse();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_ESCAPED_NAMES_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedEscapedFolderNames();
        }

        if (Environment.GetEnvironmentVariable("RPF_FILE_CALLBACK_FOCUSED_TESTS") == "1")
        {
            VerifyFocusedFileCallbackFailures();
            return Task.CompletedTask;
        }

        if (Environment.GetEnvironmentVariable("RPF_FILE_SAVE_FOCUSED_TESTS") == "1")
        {
            VerifyFocusedSave();
            return Task.CompletedTask;
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_ACCESS_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedInaccessibleFolder();
        }

        return Environment.GetEnvironmentVariable("RPF_ROOT_PROBE_FOCUSED_TESTS") == "1"
            ? VerifyFocusedRootProbe()
            : ExecuteSelectedFolderScenarios();
    }

    /// <summary>Runs the remaining focused folder scenarios or the complete native suite.</summary>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExecuteSelectedFolderScenarios()
    {
        if (Environment.GetEnvironmentVariable("RPF_FOLDER_ROW_ACTIVATION_FOCUSED_TESTS") == "1")
        {
            return VerifyFolderRowActivation();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_HIDDEN_PREFERENCE_FOCUSED_TESTS") == "1")
        {
            return VerifyFolderHiddenPreference();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_HISTORY_COMMIT_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedFolderHistoryCommit();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_ACCEPTANCE_PENDING_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedPendingAcceptance();
        }

        if (Environment.GetEnvironmentVariable("RPF_CUSTOM_PLACES_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedCustomPlaces();
        }

        if (Environment.GetEnvironmentVariable("RPF_INITIAL_HINT_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedInitialHint();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_NAME_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedFolderNames();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_FAILURE_FOCUSED_TESTS") == "1")
        {
            return VerifyFocusedFolderFailure();
        }

        if (Environment.GetEnvironmentVariable("RPF_FOLDER_RECENT_FOCUSED_TESTS") == "1")
        {
            var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
            SeedFolderRecentPersistence(dataDirectory);
            return VerifyFolderRecentPersistence(dataDirectory);
        }

        var tests = ExecuteNativeScenarios();
        VerifyApplicationOwners();
        return tests;
    }

    /// <summary>Runs every native scenario on one dedicated GTK owner thread.</summary>
    /// <returns>The folder assertions to await after the GTK thread exits.</returns>
    private static Task ExecuteNativeScenarios()
    {
        var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable)!;
        SeedFolderRecentPersistence(dataDirectory);
        VerifyDependencyFailuresAndRetry();
        var recentPersistence = VerifyFolderRecentPersistence(dataDirectory);
        var directory = Directory.CreateTempSubdirectory("rpf-native-file-dialog-");
        Task folderTests;
        try
        {
            var first = Path.Combine(directory.FullName, "one 日本語 100%.TXT");
            var second = Path.Combine(directory.FullName, "two.txt");
            File.WriteAllText(first, "first");
            File.WriteAllText(second, SecondFileContents);
            VerifyOpen(first);
            VerifyMultiple(first, second);
            VerifyCancellationAndVeto(first);
            VerifySave(directory.FullName, second);
            _ = RunOnGtkWorker(() =>
            {
                VerifyBackendOptions(directory.FullName, first);
                return true;
            });
            VerifyGtkThreadAffinity();
#if FILE_DIALOG_CALLER_TESTS
            VerifyOfficialCaller(first, directory.FullName);
#endif
#if FILE_DIALOG_PACKAGE_TESTS
            VerifySdkView(first, directory.FullName);
#endif
            // Folder dialogs must run before application owner cleanup shuts down this dispatcher.
            folderTests = Task.WhenAll(
                VerifyFolderDialogs(),
                VerifyStaleFolderSelection(),
                VerifyStaleFolderSelectionControls(),
                VerifyStaleMultiselection(),
                VerifyFolderRowActivation(),
                VerifyRootTreeImmediateAcceptance(),
                VerifyRootTreeFailureAcceptance(),
                VerifyRootTreeEditWhileNavigationPending(),
                VerifyRootTreeExistingChildAcceptance(),
                VerifyRootTreeStaleSelection(),
                VerifyRootTreeSourceSelectionNotifications(),
                VerifyTreeReentrantSynchronization(),
                VerifyFocusedFolderFailure(),
                VerifyFocusedPendingAcceptance(),
                VerifyFocusedFolderHistoryCommit(),
                Environment.GetEnvironmentVariable("GSETTINGS_BACKEND") == "memory" ? VerifyFolderHiddenPreference() : Task.CompletedTask);
        }
        finally
        {
            directory.Delete(recursive: true);
        }

        return Task.WhenAll(folderTests, recentPersistence);
    }

#if FILE_DIALOG_CALLER_TESTS
    /// <summary>Runs the same official-reference-compiled DLL for open, save and cancellation.</summary>
    /// <param name="file">The existing file.</param>
    /// <param name="directory">The owned save directory.</param>
    private static void VerifyOfficialCaller(string file, string directory)
    {
        var opened = Drive(() => FileDialogCompatibility.Caller.Run(file, save: false), static (window, _, tick) => RespondWhenLoaded(window, tick));
        Require(opened == "first:True", "The original WPF binary caller did not open the file.");
        var path = Path.Combine(directory, "binary.txt");
        var saved = Drive(() => FileDialogCompatibility.Caller.Run(path, save: true), static (window, _, tick) => RespondWhenLoaded(window, tick));
        Require(saved == "saved:True" && File.ReadAllText(path) == "binary saved", "The original WPF binary caller did not save the file.");
        var cancelled = Drive(() => FileDialogCompatibility.Caller.Run(file, save: false), static (window, _, _) => NativeMethods.Respond(window, Cancel));
        Require(cancelled == "cancel", "The original WPF binary caller did not observe cancellation.");
    }
#endif

#if FILE_DIALOG_PACKAGE_TESTS
    /// <summary>Exercises the packaged SDK's unchanged WPF view through real native dialogs.</summary>
    /// <param name="file">The existing file.</param>
    /// <param name="directory">The owned save directory.</param>
    private static void VerifySdkView(string file, string directory)
    {
        var view = new FileDialogSdkSwitch.View { Path = file };
        Require(view.Path == file, "The SDK view did not initialize its WPF text box.");
        var opened = Drive(view.Open, static (window, _, tick) => RespondWhenLoaded(window, tick));
        Require(opened == file, "The SDK view did not open the selected file.");
        Require(Drive(view.Open, static (window, _, _) => NativeMethods.Respond(window, Cancel)).Length == 0, "The SDK view ignored open cancellation.");
        var path = Path.Combine(directory, "sdk.txt");
        view.Path = path;
        Require(Drive(view.Save, static (window, _, tick) => RespondWhenLoaded(window, tick)) == path, "The SDK view did not save the selected file.");
        Require(File.ReadAllText(path) == "sdk saved", "The SDK view wrote incorrect content.");
        Require(Drive(view.Save, static (window, _, _) => NativeMethods.Respond(window, Cancel)).Length == 0, "The SDK view ignored save cancellation.");
    }
#endif

    /// <summary>Exercises owner restoration and foreign application dispatchers with native chooser windows.</summary>
    private static void VerifyApplicationOwners()
    {
        FileDialogOwnerTests.WithForeignApplication(() =>
        {
            var dialog = new OpenFileDialog { AddToRecent = false };
            Require(Drive(() => dialog.ShowDialog(), static (window, _, _) => NativeMethods.Respond(window, Cancel)) == false, "Foreign application dispatcher was accessed.");
        });
        FileDialogOwnerTests.WithApplicationOwner(owner =>
        {
            foreach (var explicitOwner in new[] { false, true })
            {
                var dialog = new OpenFileDialog { AddToRecent = false };
                var result = Drive(() => explicitOwner ? dialog.ShowDialog(owner) : dialog.ShowDialog(), (window, _, tick) =>
                {
                    var ownerEnabled = owner.Dispatcher.Invoke(() => owner.IsEnabled);
                    Require(!ownerEnabled, "Owner input remained enabled during the native dialog.");
                    RespondWhenLoaded(window, tick, Cancel);
                });
                Require(result == false && owner.IsEnabled, "Native owner state was not restored.");
            }
        });
    }

    /// <summary>Missing GTK and missing display failures permit a later successful retry.</summary>
    private static void VerifyDependencyFailuresAndRetry()
    {
        var reject = true;
        NativeLibrary.SetDllImportResolver(typeof(FileDialog).Assembly, (name, _, _) =>
            name == "libgtk-3.so.0" && reject ? throw new DllNotFoundException("test dependency absence") : 0);
        RequireException<PlatformNotSupportedException>(static () => new OpenFileDialog().ShowDialog());
        reject = false;
        var display = Environment.GetEnvironmentVariable(XDisplayVariable);
        var wayland = Environment.GetEnvironmentVariable(WaylandVariable);
        _ = NativeMethods.UnsetEnvironment(XDisplayVariable);
        _ = NativeMethods.SetEnvironment(WaylandVariable, "rpf-file-dialog-nonexistent-display", 1);
        try
        {
            RequireException<InvalidOperationException>(static () => new OpenFileDialog().ShowDialog());
        }
        finally
        {
            if (display is null)
            {
                _ = NativeMethods.UnsetEnvironment(XDisplayVariable);
            }
            else
            {
                _ = NativeMethods.SetEnvironment(XDisplayVariable, display, 1);
            }

            if (wayland is not null)
            {
                _ = NativeMethods.SetEnvironment(WaylandVariable, wayland, 1);
            }
            else
            {
                _ = NativeMethods.UnsetEnvironment(WaylandVariable);
            }
        }
    }

    /// <summary>Single selection, case-insensitive native filters and defensive file results work.</summary>
    /// <param name="file">The existing uppercase-extension file.</param>
    private static void VerifyOpen(string file)
    {
        var dialog = new OpenFileDialog { FileName = file, Filter = "Text|*.txt;*.csv|All|*.*", AddToRecent = false, ShowHiddenItems = true };
        var fired = false;
        dialog.FileOk += (_, _) => fired = true;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            Require(!message, "Unexpected open validation message.");
            if (tick < SelectionTick)
            {
                return;
            }

            _ = Call(SetFileNameMethod, window, file);
            var filter = (nint)Call("GetFilter", window)!;
            Require(FilterMatches(filter, "UPPER.TXT"), "WPF case-insensitive filter failed.");
            Require(FilterMatches(filter, "data.csv"), "Second semicolon pattern failed.");
            Require(!FilterMatches(filter, "image.png"), "Filter accepted a nonmatching extension.");
            NativeMethods.Respond(window, Accept);
        });
        Require(result == true && fired && dialog.FileName == file, "Single-file acceptance failed.");
        using var stream = dialog.OpenFile();
        Require(stream.CanRead && !stream.CanWrite, "OpenFile stream access is incorrect.");
    }

    /// <summary>Multiple selected files and the selected filter flow through the public API.</summary>
    /// <param name="first">The first selected file.</param>
    /// <param name="second">The second selected file.</param>
    private static void VerifyMultiple(string first, string second)
    {
        var dialog = new OpenFileDialog { Multiselect = true, InitialDirectory = Path.GetDirectoryName(first)!, Filter = "Text|*.txt|All|*.*", AddToRecent = false };
        var result = Drive(() => dialog.ShowDialog(), static (window, message, tick) =>
        {
            Require(!message, "Unexpected multi-select message.");
            if (tick < SelectionTick)
            {
                return;
            }

            if (tick == SelectionTick)
            {
                var filters = NativeMethods.Filters(window);
                var chosen = Marshal.ReadIntPtr(Marshal.ReadIntPtr(filters, IntPtr.Size));
                _ = Call("SetFilter", window, chosen);
                NativeMethods.FreeList(filters);
            }

            if (tick < SelectionTick * SecondFilter)
            {
                return;
            }

            NativeMethods.SelectAll(window);
            if (SelectedNames(window).Length != SecondFilter)
            {
                return;
            }

            NativeMethods.Respond(window, Accept);
        });
        Require(result == true && dialog.FileNames.Order(StringComparer.Ordinal).SequenceEqual(new[] { first, second }.Order(StringComparer.Ordinal)), "Multiple selection failed.");
        Require(dialog.FilterIndex == SecondFilter, "Selected filter was not returned.");
        foreach (var stream in dialog.OpenFiles())
        {
            stream.Dispose();
        }
    }

    /// <summary>Cancel and FileOk veto leave previous values intact and the dispatcher remains active.</summary>
    /// <param name="file">The selectable file.</param>
    private static void VerifyCancellationAndVeto(string file)
    {
        var dialog = new OpenFileDialog { FileName = file, AddToRecent = false };
        var result = Drive(() => dialog.ShowDialog(null), static (window, _, _) => NativeMethods.Respond(window, Cancel));
        Require(result == false && dialog.FileName == file, "Cancel changed the previous file name.");
        var vetoes = 0;
        dialog.FileOk += (_, args) =>
        {
            vetoes++;
            args.Cancel = true;
        };
        result = Drive(() => dialog.ShowDialog(), (window, _, tick) => RespondWhenLoaded(window, tick, vetoes == 0 ? Accept : Cancel));
        Require(result == false && vetoes == 1 && dialog.FileName == file, "FileOk veto did not preserve the dialog state.");
        dialog = new OpenFileDialog { FileName = file, AddToRecent = false };
        dialog.FileOk += (_, _) =>
        {
            dialog.FileName = "handler-change";
            dialog.FilterIndex = SecondFilter;
            throw new IOException("native FileOk callback failure");
        };
        result = Drive(() => dialog.ShowDialog(), static (window, _, tick) => RespondWhenLoaded(window, tick));
        Require(result == true && dialog.FileName == file && dialog.FilterIndex == 1, "Throwing FileOk handler did not close with restored state.");
    }

    /// <summary>Exercises open and save callback failures in real GTK choosers.</summary>
    private static void VerifyFocusedFileCallbackFailures()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-file-callback-native-");
        try
        {
            var file = Path.Combine(directory.FullName, "existing.txt");
            File.WriteAllText(file, "unchanged");
            VerifyCancellationAndVeto(file);
            var save = new SaveFileDialog { FileName = Path.Combine(directory.FullName, "new.txt"), AddToRecent = false, CreateTestFile = false };
            var previous = save.FileName;
            save.FileOk += (_, _) =>
            {
                save.FileName = "handler-change";
                save.FilterIndex = SecondFilter;
                throw new IOException("native save FileOk callback failure");
            };
            var result = Drive(() => save.ShowDialog(), static (window, _, tick) => RespondWhenLoaded(window, tick));
            Require(result == true && save.FileName == previous && save.FilterIndex == 1, "Throwing save FileOk handler did not restore state.");
            Require(!File.Exists(previous), "The save chooser created the selected file.");
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Runs the native save cases in a fresh directory.</summary>
    private static void VerifyFocusedSave()
    {
        var directory = Directory.CreateTempSubdirectory("rpf-file-save-native-");
        try
        {
            var existing = Path.Combine(directory.FullName, "existing.txt");
            File.WriteAllText(existing, SecondFileContents);
            VerifySave(directory.FullName, existing);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Creation, extension addition, overwrite rejection and confirmation leave files intact until OpenFile.</summary>
    /// <param name="directory">The save directory.</param>
    /// <param name="existing">The existing file that must not be truncated by the chooser.</param>
    private static void VerifySave(string directory, string existing)
    {
        var dialog = new SaveFileDialog { InitialDirectory = directory, FileName = "new file", DefaultExt = ".txt", CreatePrompt = true, AddToRecent = false };
        var confirmations = 0;
        var submissions = 0;
        var result = DriveSave(dialog, directory, (window, message, tick) =>
        {
            if (message)
            {
                confirmations++;
                NativeMethods.Respond(window, Yes);
            }
            else if (tick >= SelectionTick && submissions == 0)
            {
                submissions++;
                NativeMethods.Respond(window, Accept);
            }
        });
        Require(result == true && confirmations == 1 && dialog.FileName == Path.Combine(directory, "new file.txt"), "Save creation/extension failed.");
        Require(!File.Exists(dialog.FileName), "Chooser unexpectedly created the destination file.");
        using (var writer = new StreamWriter(dialog.OpenFile()))
        {
            writer.Write("saved");
        }

        Require(File.ReadAllText(dialog.FileName) == "saved", "SaveFileDialog.OpenFile did not write the selected target.");
        dialog = new SaveFileDialog { FileName = existing, AddToRecent = false };
        confirmations = 0;
        submissions = 0;
        result = DriveSave(dialog, directory, (window, message, tick) =>
        {
            if (message)
            {
                confirmations++;
                NativeMethods.Respond(window, confirmations == 1 ? No : Yes);
            }
            else if (tick >= SelectionTick && submissions < SecondFilter && submissions <= confirmations)
            {
                submissions++;
                NativeMethods.Respond(window, Accept);
            }
        });
        Require(result == true && confirmations == SecondFilter && File.ReadAllText(existing) == SecondFileContents, "Overwrite confirmation truncated or rejected the file incorrectly.");
        Require(Directory.GetFiles(directory, ".rpf-*").Length == 0, "Save probe leaked a temporary file.");
    }

    /// <summary>Posts save submissions after startup without holding the automation tick across a confirmation.</summary>
    /// <param name="dialog">The managed save dialog.</param>
    /// <param name="directory">The expected initial folder.</param>
    /// <param name="step">The scenario's response and confirmation driver.</param>
    /// <returns>The managed modal result.</returns>
    private static bool? DriveSave(SaveFileDialog dialog, string directory, Action<nint, bool, int> step)
    {
        var handlers = new List<ResponseIdleHandler>();
        uint source = 0;
        ExceptionDispatchInfo? failure = null;
        try
        {
            var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
            {
                if (message)
                {
                    step(window, true, tick);
                    return;
                }

                var button = NativeMethods.ResponseWidget(window, Accept);
                if (source != 0 || tick < SelectionTick || CurrentFolder(window) != directory ||
                    button == 0 || NativeMethods.InitialHintSensitive(button) == 0 ||
                    NativeMethods.InitialHintSensitive(FileChooser(window)) == 0)
                {
                    return;
                }

                ResponseIdleHandler handler = _ =>
                {
                    source = 0;
                    try
                    {
                        step(window, false, tick);
                    }
                    catch (Exception exception)
                    {
                        failure ??= ExceptionDispatchInfo.Capture(exception);
                        NativeMethods.Respond(window, Cancel);
                    }

                    return 0;
                };
                handlers.Add(handler);
                source = NativeMethods.ResponseIdleAdd(Marshal.GetFunctionPointerForDelegate(handler), 0);
                Require(source != 0, "The save submission could not be queued.");
            });
            failure?.Throw();
            return result;
        }
        finally
        {
            _ = RunOnGtkWorker(() =>
            {
                if (source == 0)
                {
                    return true;
                }

                _ = NativeMethods.ResponseIdleRemove(source);
                source = 0;
                return true;
            });
            GC.KeepAlive(handlers);
        }
    }

    /// <summary>Additional directory/shortcut options, native error messages and deterministic cleanup operate.</summary>
    /// <param name="directory">An existing shortcut directory.</param>
    /// <param name="file">An existing selected file.</param>
    private static void VerifyBackendOptions(string directory, string file)
    {
        var client = Guid.NewGuid();
        var model = new OpenFileDialog { DefaultDirectory = directory, RootDirectory = directory, ClientGuid = client };
        model.CustomPlaces.Add(new(directory));
        model.CustomPlaces.Add(new(Path.Combine(directory, "absent")));
        model.CustomPlaces.Add(FileDialogCustomPlaces.Documents);
        using (var backend = CreateBackend(model))
        {
            var native = (nint)Backend.GetField("_dialog", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend)!;
            _ = Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend);
            _ = Call(SetFileNameMethod, native, file);
            var result = Drive(() => (bool)InvokeBackend(backend, "Show")!, static (window, _, tick) => RespondWhenLoaded(window, tick));
            Require(result, "Direct native chooser did not accept.");
            _ = Backend.GetProperty("FileNames", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(backend);
            _ = Drive(() => InvokeBackend(backend, "Message", "Validation message with 100% literal formatting."), static (window, _, _) => NativeMethods.Respond(window, Okay));
            _ = InvokeBackend(backend, nameof(IDisposable.Dispose));
        }

        model = new OpenFileDialog { ClientGuid = client, CustomPlaces = null };
        using (var backend = CreateBackend(model))
        {
            _ = Drive(() => InvokeBackend(backend, "Show"), static (window, _, _) => NativeMethods.Respond(window, Cancel));
        }

        model = new OpenFileDialog { RootDirectory = directory, CheckFileExists = false, FileName = "optional-new-name", AddToRecent = false };
        var accepted = Drive(() => model.ShowDialog(), static (window, _, tick) => RespondWhenLoaded(window, tick));
        Require(accepted == true, "OpenFileDialog.CheckFileExists=false rejected a new name.");
        RequireException<ArgumentException>(static () => new OpenFileDialog { FileName = "bad\0name" }.ShowDialog());
    }

    /// <summary>Direct backend construction on another thread is rejected before cross-thread native access.</summary>
    private static void VerifyGtkThreadAffinity()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var backend = CreateBackend(new OpenFileDialog());
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        Require(failure is TargetInvocationException { InnerException: InvalidOperationException }, "GTK cross-thread backend access was not rejected.");
    }

    /// <summary>Runs one native scenario while manipulating actual visible GTK windows on the dispatcher thread.</summary>
    /// <typeparam name="T">The scenario result type.</typeparam>
    /// <param name="show">The blocking WPF operation.</param>
    /// <param name="step">A GTK automation step.</param>
    /// <param name="maximumTicks">The maximum number of automation ticks.</param>
    /// <returns>The WPF operation's result.</returns>
    private static T Drive<T>(Func<T> show, Action<nint, bool, int> step, int maximumTicks = MaximumTicks)
    {
        var ticks = 0;
        var inFlight = false;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        timer.Tick += (_, _) =>
        {
            if (inFlight)
            {
                return;
            }

            inFlight = true;
            try
            {
                _ = RunOnGtkWorker(() =>
                {
                    ticks++;
                    if (ticks > maximumTicks)
                    {
                        throw new TimeoutException("Native file-dialog automation timed out.");
                    }

                    var windows = NativeMethods.Windows();
                    try
                    {
                        var window = FindWindow(windows, message: true);
                        var message = window != 0;
                        window = message ? window : FindWindow(windows, message: false);
                        if (window != 0)
                        {
                            step(window, message, ticks);
                        }
                    }
                    finally
                    {
                        NativeMethods.FreeWindows(windows);
                    }

                    return true;
                });
            }
            finally
            {
                inFlight = false;
            }
        };
        timer.Start();
        try
        {
            return show();
        }
        finally
        {
            timer.Stop();
        }
    }

    /// <summary>Finds a visible message or chooser in GTK's actual top-level window list.</summary>
    /// <param name="list">The native list.</param>
    /// <param name="message">Whether to select a message dialog.</param>
    /// <returns>The native window or zero.</returns>
    private static nint FindWindow(nint list, bool message)
    {
        for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
        {
            var window = Marshal.ReadIntPtr(node);
            var isMessage = NativeMethods.IsInstance(window, NativeMethods.MessageType()) != 0;
            if (NativeMethods.Visible(window) != 0 && isMessage == message && (message || FindHiddenChooser(window) != 0))
            {
                return window;
            }
        }

        return 0;
    }

    /// <summary>Checks the actual native custom filter against a display name.</summary>
    /// <param name="filter">The GTK filter.</param>
    /// <param name="name">The proposed display name.</param>
    /// <returns>Whether GTK accepts the file.</returns>
    private static bool FilterMatches(nint filter, string name)
    {
        const int PointerSlots = 5;
        const int DisplayNameSlot = 3;
        const int DisplayNameFlag = 4;
        var info = Marshal.AllocHGlobal(IntPtr.Size * PointerSlots);
        var text = Marshal.StringToCoTaskMemUTF8(name);
        try
        {
            Marshal.WriteInt32(info, DisplayNameFlag);
            Marshal.WriteIntPtr(info, IntPtr.Size * DisplayNameSlot, text);
            return NativeMethods.Matches(filter, info) != 0;
        }
        finally
        {
            Marshal.FreeCoTaskMem(text);
            Marshal.FreeHGlobal(info);
        }
    }

    /// <summary>Reads GTK's selection independently of the WPF property.</summary>
    /// <param name="window">The chooser.</param>
    /// <returns>The native selected paths.</returns>
    private static string[] SelectedNames(nint window)
    {
        var list = (nint)Call("GetFileNames", window)!;
        var values = new List<string>();
        for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
        {
            var value = Marshal.ReadIntPtr(node);
            values.Add(Marshal.PtrToStringUTF8(value)!);
            _ = Call("Free", value);
        }

        _ = Call("FreeList", list);
        return [.. values];
    }

    /// <summary>Creates a real native backend for resource and message-path checks.</summary>
    /// <param name="model">The public dialog options.</param>
    /// <returns>The owned backend.</returns>
    private static IDisposable CreateBackend(CommonItemDialog model) => (IDisposable)Activator.CreateInstance(
        Backend,
        BindingFlags.Instance | BindingFlags.NonPublic,
        binder: null,
        [model],
        CultureInfo.InvariantCulture)!;

    /// <summary>Calls a thin source-owned GTK ABI declaration.</summary>
    /// <param name="name">The declaration name.</param>
    /// <param name="arguments">The native arguments.</param>
    /// <returns>The native result.</returns>
    private static object? Call(string name, params object[] arguments)
    {
        if (name is SetFileNameMethod or "GetFileNames" or "GetCurrentFolder" or "CurrentFolder" or "GetFilter" or "SetFilter" or "CurrentName" or "UnselectAllFolders")
        {
            arguments[0] = FileChooser((nint)arguments[0]);
        }

        return Abi.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, arguments);
    }

    /// <summary>Finds the chooser inside either a composed dialog or a stock file dialog.</summary>
    /// <param name="window">The chooser or its top-level window.</param>
    /// <returns>The borrowed chooser widget.</returns>
    private static nint FileChooser(nint window)
    {
        var chooser = FindHiddenChooser(window);
        return chooser != 0 ? chooser : window;
    }

    /// <summary>Invokes a backend operation while preserving any original exception.</summary>
    /// <param name="backend">The real backend.</param>
    /// <param name="name">The method name.</param>
    /// <param name="arguments">The arguments.</param>
    /// <returns>The method result.</returns>
    private static object? InvokeBackend(IDisposable backend, string name, params object[] arguments)
    {
        try
        {
            return Backend.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)!.Invoke(backend, arguments);
        }
        catch (TargetInvocationException exception)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException!).Throw();
            throw;
        }
    }

    /// <summary>Requires an expected exception from a synchronous native operation.</summary>
    /// <typeparam name="T">The expected exception type.</typeparam>
    /// <param name="action">The operation.</param>
    private static void RequireException<T>(Action action)
        where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    /// <summary>Submits a response after the native chooser has loaded its directory.</summary>
    /// <param name="window">The native chooser.</param>
    /// <param name="tick">The current automation tick.</param>
    /// <param name="response">The response to submit.</param>
    private static void RespondWhenLoaded(nint window, int tick, int response = Accept)
    {
        if (tick < SelectionTick)
        {
            return;
        }

        NativeMethods.Respond(window, response);
    }

    /// <summary>Reports a failed native observation.</summary>
    /// <param name="condition">The observed condition.</param>
    /// <param name="message">The diagnostic.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Declares independent native UI automation APIs.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a directory from null-terminated filesystem bytes.</summary>
        /// <param name="path">The native pathname.</param>
        /// <param name="mode">The Unix permissions.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc.so.6", EntryPoint = "mkdir")]
        internal static partial int MakeDirectory(nint path, uint mode);

        /// <summary>Removes a directory from null-terminated filesystem bytes.</summary>
        /// <param name="path">The native pathname.</param>
        /// <returns>Zero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc.so.6", EntryPoint = "rmdir")]
        internal static partial int RemoveDirectory(nint path);

        /// <summary>Changes the embedded chooser's current folder.</summary>
        /// <param name="chooser">The chooser or its window.</param>
        /// <param name="folder">The requested path.</param>
        /// <returns>Nonzero on success.</returns>
        internal static int SetCurrentFolder(nint chooser, string folder) => SetCurrentFolderCore(FileChooser(chooser), folder);

        /// <summary>Calls gtk_dialog_response.</summary>
        /// <param name="dialog">The native dialog argument.</param>
        /// <param name="response">The native response argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_dialog_response")]
        internal static partial void Respond(nint dialog, int response);

        /// <summary>Selects all rows in the embedded chooser.</summary>
        /// <param name="dialog">The chooser or its window.</param>
        internal static void SelectAll(nint dialog) => SelectAllCore(FileChooser(dialog));

        /// <summary>Lists the embedded chooser's filters.</summary>
        /// <param name="dialog">The chooser or its window.</param>
        /// <returns>The owned filter list.</returns>
        internal static nint Filters(nint dialog) => FiltersCore(FileChooser(dialog));

        /// <summary>Calls gtk_window_list_toplevels.</summary>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_window_list_toplevels")]
        internal static partial nint Windows();

        /// <summary>Calls gtk_widget_get_visible.</summary>
        /// <param name="widget">The native widget argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_widget_get_visible")]
        internal static partial int Visible(nint widget);

        /// <summary>Calls gtk_message_dialog_get_type.</summary>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_message_dialog_get_type")]
        internal static partial nint MessageType();

        /// <summary>Calls g_type_check_instance_is_a.</summary>
        /// <param name="instance">The native instance argument.</param>
        /// <param name="type">The native type argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgobject-2.0.so.0", EntryPoint = "g_type_check_instance_is_a")]
        internal static partial int IsInstance(nint instance, nint type);

        /// <summary>Calls gtk_file_filter_filter.</summary>
        /// <param name="filter">The native filter argument.</param>
        /// <param name="info">The native info argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libgtk-3.so.0", EntryPoint = "gtk_file_filter_filter")]
        internal static partial int Matches(nint filter, nint info);

        /// <summary>Calls g_slist_free.</summary>
        /// <param name="list">The native list argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_slist_free")]
        internal static partial void FreeList(nint list);

        /// <summary>Calls g_list_free.</summary>
        /// <param name="list">The native list argument.</param>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libglib-2.0.so.0", EntryPoint = "g_list_free")]
        internal static partial void FreeWindows(nint list);

        /// <summary>Calls unsetenv.</summary>
        /// <param name="name">The native name argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc.so.6", EntryPoint = "unsetenv", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int UnsetEnvironment(string name);

        /// <summary>Calls setenv.</summary>
        /// <param name="name">The native name argument.</param>
        /// <param name="value">The native value argument.</param>
        /// <param name="replace">The native replace argument.</param>
        /// <returns>The native result.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        [LibraryImport("libc.so.6", EntryPoint = "setenv", StringMarshalling = StringMarshalling.Utf8)]
        internal static partial int SetEnvironment(string name, string value, int replace);
    }
}
