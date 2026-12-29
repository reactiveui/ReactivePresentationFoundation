// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Opt-in observation of genuine WPF native custom-place ordering.</summary>
[NotInParallel]
public sealed partial class OpenFolderSidebarOrderingOracleTests
{
    /// <summary>A shared leaf name used to exercise ambiguous matches.</summary>
    private const string LocalLabel = "Local";

    /// <summary>Completion deadline.</summary>
    private const int CompletionSeconds = 40;

    /// <summary>Custom place count.</summary>
    private const int PlaceCount = 3;

    /// <summary>Number of literal places in a mixed request.</summary>
    private const int MixedLiteralCount = 2;

    /// <summary>Thread join deadline.</summary>
    private const int JoinSeconds = 5;

    /// <summary>Observer completion deadline.</summary>
    private const int ObserverJoinSeconds = 3;

    /// <summary>Owner width.</summary>
    private const int OwnerWidth = 420;

    /// <summary>Owner height.</summary>
    private const int OwnerHeight = 220;

    /// <summary>Exact cancellation deadline.</summary>
    private const int WatchdogMilliseconds = 25_000;

    /// <summary>Probe interval.</summary>
    private const int ProbeMilliseconds = 200;

    /// <summary>Appearance deadline.</summary>
    private const int AppearanceMilliseconds = 15_000;

    /// <summary>Layout settling interval.</summary>
    private const int SettleMilliseconds = 2_000;

    /// <summary>Maximum tree nodes.</summary>
    private const int MaximumNodes = 500;

    /// <summary>Navigation region divisor.</summary>
    private const int NavigationDivisor = 2;

    /// <summary>Short identity suffix for visible labels.</summary>
    private const int LabelIdLength = 8;

    /// <summary>Chooser top and left position.</summary>
    private const int ChooserPosition = 100;

    /// <summary>Chooser width for navigation inspection.</summary>
    private const int ChooserWidth = 900;

    /// <summary>Chooser height for navigation inspection.</summary>
    private const int ChooserHeight = 800;

    /// <summary>Does not promote candidate known-folder names into proven Shell identities.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MixedNameMatchesRemainInconclusive()
    {
        var sample = new Observation(["anchor", "Roaming"], string.Empty, false);
        var result = MarkIdentityLimit(sample, true);
        await Assert.That(result.Order).IsEquivalentTo(sample.Order);
        await Assert.That(result.Error).Contains("INCONCLUSIVE");
        await Assert.That(MarkIdentityLimit(sample, false).Error).IsEqualTo(string.Empty);
    }

    /// <summary>Identically named folders in different parents must fail Shell comparison.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualLeafNamesDoNotProveIdentity()
    {
        var root = Directory.CreateTempSubdirectory("rpf-shell-identity-");
        var first = root.CreateSubdirectory(Path.Combine("one", LocalLabel));
        var second = root.CreateSubdirectory(Path.Combine("two", LocalLabel));
        try
        {
            var expected = new FileDialogCustomPlace(first.FullName);
            await Assert.That(SameItem(expected, first.FullName)).IsTrue();
            await Assert.That(SameItem(expected, second.FullName)).IsFalse();
            await Assert.That(SameItem(expected, second.Name)).IsFalse();
        }
        finally
        {
            first.Delete();
            second.Delete();
            first.Parent!.Delete();
            second.Parent!.Delete();
            root.Delete();
        }
    }

    /// <summary>Rejects names that cannot identify distinct requested places.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MixedCandidateNamesMustBeDistinct()
    {
        await Assert.That(static () => ValidateCandidateLabels(["first", LocalLabel, LocalLabel]))
            .Throws<InvalidOperationException>();
        await Assert.That(static () => ValidateCandidateLabels(["second", string.Empty]))
            .Throws<InvalidOperationException>();
    }

    /// <summary>Rejects overlapping and vertically out-of-window row rectangles.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CandidateRowsMustBeSeparateAndInsideChooser()
    {
        string[] labels = ["one", "two"];
        const int chooserSize = 400;
        const int rowLeft = 10;
        const int rowTop = 10;
        const int rowWidth = 80;
        const int rowHeight = 30;
        const int overlappingTop = 20;
        const int outsideTop = 390;
        const int adjacentTop = 40;
        var chooser = new Rect(0, 0, chooserSize, chooserSize);
        List<(string Name, Rect Bounds)> overlap = [("one", new Rect(rowLeft, rowTop, rowWidth, rowHeight)), ("two", new Rect(rowLeft, overlappingTop, rowWidth, rowHeight))];
        List<(string Name, Rect Bounds)> outside = [("one", new Rect(rowLeft, rowTop, rowWidth, rowHeight)), ("two", new Rect(rowLeft, outsideTop, rowWidth, rowHeight))];
        List<(string Name, Rect Bounds)> valid = [("two", new Rect(rowLeft, adjacentTop, rowWidth, rowHeight)), ("one", new Rect(rowLeft, rowTop, rowWidth, rowHeight))];
        await Assert.That(ValidateMatches(overlap, labels, chooser)).IsEmpty();
        await Assert.That(ValidateMatches(outside, labels, chooser)).IsEmpty();
        await Assert.That(ValidateMatches(valid, labels, chooser)).IsEquivalentTo(labels, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Checks the visible order and independently verifies each target against its registration.</summary>
    /// <param name="reverse">Whether to reverse the custom-place insertion order.</param>
    /// <param name="mixed">Whether to interleave known-folder and literal places.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task ObserveNativeSidebarOrdering(bool reverse, bool mixed)
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("RPF_FOLDER_SIDEBAR_ORACLE") != "1")
        {
            Skip.Test("Requires interactive Windows and RPF_FOLDER_SIDEBAR_ORACLE=1.");
            return;
        }

        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(reverse, mixed));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observation = await completion.Task.WaitAsync(TimeSpan.FromSeconds(CompletionSeconds));
        await Assert.That(observation.Error).IsEqualTo(string.Empty);
        await Assert.That(observation.Verified).IsTrue();
        await Assert.That(observation.Order.Length).IsEqualTo(mixed ? PlaceCount + 1 : PlaceCount);
        await Assert.That(observation.Result).IsFalse();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(JoinSeconds))).IsTrue();
    }

    /// <summary>Runs only the uniquely titled chooser belonging to this process.</summary>
    /// <param name="reverse">Whether to reverse the insertion order.</param>
    /// <param name="mixed">Whether to interleave known-folder and literal places.</param>
    /// <returns>The independently sampled order.</returns>
    private static Observation Observe(bool reverse, bool mixed)
    {
        var runId = Guid.NewGuid().ToString("N");
        var title = $"WPF sidebar oracle {Environment.ProcessId} {runId}";
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"rpf-sidebar-{runId}"));
        var initial = Directory.CreateDirectory(Path.Combine(root.FullName, "initial-empty"));
        var (labels, places) = CreateRequestedPlaces(root.FullName, runId, reverse, mixed);
        var log = Path.Combine(root.FullName, "observation.log");
        var dispatcher = Dispatcher.CurrentDispatcher;
        var owner = new Window { Title = $"WPF sidebar owner {Environment.ProcessId} {runId}", Width = OwnerWidth, Height = OwnerHeight };
        var completed = new ManualResetEventSlim();
        var observation = new Observation([], "INCONCLUSIVE: chooser not sampled", null);
        var navigation = new NavigationProbe(places);
        var began = Environment.TickCount64;
        void Record(string line) => File.AppendAllText(log, $"elapsed={Environment.TickCount64 - began} {line}{Environment.NewLine}");
        Record($"title={title} pid={Environment.ProcessId} initial={initial.FullName} insertion={string.Join('|', labels)}");
        owner.Show();
        using var watchdog = new Timer(
        _ =>
        {
            if (Environment.TickCount64 - began < WatchdogMilliseconds)
            {
                return;
            }

            CancelExact(title);
        },
        null,
        ProbeMilliseconds,
        ProbeMilliseconds);
        var observer = new Thread(() =>
        {
            observation = SafeSample(title, labels, began, Record, navigation);
            completed.Set();
            CancelExact(title);
        }) { IsBackground = true };
        observer.SetApartmentState(ApartmentState.MTA);
        observer.Start();
        try
        {
            var dialog = new OpenFolderDialog { Title = title, AddToRecent = false, InitialDirectory = initial.FullName };
            foreach (var place in places)
            {
                dialog.CustomPlaces.Add(place);
            }

            dialog.FolderOk += navigation.Veto;
            var result = dialog.ShowDialog(owner);
            if (!completed.Wait(TimeSpan.FromSeconds(ObserverJoinSeconds)))
            {
                throw new TimeoutException("INCONCLUSIVE: UIA observer did not finish within its bound.");
            }

            Record($"result={result} error={observation.Error} visible-order={string.Join('|', observation.Order)}");
            return MarkIdentityLimit(observation, mixed) with { Result = result };
        }
        finally
        {
            CancelExact(title);
            owner.Close();
            dispatcher.InvokeShutdown();

            // Retain only this run's empty folders and evidence; never recursively delete.
        }
    }

    /// <summary>Does not treat matching display names as proof of known-folder identity.</summary>
    /// <param name="observation">The sampled navigation rows.</param>
    /// <param name="mixed">Whether known folders were requested.</param>
    /// <returns>The observation with an explicit identity limitation when applicable.</returns>
    private static Observation MarkIdentityLimit(Observation observation, bool mixed) =>
        mixed && !observation.Verified && observation.Error.Length == 0
            ? observation with { Error = "INCONCLUSIVE: candidate known-folder names do not prove Shell item identity." }
            : observation;

    /// <summary>Creates the exact requests and candidate UI Automation names.</summary>
    /// <param name="root">The isolated fixture directory.</param>
    /// <param name="runId">Unique fixture identity.</param>
    /// <param name="reverse">Whether to reverse the requests.</param>
    /// <param name="mixed">Whether to include application-data known folders.</param>
    /// <returns>Candidate row names and custom-place requests in the same sequence.</returns>
    private static (string[] Labels, FileDialogCustomPlace[] Places) CreateRequestedPlaces(string root, string runId, bool reverse, bool mixed)
    {
        var labels = CreateLabels(runId, false);
        var paths = CreatePlaces(root, mixed ? labels[..MixedLiteralCount] : labels);
        if (!mixed)
        {
            var literalPlaces = new FileDialogCustomPlace[paths.Count];
            for (var index = 0; index < paths.Count; index++)
            {
                literalPlaces[index] = new(paths[index]);
            }

            if (reverse)
            {
                Array.Reverse(labels);
                Array.Reverse(literalPlaces);
            }

            return (labels, literalPlaces);
        }

        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!Directory.Exists(roaming) || !Directory.Exists(local))
        {
            throw new InvalidOperationException("INCONCLUSIVE: application-data known folders are unavailable.");
        }

        string[] mixedLabels = [labels[0], Path.GetFileName(roaming), labels[1], Path.GetFileName(local)];
        ValidateCandidateLabels(mixedLabels);

        FileDialogCustomPlace[] mixedPlaces =
        [
            new(paths[0]),
            new(new Guid("3EB685DB-65F9-4CF6-A03A-E3EF65729F3D")),
            new(paths[1]),
            new(new Guid("F1B32785-6FBA-4FCF-9D55-7B8E7F157091")),
        ];
        if (reverse)
        {
            Array.Reverse(mixedLabels);
            Array.Reverse(mixedPlaces);
        }

        return (mixedLabels, mixedPlaces);
    }

    /// <summary>Rejects candidate names that cannot distinguish the requested places.</summary>
    /// <param name="mixedLabels">The proposed row names.</param>
    private static void ValidateCandidateLabels(string[] mixedLabels)
    {
        var uniqueLabels = new HashSet<string>(StringComparer.Ordinal);
        foreach (var label in mixedLabels)
        {
            if (string.IsNullOrEmpty(label) || !uniqueLabels.Add(label))
            {
                throw new InvalidOperationException("INCONCLUSIVE: candidate known-folder names are empty or ambiguous.");
            }
        }
    }

    /// <summary>Creates short unique labels in either insertion order.</summary>
    /// <param name="runId">Unique run identity.</param>
    /// <param name="reverse">Whether to reverse insertion order.</param>
    /// <returns>Requested labels.</returns>
    private static string[] CreateLabels(string runId, bool reverse)
    {
        var labelId = runId[..LabelIdLength];
        string[] labels = [$"Zulu-{labelId}", $"Alpha-{labelId}", $"Mike-{labelId}"];
        if (reverse)
        {
            Array.Reverse(labels);
        }

        return labels;
    }

    /// <summary>Creates only unique literal targets separate from the initial directory.</summary>
    /// <param name="root">This run's root.</param>
    /// <param name="labels">Unique literal target names.</param>
    /// <returns>Created target paths.</returns>
    private static List<string> CreatePlaces(string root, string[] labels)
    {
        var paths = new List<string>();
        foreach (var label in labels)
        {
            paths.Add(Directory.CreateDirectory(Path.Combine(root, label)).FullName);
        }

        return paths;
    }

    /// <summary>Converts unavailable UIA evidence to an explicit failed observation.</summary>
    /// <param name="title">Exact chooser title.</param>
    /// <param name="labels">Literal names.</param>
    /// <param name="began">Start timestamp.</param>
    /// <param name="record">Evidence sink.</param>
    /// <param name="navigation">Checks observed Shell targets.</param>
    /// <returns>Observed evidence.</returns>
    private static Observation SafeSample(string title, string[] labels, long began, Action<string> record, NavigationProbe navigation)
    {
        try
        {
            return Sample(title, labels, began, record, navigation);
        }
        catch (Exception exception)
        {
            return new([], $"INCONCLUSIVE: {exception.GetType().Name}: {exception.Message}", null);
        }
    }

    /// <summary>Reads the chooser's navigation tree and physical row coordinates.</summary>
    /// <param name="title">Exact unique title.</param>
    /// <param name="labels">Literal unique labels in insertion order.</param>
    /// <param name="began">Start timestamp.</param>
    /// <param name="record">Evidence sink.</param>
    /// <param name="navigation">Checks observed Shell targets.</param>
    /// <returns>Observed order or explicit inconclusive error.</returns>
    private static Observation Sample(string title, string[] labels, long began, Action<string> record, NavigationProbe navigation)
    {
        nint handle;
        do
        {
            Thread.Sleep(ProbeMilliseconds);
            handle = FindExact(title);
        }
        while (handle == 0 && Environment.TickCount64 - began < AppearanceMilliseconds);
        if (handle == 0)
        {
            return new([], "INCONCLUSIVE: exact chooser was not found", null);
        }

        // Resize only the verified chooser so all three rows fit without scrolling.
        ResizeChooser(handle);
        Thread.Sleep(SettleMilliseconds);
        var chooser = AutomationElement.FromHandle(handle);
        var bounds = chooser.Current.BoundingRectangle;
        var trees = chooser.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Tree));
        record($"chooser=0x{handle:X} bounds={bounds} tree-count={trees.Count}");
        var candidates = new List<(AutomationElement Tree, string[] Order)>();
        foreach (AutomationElement tree in trees)
        {
            BringLastPlaceIntoView(tree, labels[^1]);
            record($"TREE {Describe(tree)} parent={Describe(TreeWalker.ControlViewWalker.GetParent(tree))}");
            var items = tree.FindAll(TreeScope.Descendants, System.Windows.Automation.Condition.TrueCondition);
            if (items.Count > MaximumNodes)
            {
                return new([], "INCONCLUSIVE: navigation tree exceeds 500-node evidence limit", null);
            }

            var matches = new List<(string Name, Rect Bounds)>();
            foreach (AutomationElement item in items)
            {
                var current = item.Current;
                record($"NODE {Describe(item)} parent={Describe(TreeWalker.ControlViewWalker.GetParent(item))}");
                if (IsLiteralRow(current, labels))
                {
                    matches.Add((current.Name, current.BoundingRectangle));
                }
            }

            var order = ValidateMatches(matches, labels, bounds);
            if (order.Length > 0)
            {
                candidates.Add((tree, order));
            }
        }

        if (candidates.Count != 1)
        {
            return new([], $"INCONCLUSIVE: expected one unambiguous left navigation tree, found {candidates.Count}", null);
        }

        var candidate = candidates[0];
        navigation.Verify(chooser, candidate.Tree, candidate.Order, record);
        return new(candidate.Order, string.Empty, null, true);
    }

    /// <summary>Scrolls the last requested row into view when the native tree supports it.</summary>
    /// <param name="tree">A chooser-owned tree.</param>
    /// <param name="label">The unique final requested label.</param>
    private static void BringLastPlaceIntoView(AutomationElement tree, string label)
    {
        var row = tree.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, label));
        if (row is null || !row.TryGetCurrentPattern(ScrollItemPattern.Pattern, out var pattern))
        {
            return;
        }

        ((ScrollItemPattern)pattern).ScrollIntoView();
    }

    /// <summary>Ensures that the uniquely identified chooser exposes its navigation rows.</summary>
    /// <param name="handle">The verified chooser handle.</param>
    private static void ResizeChooser(nint handle)
    {
        if (NativeMethods.SetWindowPos(handle, 0, ChooserPosition, ChooserPosition, ChooserWidth, ChooserHeight, 0x0014))
        {
            return;
        }

        throw new InvalidOperationException("Could not resize the exact chooser.");
    }

    /// <summary>Checks that a UIA node is an exact visible custom-place row.</summary>
    /// <param name="current">Node properties.</param>
    /// <param name="labels">Literal names.</param>
    /// <returns>Whether this node is a requested row.</returns>
    private static bool IsLiteralRow(AutomationElement.AutomationElementInformation current, string[] labels) =>
        labels.Contains(current.Name, StringComparer.Ordinal) && current.ControlType.Equals(ControlType.TreeItem) && !current.IsOffscreen;

    /// <summary>Rejects missing, duplicate or ambiguous rows.</summary>
    /// <param name="matches">Literal matches.</param>
    /// <param name="labels">Requested names.</param>
    /// <param name="bounds">Chooser bounds.</param>
    /// <returns>Physical ordering or empty.</returns>
    private static string[] ValidateMatches(List<(string Name, Rect Bounds)> matches, string[] labels, Rect bounds)
    {
        if (matches.Count != labels.Length)
        {
            return [];
        }

        matches.Sort(static (first, second) => first.Bounds.Top.CompareTo(second.Bounds.Top));
        var names = new HashSet<string>(StringComparer.Ordinal);
        var tops = new HashSet<double>();
        var left = matches[0].Bounds.Left;
        var bottom = bounds.Top;
        foreach (var match in matches)
        {
            if (!names.Add(match.Name) || !tops.Add(match.Bounds.Top) || !ValidBounds(match.Bounds, bounds, left) || match.Bounds.Top < bottom)
            {
                return [];
            }

            bottom = match.Bounds.Bottom;
        }

        var result = new string[matches.Count];
        for (var index = 0; index < matches.Count; index++)
        {
            result[index] = matches[index].Name;
        }

        return result;
    }

    /// <summary>Requires aligned visible navigation rows.</summary>
    /// <param name="row">Row bounds.</param>
    /// <param name="chooser">Chooser bounds.</param>
    /// <param name="left">Shared left coordinate.</param>
    /// <returns>Whether bounds are unambiguous.</returns>
    private static bool ValidBounds(Rect row, Rect chooser, double left) =>
        !row.IsEmpty && row.Width > 0 && row.Height > 0 && Math.Abs(row.Left - left) < double.Epsilon &&
        row.Left >= chooser.Left && row.Right < chooser.Left + (chooser.Width / NavigationDivisor) &&
        row.Top >= chooser.Top && row.Bottom <= chooser.Bottom;

    /// <summary>Describes an element and ancestor evidence without changing UI state.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Readable identity and bounds.</returns>
    private static string Describe(AutomationElement? element)
    {
        if (element is null)
        {
            return "none";
        }

        var current = element.Current;
        return $"type={current.ControlType.ProgrammaticName} name={current.Name} id={current.AutomationId} class={current.ClassName} " +
            $"pid={current.ProcessId} bounds={current.BoundingRectangle} offscreen={current.IsOffscreen}";
    }

    /// <summary>Finds only the current process's uniquely named chooser.</summary>
    /// <param name="title">Exact unique title.</param>
    /// <returns>The validated handle.</returns>
    private static nint FindExact(string title)
    {
        var handle = NativeMethods.FindWindow(null, title);
        _ = NativeMethods.GetWindowThreadProcessId(handle, out var processId);
        return processId == Environment.ProcessId ? handle : 0;
    }

    /// <summary>Cancels only the independently identified chooser.</summary>
    /// <param name="title">Exact unique chooser title.</param>
    private static void CancelExact(string title)
    {
        var handle = FindExact(title);
        if (handle == 0)
        {
            return;
        }

        _ = NativeMethods.PostMessage(handle, 0x0010, 0, 0);
    }

    /// <summary>Compares Shell items independently of localized row labels.</summary>
    /// <param name="place">The requested literal or known folder.</param>
    /// <param name="path">The folder observed by WPF.</param>
    /// <returns>Whether the Shell items match.</returns>
    private static unsafe bool SameItem(FileDialogCustomPlace place, string path)
    {
        if (!Path.IsPathFullyQualified(path))
        {
            return false;
        }

        nint expected = 0;
        nint actual = 0;
        try
        {
            var shellItem = new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
            var known = place.KnownFolder;
            var status = known == Guid.Empty
                ? NativeMethods.ParseItem(place.Path, 0, in shellItem, out expected)
                : NativeMethods.KnownItem(in known, 0, 0, in shellItem, out expected);
            Marshal.ThrowExceptionForHR(status);
            Marshal.ThrowExceptionForHR(NativeMethods.ParseItem(path, 0, in shellItem, out actual));
            if (expected == 0 || actual == 0)
            {
                return false;
            }

            // A known folder and its filesystem alias can have different PIDLs.
            // Ask IShellItem.Compare to check the canonical filesystem target.
            const int CompareSlot = 7;
            const uint Canonical = 0x10000000;
            const uint TestFileSystemPathIfNotEqual = 0x20000000;
            var compare = (delegate* unmanaged[Stdcall]<nint, nint, uint, int*, int>)(*(nint**)expected)[CompareSlot];
            int order;
            Marshal.ThrowExceptionForHR(compare(expected, actual, Canonical | TestFileSystemPathIfNotEqual, &order));
            return order == 0;
        }
        finally
        {
            if (actual != 0)
            {
                _ = Marshal.Release(actual);
            }

            if (expected != 0)
            {
                _ = Marshal.Release(expected);
            }
        }
    }

    /// <summary>Exact-window identity and cancellation.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Parses a filesystem path into an owned Shell item.</summary>
        [LibraryImport("shell32.dll", EntryPoint = "SHCreateItemFromParsingName", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int ParseItem(string path, nint context, in Guid iid, out nint item);

        /// <summary>Resolves a registered known-folder identifier.</summary>
        [LibraryImport("shell32.dll", EntryPoint = "SHGetKnownFolderItem")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int KnownItem(in Guid folder, uint flags, nint token, in Guid iid, out nint item);

        /// <summary>Finds the uniquely titled chooser.</summary>
        [LibraryImport("user32.dll", EntryPoint = "FindWindowW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial nint FindWindow(string? className, string title);

        /// <summary>Checks native process identity.</summary>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial uint GetWindowThreadProcessId(nint window, out uint processId);

        /// <summary>Requests cancellation of the exact chooser.</summary>
        [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PostMessage(nint window, int message, nint word, nint value);

        /// <summary>Resizes only the independently verified chooser without activation or z-order changes.</summary>
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);
    }

    /// <summary>Proves the target behind each row using the vetoed WPF selection.</summary>
    /// <param name="places">Requests in registration order.</param>
    private sealed class NavigationProbe(FileDialogCustomPlace[] places)
    {
        /// <summary>Selections delivered synchronously to the WPF owner.</summary>
        private readonly System.Collections.Concurrent.ConcurrentQueue<string> _selections = new();

        /// <summary>Records the real path and keeps the chooser open.</summary>
        /// <param name="sender">The WPF chooser.</param>
        /// <param name="args">The cancellable callback.</param>
        internal void Veto(object? sender, System.ComponentModel.CancelEventArgs args)
        {
            args.Cancel = true;
            _selections.Enqueue(((OpenFolderDialog)sender!).FolderName);
        }

        /// <summary>Checks each distinct row in its measured top-to-bottom order.</summary>
        /// <param name="chooser">The identified chooser.</param>
        /// <param name="tree">The navigation tree.</param>
        /// <param name="order">The initially visible row names.</param>
        /// <param name="record">Evidence sink.</param>
        internal void Verify(AutomationElement chooser, AutomationElement tree, string[] order, Action<string> record)
        {
            var button = chooser.FindFirst(TreeScope.Descendants, new AndCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.AutomationIdProperty, "1")));
            if (button is null || button.Current.ProcessId != Environment.ProcessId)
            {
                throw new InvalidOperationException("No chooser-owned primary button.");
            }

            for (var i = 0; i < order.Length; i++)
            {
                var rows = tree.FindAll(TreeScope.Descendants, new AndCondition(
                    new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TreeItem),
                    new PropertyCondition(AutomationElement.NameProperty, order[i])));
                if (rows.Count != 1 || rows[0].Current.ProcessId != Environment.ProcessId)
                {
                    throw new InvalidOperationException("Missing or ambiguous shortcut row.");
                }

                var row = rows[0];
                ((SelectionItemPattern)row.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
                const int NavigationMilliseconds = 600;
                Thread.Sleep(NavigationMilliseconds);
                ((InvokePattern)button.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
                if (!SpinWait.SpinUntil(() => !_selections.IsEmpty, SettleMilliseconds) || !_selections.TryDequeue(out var path))
                {
                    throw new InvalidOperationException("WPF did not report a folder for the selected row.");
                }

                var same = SameItem(places[i], path);
                record($"registration={i} verified={same} folder={Path.GetFileName(path)}");
                if (!same)
                {
                    throw new InvalidOperationException("Selected Shell item differs from registration.");
                }
            }
        }
    }

    /// <summary>Observation data.</summary>
    /// <param name="Order">Physical top-to-bottom custom-place order.</param>
    /// <param name="Error">Empty on a conclusive observation.</param>
    /// <param name="Result">Modal result.</param>
    /// <param name="Verified">Whether every navigation target matched its Shell ID.</param>
    private sealed record Observation(string[] Order, string Error, bool? Result, bool Verified = false);
}
