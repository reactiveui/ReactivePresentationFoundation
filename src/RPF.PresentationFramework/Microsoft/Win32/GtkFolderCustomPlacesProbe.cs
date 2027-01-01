// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Security;
using System.Text;

namespace Microsoft.Win32;

/// <summary>Prepares custom shortcuts without blocking the GTK owner thread.</summary>
internal sealed class GtkFolderCustomPlacesProbe : IDisposable
{
    /// <summary>A path outside the tested nested forms.</summary>
    private const int NoNestedPlace = 0;

    /// <summary>A nested path containing ordinary components.</summary>
    private const int OrdinaryNestedPlace = 1;

    /// <summary>A nested path whose observed Shell resolution skips the place.</summary>
    private const int SkippedNestedPlace = 2;

    /// <summary>Characters that make a relative path more than a bare name.</summary>
    private static readonly SearchValues<char> RelativeSeparators = SearchValues.Create("/\\:");

    /// <summary>Protects result publication and cancellation.</summary>
    private readonly Lock _gate = new();

    /// <summary>The immutable descriptors captured on the dialog owner thread.</summary>
    private readonly Place?[] _places;

    /// <summary>The known-folder resolver, without GTK state.</summary>
    private readonly Func<Guid, string?, string?>? _resolvePlace;

    /// <summary>The filesystem check, without GTK state.</summary>
    private readonly Func<string, bool>? _directoryExists;

    /// <summary>The owner-thread current directory used by relative custom places.</summary>
    private readonly string? _currentDirectory;

    /// <summary>Whether file-dialog shortcuts preserve a deferred process-directory failure.</summary>
    private readonly bool _fileDialog;

    /// <summary>The captured directory failure, deferred until a file-dialog relative path needs it.</summary>
    private readonly ExceptionDispatchInfo? _currentDirectoryError;

    /// <summary>The cancellable queued read.</summary>
    private readonly GtkFolderCustomPlacesExecutor.Ticket? _ticket;

    /// <summary>The prepared shortcuts in their original order, including duplicates.</summary>
    private string[] _paths = [];

    /// <summary>The original resolution failure for delivery on the owner thread.</summary>
    private ExceptionDispatchInfo? _error;

    /// <summary>Whether the worker has finished all resolver and filesystem calls.</summary>
    private bool _completed;

    /// <summary>Whether an unconsumed result is available.</summary>
    private bool _ready;

    /// <summary>Whether delivery and further filesystem work have stopped.</summary>
    private bool _closed;

    /// <summary>Initializes a new instance of the <see cref="GtkFolderCustomPlacesProbe"/> class.</summary>
    /// <param name="places">The owner-thread shortcut collection to snapshot, if any.</param>
    /// <param name="resolvePlace">An optional known-folder resolver for tests.</param>
    /// <param name="directoryExists">An optional filesystem check for tests.</param>
    /// <param name="useCapturedDirectory">Whether to use the supplied startup directory instead of capturing it now.</param>
    /// <param name="capturedDirectory">The earlier startup directory, or null if it was unavailable.</param>
    /// <param name="canContinue">An optional owner-thread check after collection callbacks.</param>
    /// <param name="fileDialog">Selects file-dialog directory handling and carries an earlier process-directory capture failure.</param>
    internal GtkFolderCustomPlacesProbe(
        IList<FileDialogCustomPlace>? places,
        Func<Guid, string?, string?>? resolvePlace = null,
        Func<string, bool>? directoryExists = null,
        bool useCapturedDirectory = false,
        string? capturedDirectory = null,
        Func<bool>? canContinue = null,
        FileDialogOptions? fileDialog = null)
    {
        _places = SnapshotPlaces(places, canContinue);
        _resolvePlace = resolvePlace;
        _directoryExists = directoryExists;
        _fileDialog = fileDialog is not null;
        if (canContinue?.Invoke() == false)
        {
            _closed = true;
            return;
        }

        if (directoryExists is null && _places.Length != 0)
        {
            var currentDirectoryError = fileDialog?.CurrentDirectoryError;
            _currentDirectory = useCapturedDirectory ? capturedDirectory : CaptureCurrentDirectory(out currentDirectoryError);
            _currentDirectoryError = currentDirectoryError;
        }

        if (_places.Length == 0)
        {
            _ready = true;
        }
        else
        {
            _ticket = GtkFolderCustomPlacesExecutor.Enqueue(Read);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            Volatile.Write(ref _closed, true);
            _ready = false;
            _paths = [];
            _error = null;
            if (!_completed)
            {
                _ = _ticket?.Cancel();
            }
        }
    }

    /// <summary>Captures standard mutable collections before the first dispatcher wait.</summary>
    /// <param name="places">The caller's shortcut collection.</param>
    /// <returns>A stable array, or the custom collection whose callback order must be preserved.</returns>
    internal static IList<FileDialogCustomPlace>? CaptureForDialog(IList<FileDialogCustomPlace>? places)
    {
        // Custom enumerators may cancel the dialog or throw on any callback.
        // Only copy collections whose enumeration cannot invoke caller code.
        var type = places?.GetType();
        if (type != typeof(List<FileDialogCustomPlace>) && type != typeof(FileDialogCustomPlace[]) &&
            type != typeof(ObservableCollection<FileDialogCustomPlace>))
        {
            return places;
        }

        var copy = new FileDialogCustomPlace[places!.Count];
        places.CopyTo(copy, 0);
        return copy;
    }

    /// <summary>Consumes the prepared shortcuts or original failure without filesystem work.</summary>
    /// <param name="paths">The existing shortcuts in collection order.</param>
    /// <returns>Whether the one-shot result was available.</returns>
    internal bool TryTake(out string[] paths)
    {
        lock (_gate)
        {
            paths = [];
            if (_closed)
            {
                return false;
            }

            if (!_ready)
            {
                // Never wait for a filesystem call owned solely by a closed dialog.
                // Returning an empty result omits this optional place for this showing.
                return _ticket?.TryWithdrawIfExhausted() == true;
            }

            _ready = false;
            paths = _paths;
            _paths = [];
            var error = _error;
            _error = null;
            error?.Throw();
            return true;
        }
    }

    /// <summary>Captures the owner-thread directory without failing absolute custom places.</summary>
    /// <param name="error">The capture failure for later relative-path resolution.</param>
    /// <returns>The current directory, or null when it is unavailable.</returns>
    private static string? CaptureCurrentDirectory(out ExceptionDispatchInfo? error)
    {
        error = null;
        try
        {
            return Environment.CurrentDirectory;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            error = ExceptionDispatchInfo.Capture(exception);
            return null;
        }
    }

    /// <summary>Snapshots descriptors while respecting closure during collection callbacks.</summary>
    /// <param name="places">The collection to snapshot.</param>
    /// <param name="canContinue">Checks whether the dialog remains open.</param>
    /// <returns>The descriptors captured before closure.</returns>
    private static Place?[] SnapshotPlaces(IList<FileDialogCustomPlace>? places, Func<bool>? canContinue)
    {
        var snapshot = new List<Place?>();
        if (places is not null && (canContinue?.Invoke() ?? true) && places.Count != 0 && (canContinue?.Invoke() ?? true))
        {
            CaptureEnumerator(places, snapshot, canContinue);
        }

        return [.. snapshot];
    }

    /// <summary>Stops collection callbacks when the owning chooser closes.</summary>
    /// <param name="places">The caller-owned collection.</param>
    /// <param name="snapshot">The captured descriptors.</param>
    /// <param name="canContinue">Checks whether the chooser remains available.</param>
    private static void CaptureEnumerator(IList<FileDialogCustomPlace> places, List<Place?> snapshot, Func<bool>? canContinue)
    {
        using var enumerator = places.GetEnumerator();
        while ((canContinue?.Invoke() ?? true) && enumerator.MoveNext())
        {
            if (canContinue?.Invoke() == false)
            {
                break;
            }

            var place = enumerator.Current;
            if (canContinue?.Invoke() == false)
            {
                break;
            }

            snapshot.Add(place is null ? null : new(place.KnownFolder, place.Path));
        }
    }

    /// <summary>Checks whether an optional folder shortcut has a usable Unix path.</summary>
    /// <param name="path">The path obtained from the descriptor.</param>
    /// <returns>Whether the path can be encoded without changing its identity.</returns>
    private static bool IsRepresentable(string? path)
    {
        try
        {
            GtkFileSystemPath.Validate(path);
            return true;
        }
        catch (IOException exception) when (exception.InnerException is EncoderFallbackException)
        {
            // WPF ignores a place that cannot be resolved and continues with later places.
            return false;
        }
    }

    /// <summary>Applies the native-string prefix rules for shortcuts.</summary>
    /// <param name="path">The resolved path.</param>
    /// <returns>The path to validate.</returns>
    private static string? NormalizePlacePath(string? path) => path is null ? null : FolderDialogNameSyntax.InitialName(path);

    /// <summary>Identifies the bounded bare-name case observed in the Shell oracle.</summary>
    /// <param name="path">The nonempty relative path.</param>
    /// <returns>Whether the path is a bare name.</returns>
    private static bool IsBareName(string path) => path.Length != 0 && path.AsSpan().IndexOfAny(RelativeSeparators) < 0 && path is not "." and not "..";

    /// <summary>Identifies explicit current- and parent-directory custom-place syntax.</summary>
    /// <param name="path">The relative custom place.</param>
    /// <returns>Whether Shell rejects the tested leading component.</returns>
    private static bool IsExplicitRelativeComponent(string path) => path is ".."
        || path.StartsWith("./", StringComparison.Ordinal) || path.StartsWith(".\\", StringComparison.Ordinal)
        || path.StartsWith("../", StringComparison.Ordinal) || path.StartsWith("..\\", StringComparison.Ordinal);

    /// <summary>Classifies the observed nested Shell path forms.</summary>
    /// <param name="path">The supplied path.</param>
    /// <param name="separator">The separator between components.</param>
    /// <returns>The observed nested form, or none for untested syntax.</returns>
    private static int ClassifyNestedPath(string path, char separator)
    {
        if (IsObservedTrailingPlace(path))
        {
            return ClassifyTrailingPath(path, separator);
        }

        if (IsUnobservedNestedSyntax(path))
        {
            return NoNestedPlace;
        }

        var components = path.Split(separator);
        if (components.Length < 2 || !IsBareName(components[0]))
        {
            return NoNestedPlace;
        }

        var kind = OrdinaryNestedPlace;
        foreach (var component in components.AsSpan(1))
        {
            if (!IsBareName(component))
            {
                kind = SkippedNestedPlace;
            }
        }

        return kind;
    }

    /// <summary>Classifies a trailing path for the requested separator.</summary>
    /// <param name="path">The observed trailing path.</param>
    /// <param name="separator">The separator being classified.</param>
    /// <returns>The observed classification.</returns>
    private static int ClassifyTrailingPath(string path, char separator)
    {
        var slash = path.IndexOf('/');
        var backslash = path.IndexOf('\\');
        if (separator == '/')
        {
            return slash >= 0 && (backslash < 0 || slash < backslash) ? OrdinaryNestedPlace : NoNestedPlace;
        }

        return path.EndsWith('/') || !HasOrdinaryTrailingComponents(path) ? SkippedNestedPlace : OrdinaryNestedPlace;
    }

    /// <summary>Identifies path forms outside the observed nested Shell cases.</summary>
    /// <param name="path">The supplied path.</param>
    /// <returns>Whether its syntax remains unverified.</returns>
    private static bool IsUnobservedNestedSyntax(string path) => path.Contains(':') || path.EndsWith('/') || path.EndsWith('\\');

    /// <summary>Identifies trailing forms beginning with an ordinary Shell component.</summary>
    /// <param name="path">The relative custom-place path.</param>
    /// <returns>Whether this is one of the observed trailing forms.</returns>
    private static bool IsObservedTrailingPlace(string path)
    {
        if (!path.EndsWith('/') && !path.EndsWith('\\'))
        {
            return false;
        }

        var firstSeparator = path.AsSpan().IndexOfAny('/', '\\');
        return firstSeparator > 0 && !path.Contains(':') && IsBareName(path[..firstSeparator]);
    }

    /// <summary>Checks whether all components before the final separator are ordinary names.</summary>
    /// <param name="path">The trailing custom-place path.</param>
    /// <returns>Whether all preceding components are ordinary.</returns>
    private static bool HasOrdinaryTrailingComponents(string path)
    {
        foreach (var component in path[..^1].Split('\\'))
        {
            if (!IsBareName(component))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Resolves, validates and checks each shortcut in order on the dedicated worker.</summary>
    private void Read()
    {
        var paths = new List<string>();
        Func<bool>? cancellationCheck = null;
        ExceptionDispatchInfo? error = null;
        try
        {
            foreach (var place in _places)
            {
                if (IsClosed())
                {
                    return;
                }

                // A null descriptor retains its original dereference failure at this position.
                var path = ResolvePlace(place!.KnownFolder, place.Path, ref cancellationCheck);
                if (IsClosed())
                {
                    return;
                }

                path = NormalizePlacePath(path);
                if (!IsRepresentable(path))
                {
                    continue;
                }

                if (IsClosed())
                {
                    return;
                }

                var usable = ResolveUsablePath(path, ref cancellationCheck);
                if (usable is not null)
                {
                    paths.Add(usable);
                }
            }
        }
        catch (Exception exception)
        {
            error = ExceptionDispatchInfo.Capture(exception);
        }

        lock (_gate)
        {
            _completed = true;
            if (!_closed)
            {
                _paths = [.. paths];
                _error = error;
                _ready = true;
            }
        }
    }

    /// <summary>Shares the probe cancellation check across known-folder and filesystem lookups.</summary>
    /// <param name="knownFolder">The shortcut identifier.</param>
    /// <param name="path">The original literal path.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>The shortcut path, or null for an unavailable shortcut.</returns>
    private string? ResolvePlace(Guid knownFolder, string? path, ref Func<bool>? cancellationCheck)
    {
        if (_resolvePlace is { } resolve)
        {
            return resolve(knownFolder, path);
        }

        return knownFolder == Guid.Empty ? path : GtkKnownFolders.ResolveCancellable(knownFolder, path, GetCancellationCheck(ref cancellationCheck));
    }

    /// <summary>Resolves a valid shortcut or invokes an injected filesystem check.</summary>
    /// <param name="path">The known-folder or literal path.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>The usable path, or null.</returns>
    private string? ResolveUsablePath(string? path, ref Func<bool>? cancellationCheck)
    {
        if (path is null)
        {
            return null;
        }

        if (IsUnavailableRootedPlace(path, ref cancellationCheck))
        {
            return null;
        }

        if (path == ".")
        {
            throw new ArgumentException("A single-dot custom place cannot be resolved by the Shell.", nameof(path));
        }

        if (IsExplicitRelativeComponent(path))
        {
            throw new ArgumentException("A custom place cannot begin with an explicit current or parent directory component.", nameof(path));
        }

        if (!Path.IsPathFullyQualified(path) && ClassifyNestedPath(path, '/') != NoNestedPlace)
        {
            throw new ArgumentException("A forward-slash relative custom place cannot be resolved by the Shell.", nameof(path));
        }

        if (_directoryExists is { } exists)
        {
            return exists(path) ? path : null;
        }

        return ResolveDirectoryAtCapture(path, ref cancellationCheck);
    }

    /// <summary>Checks rejected syntax and parent-dependent unavailable paths.</summary>
    /// <param name="path">The native-visible path.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>Whether a missing parent makes the place unavailable.</returns>
    private bool IsUnavailableRootedPlace(string path, ref Func<bool>? cancellationCheck)
    {
        if (FolderDialogNameSyntax.IsRejectedShellColonPlace(path, out var componentStart))
        {
            throw new ArgumentException("Value does not fall within the expected range.");
        }

        if (componentStart < 0)
        {
            return false;
        }

        if (!RootedDriveParentsExist(path, componentStart, ref cancellationCheck) || IsClosed())
        {
            return true;
        }

        throw new ArgumentException("Value does not fall within the expected range.");
    }

    /// <summary>Checks literal Unix parent prefixes before reporting a later Shell syntax error.</summary>
    /// <param name="path">The rooted-drive spelling.</param>
    /// <param name="componentStart">The beginning of the invalid component.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>Whether all preceding prefixes exist and the probe remains open.</returns>
    private bool RootedDriveParentsExist(string path, int componentStart, ref Func<bool>? cancellationCheck)
    {
        const int driveRootLength = 3;
        for (var index = driveRootLength; index < componentStart; index++)
        {
            if (path[index] != '\\')
            {
                continue;
            }

            if (IsClosed())
            {
                return false;
            }

            if (!RootedDriveParentExists(path, index, ref cancellationCheck) || IsClosed())
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Checks one literal parent while avoiding a temporary Unix prefix string.</summary>
    /// <param name="path">The validated rooted-drive spelling.</param>
    /// <param name="length">The length of the prefix to check.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>Whether the parent exists.</returns>
    private bool RootedDriveParentExists(string path, int length, ref Func<bool>? cancellationCheck)
    {
        if (_directoryExists is { } lookup)
        {
            return lookup(path[..length]);
        }

        if (OperatingSystem.IsWindows())
        {
            return ResolveDirectoryAtCapture(path[..length], ref cancellationCheck) is not null;
        }

        if (_fileDialog)
        {
            _currentDirectoryError?.Throw();
        }

        if (_currentDirectory is null)
        {
            return false;
        }

        try
        {
            var anchored = Path.Join(_currentDirectory.AsSpan(), path.AsSpan(0, length));
            return UnixFileSystemPath.ResolveDirectoryHintCancellable(anchored, GetCancellationCheck(ref cancellationCheck)) is not null;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return false;
        }
    }

    /// <summary>Checks cancellation between potentially blocking operations.</summary>
    /// <returns>Whether the dialog no longer needs a result.</returns>
    private bool IsClosed() => Volatile.Read(ref _closed);

    /// <summary>Reuses the worker-owned cancellation callback for known folders and filesystem lookups.</summary>
    /// <param name="cancellationCheck">The callback stored in the active read.</param>
    /// <returns>The callback that observes this probe's cancellation state.</returns>
    private Func<bool> GetCancellationCheck(ref Func<bool>? cancellationCheck) => cancellationCheck ??= IsClosed;

    /// <summary>Resolves observed Shell paths or falls back to the captured process directory.</summary>
    /// <param name="path">The resolved custom-place path.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>An absolute existing directory, or null when unavailable.</returns>
    private string? ResolveDirectoryAtCapture(string path, ref Func<bool>? cancellationCheck)
    {
        if (path.Length == 0 || Path.IsPathFullyQualified(path))
        {
            return ResolveDirectorySafely(path, null, ref cancellationCheck);
        }

        if (IsBareName(path))
        {
            return ResolveDesktopName(path, ref cancellationCheck);
        }

        var nested = ClassifyNestedPath(path, '\\');
        if (nested != NoNestedPlace)
        {
            return ResolveNestedPath(path, nested, ref cancellationCheck);
        }

        if (_fileDialog)
        {
            _currentDirectoryError?.Throw();
        }

        return _currentDirectory is null ? null : ResolveDirectorySafely(path, _currentDirectory, ref cancellationCheck);
    }

    /// <summary>Skips malformed filesystem paths without swallowing lookup or captured-directory failures.</summary>
    /// <param name="path">The supplied directory.</param>
    /// <param name="parent">An optional directory to anchor the path.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>The resolved directory, or null when the path is unusable.</returns>
    private string? ResolveDirectorySafely(string path, string? parent, ref Func<bool>? cancellationCheck)
    {
        try
        {
            return UnixFileSystemPath.ResolveDirectoryHintCancellable(parent is null ? path : Path.Combine(parent, path), GetCancellationCheck(ref cancellationCheck));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>Resolves a bare name beneath the configured desktop.</summary>
    /// <param name="path">The supplied bare name.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>The existing desktop directory, or null.</returns>
    private string? ResolveDesktopName(string path, ref Func<bool>? cancellationCheck)
    {
        var desktop = ResolvePlace(FileDialogCustomPlaces.Desktop.KnownFolder, null, ref cancellationCheck);
        return !IsClosed() && !string.IsNullOrEmpty(desktop) && Path.IsPathFullyQualified(desktop)
            ? ResolveDirectorySafely(path, desktop, ref cancellationCheck)
            : null;
    }

    /// <summary>Resolves a classified backslash path, or omits an unresolved form.</summary>
    /// <param name="path">The relative Shell path.</param>
    /// <param name="kind">The observed nested form.</param>
    /// <param name="cancellationCheck">The worker-owned cancellation callback, created on demand.</param>
    /// <returns>The usable desktop path, or null.</returns>
    private string? ResolveNestedPath(string path, int kind, ref Func<bool>? cancellationCheck) => kind == SkippedNestedPlace
        ? null
        : ResolveDesktopName((IsObservedTrailingPlace(path) ? path[..^1] : path).Replace('\\', Path.DirectorySeparatorChar), ref cancellationCheck);

    /// <summary>Selects file-dialog path semantics while retaining a deferred process-directory failure.</summary>
    /// <param name="CurrentDirectoryError">The earlier process-directory capture failure, if any.</param>
    internal sealed record FileDialogOptions(ExceptionDispatchInfo? CurrentDirectoryError = null);

    /// <summary>An immutable shortcut descriptor, without a reference to the dialog model.</summary>
    /// <param name="KnownFolder">The captured known-folder identifier.</param>
    /// <param name="Path">The captured literal path.</param>
    private sealed record Place(Guid KnownFolder, string? Path);
}
