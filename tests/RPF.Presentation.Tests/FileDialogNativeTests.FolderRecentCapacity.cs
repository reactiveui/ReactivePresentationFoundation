// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Xml.Linq;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Accepts nested native choosers while a full pending history queue is flushing.</summary>
    /// <param name="dataDirectory">The isolated recent-history directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderRecentCapacityReentrancy(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-recent-capacity-");
        var recent = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkRecentFolders", throwOnError: true)!;
        var field = recent.GetField("_launchCommit", BindingFlags.Static | BindingFlags.NonPublic)!;
        var original = field.GetValue(null);
        try
        {
            var scenario = new RecentCapacityScenario(root.FullName, recent);
            field.SetValue(null, scenario.Coordinator);
            var pendingBeforeAcceptance = !scenario.SeedCompleted;
            var outer = AcceptRecentCapacityOverflow(root.FullName, scenario.Outer);
            var file = Path.Combine(dataDirectory, "recently-used.xbel");
            var bookmarks = ObservePersistedBookmarks(file);
            var beforeCompletion = XDocument.Load(file).ToString(SaveOptions.DisableFormatting);
            scenario.CompleteIdentity();
            _ = ObservePersistedBookmarks(file);
            var afterCompletion = XDocument.Load(file).ToString(SaveOptions.DisableFormatting);

            await Assert.That(pendingBeforeAcceptance).IsTrue();
            await Assert.That(outer.Result).IsTrue();
            await Assert.That(outer.Selected).IsEqualTo(scenario.Outer);
            await Assert.That(scenario.Nested.Result).IsTrue();
            await Assert.That(scenario.Nested.Selected).IsEqualTo(scenario.Inner);
            await Assert.That(scenario.SeedCompleted).IsTrue();
            await Assert.That(scenario.SeedCommitted).IsTrue();
            await Assert.That(string.Join('\n', scenario.Registered)).IsEqualTo(string.Join('\n', scenario.Expected));
            await Assert.That(scenario.OnOwnerThread).IsTrue();
            await Assert.That(scenario.UsedFallback).IsTrue();
            await Assert.That(afterCompletion).IsEqualTo(beforeCompletion);
            await Assert.That(BookmarkCount(bookmarks, new Uri(dataDirectory).AbsoluteUri)).IsEqualTo(1);
            foreach (var path in scenario.Expected)
            {
                var uri = new Uri(path).AbsoluteUri;
                await Assert.That(BookmarkCount(bookmarks, uri)).IsEqualTo(1);
                await Assert.That(RecentApplicationCount(file, uri)).IsEqualTo("1");
            }
        }
        finally
        {
            field.SetValue(null, original);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Clicks the outer chooser's Select button and leaves the nested modal driver in control.</summary>
    /// <param name="root">The initial chooser folder.</param>
    /// <param name="path">The folder whose acceptance overflows the pending queue.</param>
    /// <returns>The outer result and selected folder.</returns>
    private static (bool? Result, string Selected) AcceptRecentCapacityOverflow(string root, string path)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = true };
        var accepting = false;
        var prepared = false;
        dialog.FolderOk += (_, _) => accepting = true;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            // The outer timer also runs inside the nested modal frame.
            if (message || accepting || tick < SelectionTick || FindFolderNameEntry(window) == 0)
            {
                return;
            }

            if (!prepared)
            {
                _ = Call("SetFileName", window, path);
                prepared = SelectedNames(window).Contains(path, StringComparer.Ordinal);
                return;
            }

            if (!SelectedNames(window).Contains(path, StringComparer.Ordinal))
            {
                return;
            }

            ClickFolderSelect(window);
        });
        return (result, dialog.FolderName);
    }

    /// <summary>Reads the native application's registration count independently from the XBEL file.</summary>
    /// <param name="file">The isolated database.</param>
    /// <param name="uri">The registered folder URI.</param>
    /// <returns>The stored application count, or null when absent.</returns>
    private static string? RecentApplicationCount(string file, string uri)
    {
        XNamespace bookmarkNamespace = "http://www.freedesktop.org/standards/desktop-bookmarks";
        var root = XDocument.Load(file).Root;
        if (root is null)
        {
            return null;
        }

        foreach (var bookmark in root.Elements(BookmarkElement))
        {
            if ((string?)bookmark.Attribute("href") != uri)
            {
                continue;
            }

            using var applications = bookmark.Descendants(bookmarkNamespace + "application").GetEnumerator();
            return applications.MoveNext() ? (string?)applications.Current.Attribute("count") : null;
        }

        return null;
    }

    /// <summary>Composes a deterministic pending coordinator with the actual native registration operation.</summary>
    private sealed class RecentCapacityScenario
    {
        /// <summary>The reflection flags used for the internal coordinator contract.</summary>
        private const BindingFlags InternalInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>The owning GTK thread.</summary>
        private readonly Thread _thread = Thread.CurrentThread;

        /// <summary>The first pending ticket.</summary>
        private readonly object _seed;

        /// <summary>The coordinator poll operation.</summary>
        private readonly Action _poll;

        /// <summary>The controlled reader completion.</summary>
        private Action? _read;

        /// <summary>Initializes a new instance of the <see cref="RecentCapacityScenario"/> class.</summary>
        /// <param name="root">The owned directory containing all selected folders.</param>
        /// <param name="recent">The production recent-folder registrar.</param>
        internal RecentCapacityScenario(string root, Type recent)
        {
            var assembly = recent.Assembly;
            var preparationType = assembly.GetType("Microsoft.Win32.GtkRecentLaunchPreparation", throwOnError: true)!;
            var coordinatorType = assembly.GetType("Microsoft.Win32.GtkRecentLaunchCommit", throwOnError: true)!;
            var preparation = Activator.CreateInstance(
                preparationType,
                InternalInstance,
                null,
                [(Func<string[]?>)(static () => ["/usr/bin/dotnet", "/tmp/rpf-capacity-late-identity.dll"]), (Action<Action>)(work => _read = work)],
                null)!;
            _ = preparationType.GetMethod("Start", InternalInstance)!.Invoke(preparation, null);
            var register = recent.GetMethod("RegisterAccepted", BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<Action<string[], string[]?>>();
            var capacity = (int)coordinatorType.GetField("MaximumPendingFolders", BindingFlags.Static | BindingFlags.NonPublic)!.GetRawConstantValue()!;
            var names = new string[capacity];
            for (var index = 0; index < names.Length; index++)
            {
                names[index] = Directory.CreateDirectory(Path.Combine(root, index.ToString(CultureInfo.InvariantCulture))).FullName;
            }

            Outer = Directory.CreateDirectory(Path.Combine(root, "outer")).FullName;
            Inner = Directory.CreateDirectory(Path.Combine(root, "inner")).FullName;
            Expected = [.. names, Outer, Inner];
            Coordinator = Activator.CreateInstance(
                coordinatorType,
                InternalInstance,
                null,
                [preparation, (Action<string[], string[]?>)((paths, prefix) =>
                {
                    OnOwnerThread &= Thread.CurrentThread == _thread;
                    UsedFallback &= prefix is null;
                    Registered.AddRange(paths);
                    register(paths, prefix);
                    if (paths[0] != names[0])
                    {
                        return;
                    }

                    Nested = SelectFolderForPersistence(root, Inner, addToRecent: true, veto: false);
                }), new FrozenRecentClock()],
                null)!;
            _poll = coordinatorType.GetMethod("Poll", InternalInstance)!.CreateDelegate<Action>(Coordinator);
            _seed = coordinatorType.GetMethod("Begin", InternalInstance)!.Invoke(Coordinator, [names, (Func<bool>)(static () => false)])!;
        }

        /// <summary>Gets the coordinator injected only for this native scenario.</summary>
        internal object Coordinator { get; }

        /// <summary>Gets the outer native chooser selection.</summary>
        internal string Outer { get; }

        /// <summary>Gets the nested native chooser selection.</summary>
        internal string Inner { get; }

        /// <summary>Gets the full expected registration order.</summary>
        internal string[] Expected { get; }

        /// <summary>Gets the observed production registration order.</summary>
        internal List<string> Registered { get; } = [];

        /// <summary>Gets the nested chooser result.</summary>
        internal (bool? Result, string Selected, int Vetoes) Nested { get; private set; }

        /// <summary>Gets a value indicating whether every registration ran on the GTK owner.</summary>
        internal bool OnOwnerThread { get; private set; } = true;

        /// <summary>Gets a value indicating whether every registration used the capacity fallback.</summary>
        internal bool UsedFallback { get; private set; } = true;

        /// <summary>Gets a value indicating whether the full pending batch completed.</summary>
        internal bool SeedCompleted => (bool)_seed.GetType().GetProperty("IsCompleted", InternalInstance)!.GetValue(_seed)!;

        /// <summary>Gets a value indicating whether the full pending batch committed.</summary>
        internal bool SeedCommitted => (bool)_seed.GetType().GetProperty("IsCommitted", InternalInstance)!.GetValue(_seed)!;

        /// <summary>Publishes late identity and polls again to detect duplicate registration.</summary>
        internal void CompleteIdentity()
        {
            _read!();
            _poll();
        }
    }

    /// <summary>Holds deadlines still so only capacity can settle the injected pending batch.</summary>
    private sealed class FrozenRecentClock : TimeProvider
    {
        /// <inheritdoc/>
        public override long GetTimestamp() => 0;
    }
}
