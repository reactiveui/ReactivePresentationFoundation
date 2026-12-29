// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Enumeration;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Windows;
using RPF.Platform;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Owns a GTK 3 file chooser and its native resource lifetime.</summary>
internal sealed partial class GtkFileDialog : IDisposable
{
    /// <summary>The affirmative chooser response.</summary>
    private const int Accept = -3;

    /// <summary>The affirmative response owned by the composed folder dialog.</summary>
    private const int FolderAccept = 1;

    /// <summary>The response owned by the composed folder entry.</summary>
    private const int FolderEntryActivate = 2;

    /// <summary>The chooser cancellation response.</summary>
    private const int Cancel = -6;

    /// <summary>The affirmative confirmation response.</summary>
    private const int Yes = -8;

    /// <summary>The negative confirmation response.</summary>
    private const int No = -9;

    /// <summary>The acknowledgement response.</summary>
    private const int Okay = -5;

    /// <summary>The display-name flag passed to native custom filters.</summary>
    private const int DisplayNameFlag = 4;

    /// <summary>The GTK file chooser action for selecting folders.</summary>
    private const int SelectFolderAction = 2;

    /// <summary>The token count in one description/pattern pair.</summary>
    private const int FilterPairSize = 2;

    /// <summary>The pointer-sized offset of GtkFileFilterInfo.display_name.</summary>
    private const int DisplayNamePointerIndex = 3;

    /// <summary>Serializes initialization of the process-global GTK runtime.</summary>
#if NET9_0_OR_GREATER
    private static readonly Lock InitializationGate = new();
#else
    private static readonly object InitializationGate = new();
#endif

    /// <summary>Persists accepted locations for explicit clients.</summary>
    private static readonly DialogClientStateStore ClientDirectories = new();

    /// <summary>The GTK owner thread, once initialization succeeds.</summary>
    private static Thread? _gtkThread;

    /// <summary>The canonical dialog being presented.</summary>
    private readonly CommonItemDialog _model;

    /// <summary>The caller-owned session when GTK runs on the shared worker.</summary>
    private readonly GtkDialogSession? _session;

    /// <summary>Marshals managed model access back to the caller.</summary>
    private readonly GtkDialogCallerBridge? _callerBridge;

    /// <summary>The caller lifetime token for shared-worker cancellation.</summary>
    private readonly CancellationToken _callerCancellation;

    /// <summary>The captured parent identity for a shared-worker dialog.</summary>
    private readonly GtkDialogParentInfo _parentInfo;

    /// <summary>The client identity captured when the chooser is configured.</summary>
    private readonly Guid? _clientGuid;

    /// <summary>Persists accepted directories without accessing GTK from a worker.</summary>
    private readonly Action<Guid, string> _writeRememberedDirectory;

    /// <summary>The recent-history option captured when the chooser is configured.</summary>
    private readonly bool _addToRecent;

    /// <summary>The link-resolution option captured for this native chooser.</summary>
    private readonly bool _dereferenceLinks;

    /// <summary>Whether this chooser forces hidden entries to be shown.</summary>
    private readonly bool _forceHiddenItems;

    /// <summary>Keeps the hidden-visibility observer alive until the chooser is destroyed.</summary>
    private readonly HiddenVisibilityHandler _hiddenVisibilityHandler;

    /// <summary>Keeps the shared-preference notification handler alive until it is disconnected.</summary>
    private readonly HiddenPreferenceHandler _hiddenPreferenceHandler;

    /// <summary>The optional managed filesystem operation used to discover a folder root.</summary>
    private readonly Func<string, bool>? _rootExists;

    /// <summary>The optional shortcut resolver captured for deferred preparation.</summary>
    private readonly Func<Guid, string?, string?>? _resolveFolderCustomPlace;

    /// <summary>The optional shortcut existence check captured for deferred preparation.</summary>
    private readonly Func<string, bool>? _folderCustomPlaceExists;

    /// <summary>The filters retained by the native chooser.</summary>
    private readonly List<nint> _filters = [];

    /// <summary>Keeps managed filter callbacks alive until the chooser is destroyed.</summary>
    private readonly List<FilterHandler> _handlers = [];

    /// <summary>Keeps the close-request handler alive for the whole chooser lifetime.</summary>
    private readonly DeleteHandler _deleteHandler;

    /// <summary>Keeps folder activation connected until the chooser is destroyed.</summary>
    private readonly FileActivatedHandler _fileActivatedHandler;

    /// <summary>The exported Wayland owner retained while the chooser is alive.</summary>
    private readonly GtkDialogParent? _parent;

    /// <summary>The X11 owner retained while the chooser is alive.</summary>
    private readonly IX11DialogParentHost? _x11Parent;

    /// <summary>Tracks owner close across initialization and nested dialogs.</summary>
    private readonly GtkDialogOwnerLifetime _ownerLifetime;

    /// <summary>Whether hidden visibility changed while the chooser was mapped.</summary>
    private bool _hiddenVisibilityChanged;

    /// <summary>The shared preference observed when the chooser last changed visibility.</summary>
    private bool? _hiddenPreferenceAtChange;

    /// <summary>The count of shared-preference notifications observed on the GTK thread.</summary>
    private ulong _hiddenPreferenceVersion;

    /// <summary>The notification count when chooser visibility last changed.</summary>
    private ulong _hiddenPreferenceVersionAtChange;

    /// <summary>The most recent preference value observed by the settings subscription.</summary>
    private bool _hiddenObservedPreference;

    /// <summary>Whether RPF is restoring visibility before native unmapping.</summary>
    private bool _restoringHiddenVisibility;

    /// <summary>The owned settings object used for preference notifications.</summary>
    [SuppressMessage("Reliability", "SST2317", Justification = "The settings observer is disconnected and released on the GTK owner thread; finalizer-thread cleanup is unsafe.")]
    private nint _hiddenPreferenceSettings;

    /// <summary>The settings notification signal connection, or zero when unavailable.</summary>
    private nuint _hiddenPreferenceSignal;

    /// <summary>The last observed chooser visibility.</summary>
    private bool _observedHiddenVisibility;

    /// <summary>The independent folder-name entry used by folder dialogs.</summary>
    private GtkFolderNameEntry? _folderNameEntry;

    /// <summary>The optional folder navigation tree rooted at the requested path.</summary>
    private GtkFolderRootTree? _folderRootTree;

    /// <summary>The one-shot background check for the optional folder navigation tree.</summary>
    private GtkFolderRootProbe? _folderRootProbe;

    /// <summary>Whether root preparation has completed.</summary>
    private bool _folderRootReady;

    /// <summary>Whether root preparation is active on the owner thread.</summary>
    private bool _folderRootApplying;

    /// <summary>Whether the folder-name startup hint has been applied.</summary>
    private bool _folderInitialNameApplied;

    /// <summary>Whether the folder-name hint is being installed.</summary>
    private bool _folderInitialNameApplying;

    /// <summary>The independently bounded initial, remembered and default folder resolution.</summary>
    private GtkFolderInitialDirectoryProbe? _folderInitialDirectoryProbe;

    /// <summary>The resolved initial folder, captured before chooser presentation.</summary>
    private string _folderInitialDirectory = string.Empty;

    /// <summary>Whether startup resolution has completed without cancellation.</summary>
    private bool _folderInitialDirectoryReady;

    /// <summary>The shared startup failure retained across reentrant dispatcher waits.</summary>
    private ExceptionDispatchInfo? _folderInitialDirectoryError;

    /// <summary>Whether the startup folder has been applied to the native chooser.</summary>
    private bool _folderInitialDirectoryApplied;

    /// <summary>Whether the initial native folder setter is active during reentry.</summary>
    private bool _folderInitialDirectoryApplying;

    /// <summary>The independently bounded custom shortcut preflight.</summary>
    private GtkFolderCustomPlacesProbe? _folderCustomPlacesProbe;

    /// <summary>The working directory captured before startup dispatcher reentry.</summary>
    private string? _folderCustomPlaceDirectory;

    /// <summary>Whether the list has been observed for asynchronous shortcut additions.</summary>
    private bool _observingShortcuts;

    /// <summary>Whether native shortcut installation is active on the owner thread.</summary>
    private bool _folderCustomPlacesApplying;

    /// <summary>Whether every prepared shortcut has been installed.</summary>
    private bool _folderCustomPlacesApplied;

    /// <summary>The last validated folder selection.</summary>
    private string[]? _acceptedFolders;

    /// <summary>The owned native chooser, or zero after disposal.</summary>
    [SuppressMessage("Reliability", "SST2317", Justification = "The chooser is disposed on its GTK owner thread; finalizer-thread destruction is unsafe.")]
    private nint _dialog;

    /// <summary>The chooser widget, distinct from the folder dialog's response owner.</summary>
    private nint _chooser;

    /// <summary>Initializes a new instance of the <see cref="GtkFileDialog"/> class.</summary>
    /// <param name="model">The managed options.</param>
    internal GtkFileDialog(CommonItemDialog model)
        : this(model, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFileDialog"/> class on the shared GTK worker.</summary>
    /// <param name="model">The managed options.</param>
    /// <param name="session">The caller-owned session.</param>
    /// <param name="cancellationToken">The caller lifetime cancellation.</param>
    internal GtkFileDialog(CommonItemDialog model, GtkDialogSession session, CancellationToken cancellationToken)
        : this(model, new(null, null, null, null, null, null), (session, cancellationToken))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFileDialog"/> class with an injectable root check.</summary>
    /// <param name="model">The managed options.</param>
    /// <param name="rootExists">An optional filesystem operation for root discovery tests.</param>
    internal GtkFileDialog(CommonItemDialog model, Func<string, bool>? rootExists)
        : this(model, rootExists, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFileDialog"/> class with injectable folder startup operations.</summary>
    /// <param name="model">The managed options.</param>
    /// <param name="rootExists">An optional filesystem operation for root discovery tests.</param>
    /// <param name="initialDirectoryResolver">An optional folder startup resolver for tests.</param>
    /// <param name="readRememberedDirectory">An optional persistent-state reader for tests.</param>
    internal GtkFileDialog(
        CommonItemDialog model,
        Func<string, bool>? rootExists,
        Func<string, string?>? initialDirectoryResolver,
        Func<Guid, string?>? readRememberedDirectory)
        : this(model, rootExists, initialDirectoryResolver, readRememberedDirectory, null, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFileDialog"/> class with injectable folder startup and shortcut operations.</summary>
    /// <param name="model">The managed options.</param>
    /// <param name="rootExists">An optional filesystem operation for root discovery tests.</param>
    /// <param name="initialDirectoryResolver">An optional folder startup resolver for tests.</param>
    /// <param name="readRememberedDirectory">An optional persistent-state reader for tests.</param>
    /// <param name="resolveCustomPlace">An optional known-folder resolver for tests.</param>
    /// <param name="customPlaceExists">An optional custom shortcut filesystem check for tests.</param>
    internal GtkFileDialog(
        CommonItemDialog model,
        Func<string, bool>? rootExists,
        Func<string, string?>? initialDirectoryResolver,
        Func<Guid, string?>? readRememberedDirectory,
        Func<Guid, string?, string?>? resolveCustomPlace,
        Func<string, bool>? customPlaceExists)
        : this(model, rootExists, initialDirectoryResolver, readRememberedDirectory, resolveCustomPlace, customPlaceExists, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFileDialog"/> class with injectable folder persistence.</summary>
    /// <param name="model">The managed options.</param>
    /// <param name="rootExists">An optional filesystem operation for root discovery tests.</param>
    /// <param name="initialDirectoryResolver">An optional folder startup resolver for tests.</param>
    /// <param name="readRememberedDirectory">An optional persistent-state reader for tests.</param>
    /// <param name="resolveCustomPlace">An optional known-folder resolver for tests.</param>
    /// <param name="customPlaceExists">An optional custom shortcut filesystem check for tests.</param>
    /// <param name="writeRememberedDirectory">An optional persistent-state writer for tests.</param>
    internal GtkFileDialog(
        CommonItemDialog model,
        Func<string, bool>? rootExists,
        Func<string, string?>? initialDirectoryResolver,
        Func<Guid, string?>? readRememberedDirectory,
        Func<Guid, string?, string?>? resolveCustomPlace,
        Func<string, bool>? customPlaceExists,
        Action<Guid, string>? writeRememberedDirectory)
        : this(model, new(rootExists, initialDirectoryResolver, readRememberedDirectory, resolveCustomPlace, customPlaceExists, writeRememberedDirectory), null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GtkFileDialog"/> class with optional cross-dispatcher ownership.</summary>
    /// <param name="model">The managed dialog.</param>
    /// <param name="services">Optional operations used by focused tests.</param>
    /// <param name="context">The caller session and its cancellation, when shared.</param>
    private GtkFileDialog(
        CommonItemDialog model,
        GtkFileDialogServices services,
        (GtkDialogSession Session, CancellationToken Token)? context)
    {
        var session = context?.Session;
        var cancellationToken = context?.Token ?? CancellationToken.None;
        _model = model;
        _session = session;
        _callerCancellation = cancellationToken;
        _ownerLifetime = session is null ? new(model.DialogOwner) : new(null, cancellationToken);
        _callerBridge = session is null ? null : GtkDialogLoop.CreateCallerBridge(session.Caller, _ownerLifetime, session.CallerMailbox);
        _resolveFolderCustomPlace = services.ResolveCustomPlace;
        _folderCustomPlaceExists = services.CustomPlaceExists;
        _writeRememberedDirectory = services.WriteRememberedDirectory ?? (static (client, directory) => ClientDirectories.Write(client, directory));
        _hiddenVisibilityHandler = OnHiddenVisibilityChanged;
        _hiddenPreferenceHandler = OnHiddenPreferenceChanged;
        _rootExists = services.RootExists;
        _deleteHandler = OnDelete;
        _fileActivatedHandler = OnFolderFileActivated;
        try
        {
            if (_ownerLifetime.IsCancelled)
            {
                return;
            }

            (_clientGuid, _addToRecent, _dereferenceLinks, _forceHiddenItems) = ReadOnCaller(
                () => (model.ClientGuid, model.AddToRecent, model.DereferenceLinks, model.ShowHiddenItems));

            GtkRecentFolders.PrepareLaunchIdentity(_model, _addToRecent);

            InitializeGtk();
            if (_ownerLifetime.IsCancelled)
            {
                return;
            }

            var saving = ReadOnCaller(() => model is SaveFileDialog || (model is OpenFileDialog { CheckFileExists: false, Multiselect: false }));
            CreateChooser(model, saving);
            session?.SetPresentationClose(ClosePresentation);
            _ = NativeMethods.Connect(_dialog, "delete-event", Marshal.GetFunctionPointerForDelegate(_deleteHandler), 0, 0, 0);
            Configure(saving, services.InitialDirectoryResolver, services.ReadRememberedDirectory);
            ConnectHiddenVisibilityObserver();
            (_x11Parent, _parent, _parentInfo) = ResolveParent(session, model);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>The native filter callback.</summary>
    /// <param name="info">The native file information.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Whether the file matches.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int FilterHandler(nint info, nint data);

    /// <summary>Handles activation from the embedded file chooser.</summary>
    /// <param name="chooser">The emitting chooser.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void FileActivatedHandler(nint chooser, nint data);

    /// <summary>Handles a native close request.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="nativeEvent">The native delete event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Nonzero to defer destruction until disposal.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int DeleteHandler(nint dialog, nint nativeEvent, nint data);

    /// <summary>The hidden-visibility property notification signature.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="property">The changed property.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void HiddenVisibilityHandler(nint dialog, nint property, nint data);

    /// <summary>The shared settings change notification signature.</summary>
    /// <param name="settings">The emitting settings object.</param>
    /// <param name="key">The changed key.</param>
    /// <param name="data">The callback data.</param>
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void HiddenPreferenceHandler(nint settings, nint key, nint data);

    /// <summary>Gets whether the owner or the chooser has requested closure.</summary>
    internal bool IsCancelled => _ownerLifetime.IsCancelled;

    /// <summary>Gets the caller exchange for a shared-worker dialog.</summary>
    internal GtkDialogCallerBridge CallerBridge => _callerBridge ?? throw new InvalidOperationException("The chooser has no caller session.");

    /// <summary>Gets the selected one-based filter index.</summary>
    internal int FilterIndex => _filters.Count == 0 ? ReadOnCaller(() => ((FileDialog)_model).FilterIndex) : _filters.IndexOf(NativeMethods.GetFilter(_chooser)) + 1;

    /// <summary>Gets the selected local paths and releases the native list and strings.</summary>
    internal string[] FileNames
    {
        get
        {
            var result = _acceptedFolders is null ? GetSelectedNames() : new List<string>(_acceptedFolders);
            if (_acceptedFolders is null)
            {
                ResolveSelectedFolderLinks(result);
            }

            return [.. result];
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        ReleasePresentationClose();
        _ownerLifetime.Cancel();
        FinishFolderPreparation(ready: false);
        _folderInitialDirectoryProbe?.Dispose();
        _folderInitialDirectoryProbe = null;
        _fileInitialSelectionProbe?.Dispose();
        _fileInitialSelectionProbe = null;
        _folderCustomPlacesProbe?.Dispose();
        _folderCustomPlacesProbe = null;
        _folderRootProbe?.Dispose();
        _folderRootProbe = null;
        if (_dialog == 0)
        {
            DisconnectHiddenPreferenceObserver();
            _ownerLifetime.Dispose();
            return;
        }

        try
        {
            _folderNameEntry?.Disconnect(_chooser);
            _folderRootTree?.Dispose();
            RestoreHiddenPreference();
            NativeMethods.Destroy(_dialog);
            _dialog = 0;
            _chooser = 0;
            GC.KeepAlive(_handlers);
            GC.KeepAlive(_deleteHandler);
            GC.KeepAlive(_fileActivatedHandler);
            GC.KeepAlive(_hiddenVisibilityHandler);
        }
        finally
        {
            try
            {
                DisconnectHiddenPreferenceObserver();
            }
            finally
            {
                try
                {
                    if (_session is null)
                    {
                        _parent?.Dispose();
                    }
                }
                finally
                {
                    _ownerLifetime.Dispose();
                }
            }
        }
    }

    /// <summary>Shows or resumes the native chooser.</summary>
    /// <returns>Whether a selection was submitted.</returns>
    internal bool Show() => ShowCore(null);

    /// <summary>Shows the chooser with application acceptance inside connected response handling.</summary>
    /// <param name="acceptSelection">Validates a selection while response handling remains connected.</param>
    /// <returns>Whether a selection was submitted.</returns>
    internal bool ShowWithAcceptance(Func<string[], int, bool> acceptSelection) => ShowCore(acceptSelection);

    /// <summary>Shows a default-negative creation/replacement confirmation.</summary>
    /// <param name="message">The text to display.</param>
    /// <returns>Whether the user confirmed.</returns>
    internal bool Confirm(string message) => ShowMessage(message, true) == Yes;

    /// <summary>Shows a validation error without dismissing the chooser.</summary>
    /// <param name="message">The text to display.</param>
    internal void Message(string message) => _ = ShowMessage(message, false);

    /// <summary>Remembers a location only after the application accepts it.</summary>
    /// <param name="names">The accepted item paths.</param>
    /// <returns>Whether the accepted selection survived owner closure or shutdown.</returns>
    internal bool RememberAcceptedSelection(string[] names)
    {
        if (!CommitAcceptedDirectory(names))
        {
            return false;
        }

        if (_model is OpenFolderDialog && _addToRecent)
        {
            RestoreHiddenPreference();
            NativeMethods.Hide(_dialog);
            return GtkRecentFolders.AddAccepted(names, _ownerLifetime) && !IsCancelled;
        }

        return !IsCancelled;
    }

    /// <summary>Captures the process directory without failing unused absolute hints.</summary>
    /// <returns>The directory, or its deferred failure.</returns>
    private static (string Directory, ExceptionDispatchInfo? Error) CaptureCurrentDirectory()
    {
        try
        {
            return (Environment.CurrentDirectory, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecurityException)
        {
            return (string.Empty, ExceptionDispatchInfo.Capture(exception));
        }
    }

    /// <summary>Selects a host capability appropriate to the GTK display.</summary>
    /// <param name="owner">The managed owner.</param>
    /// <param name="dialog">The GTK chooser.</param>
    /// <param name="lifetime">The owner lifetime.</param>
    /// <returns>The selected X11 or Wayland parent.</returns>
    private static (IX11DialogParentHost? X11, GtkDialogParent? Wayland) CreateParent(Window? owner, nint dialog, GtkDialogOwnerLifetime lifetime)
    {
        var host = owner?.NativeHost;
        return host is IX11DialogParentHost x11 && (host is not IWaylandDialogParentHost || GtkX11Parent.IsX11Display(dialog))
            ? (x11, null)
            : (null, GtkDialogParent.TryCreateWithLifetime(owner, lifetime));
    }

    /// <summary>Checks the runtime dependency, display and GTK thread affinity.</summary>
    private static void InitializeGtk()
    {
        lock (InitializationGate)
        {
            if (_gtkThread is not null)
            {
                if (_gtkThread != Thread.CurrentThread)
                {
                    throw new InvalidOperationException("GTK file dialogs must share a UI thread.");
                }

                return;
            }

            try
            {
                if (NativeMethods.Initialize(0, 0) == 0)
                {
                    throw new InvalidOperationException("A graphical X11 or Wayland display is required to show a file dialog.");
                }
            }
            catch (DllNotFoundException exception)
            {
                throw new PlatformNotSupportedException("Linux file dialogs require the GTK 3 runtime (libgtk-3.so.0).", exception);
            }

            _gtkThread = Thread.CurrentThread;
        }
    }

    /// <summary>Shows or resumes the chooser with optional connected application acceptance.</summary>
    /// <param name="acceptSelection">Validates a selection while response handling remains connected.</param>
    /// <returns>Whether a selection was submitted.</returns>
    private bool ShowCore(Func<string[], int, bool>? acceptSelection)
    {
        _acceptedFolders = null;
        var ready = PrepareFolderChooserForShow();
        CheckCallbacks();
        if (!ready)
        {
            return false;
        }

        while (!IsCancelled && RunChooser(acceptSelection) == Accept && !IsCancelled)
        {
            if (_folderNameEntry is not null)
            {
                CheckCallbacks();
                if (IsCancelled)
                {
                    return false;
                }

                if (_acceptedFolders is null)
                {
                    Message(CommonDialogResources.GetString("GtkFolderInvalidSelection"));
                    continue;
                }

                return true;
            }

            return true;
        }

        return false;
    }

    /// <summary>Creates a chooser with folder responses owned entirely by RPF.</summary>
    /// <param name="model">The managed dialog.</param>
    /// <param name="saving">Whether the file dialog uses save behavior.</param>
    private void CreateChooser(CommonItemDialog model, bool saving)
    {
        var title = ReadOnCaller(() => model.Title);
        if (model is not OpenFolderDialog)
        {
            _dialog = NativeMethods.CreateFileDialog(title, 0, saving ? 1 : 0, 0);
            _chooser = _dialog;
            return;
        }

        _dialog = NativeMethods.CreateFolderDialog();
        _chooser = NativeMethods.CreateFolderChooser(SelectFolderAction);
        NativeMethods.SetWindowTitle(_dialog, title);
        NativeMethods.PackBox(NativeMethods.GetDialogContent(_dialog), _chooser, 1, 1, 0);
        _ = NativeMethods.Connect(_chooser, "file-activated", Marshal.GetFunctionPointerForDelegate(_fileActivatedHandler), 0, 0, 0);
    }

    /// <summary>Routes folder activation through RPF validation without GTK dialog side effects.</summary>
    /// <param name="chooser">The emitting chooser.</param>
    /// <param name="data">The callback data.</param>
    private void OnFolderFileActivated(nint chooser, nint data)
    {
        if (_dialog == 0 || chooser != _chooser || IsCancelled)
        {
            return;
        }

        NativeMethods.Respond(_dialog, FolderAccept);
    }

    /// <summary>Persists accepted history while keeping the dispatcher responsive.</summary>
    /// <param name="names">The accepted item paths.</param>
    /// <returns>Whether persistence completed before owner closure or shutdown.</returns>
    private bool CommitAcceptedDirectory(string[] names)
    {
        if (_clientGuid is not Guid client || names.Length == 0)
        {
            return !IsCancelled;
        }

        var directory = _model is OpenFolderDialog ? names[0] : Path.GetDirectoryName(names[0]);
        if (directory is null)
        {
            return !IsCancelled;
        }

        RestoreHiddenPreference();
        NativeMethods.Hide(_dialog);
        if (IsCancelled)
        {
            return false;
        }

        using var commit = new FolderDialogHistoryCommit(_writeRememberedDirectory, client, directory);
        return GtkDialogLoop.WaitUntil(
            () =>
            {
                CheckCallbacks();
                return commit.TryTake();
            },
            _ownerLifetime);
    }

    /// <summary>Prevents a forced chooser view from becoming GTK's saved preference.</summary>
    private void RestoreHiddenPreference()
    {
        if (!_forceHiddenItems || NativeMethods.IsMapped(_dialog) == 0 || !GtkHiddenPreference.TryRead(out var showHidden) ||
            !GtkHiddenPreference.ShouldRestore(
                _hiddenVisibilityChanged,
                _hiddenPreferenceAtChange,
                showHidden,
                _hiddenPreferenceSettings != 0 && _hiddenPreferenceVersion != _hiddenPreferenceVersionAtChange))
        {
            return;
        }

        _restoringHiddenVisibility = true;
        try
        {
            NativeMethods.ShowHidden(_chooser, showHidden ? 1 : 0);
        }
        finally
        {
            _restoringHiddenVisibility = false;
        }
    }

    /// <summary>Tracks chooser visibility changes after it becomes interactive.</summary>
    /// <param name="dialog">The chooser.</param>
    /// <param name="property">The changed property.</param>
    /// <param name="data">The callback data.</param>
    private void OnHiddenVisibilityChanged(nint dialog, nint property, nint data)
    {
        var visible = NativeMethods.GetShowHidden(dialog) != 0;
        if (!_restoringHiddenVisibility && NativeMethods.IsMapped(dialog) != 0 && visible != _observedHiddenVisibility)
        {
            _hiddenVisibilityChanged = true;
            if (_hiddenPreferenceSettings != 0)
            {
                _hiddenObservedPreference = GtkHiddenPreference.ReadObservedPreference(_hiddenPreferenceSettings);
                _hiddenPreferenceAtChange = _hiddenObservedPreference;
            }
            else
            {
                _hiddenPreferenceAtChange = GtkHiddenPreference.TryRead(out var preference) ? preference : null;
            }

            _hiddenPreferenceVersionAtChange = _hiddenPreferenceVersion;
        }

        _observedHiddenVisibility = visible;
    }

    /// <summary>Records a shared preference change observed after connection.</summary>
    /// <param name="settings">The emitting settings object.</param>
    /// <param name="key">The changed key.</param>
    /// <param name="data">The callback data.</param>
    private void OnHiddenPreferenceChanged(nint settings, nint key, nint data)
    {
        if (settings != _hiddenPreferenceSettings)
        {
            return;
        }

        var current = GtkHiddenPreference.ReadObservedPreference(settings);
        if (current == _hiddenObservedPreference)
        {
            return;
        }

        _hiddenObservedPreference = current;
        _hiddenPreferenceVersion = unchecked(_hiddenPreferenceVersion + 1);
    }

    /// <summary>Disconnects the shared preference observer on the GTK thread.</summary>
    private void DisconnectHiddenPreferenceObserver()
    {
        var settings = _hiddenPreferenceSettings;
        var signal = _hiddenPreferenceSignal;
        _hiddenPreferenceSettings = 0;
        _hiddenPreferenceSignal = 0;
        if (settings == 0)
        {
            return;
        }

        try
        {
            if (signal != 0)
            {
                NativeMethods.Disconnect(settings, signal);
            }
        }
        finally
        {
            GtkHiddenPreference.ReleaseSettings(settings);
            GC.KeepAlive(_hiddenPreferenceHandler);
        }
    }

    /// <summary>Observes visibility changes until the chooser destroys its own signal handlers.</summary>
    private void ConnectHiddenVisibilityObserver()
    {
        if (!_forceHiddenItems)
        {
            return;
        }

        _observedHiddenVisibility = NativeMethods.GetShowHidden(_chooser) != 0;
        _ = NativeMethods.Connect(_chooser, "notify::show-hidden", Marshal.GetFunctionPointerForDelegate(_hiddenVisibilityHandler), 0, 0, 0);
        ConnectHiddenPreferenceObserver();
    }

    /// <summary>Subscribes to observable preference transitions on GTK's event context.</summary>
    private void ConnectHiddenPreferenceObserver()
    {
        _hiddenPreferenceSettings = GtkHiddenPreference.CreateObservableSettings();
        if (_hiddenPreferenceSettings == 0)
        {
            return;
        }

        _hiddenPreferenceSignal = NativeMethods.Connect(_hiddenPreferenceSettings, "changed::show-hidden", Marshal.GetFunctionPointerForDelegate(_hiddenPreferenceHandler), 0, 0, 0);
        if (_hiddenPreferenceSignal == 0)
        {
            DisconnectHiddenPreferenceObserver();
            return;
        }

        _hiddenObservedPreference = GtkHiddenPreference.ReadObservedPreference(_hiddenPreferenceSettings);
    }

    /// <summary>Applies the prepared initial folder before the chooser is presented.</summary>
    /// <returns>Whether the chooser remains available.</returns>
    private bool ApplyInitialFolder()
    {
        if (_model is not OpenFolderDialog || _folderInitialDirectoryApplied)
        {
            return !IsCancelled && _dialog != 0 && !_folderInitialDirectoryApplying;
        }

        var directory = ChooseFolderDirectory();
        if (IsCancelled || _dialog == 0)
        {
            return false;
        }

        if (_folderInitialDirectoryApplied)
        {
            return !_folderInitialDirectoryApplying;
        }

        _folderInitialDirectoryApplied = true;
        if (directory.Length == 0)
        {
            return true;
        }

        _folderInitialDirectoryApplying = true;
        try
        {
            _folderNameEntry!.RequestInitialFolder(directory);
            return !IsCancelled && _dialog != 0;
        }
        finally
        {
            _folderInitialDirectoryApplying = false;
        }
    }

    /// <summary>Records a native close without letting GTK destroy the still-owned chooser.</summary>
    /// <param name="dialog">The emitting chooser.</param>
    /// <param name="nativeEvent">The native delete event.</param>
    /// <param name="data">The callback data.</param>
    /// <returns>Nonzero to stop the default destruction.</returns>
    private int OnDelete(nint dialog, nint nativeEvent, nint data)
    {
        _ownerLifetime.Cancel();
        return 1;
    }

    /// <summary>Reimports the owner before showing or resuming the chooser.</summary>
    /// <param name="acceptSelection">Validates a selection while response handling remains connected.</param>
    /// <returns>The native response.</returns>
    private int RunChooser(Func<string[], int, bool>? acceptSelection)
    {
        if (IsCancelled)
        {
            return Cancel;
        }

        if (!PrepareDialogParentForRun())
        {
            return Cancel;
        }

        using var acceptance = _folderNameEntry is null ? null : new GtkFolderAcceptanceSession(_chooser, _folderNameEntry, GetSelectedNames, _dereferenceLinks);
        var callbacks = CreateAcceptanceCallbacks(acceptance, acceptSelection);
        var response = GtkDialogLoop.Run(
            _dialog,
            CheckCallbacks,
            _ownerLifetime,
            PumpRootProbe,
            acceptance is null ? null : acceptance.FilterResponse,
            acceptance is null ? null : acceptance.CompleteResponse,
            callbacks);
        _acceptedFolders = acceptance?.AcceptedSelection;
        return response is FolderAccept or FolderEntryActivate && _folderNameEntry is not null ? Accept : response;
    }

    /// <summary>Connects application acceptance to the lifetime of a deferred native response.</summary>
    /// <param name="acceptance">The folder validation, if any.</param>
    /// <param name="acceptSelection">The optional application acceptance transaction.</param>
    /// <returns>The grouped callbacks, or null for a native-only invocation.</returns>
    private GtkDialogAcceptance? CreateAcceptanceCallbacks(GtkFolderAcceptanceSession? acceptance, Func<string[], int, bool>? acceptSelection) =>
        acceptSelection is null ? null : new GtkDialogAcceptance(
            value => AcceptResponse(value, acceptance, acceptSelection),
            acceptance is null ? null : acceptance.IsResponsePending);

    /// <summary>Publishes a validated native selection while keeping response handling connected.</summary>
    /// <param name="value">The native response.</param>
    /// <param name="acceptance">The deferred folder validation, if any.</param>
    /// <param name="acceptSelection">The application acceptance transaction.</param>
    /// <returns>Whether the native modal invocation may complete.</returns>
    private bool AcceptResponse(int value, GtkFolderAcceptanceSession? acceptance, Func<string[], int, bool> acceptSelection)
    {
        if (value is not (Accept or FolderAccept or FolderEntryActivate))
        {
            return true;
        }

        _acceptedFolders = acceptance?.AcceptedSelection;
        if (acceptance is not null && _acceptedFolders is null)
        {
            Message(CommonDialogResources.GetString("GtkFolderInvalidSelection"));
            return false;
        }

        var names = FileNames;
        var filterIndex = _model is FileDialog ? FilterIndex : 0;
        return !IsCancelled && acceptSelection(names, filterIndex);
    }

    /// <summary>Attaches a discovered root on the active chooser's GTK owner thread.</summary>
    private void PumpRootProbe()
    {
        if (_dialog == 0 || IsCancelled || _folderRootProbe is null)
        {
            return;
        }

        if (_gtkThread != Thread.CurrentThread)
        {
            throw new InvalidOperationException("The GTK folder tree must be attached on its owner thread.");
        }

        if (!_folderRootProbe.TryTake(out var root))
        {
            return;
        }

        _folderRootProbe.Dispose();
        _folderRootProbe = null;
        if (root is null)
        {
            return;
        }

        var tree = new GtkFolderRootTree(_chooser, root, NativeMethods.GetShowHidden(_chooser) != 0);
        try
        {
            if (_folderNameEntry is { } entry)
            {
                tree.NavigationRequested = entry.BeginTreeNavigation;
                entry.TreeNavigationRetired = tree.RestoreCurrentFolderSelection;
                entry.AttachRootTree(tree.Widget);
            }
            else
            {
                NativeMethods.SetExtraWidget(_chooser, tree.Widget);
            }

            _folderRootTree = tree;
        }
        catch
        {
            if (_folderNameEntry is { } entry)
            {
                entry.TreeNavigationRetired = null;
            }

            tree.Dispose();
            throw;
        }
    }

    /// <summary>Rethrows failures captured by GTK callbacks on the managed event pump.</summary>
    private void CheckCallbacks()
    {
        _startupKeyboardError?.Throw();
        _folderNameEntry?.ThrowIfFailed();
        _folderRootTree?.ThrowIfFailed();
    }

    /// <summary>Reads and releases the native selected path list.</summary>
    /// <returns>The selected local paths.</returns>
    private List<string> GetSelectedNames()
    {
        var result = new List<string>();
        var list = NativeMethods.GetFileNames(_chooser);
        try
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                result.Add(GtkFileSystemPath.Decode(Marshal.ReadIntPtr(node)));
            }
        }
        finally
        {
            for (var node = list; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
            {
                NativeMethods.Free(Marshal.ReadIntPtr(node));
            }

            NativeMethods.FreeList(list);
        }

        return result;
    }

    /// <summary>Resolves selected directory links before publishing folder results.</summary>
    /// <param name="names">The native selected paths.</param>
    private void ResolveSelectedFolderLinks(List<string> names)
    {
        if (_model is not OpenFolderDialog || !_dereferenceLinks)
        {
            return;
        }

        for (var index = 0; index < names.Count; index++)
        {
            var name = names[index];
            if (Directory.Exists(name))
            {
                names[index] = UnixFileSystemPath.ResolveDirectoryLink(name);
            }
        }
    }

    /// <summary>Applies common native options and initial selection.</summary>
    /// <param name="saving">Whether the chooser accepts a new file name.</param>
    /// <param name="initialDirectoryResolver">An optional folder startup resolver.</param>
    /// <param name="readRememberedDirectory">An optional persistent-state reader.</param>
    private void Configure(
        bool saving,
        Func<string, string?>? initialDirectoryResolver,
        Func<Guid, string?>? readRememberedDirectory)
    {
        _ = NativeMethods.AddButton(_dialog, CommonDialogResources.GetString("GtkDialogCancel"), Cancel);
        var acceptLabel = _model switch
        {
            SaveFileDialog => CommonDialogResources.GetString("GtkDialogSave"),
            OpenFolderDialog => CommonDialogResources.GetString("GtkDialogSelect"),
            _ => CommonDialogResources.GetString("GtkDialogOpen"),
        };
        var acceptResponse = _model is OpenFolderDialog ? FolderAccept : Accept;
        _ = NativeMethods.AddButton(_dialog, acceptLabel, acceptResponse);
        NativeMethods.DefaultResponse(_dialog, acceptResponse);
        NativeMethods.Modal(_dialog, 1);
        NativeMethods.LocalOnly(_chooser, 1);
        var (multiple, showHidden) = ReadOnCaller(() =>
            (_model is OpenFileDialog { Multiselect: true } or OpenFolderDialog { Multiselect: true }, _model.ShowHiddenItems));
        NativeMethods.Multiple(_chooser, multiple ? 1 : 0);
        if (showHidden)
        {
            NativeMethods.ShowHidden(_chooser, 1);
        }

        if (_model is OpenFolderDialog folderDialog)
        {
            ConfigureFolderName(folderDialog, initialDirectoryResolver, readRememberedDirectory);
        }

        if (_model is not FileDialog fileDialog)
        {
            return;
        }

        ConfigureFilters(fileDialog);
        BeginFileSelection(fileDialog, saving, initialDirectoryResolver, readRememberedDirectory);
    }

    /// <summary>Builds the folder-name entry and optional navigation tree.</summary>
    /// <param name="dialog">The managed folder dialog.</param>
    /// <param name="initialDirectoryResolver">An optional folder startup resolver.</param>
    /// <param name="readRememberedDirectory">An optional persistent-state reader.</param>
    private void ConfigureFolderName(OpenFolderDialog dialog, Func<string, string?>? initialDirectoryResolver, Func<Guid, string?>? readRememberedDirectory)
    {
        var (folderName, initialDirectory, defaultDirectory, multiselect) = ReadOnCaller(() =>
            (dialog.FolderName, dialog.InitialDirectory, dialog.DefaultDirectory, dialog.Multiselect));
        var name = FolderDialogNameSyntax.InitialName(folderName);
        try
        {
            GtkFileSystemPath.Validate(name);
        }
        catch (IOException)
        {
            // Do not pass malformed UTF-16 to GTK; validation is delivered after root preparation.
            name = string.Empty;
        }

        var (currentDirectory, currentDirectoryError) = CaptureCurrentDirectory();
        _folderCustomPlaceDirectory = currentDirectoryError is null ? currentDirectory : null;
        Func<Guid, Func<bool>, string?> readHistory = readRememberedDirectory is null
            ? static (client, cancelled) => ClientDirectories.Read(client, cancelled)
            : (client, _) => readRememberedDirectory(client);
        _folderInitialDirectoryProbe = GtkFolderInitialDirectoryProbe.CreateWithCancellation(
            initialDirectory,
            defaultDirectory,
            _clientGuid,
            currentDirectory,
            initialDirectoryResolver,
            readHistory,
            currentDirectoryError);
        _folderNameEntry = new(_chooser, _dialog, name, multiselect);
    }

    /// <summary>Selects an existing initial, remembered or default folder hint.</summary>
    /// <returns>The resolved folder, or an empty string when no hint is usable.</returns>
    private string ChooseFolderDirectory()
    {
        if (IsCancelled)
        {
            return _folderInitialDirectory;
        }

        if (_folderInitialDirectoryReady)
        {
            _folderInitialDirectoryError?.Throw();
            return _folderInitialDirectory;
        }

        var probe = _folderInitialDirectoryProbe;
        if (probe is null)
        {
            return string.Empty;
        }

        try
        {
            if (!TryCompleteFolderInitialDirectory(probe))
            {
                EnsureFolderPreparationVisible();
                if (!GtkDialogLoop.WaitUntil(() => TryCompleteFolderInitialDirectory(probe), _ownerLifetime))
                {
                    _ownerLifetime.Cancel();
                }
            }

            _folderInitialDirectoryError?.Throw();
            return _folderInitialDirectory;
        }
        finally
        {
            probe.Dispose();
            _folderInitialDirectoryProbe = null;
        }
    }

    /// <summary>Publishes completion once for every reentrant wait on this chooser.</summary>
    /// <param name="probe">The startup operation shared by active dispatcher frames.</param>
    /// <returns>Whether the shared result or failure is available.</returns>
    private bool TryCompleteFolderInitialDirectory(GtkFolderInitialDirectoryProbe probe)
    {
        if (_folderInitialDirectoryReady)
        {
            return true;
        }

        try
        {
            if (!probe.TryTake(out var directory))
            {
                return false;
            }

            _folderInitialDirectory = directory;
        }
        catch (Exception exception)
        {
            _folderInitialDirectoryError = ExceptionDispatchInfo.Capture(exception);
        }

        _folderInitialDirectoryReady = true;
        return true;
    }

    /// <summary>Prepares the folder and shortcuts before presentation.</summary>
    /// <returns>Whether presentation may proceed.</returns>
    private bool PrepareFolderChooser() =>
        FolderStartupAvailable() && ApplyInitialFolder() &&
        FolderStartupAvailable() && ApplyInitialFileSelection() &&
        PrepareRemainingStartup();

    /// <summary>Completes root, folder-name and shortcut startup.</summary>
    /// <returns>Whether presentation may proceed.</returns>
    private bool PrepareRemainingStartup() =>
        FolderStartupAvailable() && ApplyFolderRoot() &&
        FolderStartupAvailable() && ApplyFolderInitialName() &&
        FolderStartupAvailable() && ApplyFolderCustomPlaces();

    /// <summary>Stops folder startup when its dispatcher is shutting down.</summary>
    /// <returns>Whether folder preparation can continue.</returns>
    private bool FolderStartupAvailable() => !FolderPlacesClosed();

    /// <summary>Validates and applies the name after the root and before custom places.</summary>
    /// <returns>Whether startup can proceed.</returns>
    private bool ApplyFolderInitialName()
    {
        if (_model is not OpenFolderDialog folder || _folderInitialNameApplied)
        {
            return !IsCancelled && _dialog != 0 && !_folderInitialNameApplying;
        }

        var name = FolderDialogNameSyntax.InitialName(ReadOnCaller(() => folder.FolderName));
        GtkFileSystemPath.Validate(name);
        _folderInitialNameApplied = true;
        _folderInitialNameApplying = true;
        try
        {
            _folderNameEntry!.ApplyInitialName(name);
            return !IsCancelled && _dialog != 0;
        }
        finally
        {
            _folderInitialNameApplying = false;
        }
    }

    /// <summary>Prepares the root after initial hints and before custom shortcuts.</summary>
    /// <returns>Whether the chooser can continue startup.</returns>
    private bool ApplyFolderRoot()
    {
        if (_folderRootReady)
        {
            return !FolderRootUnavailable();
        }

        if (FolderRootUnavailable())
        {
            return false;
        }

        _folderRootApplying = true;
        try
        {
            _folderRootProbe = new(ReadOnCaller(() => _model.RootDirectory), _rootExists, useCapturedDirectory: _model is OpenFolderDialog, capturedDirectory: _folderCustomPlaceDirectory);
            WaitForFolderRoot();
            return _folderRootReady && !IsCancelled && _dialog != 0;
        }
        finally
        {
            _folderRootProbe?.Dispose();
            _folderRootProbe = null;
            _folderRootApplying = false;
        }
    }

    /// <summary>Checks whether root preparation is unavailable or reentrant.</summary>
    /// <returns>Whether startup cannot enter the root stage.</returns>
    private bool FolderRootUnavailable() => IsCancelled || _dialog == 0 || _folderRootApplying;

    /// <summary>Waits for a root while keeping the chooser cancellable.</summary>
    private void WaitForFolderRoot()
    {
        if (TryCompleteFolderRoot())
        {
            return;
        }

        EnsureFolderPreparationVisible();
        if (GtkDialogLoop.WaitUntil(TryCompleteFolderRoot, _ownerLifetime))
        {
            return;
        }

        _ownerLifetime.Cancel();
    }

    /// <summary>Consumes the root result and attaches its tree on the GTK thread.</summary>
    /// <returns>Whether root preparation has completed.</returns>
    private bool TryCompleteFolderRoot()
    {
        PumpRootProbe();
        _folderRootReady = _folderRootProbe is null;
        return _folderRootReady;
    }

    /// <summary>Checks whether shortcut preparation cannot continue.</summary>
    /// <returns>Whether presentation is unavailable or reentrant.</returns>
    private bool FolderCustomPlacesUnavailable() => FolderPlacesClosed() || _folderCustomPlacesApplying;

    /// <summary>Checks whether the chooser has closed or its dispatcher is shutting down.</summary>
    /// <returns>Whether shortcut work must stop.</returns>
    private bool FolderPlacesClosed() => IsCancelled || _dialog == 0 || PresentationRuntime.IsDispatcherStopping;

    /// <summary>Waits for custom shortcut preflight before owner-thread GTK installation.</summary>
    /// <returns>Whether every shortcut is installed and the chooser remains available.</returns>
    private bool ApplyFolderCustomPlaces()
    {
        if (_folderCustomPlacesApplied)
        {
            return !FolderCustomPlacesUnavailable();
        }

        // A GTK callback cannot wait for its own pending AddShortcut call to return.
        // Deferring that nested presentation also keeps an incomplete list hidden.
        if (FolderCustomPlacesUnavailable())
        {
            return false;
        }

        if (_gtkThread != Thread.CurrentThread)
        {
            throw new InvalidOperationException("GTK folder shortcuts must be installed on their owner thread.");
        }

        _folderCustomPlacesApplying = true;
        try
        {
            return PrepareFolderPlaces() && RestoreFileHintsAfterPlaces();
        }
        finally
        {
            _folderCustomPlacesApplying = false;
        }
    }

    /// <summary>Resolves and installs one shortcut before the enumerator advances.</summary>
    /// <param name="place">The caller-provided descriptor.</param>
    /// <returns>Whether the chooser remains available.</returns>
    private bool PrepareFolderPlace(FileDialogCustomPlace place)
    {
        if (FolderPlacesClosed())
        {
            return false;
        }

        using var probe = new GtkFolderCustomPlacesProbe(
            [place],
            _resolveFolderCustomPlace,
            _folderCustomPlaceExists,
            useCapturedDirectory: true,
            capturedDirectory: _folderCustomPlaceDirectory,
            canContinue: () => !FolderPlacesClosed(),
            fileDialog: _model is FileDialog ? new(_fileCustomPlaceDirectoryError) : null);
        _folderCustomPlacesProbe = probe;
        try
        {
            string[] paths = [];
            if (!probe.TryTake(out paths))
            {
                _fileCustomPlacesWaited = _model is FileDialog;
                EnsureFolderPreparationVisible();
                if (!GtkDialogLoop.WaitUntil(() => probe.TryTake(out paths), _ownerLifetime))
                {
                    _ownerLifetime.Cancel();
                    return false;
                }
            }

            return InstallFolderPlace(paths);
        }
        finally
        {
            _folderCustomPlacesProbe = null;
        }
    }

    /// <summary>Installs a resolved shortcut on its GTK owner thread.</summary>
    /// <param name="paths">The zero or one resolved shortcut.</param>
    /// <returns>Whether the chooser remains available.</returns>
    private bool InstallFolderPlace(string[] paths)
    {
        foreach (var path in paths)
        {
            if (FolderPlacesClosed())
            {
                return false;
            }

            if (!_observingShortcuts)
            {
                GtkShortcutOrder.Attach(_chooser);
                _observingShortcuts = true;
            }

            GtkShortcutInstaller.Install(_chooser, path, NativeMethods.AddShortcut, NativeMethods.FreeError);
        }

        return !FolderPlacesClosed();
    }

    /// <summary>Creates native filter choices with case-insensitive WPF-style glob matching.</summary>
    /// <param name="model">The file-specific filter options.</param>
    private void ConfigureFilters(FileDialog model)
    {
        var tokens = ReadOnCaller(() => model.Filter).Split('|');
        for (var index = 0; index + 1 < tokens.Length; index += FilterPairSize)
        {
            var filter = NativeMethods.CreateFilter();
            NativeMethods.FilterName(filter, tokens[index]);
            var patterns = tokens[index + 1].Split(';');
            FilterHandler handler = (info, _) =>
            {
                var name = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(info, IntPtr.Size * DisplayNamePointerIndex))!;
                foreach (var pattern in patterns)
                {
                    if (FileSystemName.MatchesSimpleExpression(pattern == "*.*" ? "*" : pattern, name))
                    {
                        return 1;
                    }
                }

                return 0;
            };
            _handlers.Add(handler);
            NativeMethods.FilterCustom(filter, DisplayNameFlag, Marshal.GetFunctionPointerForDelegate(handler), 0, 0);
            NativeMethods.AddFilter(_chooser, filter);
            _filters.Add(filter);
        }

        if (_filters.Count != 0)
        {
            var index = Math.Clamp(ReadOnCaller(() => model.FilterIndex) - 1L, 0, _filters.Count - 1);
            NativeMethods.SetFilter(_chooser, _filters[(int)index]);
        }
    }

    /// <summary>Runs a child message dialog and releases it even when dispatcher work fails.</summary>
    /// <param name="message">The literal message, never used as a printf format.</param>
    /// <param name="confirmation">Whether the message asks for a yes/no decision.</param>
    /// <returns>The selected native response.</returns>
    private int ShowMessage(string message, bool confirmation)
    {
        if (IsCancelled)
        {
            return Cancel;
        }

        var dialog = NativeMethods.CreateMessage(_dialog, 1, 1, 0, "%s", message);
        try
        {
            if (confirmation)
            {
                _ = NativeMethods.AddButton(dialog, CommonDialogResources.GetString("GtkDialogNo"), No);
                _ = NativeMethods.AddButton(dialog, CommonDialogResources.GetString("GtkDialogYes"), Yes);
                NativeMethods.DefaultResponse(dialog, No);
            }
            else
            {
                _ = NativeMethods.AddButton(dialog, CommonDialogResources.GetString("GtkDialogOkay"), Okay);
            }

            var response = GtkDialogLoop.Run(dialog, lifetime: _ownerLifetime);
            return IsCancelled ? Cancel : response;
        }
        finally
        {
            NativeMethods.Destroy(dialog);
        }
    }
}
