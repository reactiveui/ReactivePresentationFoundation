// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Characterizes acceptance while the optional launch-identity reader is still blocked.</summary>
    /// <param name="dataDirectory">The isolated recent-history directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderRecentIdentityRace(string dataDirectory)
    {
        const int TimeoutSeconds = 5;
        const string Entry = "/tmp/rpf-recent-test-entry.dll";
        var root = Directory.CreateTempSubdirectory("rpf-recent-race-");
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var owner = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkRecentFolders", throwOnError: true)!;
        var preparation = owner.GetField("LaunchPreparation", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
        var type = preparation.GetType();
        var reader = type.GetField("_read", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var prefix = type.GetField("_prefix", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var originalReader = reader.GetValue(preparation);
        var originalPrefix = prefix.GetValue(preparation);
        var get = type.GetMethod("TryGet", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var scheduler = type.GetField("_schedule", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var originalScheduler = scheduler.GetValue(preparation);
        Task? completedBeforeReturn = null;
        try
        {
            var file = Path.Combine(dataDirectory, "recently-used.xbel");
            completedBeforeReturn = ExerciseCompletedRecentIdentity(root.FullName, file, preparation, reader, scheduler, prefix, get);

            scheduler.SetValue(preparation, originalScheduler);
            prefix.SetValue(preparation, null);
            reader.SetValue(preparation, (Func<string[]?>)(() =>
            {
                entered.Set();
                release.Wait();
                return ["/usr/bin/dotnet", Entry];
            }));

            var selected = Directory.CreateDirectory(Path.Combine(root.FullName, "selected")).FullName;
            var result = SelectFolderForPersistence(root.FullName, selected, addToRecent: true, veto: false);
            var identityStarted = entered.Wait(TimeSpan.FromSeconds(TimeoutSeconds));
            var beforeBookmarks = ObservePersistedBookmarks(file);
            var uri = new Uri(selected).AbsoluteUri;
            var beforeCompletion = ReadRecentLaunchCommand(file, uri);

            release.Set();
            var identityCompleted = SpinWait.SpinUntil(() => get.Invoke(preparation, null) is not null, TimeSpan.FromSeconds(TimeoutSeconds));
            var afterBookmarks = ObservePersistedBookmarks(file);
            var afterCompletion = ReadRecentLaunchCommand(file, uri);

            await Assert.That(result.Result).IsTrue();
            await completedBeforeReturn;
            await Assert.That(result.Selected).IsEqualTo(selected);
            await Assert.That(identityStarted).IsTrue();
            await Assert.That(identityCompleted).IsTrue();
            await Assert.That(beforeCompletion).IsNotNull();
            await Assert.That(beforeCompletion!.Contains(Entry, StringComparison.Ordinal)).IsFalse();
            await Assert.That(afterCompletion).IsEqualTo(beforeCompletion);
            await Assert.That(BookmarkCount(beforeBookmarks, uri)).IsEqualTo(1);
            await Assert.That(BookmarkCount(afterBookmarks, uri)).IsEqualTo(1);
            await Assert.That(BookmarkCount(afterBookmarks, new Uri(dataDirectory).AbsoluteUri)).IsEqualTo(1);
        }
        finally
        {
            release.Set();
            RestoreRecentIdentity(preparation, originalReader, originalPrefix);
            scheduler.SetValue(preparation, originalScheduler);
            root.Delete(recursive: true);
        }
    }

    /// <summary>Releases a controlled identity reader during the accepted modal wait.</summary>
    /// <param name="root">The owned test directory.</param>
    /// <param name="file">The recent bookmark file.</param>
    /// <param name="preparation">The shared identity preparation.</param>
    /// <param name="reader">The identity reader field.</param>
    /// <param name="scheduler">The identity scheduler field.</param>
    /// <param name="prefix">The cached prefix field.</param>
    /// <param name="get">The prefix accessor.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static Task ExerciseCompletedRecentIdentity(string root, string file, object preparation, FieldInfo reader, FieldInfo scheduler, FieldInfo prefix, MethodInfo get)
    {
        Action? pending = null;
        reader.SetValue(preparation, (Func<string[]?>)(static () => ["/usr/bin/dotnet", "/tmp/rpf-recent-test-entry.dll"]));
        scheduler.SetValue(preparation, (Action<Action>)(work => pending = work));
        prefix.SetValue(preparation, null);
        var fast = Directory.CreateDirectory(Path.Combine(root, "fast")).FullName;
        var result = SelectFolderForPersistence(root, fast, addToRecent: true, veto: false, () =>
            _ = Dispatcher.CurrentDispatcher.BeginInvoke((Action)(() => pending!())));
        var readyAtReturn = get.Invoke(preparation, null) is not null;
        _ = ObservePersistedBookmarks(file);
        var command = ReadRecentLaunchCommand(file, new Uri(fast).AbsoluteUri);
        return VerifyCompletedRecentIdentity(result, fast, readyAtReturn, command);
    }

    /// <summary>Checks a controlled identity completion posted after acceptance and before modal return.</summary>
    /// <param name="result">The accepted dialog result.</param>
    /// <param name="selected">The selected path.</param>
    /// <param name="readyAtReturn">Whether the posted completion ran before ShowDialog returned.</param>
    /// <param name="command">The persisted launch command.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyCompletedRecentIdentity((bool? Result, string Selected, int Vetoes) result, string selected, bool readyAtReturn, string? command)
    {
        await Assert.That(result.Result).IsTrue();
        await Assert.That(result.Selected).IsEqualTo(selected);
        await Assert.That(readyAtReturn).IsTrue();
        await Assert.That(command).IsNotNull();
        await Assert.That(command!).Contains("/tmp/rpf-recent-test-entry.dll");
    }

    /// <summary>Waits for the test reader and restores the process-local preparation state.</summary>
    /// <param name="preparation">The preparation instance.</param>
    /// <param name="originalReader">The prior reader.</param>
    /// <param name="originalPrefix">The prior cached prefix.</param>
    private static void RestoreRecentIdentity(object preparation, object? originalReader, object? originalPrefix)
    {
        const int TimeoutSeconds = 5;
        var type = preparation.GetType();
        var running = type.GetField("_running", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var gate = (Lock)type.GetField("_gate", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(preparation)!;
        if (!SpinWait.SpinUntil(
            () =>
            {
                lock (gate)
                {
                    return !(bool)running.GetValue(preparation)!;
                }
            },
            TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("Recent launch identity reader did not finish after release.");
        }

        lock (gate)
        {
            type.GetField("_read", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(preparation, originalReader);
            type.GetField("_prefix", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(preparation, originalPrefix);
        }
    }
}
