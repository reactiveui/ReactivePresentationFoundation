// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.Versioning;

namespace Microsoft.Win32;

#nullable disable annotations
/// <summary>Lets the user select one or more folders.</summary>
public sealed class OpenFolderDialog : CommonItemDialog
{
    /// <summary>Occurs when a folder selection is about to be accepted.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF requires the canonical CancelEventHandler event delegate.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF requires the canonical CancelEventHandler event delegate.")]
    public event CancelEventHandler FolderOk;

    /// <summary>Gets or sets the first selected folder name.</summary>
    public string FolderName
    {
        get => Items is { Length: > 0 } ? Items[0] : string.Empty;
        set => Items = value is null ? null : [value];
    }

    /// <summary>Gets a copy of the selected folder names.</summary>
    public string[] FolderNames => Items is null ? [] : (string[])Items.Clone();

    /// <summary>Gets the final component of the first selected folder name.</summary>
    public string SafeFolderName => Path.GetFileName(FolderName) ?? string.Empty;

    /// <summary>Gets the final components of the selected folder names.</summary>
    public string[] SafeFolderNames => Array.ConvertAll(FolderNames, static name => Path.GetFileName(name) ?? string.Empty);

    /// <summary>Gets or sets whether multiple folders can be selected.</summary>
    public bool Multiselect { get; set; }

    /// <inheritdoc/>
    public override void Reset()
    {
        base.Reset();
        Multiselect = false;
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        var baseText = base.ToString();
        return $"{baseText}, FolderName: {FolderName}";
    }

    /// <summary>Publishes a tentative selection and restores the old selection if it is rejected.</summary>
    /// <param name="names">The selected folder paths.</param>
    /// <returns>Whether the selection was accepted.</returns>
    internal bool TryAccept(string[] names)
    {
        var previous = Items;
        var accepted = false;
        try
        {
            Items = (string[])names.Clone();
            var args = new CancelEventArgs();
            OnItemOk(args);
            accepted = !args.Cancel;
            return accepted;
        }
        finally
        {
            if (!accepted)
            {
                Items = previous;
            }
        }
    }

    /// <summary>Reads and publishes a native selection within the same rollback transaction.</summary>
    /// <param name="dialog">The borrowed Shell callback interface.</param>
    /// <returns>Whether the selection was accepted.</returns>
    [SupportedOSPlatform("windows")]
    internal bool TryAcceptFromWindows(nint dialog)
    {
        var previous = Items;
        var accepted = false;
        try
        {
            accepted = TryAccept(WindowsFolderDialog.ReadResults(dialog));
            return accepted;
        }
        finally
        {
            if (!accepted)
            {
                Items = previous;
            }
        }
    }

    /// <summary>Completes an accepted result after any reentrant persistence wait.</summary>
    /// <param name="commit">The accepted-history operation.</param>
    /// <returns>Whether the accepted result completed.</returns>
    internal bool CompleteAcceptedSelection(Func<bool> commit)
    {
        var acceptedItems = Items;
        if (!commit())
        {
            return false;
        }

        Items = acceptedItems;
        return true;
    }

    /// <inheritdoc/>
    protected override void OnItemOk(CancelEventArgs e) => FolderOk?.Invoke(this, e);

    /// <inheritdoc/>
    private protected override bool RunNativeDialog(IntPtr hwndOwner)
    {
        if (OperatingSystem.IsWindows())
        {
            return WindowsFolderDialog.Show(this, hwndOwner);
        }

        if (OperatingSystem.IsMacOS())
        {
            return ShowPlatformDialog();
        }

        using var session = new GtkDialogSession(DialogOwner);
        return session.Run(token => ShowGtk(session, token));
    }

    /// <summary>Runs the GTK chooser while application callbacks remain on the caller dispatcher.</summary>
    /// <param name="session">The caller-owned session.</param>
    /// <param name="cancellationToken">The caller lifetime cancellation.</param>
    /// <returns>Whether a folder was accepted.</returns>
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
                () => CompleteAcceptedSelection(() => GtkSharedDispatcher.Invoke(() => dialog.RememberAcceptedSelection(acceptedNames))),
                out var result) && result;

            bool AcceptSelection(string[] names, int _)
            {
                if (!dialog.CallerBridge.TryInvoke(() => TryAcceptFromNative(names), out var accepted) || !accepted)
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

    /// <summary>Matches the WPF native callback result when the acceptance handler throws.</summary>
    /// <param name="names">The tentative selection.</param>
    /// <returns>Whether the native dialog should complete.</returns>
    private bool TryAcceptFromNative(string[] names)
    {
        try
        {
            return TryAccept(names);
        }
        catch (Exception)
        {
            // WPF's COM callback returns S_OK after restoring the previous selection.
            return true;
        }
    }

    /// <summary>Invokes the registered platform service with the current owner and acceptance transaction.</summary>
    /// <returns>Whether the service accepted a selection.</returns>
    private bool ShowPlatformDialog()
    {
        var service = RPF.Presentation.PresentationRuntime.FolderDialogService
            ?? throw new InvalidOperationException("Register a folder-dialog service before showing a folder dialog on this platform.");
        if (service is not RPF.Presentation.ICancellableFolderDialogService cancellable)
        {
            return service.Show(this, DialogOwner, TryAcceptFromNative);
        }

        if (DialogOwner is null)
        {
            return cancellable.Show(this, null, TryAcceptFromNative, CancellationToken.None);
        }

        using var owner = new FolderDialogOwnerCancellation(DialogOwner);
        return !owner.Token.IsCancellationRequested && cancellable.Show(this, DialogOwner, TryAcceptFromNative, owner.Token) && !owner.Token.IsCancellationRequested;
    }
}
#nullable restore annotations
