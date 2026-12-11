// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32;

namespace CustomPlaceConfigurationOracle;

/// <summary>Records genuine WPF's custom-place configuration without displaying a dialog.</summary>
[NotInParallel]
public sealed partial class CustomPlaceConfigurationTests
{
    /// <summary>The fake IFileDialog vtable size.</summary>
    private const int SlotCount = 29;

    /// <summary>The apartment probe timeout in seconds.</summary>
    private const int TimeoutSeconds = 20;

    /// <summary>The relative current-directory probe mode.</summary>
    private const string RelativeCurrentMode = "relative-current";

    /// <summary>The leading parent relative-path probe mode.</summary>
    private const string RelativeParentMode = "relative-parent";

    /// <summary>The relative desktop-file probe mode.</summary>
    private const string RelativeDesktopMode = "relative-desktop";

    /// <summary>The isolated relative desktop-folder probe mode.</summary>
    private const string RelativeDesktopFolderMode = "relative-desktop-folder";

    /// <summary>The relative path with an explicit current-directory segment.</summary>
    private const string RelativeDotPrefixMode = "relative-dot-prefix";

    /// <summary>The relative path with an explicit slash-prefixed segment.</summary>
    private const string RelativeDotSlashMode = "relative-dot-slash";

    /// <summary>The backslash-prefixed missing path probe.</summary>
    private const string MissingDotPrefixMode = "missing-dot-prefix";

    /// <summary>The slash-prefixed missing path probe.</summary>
    private const string MissingDotSlashMode = "missing-dot-slash";

    /// <summary>The literal custom-place spelling probe.</summary>
    private const string LiteralInputMode = "literal-input";

    /// <summary>The reason desktop cases require an isolated process and ordinary desktop.</summary>
    private const string DesktopIsolationMessage = "Run this isolated oracle on an ordinary local desktop directory.";

    /// <summary>The reason process-directory cases require a dedicated test process.</summary>
    private const string IsolatedProcessMessage = "Run this process-directory oracle alone with its exact treenode filter.";

    /// <summary>The native calls made before custom-place resolution.</summary>
    private const string CallsBeforePlaces = "title|name|options";

    /// <summary>The calls when only the second place is added.</summary>
    private const string CallsWithSecondPlace = "title|name|options|place:second:0";

    /// <summary>The enumerator acquisition marker.</summary>
    private const string EnumerateCall = "enumerate";

    /// <summary>The calls made by WPF into the fake Shell dialog and observed collection.</summary>
    private static readonly List<string> Calls = [];

    /// <summary>The application-owned failure thrown by the test enumerator.</summary>
    private static readonly InvalidOperationException DisposeFailure = new("custom-place enumerator disposal failed");

    /// <summary>The model being configured on the dedicated apartment.</summary>
    private static CommonItemDialog? _model;

    /// <summary>Whether SetOptions replaces the caller's collection.</summary>
    private static bool _replaceOnOptions;

    /// <summary>The second fixture directory.</summary>
    private static string _second = string.Empty;

    /// <summary>The result injected for the first custom-place call.</summary>
    private static int _firstPlaceResult;

    /// <summary>The number of custom-place calls observed in this configuration.</summary>
    private static int _placeCalls;

    /// <summary>The filesystem path received by the first native place call.</summary>
    private static string? _firstPlacePath;

    /// <summary>Checks call order, enumeration, null handling, and reentrant collection replacement.</summary>
    /// <param name="mode">The diagnostic case.</param>
    /// <param name="expected">The normalized call sequence.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("order", "title|name|options|place:first:0|place:second:0")]
    [Arguments("replace-options", CallsWithSecondPlace)]
    [Arguments("enumeration", "title|name|options|enumerate")]
    [Arguments("empty-enumeration", "title|name|options")]
    [Arguments("replace-count", "title|name|options|count|place:first:0")]
    [Arguments("null-list", "title|name|options")]
    [Arguments("invalid-unicode", CallsWithSecondPlace)]
    public async Task ConfigurationMatchesWpf11(string mode, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(mode));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed).IsEqualTo(expected);
    }

    /// <summary>Argument failures continue enumeration while other native failures stop it.</summary>
    /// <param name="result">The first AddPlace HRESULT.</param>
    /// <param name="propagates">Whether configuration must propagate the failure.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(unchecked((int)0x80070057), false)]
    [Arguments(unchecked((int)0x80131502), false)]
    [Arguments(unchecked((int)0x80004005), true)]
    public async Task PlaceFailureMatchesWpf11(int result, bool propagates)
    {
        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Exception? error = null;
                var calls = Observe("order", result, exception => error = exception);
                completion.SetResult((calls, error));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed.Error is not null).IsEqualTo(propagates);
        if (propagates)
        {
            await Assert.That(observed.Error).IsTypeOf<COMException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(result);
            await Assert.That(observed.Error.Data.Contains("ComCleanupError")).IsFalse();
            await Assert.That(observed.Error.Data.Contains("DirectoryCleanupError")).IsFalse();
        }

        await Assert.That(observed.Calls).IsEqualTo(propagates
            ? "title|name|options|place:first:0"
            : "title|name|options|place:first:0|place:second:0");
    }

    /// <summary>Checks enumerator disposal failure after success and a failing AddPlace.</summary>
    /// <param name="placeResult">The HRESULT returned by the first native AddPlace.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(unchecked((int)0x80004005))]
    public async Task DisposalFailurePrecedenceMatchesWpf11(int placeResult)
    {
        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Exception? error = null;
                var calls = Observe("dispose-failure", placeResult, exception => error = exception);
                completion.SetResult((calls, error));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed.Error).IsSameReferenceAs(DisposeFailure);
        await Assert.That(observed.Calls).IsEqualTo("title|name|options|enumerate|place:first:0|dispose");
    }

    /// <summary>Checks disposal precedence over a Shell path-resolution failure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisposalFailureOverridesDotPathFailure()
    {
        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => ObserveDotPrefix("dispose-dot-failure", completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed.Error).IsSameReferenceAs(DisposeFailure);
        await Assert.That(observed.Calls).IsEqualTo("title|name|options|enumerate|dispose");
    }

    /// <summary>Checks callbacks after dispatcher shutdown begins inside MoveNext.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DispatcherShutdownDuringMoveNextContinuesForeach()
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe("shutdown-move"));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed).IsEqualTo("title|name|options|enumerate|move|current|place:first:0|end|dispose");
    }

    /// <summary>Checks file-dialog custom-place resolution without displaying the dialog.</summary>
    /// <param name="kind">The open or save dialog.</param>
    /// <param name="mode">The malformed custom-place case.</param>
    /// <param name="expected">The expected common configuration calls.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments("open", "invalid-unicode", "title|name|options|place:second:0|extension")]
    [Arguments("save", "invalid-unicode", "title|name|options|place:second:0|extension")]
    [Arguments("open", "null-suffix", "title|name|options|place:first:0|place:second:0|extension")]
    [Arguments("save", "null-suffix", "title|name|options|place:first:0|place:second:0|extension")]
    public async Task FileDialogPlaceResolutionMatchesWpf11(string kind, string mode, string expected)
    {
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(mode, kind: kind));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed).IsEqualTo(expected);
    }

    /// <summary>Checks whether Shell resolves a relative custom place against the process directory.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RelativePlaceIsNotResolvedAgainstCurrentDirectory()
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RelativePlaceIsNotResolvedAgainstCurrentDirectory";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(RelativeCurrentMode));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed).IsEqualTo(CallsWithSecondPlace);
    }

    /// <summary>Checks how Shell resolves an existing relative desktop item.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RelativePlaceCanResolveFromDesktop()
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RelativePlaceCanResolveFromDesktop";
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal) || !File.Exists(Path.Combine(desktop, "desktop.ini")))
        {
            Skip.Test("Run this isolated process-directory oracle where the desktop has desktop.ini.");
            return;
        }

        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(Observe(RelativeDesktopMode));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed).IsEqualTo("title|name|options|place:desktop.ini:0|place:second:0");
    }

    /// <summary>Checks a real relative desktop folder without displaying a dialog.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RelativeFolderCanResolveFromDesktop()
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/RelativeFolderCanResolveFromDesktop";
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal) || string.IsNullOrEmpty(desktop) || !Directory.Exists(desktop)
            || (File.GetAttributes(desktop) & FileAttributes.ReparsePoint) != 0)
        {
            Skip.Test(DesktopIsolationMessage);
            return;
        }

        var name = $"rpf-place-oracle-{Guid.NewGuid():N}";
        var folder = Path.Combine(desktop, name);
        if (Directory.Exists(folder))
        {
            throw new IOException("The unique desktop fixture already exists.");
        }

        _ = Directory.CreateDirectory(folder);
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => ObserveDesktopFolder(name, completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        try
        {
            thread.Start();
            var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await Assert.That(observed).IsEqualTo($"title|name|options|place:{name}:0|place:second:0");
            await Assert.That(string.Equals(_firstPlacePath, folder, StringComparison.OrdinalIgnoreCase)).IsTrue();
        }
        catch (TimeoutException exception) when (!completion.Task.IsCompleted)
        {
            throw new TimeoutException($"The isolated oracle is still running. Close its process before removing {folder}.", exception);
        }
        finally
        {
            if (completion.Task.IsCompleted || !thread.IsAlive)
            {
                Directory.Delete(folder);
            }
        }
    }

    /// <summary>Observes how the Shell configures custom places with colon syntax.</summary>
    /// <param name="input">The exact custom-place spelling.</param>
    /// <returns>The asynchronous observation.</returns>
    [Test]
    [Arguments("rpf:folder")]
    [Arguments("rpf:folder\\child")]
    [Arguments("rpf:folder/child")]
    [Arguments("rpf::folder")]
    [Arguments("C:rpf-place-nonexistent-4a60d67")]
    [Arguments("C:.")]
    [Arguments("C:..")]
    [Arguments("C:")]
    [Arguments("C:first")]
    [Arguments("C:second")]
    [Arguments("C:first\\..")]
    [Arguments("C:\\Windows")]
    [Arguments("Z:rpf-place-nonexistent-4a60d67")]
    [Arguments("rpf:")]
    public async Task ColonPlaceObservation(string input)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/ColonPlaceObservation";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Exception? error = null;
                var calls = Observe(LiteralInputMode, observeFailure: exception => error = exception, desktopName: input);
                completion.SetResult((calls, error));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await TestContext.Current!.OutputWriter.WriteLineAsync(
            $"input={input}; firstPath={_firstPlacePath}; calls={observed.Calls}; error={observed.Error?.GetType().FullName}; hresult={observed.Error?.HResult:X8}");
        await TestContext.Current.OutputWriter.WriteLineAsync($"parameter={(observed.Error as ArgumentException)?.ParamName ?? "<null>"}; message={observed.Error?.Message}");
        await AssertColonObservation(input, observed);
    }

    /// <summary>Checks nested desktop paths against a distinct same-named process-directory fixture.</summary>
    /// <param name="slash">Whether the relative path uses forward slashes.</param>
    /// <param name="leaf">The requested child name, existing or missing on the desktop.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, "child")]
    [Arguments(true, "child")]
    [Arguments(true, "missing")]
    [Arguments(false, "child.name")]
    [Arguments(true, "child.name")]
    [Arguments(false, "child\\grandchild\\leaf")]
    [Arguments(true, "child\\grandchild\\leaf")]
    [Arguments(false, "child\\grandchild\\..\\grandchild\\leaf")]
    [Arguments(true, "child\\grandchild\\..\\grandchild\\leaf")]
    [Arguments(false, "child/grandchild\\leaf")]
    [Arguments(false, "child\\grandchild/leaf")]
    [Arguments(false, "child\\\\grandchild\\leaf")]
    [Arguments(false, "child//grandchild/leaf")]
    [Arguments(false, "child\\.\\grandchild\\leaf")]
    [Arguments(false, "child/./grandchild/leaf")]
    [Arguments(true, "child\\\\grandchild\\leaf")]
    [Arguments(true, "child\\.\\grandchild\\leaf")]
    [Arguments(true, "child/grandchild\\leaf")]
    [Arguments(true, "child\\grandchild/leaf")]
    public async Task NestedRelativeFolderCanResolveFromDesktop(bool slash, string leaf)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/NestedRelativeFolderCanResolveFromDesktop";
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal) || string.IsNullOrEmpty(desktop) || !Directory.Exists(desktop)
            || (File.GetAttributes(desktop) & FileAttributes.ReparsePoint) != 0)
        {
            Skip.Test(DesktopIsolationMessage);
            return;
        }

        var name = $"rpf-place-nested-oracle-{Guid.NewGuid():N}";
        var folder = Path.Combine(desktop, name);
        var child = Path.GetFullPath(Path.Combine(folder, ExistingNestedLeaf(leaf)));
        EnsureUniqueFixture(folder);
        _ = Directory.CreateDirectory(child);
        var relative = NestedRelativePath(name, slash, leaf);
        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => ObserveRelativeFolder(relative, completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        try
        {
            thread.Start();
            var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await TestContext.Current!.OutputWriter.WriteLineAsync(
                $"Relative={relative}; desktop={child}; Shell={_firstPlacePath}; calls={observed.Calls}; exception={observed.Error}");
            await AssertNestedObservation(slash, child, observed, ShellSkipsNestedLeaf(leaf));
        }
        catch (TimeoutException exception) when (!completion.Task.IsCompleted)
        {
            throw new TimeoutException($"The isolated oracle is still running. Close its process before removing {folder}.", exception);
        }
        finally
        {
            if (completion.Task.IsCompleted || !thread.IsAlive)
            {
                DeleteFixtureChain(child, desktop);
            }
        }
    }

    /// <summary>Observes trailing separators on desktop-relative folder paths.</summary>
    /// <param name="nested">Whether a child component precedes the separator.</param>
    /// <param name="slash">Whether the final separator is a forward slash.</param>
    /// <param name="exists">Whether the requested desktop folder exists.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false, true)]
    [Arguments(false, true, true)]
    [Arguments(false, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, false, true)]
    [Arguments(true, true, true)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    public async Task TrailingSeparatorObservation(bool nested, bool slash, bool exists)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/TrailingSeparatorObservation";
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!CanRunTrailingOracle(filter, desktop))
        {
            Skip.Test(DesktopIsolationMessage);
            return;
        }

        var name = $"rpf-place-trailing-oracle-{Guid.NewGuid():N}";
        var folder = Path.Combine(desktop, name);
        var requested = nested ? Path.Combine(folder, "child") : folder;
        EnsureUniqueFixture(folder);
        PrepareTrailingFixture(exists, nested, folder, requested);

        var relative = name + (nested ? "\\child" : string.Empty) + (slash ? "/" : "\\");
        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => ObserveRelativeFolder(relative, completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        try
        {
            thread.Start();
            var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await TestContext.Current!.OutputWriter.WriteLineAsync(
                $"relative={relative}; exists={exists}; requested={requested}; shell={_firstPlacePath}; calls={observed.Calls}; error={observed.Error}");
            await AssertTrailingObservation(nested, slash, exists, requested, observed);
        }
        catch (TimeoutException exception) when (!completion.Task.IsCompleted)
        {
            throw new TimeoutException($"The isolated oracle is still running. Close its process before removing {folder}.", exception);
        }
        finally
        {
            if ((completion.Task.IsCompleted || !thread.IsAlive) && Directory.Exists(folder))
            {
                DeleteFixtureChain(exists ? requested : folder, desktop);
            }
        }
    }

    /// <summary>Observes deep desktop-relative paths with trailing separators.</summary>
    /// <param name="slash">Whether the first separator is a forward slash.</param>
    /// <param name="ending">The trailing separator sequence.</param>
    /// <param name="exists">Whether the requested Desktop target exists.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, "\\", false)]
    [Arguments(false, "\\", true)]
    [Arguments(false, "/", false)]
    [Arguments(false, "/", true)]
    [Arguments(false, "\\\\", false)]
    [Arguments(false, "\\\\", true)]
    [Arguments(false, "\\/", false)]
    [Arguments(false, "\\/", true)]
    [Arguments(false, "/\\", false)]
    [Arguments(false, "/\\", true)]
    [Arguments(true, "\\", false)]
    [Arguments(true, "\\", true)]
    [Arguments(true, "/", false)]
    [Arguments(true, "/", true)]
    [Arguments(true, "\\\\", false)]
    [Arguments(true, "\\\\", true)]
    [Arguments(true, "\\/", false)]
    [Arguments(true, "\\/", true)]
    [Arguments(true, "/\\", false)]
    [Arguments(true, "/\\", true)]
    public async Task DeepTrailingSeparatorObservation(bool slash, string ending, bool exists)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/DeepTrailingSeparatorObservation";
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!CanRunTrailingOracle(filter, desktop))
        {
            Skip.Test(DesktopIsolationMessage);
            return;
        }

        await ObserveDeepTrailingFolder(desktop, "child\\grandchild", slash, ending, exists);
        await ObserveDeepTrailingFolder(desktop, "child\\grandchild\\leaf", slash, ending, exists);
    }

    /// <summary>Checks the Shell failure for a dot-prefixed custom place.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DotPrefixedPlacePropagatesArgumentException()
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/DotPrefixedPlacePropagatesArgumentException";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => ObserveDotPrefix(RelativeDotPrefixMode, completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
        await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
    }

    /// <summary>Checks the Shell failure for a slash-prefixed dot segment.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DotSlashPlacePropagatesArgumentException()
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/DotSlashPlacePropagatesArgumentException";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => ObserveDotPrefix(RelativeDotSlashMode, completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
        await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
    }

    /// <summary>Checks dot-prefixed paths that do not exist in the process directory.</summary>
    /// <param name="slash">Whether to use a forward slash.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingDotPrefixedPlacePropagatesArgumentException(bool slash)
    {
        const string filter = "/*/*/CustomPlaceConfigurationTests/MissingDotPrefixedPlacePropagatesArgumentException";
        if (!Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal))
        {
            Skip.Test(IsolatedProcessMessage);
            return;
        }

        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var mode = slash ? MissingDotSlashMode : MissingDotPrefixMode;
        var thread = new Thread(() => ObserveDotPrefix(mode, completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
        await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
    }

    /// <summary>Checks one deep spelling against a same-named process-directory fixture.</summary>
    /// <param name="desktop">The Desktop directory.</param>
    /// <param name="leaf">The child components.</param>
    /// <param name="slash">Whether the first separator is a forward slash.</param>
    /// <param name="ending">The trailing separator sequence.</param>
    /// <param name="exists">Whether the Desktop target exists.</param>
    /// <returns>The assertions.</returns>
    private static async Task ObserveDeepTrailingFolder(string desktop, string leaf, bool slash, string ending, bool exists)
    {
        var name = $"rpf-place-deep-trailing-{Guid.NewGuid():N}";
        var folder = Path.Combine(desktop, name);
        var requested = Path.Combine(folder, leaf);
        EnsureUniqueFixture(folder);
        var created = exists ? requested : Path.GetDirectoryName(requested)!;
        _ = Directory.CreateDirectory(created);
        var relative = name + (slash ? "/" : "\\") + leaf + ending;
        var completion = new TaskCompletionSource<(string Calls, Exception? Error)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => ObserveRelativeFolder(relative, completion)) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        try
        {
            thread.Start();
            var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            await TestContext.Current!.OutputWriter.WriteLineAsync(
                $"relative={relative}; exists={exists}; requested={requested}; shell={_firstPlacePath}; calls={observed.Calls}; error={observed.Error}");
            await AssertNestedObservation(slash, requested, observed, !exists || ending != "\\");
        }
        catch (TimeoutException exception) when (!completion.Task.IsCompleted)
        {
            throw new TimeoutException($"The isolated oracle is still running. Close its process before removing {folder}.", exception);
        }
        finally
        {
            if (completion.Task.IsCompleted || !thread.IsAlive)
            {
                DeleteFixtureChain(created, desktop);
            }
        }
    }

    /// <summary>Checks the observed Shell behavior.</summary>
    /// <param name="nested">Whether the path is nested.</param>
    /// <param name="slash">Whether the last separator is a slash.</param>
    /// <param name="exists">Whether the desktop item exists.</param>
    /// <param name="requested">The expected desktop path.</param>
    /// <param name="observed">The native calls and error.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertTrailingObservation(bool nested, bool slash, bool exists, string requested, (string Calls, Exception? Error) observed)
    {
        if (!nested && slash)
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
            await Assert.That(_firstPlacePath).IsNull();
            return;
        }

        await Assert.That(observed.Error).IsNull();
        if (!exists || slash)
        {
            await Assert.That(observed.Calls).IsEqualTo(CallsWithSecondPlace);
            await Assert.That(_firstPlacePath).IsEqualTo(_second);
            return;
        }

        await Assert.That(observed.Calls).IsEqualTo($"title|name|options|place:{Path.GetFileName(requested)}:0|place:second:0");
        await Assert.That(string.Equals(_firstPlacePath, requested, StringComparison.OrdinalIgnoreCase)).IsTrue();
    }

    /// <summary>Checks the isolated desktop prerequisites.</summary>
    /// <param name="filter">The required filter.</param>
    /// <param name="desktop">The desktop path.</param>
    /// <returns>Whether the oracle can run.</returns>
    private static bool CanRunTrailingOracle(string filter, string desktop) =>
        Environment.GetCommandLineArgs().Contains(filter, StringComparer.Ordinal)
        && !string.IsNullOrEmpty(desktop) && Directory.Exists(desktop)
        && (File.GetAttributes(desktop) & FileAttributes.ReparsePoint) == 0;

    /// <summary>Creates the requested desktop fixture.</summary>
    /// <param name="exists">Whether the requested item exists.</param>
    /// <param name="nested">Whether the requested item is nested.</param>
    /// <param name="folder">The fixture root.</param>
    /// <param name="requested">The requested path.</param>
    private static void PrepareTrailingFixture(bool exists, bool nested, string folder, string requested)
    {
        if (exists)
        {
            _ = Directory.CreateDirectory(requested);
        }
        else if (nested)
        {
            _ = Directory.CreateDirectory(folder);
        }
    }

    /// <summary>Chooses an existing fixture child for the missing-path case.</summary>
    /// <param name="leaf">The requested leaf.</param>
    /// <returns>The name to create on the desktop.</returns>
    private static string ExistingNestedLeaf(string leaf) => leaf == "missing" ? "child" : leaf;

    /// <summary>Checks that a fixture path is owned exclusively by this test.</summary>
    /// <param name="folder">The proposed fixture root.</param>
    private static void EnsureUniqueFixture(string folder)
    {
        if (!Directory.Exists(folder) && !File.Exists(folder))
        {
            return;
        }

        throw new IOException("The unique desktop fixture already exists.");
    }

    /// <summary>Creates mixed spellings verbatim while converting ordinary slash cases.</summary>
    /// <param name="name">The unique fixture root.</param>
    /// <param name="slash">Whether the first separator is a forward slash.</param>
    /// <param name="leaf">The nested spelling.</param>
    /// <returns>The exact relative input.</returns>
    private static string NestedRelativePath(string name, bool slash, string leaf) => slash
        ? $"{name}/{(leaf.Contains('/', StringComparison.Ordinal) ? leaf : leaf.Replace('\\', '/'))}"
        : $"{name}\\{leaf}";

    /// <summary>Identifies the nested spellings independently observed to be skipped by Shell.</summary>
    /// <param name="leaf">The requested nested spelling.</param>
    /// <returns>Whether Shell skips the first place.</returns>
    private static bool ShellSkipsNestedLeaf(string leaf) => leaf.Contains("..", StringComparison.Ordinal)
        || leaf.Contains('/', StringComparison.Ordinal) || leaf.Contains("\\\\", StringComparison.Ordinal)
        || leaf.Contains("\\.\\", StringComparison.Ordinal);

    /// <summary>Checks the observed result for the pinned Windows host.</summary>
    /// <param name="input">The original custom-place spelling.</param>
    /// <param name="observed">The fake dialog calls and failure.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertColonObservation(string input, (string Calls, Exception? Error) observed)
    {
        if (input.StartsWith("rpf:", StringComparison.Ordinal))
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(_firstPlacePath).IsEqualTo(input);
            await Assert.That(observed.Calls).IsEqualTo($"title|name|options|place:{Path.GetFileName(input)}:0|place:second:0");
        }
        else if (input is "C:" or "C:\\Windows")
        {
            await Assert.That(observed.Error).IsNull();
            await Assert.That(_firstPlacePath).IsEqualTo(input == "C:" ? "C:\\" : input);
            await Assert.That(observed.Calls).IsEqualTo(input == "C:" ? "title|name|options|place::0|place:second:0" : "title|name|options|place:Windows:0|place:second:0");
        }
        else
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
        }
    }

    /// <summary>Asserts the independently observed Shell behavior for each separator.</summary>
    /// <param name="slash">Whether the path has a forward slash.</param>
    /// <param name="child">The expected absolute desktop child.</param>
    /// <param name="observed">The recorded calls and failure.</param>
    /// <param name="skippedLeaf">Whether the Shell skips the malformed nested relative path.</param>
    /// <returns>The assertions.</returns>
    private static async Task AssertNestedObservation(bool slash, string child, (string Calls, Exception? Error) observed, bool skippedLeaf)
    {
        if (slash)
        {
            await Assert.That(observed.Error).IsTypeOf<ArgumentException>();
            await Assert.That(observed.Error!.HResult).IsEqualTo(unchecked((int)0x80070057));
            await Assert.That(observed.Calls).IsEqualTo(CallsBeforePlaces);
            await Assert.That(_firstPlacePath).IsNull();
            return;
        }

        await Assert.That(observed.Error).IsNull();
        if (skippedLeaf)
        {
            await Assert.That(observed.Calls).IsEqualTo(CallsWithSecondPlace);
            await Assert.That(_firstPlacePath).IsEqualTo(_second);
            return;
        }

        await Assert.That(observed.Calls).IsEqualTo($"title|name|options|place:{Path.GetFileName(child)}:0|place:second:0");
        await Assert.That(string.Equals(_firstPlacePath, child, StringComparison.OrdinalIgnoreCase)).IsTrue();
    }

    /// <summary>Runs a dot-prefix observation on its isolated apartment.</summary>
    /// <param name="mode">The path syntax to test.</param>
    /// <param name="completion">The observation completion.</param>
    private static void ObserveDotPrefix(string mode, TaskCompletionSource<(string Calls, Exception? Error)> completion)
    {
        try
        {
            Exception? error = null;
            var calls = Observe(mode, observeFailure: exception => error = exception);
            completion.SetResult((calls, error));
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
    }

    /// <summary>Records a relative folder configuration and its original exception.</summary>
    /// <param name="relative">The relative path.</param>
    /// <param name="completion">The observation completion.</param>
    private static void ObserveRelativeFolder(string relative, TaskCompletionSource<(string Calls, Exception? Error)> completion)
    {
        try
        {
            Exception? error = null;
            var calls = Observe(RelativeDesktopFolderMode, observeFailure: exception => error = exception, desktopName: relative);
            completion.SetResult((calls, error));
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
    }

    /// <summary>Runs the desktop-folder observation on its isolated apartment.</summary>
    /// <param name="name">The unique desktop folder name.</param>
    /// <param name="completion">The observation completion.</param>
    private static void ObserveDesktopFolder(string name, TaskCompletionSource<string> completion)
    {
        try
        {
            completion.SetResult(Observe(RelativeDesktopFolderMode, desktopName: name));
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
    }

    /// <summary>Builds a fake IFileDialog with only the slots exercised by these cases.</summary>
    /// <param name="mode">The diagnostic case.</param>
    /// <param name="firstPlaceResult">The native result injected for the first place.</param>
    /// <param name="observeFailure">Receives the original configuration error for failure assertions.</param>
    /// <param name="kind">The folder, open-file or save-file model.</param>
    /// <param name="desktopName">The isolated desktop-folder name, when used.</param>
    /// <returns>The normalized native calls.</returns>
    private static unsafe string Observe(string mode, int firstPlaceResult = 0, Action<Exception>? observeFailure = null, string kind = "folder", string? desktopName = null)
    {
        var root = Directory.CreateTempSubdirectory("rpf-wpf-custom-places-");
        var defaultName = UsesUniqueCurrentName(mode) ? Path.GetFileName(root.FullName) : "first";
        var firstName = mode == RelativeDesktopFolderMode ? desktopName! : defaultName;
        var first = Directory.CreateDirectory(Path.Combine(root.FullName, firstName)).FullName;
        _second = Directory.CreateDirectory(Path.Combine(root.FullName, "second")).FullName;
        Calls.Clear();
        _firstPlaceResult = firstPlaceResult;
        _placeCalls = 0;
        _firstPlacePath = null;
        _replaceOnOptions = mode == "replace-options";
        _model = CreateModel(kind, first);
        _model.CustomPlaces = CreatePlaces(mode, first, firstName, desktopName, _model.CustomPlaces);

        nint* slots = stackalloc nint[SlotCount];
        new Span<nint>(slots, SlotCount).Clear();
        slots[0] = (nint)(delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)&Query;
        slots[1] = (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&Reference;
        slots[2] = slots[1];
        slots[9] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&Options;
        slots[15] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&Name;
        slots[17] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&Title;
        slots[21] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int, int>)&Place;
        slots[22] = (nint)(delegate* unmanaged[Stdcall]<nint, char*, int>)&Extension;
        nint* instance = stackalloc nint[1];
        instance[0] = (nint)slots;
#if !RPF_CANDIDATE
        object? nativeDialog = null;
#endif
        Exception? originalError = null;
        var previousDirectory = UsesIsolatedDirectory(mode) ? Environment.CurrentDirectory : null;
        try
        {
            if (previousDirectory is not null)
            {
                Environment.CurrentDirectory = root.FullName;
            }
#if RPF_CANDIDATE
            var backend = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.WindowsFolderDialog", throwOnError: true)!;
            var method = _model is FileDialog ? "ConfigureFileDialog" : "Configure";
            _ = backend.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [(nint)instance, _model]);
#else
            nativeDialog = Marshal.GetObjectForIUnknown((nint)instance);
            _ = typeof(CommonItemDialog).GetMethod("PrepareDialog", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_model, [nativeDialog]);
#endif
            return string.Join("|", Calls);
        }
        catch (Exception exception)
        {
            originalError = exception;
            if (observeFailure is null || exception is not TargetInvocationException { InnerException: { } inner })
            {
                throw;
            }

            originalError = inner;
            observeFailure(inner);
            return string.Join("|", Calls);
        }
        finally
        {
            _model = null;
            if (previousDirectory is not null)
            {
                Environment.CurrentDirectory = previousDirectory;
            }
#if !RPF_CANDIDATE
            CleanupWpf(root, first, nativeDialog, originalError);
#else
            Cleanup(root, first, originalError);
#endif
        }
    }

    /// <summary>Creates the requested dialog and its default custom places.</summary>
    /// <param name="kind">The requested dialog kind.</param>
    /// <param name="first">The first fixture path.</param>
    /// <returns>The dialog model.</returns>
    private static CommonItemDialog CreateModel(string kind, string first)
    {
        CommonItemDialog model = kind switch
        {
            "open" => new OpenFileDialog(),
            "save" => new SaveFileDialog(),
            _ => new OpenFolderDialog(),
        };
        model.CustomPlaces = [new(first), new(_second)];
        return model;
    }

    /// <summary>Determines whether the case uses an isolated process directory.</summary>
    /// <param name="mode">The diagnostic case.</param>
    /// <returns>Whether the process directory changes during the case.</returns>
    private static bool UsesIsolatedDirectory(string mode) => mode is LiteralInputMode or RelativeCurrentMode or RelativeDesktopMode or RelativeDesktopFolderMode
        or RelativeDotPrefixMode or RelativeDotSlashMode or MissingDotPrefixMode or MissingDotSlashMode;

    /// <summary>Determines whether the current-directory leaf must be unique.</summary>
    /// <param name="mode">The diagnostic case.</param>
    /// <returns>Whether the case needs a unique leaf.</returns>
    private static bool UsesUniqueCurrentName(string mode) => mode is RelativeCurrentMode or RelativeDotPrefixMode or RelativeDotSlashMode or MissingDotPrefixMode or MissingDotSlashMode;

    /// <summary>Selects the caller-owned collection for the diagnostic case.</summary>
    /// <param name="mode">The diagnostic case.</param>
    /// <param name="first">The first absolute path.</param>
    /// <param name="firstName">The first leaf name.</param>
    /// <param name="desktopName">The desktop folder name, when used.</param>
    /// <param name="defaults">The model's initial collection.</param>
    /// <returns>The collection used by the case.</returns>
    private static IList<FileDialogCustomPlace> CreatePlaces(string mode, string first, string firstName, string? desktopName, IList<FileDialogCustomPlace> defaults) => mode switch
    {
        "enumeration" => new TrackingPlaces(includeEmptyPath: true),
        "empty-enumeration" => new TrackingPlaces(includeEmptyPath: false),
        "replace-count" => new CountPlaces(first),
        "dispose-failure" => new DisposalPlaces(first),
        "dispose-dot-failure" => new DisposalPlaces($".\\{firstName}-missing"),
        "shutdown-move" => new ShutdownPlaces(first),
        "null-list" => null!,
        "invalid-unicode" => [new("\ud800"), new(_second)],
        "null-suffix" => [new($"{first}\0\ud800"), new(_second)],
        _ => CreateRelativePlaces(mode, firstName, desktopName, defaults),
    };

    /// <summary>Selects a relative-path collection when requested.</summary>
    /// <param name="mode">The diagnostic case.</param>
    /// <param name="firstName">The current-directory fixture name.</param>
    /// <param name="desktopName">The desktop fixture name, when used.</param>
    /// <param name="defaults">The default collection.</param>
    /// <returns>The selected collection.</returns>
    private static IList<FileDialogCustomPlace> CreateRelativePlaces(string mode, string firstName, string? desktopName, IList<FileDialogCustomPlace> defaults) => mode switch
    {
        RelativeCurrentMode => [new(firstName), new(_second)],
        RelativeDesktopMode => [new("desktop.ini"), new(_second)],
        RelativeDesktopFolderMode or RelativeParentMode or LiteralInputMode => [new(desktopName!), new(_second)],
        RelativeDotPrefixMode => [new($".\\{firstName}"), new(_second)],
        RelativeDotSlashMode => [new($"./{firstName}"), new(_second)],
        MissingDotPrefixMode => [new($".\\{firstName}-missing"), new(_second)],
        MissingDotSlashMode => [new($"./{firstName}-missing"), new(_second)],
        _ => defaults,
    };

#if !RPF_CANDIDATE
    /// <summary>Releases the WPF wrapper before removing fixture directories.</summary>
    /// <param name="root">The temporary fixture root.</param>
    /// <param name="first">The first fixture directory.</param>
    /// <param name="nativeDialog">The genuine WPF runtime COM wrapper, if created.</param>
    /// <param name="originalError">The original configuration failure, if any.</param>
    private static void CleanupWpf(DirectoryInfo root, string first, object? nativeDialog, Exception? originalError)
    {
        try
        {
            if (nativeDialog is not null)
            {
                _ = Marshal.FinalReleaseComObject(nativeDialog);
            }
        }
        catch (Exception cleanupError) when (originalError is not null)
        {
            originalError.Data["ComCleanupError"] = cleanupError;
        }
        finally
        {
            Cleanup(root, first, originalError);
        }
    }
#endif

    /// <summary>Removes fixture directories without hiding an existing configuration error.</summary>
    /// <param name="root">The temporary fixture root.</param>
    /// <param name="first">The first fixture directory.</param>
    /// <param name="originalError">The original configuration failure, if any.</param>
    private static void Cleanup(DirectoryInfo root, string first, Exception? originalError)
    {
        try
        {
            DeleteFixtureChain(Path.TrimEndingDirectorySeparator(Path.GetFullPath(first)), root.FullName);

            Directory.Delete(_second);
            root.Delete();
        }
        catch (Exception cleanupError) when (originalError is not null)
        {
            originalError.Data["DirectoryCleanupError"] = cleanupError;
        }
    }

    /// <summary>Deletes only empty directories in the test-owned fixture chain.</summary>
    /// <param name="leaf">The owned deepest directory.</param>
    /// <param name="boundary">The existing parent, which is never deleted.</param>
    private static void DeleteFixtureChain(string leaf, string boundary)
    {
        var current = leaf;
        while (!string.Equals(current, boundary, StringComparison.OrdinalIgnoreCase))
        {
            Directory.Delete(current);
            current = Path.GetDirectoryName(current)!;
        }
    }

    /// <summary>Returns the fake interface for the requested WPF Shell contract.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="identifier">The native identifier.</param>
    /// <param name="result">The returned interface pointer.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Query(nint instance, Guid* identifier, nint* result)
    {
        *result = instance;
        return 0;
    }

    /// <summary>Keeps the stack-owned fake interface alive until configuration returns.</summary>
    /// <param name="instance">The native instance.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static uint Reference(nint instance) => 1;

    /// <summary>Records options and optionally replaces the custom-place collection.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="options">The native options.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int Options(nint instance, uint options)
    {
        Calls.Add("options");
        if (_replaceOnOptions)
        {
            _model!.CustomPlaces = [new(_second)];
        }

        return 0;
    }

    /// <summary>Records the initial file name.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="name">The native name.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Name(nint instance, char* name)
    {
        Calls.Add("name");
        return 0;
    }

    /// <summary>Records the dialog title.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="title">The native title.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Title(nint instance, char* title)
    {
        Calls.Add("title");
        return 0;
    }

    /// <summary>Accepts the file dialog's default extension.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="extension">The default extension.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Extension(nint instance, char* extension)
    {
        Calls.Add("extension");
        return 0;
    }

    /// <summary>Reads the real Shell item's filesystem name and native insertion position.</summary>
    /// <param name="instance">The native instance.</param>
    /// <param name="item">The native item.</param>
    /// <param name="position">The native position.</param>
    /// <returns>The native result.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static unsafe int Place(nint instance, nint item, int position)
    {
        nint name = 0;
        var table = *(nint**)item;
        var result = ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)table[5])(item, 0x80028000, &name);
        try
        {
            var path = Marshal.PtrToStringUni(name);
            if (_placeCalls == 0)
            {
                _firstPlacePath = path;
            }

            Calls.Add($"place:{Path.GetFileName(path)}:{position}");
            _placeCalls++;
            return result < 0 || _placeCalls != 1 ? result : _firstPlaceResult;
        }
        finally
        {
            Marshal.FreeCoTaskMem(name);
        }
    }

    /// <summary>Replaces the model property while WPF reads the original list's count.</summary>
    private sealed class CountPlaces : Collection<FileDialogCustomPlace>, ICollection<FileDialogCustomPlace>
    {
        /// <summary>Initializes a new instance of the <see cref="CountPlaces"/> class.</summary>
        /// <param name="path">The retained path.</param>
        public CountPlaces(string path) => Add(new(path));

        int ICollection<FileDialogCustomPlace>.Count
        {
            get
            {
                Calls.Add("count");
                _model!.CustomPlaces = [new(_second)];
                return Count;
            }
        }
    }

    /// <summary>Records acquisition of the collection's enumerator.</summary>
    private sealed class TrackingPlaces : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>Initializes a new instance of the <see cref="TrackingPlaces"/> class.</summary>
        /// <param name="includeEmptyPath">Whether to include an empty path descriptor.</param>
        public TrackingPlaces(bool includeEmptyPath)
        {
            if (!includeEmptyPath)
            {
                return;
            }

            Add(new(string.Empty));
        }

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Calls.Add(EnumerateCall);
            return GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();
    }

    /// <summary>Uses an application-owned enumerator that fails during disposal.</summary>
    private sealed class DisposalPlaces : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>Initializes a new instance of the <see cref="DisposalPlaces"/> class.</summary>
        /// <param name="path">The custom place path.</param>
        public DisposalPlaces(string path) => Add(new(path));

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Calls.Add(EnumerateCall);
            return new DisposalEnumerator(GetEnumerator(), FailDisposal);
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();

        /// <summary>Simulates an application cleanup callback failure.</summary>
        private static void FailDisposal() => throw DisposeFailure;
    }

    /// <summary>Delegates enumeration and fails when the consumer disposes it.</summary>
    /// <param name="inner">The wrapped enumerator.</param>
    /// <param name="onDispose">The application cleanup callback.</param>
    private sealed class DisposalEnumerator(IEnumerator<FileDialogCustomPlace> inner, Action onDispose) : IEnumerator<FileDialogCustomPlace>
    {
        /// <inheritdoc />
        public FileDialogCustomPlace Current => inner.Current;

        object IEnumerator.Current => Current;

        /// <inheritdoc />
        public bool MoveNext() => inner.MoveNext();

        /// <inheritdoc />
        public void Reset() => inner.Reset();

        /// <inheritdoc />
        public void Dispose()
        {
            Calls.Add("dispose");
            inner.Dispose();
            onDispose();
        }
    }

    /// <summary>Supplies an enumerator that starts dispatcher shutdown.</summary>
    private sealed class ShutdownPlaces : Collection<FileDialogCustomPlace>, IEnumerable<FileDialogCustomPlace>
    {
        /// <summary>The existing custom-place directory.</summary>
        private readonly string _path;

        /// <summary>Initializes a new instance of the <see cref="ShutdownPlaces"/> class.</summary>
        /// <param name="path">The existing custom-place directory.</param>
        public ShutdownPlaces(string path)
        {
            _path = path;
            Add(new(path));
        }

        IEnumerator<FileDialogCustomPlace> IEnumerable<FileDialogCustomPlace>.GetEnumerator()
        {
            Calls.Add(EnumerateCall);
            return new ShutdownEnumerator(_path);
        }

        IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<FileDialogCustomPlace>)this).GetEnumerator();
    }

    /// <summary>Starts shutdown during the first MoveNext callback.</summary>
    /// <param name="path">The existing custom-place directory.</param>
    private sealed class ShutdownEnumerator(string path) : IEnumerator<FileDialogCustomPlace>
    {
        /// <summary>Whether the first item has been returned.</summary>
        private bool _moved;

        /// <inheritdoc />
        public FileDialogCustomPlace Current
        {
            get
            {
                Calls.Add("current");
                return new(path);
            }
        }

        object IEnumerator.Current => Current;

        /// <inheritdoc />
        public bool MoveNext()
        {
            if (_moved)
            {
                Calls.Add("end");
                return false;
            }

            _moved = true;
            Calls.Add("move");
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            return true;
        }

        /// <inheritdoc />
        public void Reset() => throw new NotSupportedException();

        /// <inheritdoc />
        public void Dispose() => Calls.Add("dispose");
    }
}
