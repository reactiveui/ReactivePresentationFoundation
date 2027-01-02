// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace Microsoft.Win32;

#nullable disable annotations
/// <summary>Provides the shared open/save file-dialog contract.</summary>
[SuppressMessage("Design", "SST1496", Justification = "WPF declares FileDialog abstract with assembly-restricted construction.")]
public abstract partial class FileDialog : CommonItemDialog
{
    /// <summary>The number of tokens in a filter description/pattern pair.</summary>
    private const int FilterPairSize = 2;

    /// <summary>Retains the distinction between an absent and an explicitly empty extension.</summary>
    private string _defaultExtension;

    /// <summary>Initializes a new instance of the <see cref="FileDialog"/> class.</summary>
    private protected FileDialog() => Initialize();

    /// <summary>Occurs when a valid selection is about to be accepted.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF requires the canonical CancelEventHandler event delegate.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF requires the canonical CancelEventHandler event delegate.")]
    public event CancelEventHandler FileOk;

    /// <summary>Gets the selected file name without its directory.</summary>
    public string SafeFileName => Path.GetFileName(FileName) ?? string.Empty;

    /// <summary>Gets a defensive copy of the selected names without their directories.</summary>
    public string[] SafeFileNames => Array.ConvertAll(FileNames, static name => Path.GetFileName(name) ?? string.Empty);

    /// <summary>Gets or sets the first selected file name.</summary>
    public string FileName
    {
        get => Items is { Length: > 0 } ? Items[0] : string.Empty;
        set => Items = value is null ? null : [value];
    }

    /// <summary>Gets a defensive copy of all selected file names.</summary>
    public string[] FileNames => Items is null ? [] : (string[])Items.Clone();

    /// <summary>Gets or sets whether an omitted extension is appended.</summary>
    public bool AddExtension { get; set; }

    /// <summary>Gets or sets whether selected files must exist.</summary>
    public bool CheckFileExists { get; set; }

    /// <summary>Gets or sets whether selected parent directories must exist.</summary>
    public bool CheckPathExists { get; set; } = true;

    /// <summary>Gets or sets the preferred extension, with one leading period removed.</summary>
    public string DefaultExt
    {
        get => _defaultExtension ?? string.Empty;
        set
        {
            _defaultExtension = string.IsNullOrEmpty(value) ? null : value;
            if (value?.StartsWith('.') != true)
            {
                return;
            }

            _defaultExtension = value[1..];
        }
    }

    /// <summary>Gets or sets description/pattern pairs separated by vertical bars.</summary>
    public string Filter
    {
        get => field ?? string.Empty;
        set
        {
            if (!string.IsNullOrEmpty(value) && value.AsSpan().Count('|') % FilterPairSize == 0)
            {
                throw new ArgumentException(CommonDialogResources.GetString("FileDialogInvalidFilter"));
            }

            field = value;
        }
    }

    /// <summary>Gets or sets the one-based selected filter index.</summary>
    public int FilterIndex { get; set; }

    /// <summary>Gets or sets whether directory changes should be restored.</summary>
    public bool RestoreDirectory { get; set; }

    /// <inheritdoc/>
    public override void Reset()
    {
        base.Reset();
        Initialize();
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST2220", Justification = "The explicit base call preserves inherited WPF formatting without recursive interpolation.")]
    public override string ToString() => $"{base.ToString()}, FileName: {FileName}";

    /// <summary>Applies dialog-specific validation after common checks.</summary>
    /// <param name="name">The selected path.</param>
    /// <param name="confirm">The confirmation presenter.</param>
    /// <param name="message">The validation-error presenter.</param>
    /// <returns>Whether the concrete dialog accepts the path.</returns>
    internal virtual bool ValidateSelectedPath(string name, Func<string, bool> confirm, Action<string> message) => true;

    /// <summary>Completes an accepted result after any reentrant persistence wait.</summary>
    /// <param name="commit">The accepted-history operation.</param>
    /// <returns>Whether the accepted result completed.</returns>
    internal bool CompleteAcceptedSelection(Func<bool> commit)
    {
        var acceptedItems = Items;
        var acceptedFilterIndex = FilterIndex;
        if (!commit())
        {
            return false;
        }

        Items = acceptedItems;
        FilterIndex = acceptedFilterIndex;
        return true;
    }

    /// <inheritdoc/>
    protected override void OnItemOk(CancelEventArgs e) => FileOk?.Invoke(this, e);

    /// <inheritdoc/>
    private protected override bool RunNativeDialog(IntPtr hwndOwner)
    {
        if (OperatingSystem.IsWindows())
        {
            return WindowsFolderDialog.Show(this, hwndOwner);
        }

        if (OperatingSystem.IsMacOS())
        {
            var service = RPF.Presentation.PresentationRuntime.FileDialogService
                ?? throw new InvalidOperationException("Register a file-dialog service before showing a file dialog on macOS.");
            using var owner = DialogOwner is null ? null : new FolderDialogOwnerCancellation(DialogOwner);
            var token = owner?.Token ?? CancellationToken.None;
            return !token.IsCancellationRequested && service.Show(this, DialogOwner, AcceptPlatformSelection, token) && !token.IsCancellationRequested;
        }

        using var session = new GtkDialogSession(this);
        return session.Run(token => ShowGtk(session, token));
    }

    /// <summary>Runs the GTK chooser while validation and callbacks remain on the caller dispatcher.</summary>
    /// <param name="session">The caller-owned session.</param>
    /// <param name="cancellationToken">The caller lifetime cancellation.</param>
    /// <returns>Whether a file selection was accepted.</returns>
    private bool ShowGtk(GtkDialogSession session, CancellationToken cancellationToken)
    {
        try
        {
            using var dialog = new GtkFileDialog(this, session, cancellationToken);
            string[] acceptedNames = null;
            if (!dialog.ShowWithAcceptance(AcceptSelection) || dialog.IsCancelled || acceptedNames is null)
            {
                return false;
            }

            return dialog.CallerBridge.TryInvoke(
                () => CompleteAcceptedSelection(() => session.InvokeWorker(() => dialog.RememberAcceptedSelection(acceptedNames))),
                out var result) && result;

            bool AcceptSelection(string[] names, int filterIndex)
            {
                if (!dialog.CallerBridge.TryInvoke(
                    () => AcceptGtkSelection(session, dialog, names, filterIndex),
                    out var accepted) || !accepted)
                {
                    return false;
                }

                acceptedNames ??= names;
                return true;
            }
        }
        catch (OperationCanceledException exception) when (session.IsCancellation(exception, cancellationToken))
        {
            return false;
        }
    }

    /// <summary>Applies native callback failure semantics without consuming GTK worker failures.</summary>
    /// <param name="session">The caller-owned native session.</param>
    /// <param name="dialog">The worker-owned chooser.</param>
    /// <param name="names">The tentative native selection.</param>
    /// <param name="filterIndex">The tentative native filter.</param>
    /// <returns>Whether the native response should close the chooser.</returns>
    private bool AcceptGtkSelection(GtkDialogSession session, GtkFileDialog dialog, string[] names, int filterIndex)
    {
        var workerFailure = new GtkDialogWorkerFailure();
        var closeRequested = TryAcceptFromNative(
            names,
            filterIndex,
            message => workerFailure.Invoke(() => session.InvokeWorker(() => dialog.Confirm(message))),
            message =>
            {
                _ = workerFailure.Invoke(() => session.InvokeWorker(() =>
                {
                    dialog.Message(message);
                    return true;
                }));
            });
        workerFailure.ThrowIfFailed();
        return closeRequested;
    }

    /// <summary>Restores file-specific options, leaving derived reset quirks intact.</summary>
    private void Initialize()
    {
        AddExtension = true;
        CheckFileExists = false;
        CheckPathExists = true;
        DefaultExt = null;
        Filter = null;
        FilterIndex = 1;
        RestoreDirectory = false;
    }
}
#nullable restore annotations
