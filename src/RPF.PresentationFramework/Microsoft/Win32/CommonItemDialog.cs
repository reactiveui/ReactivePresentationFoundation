// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

#nullable disable annotations
/// <summary>Provides common options for file-system item dialogs.</summary>
public abstract class CommonItemDialog : CommonDialog
{
    /// <summary>Tracks nested Unix item dialogs using each managed owner.</summary>
    [ThreadStatic]
    private static Dictionary<Window, int> _ownerScopes;

    /// <summary>Initializes a new instance of the <see cref="CommonItemDialog"/> class.</summary>
    private protected CommonItemDialog() => Initialize();

    /// <summary>Gets or sets whether accepted items are added to recent history.</summary>
    public bool AddToRecent { get; set; }

    /// <summary>Gets or sets an identifier for the dialog's remembered state.</summary>
    public Guid? ClientGuid { get; set; }

    /// <summary>Gets or sets the fallback directory.</summary>
    public string DefaultDirectory { get => field ?? string.Empty; set; }

    /// <summary>Gets or sets whether links are followed.</summary>
    public bool DereferenceLinks { get; set; }

    /// <summary>Gets or sets the initial directory.</summary>
    public string InitialDirectory { get => field ?? string.Empty; set; }

    /// <summary>Gets or sets the navigation root hint.</summary>
    public string RootDirectory { get => field ?? string.Empty; set; }

    /// <summary>Gets or sets whether hidden items are displayed.</summary>
    public bool ShowHiddenItems { get; set; }

    /// <summary>Gets or sets the dialog title.</summary>
    public string Title { get => field ?? string.Empty; set; }

    /// <summary>Gets or sets whether names are validated before acceptance.</summary>
    public bool ValidateNames { get; set; }

    /// <summary>Gets or sets shortcuts offered by the dialog.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "WPF explicitly allows replacing CustomPlaces, including null.")]
    public IList<FileDialogCustomPlace> CustomPlaces { get; set; }

    /// <inheritdoc/>
    internal override bool RequiresUnixDispatcher => true;

    /// <summary>Gets or sets current names separately from defensive public copies.</summary>
    private protected string[] Items { get; set; }

    /// <inheritdoc/>
    public override void Reset() => Initialize();

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST2220", Justification = "The explicit base call preserves inherited WPF formatting without recursive interpolation.")]
    public override string ToString() => $"{base.ToString()}: Title: {Title}";

    /// <summary>Allows a derived dialog to reject an accepted item.</summary>
    /// <param name="e">The cancellation state.</param>
    protected virtual void OnItemOk(CancelEventArgs e)
    {
    }

    /// <inheritdoc/>
    protected override bool RunDialog(IntPtr hwndOwner)
    {
        var owner = DialogOwner;
        return OperatingSystem.IsWindows() || owner is null
            ? RunNativeDialog(hwndOwner)
            : RunWithOwnerModal(owner, () => RunNativeDialog(hwndOwner));
    }

    /// <summary>Runs the concrete item dialog.</summary>
    /// <param name="hwndOwner">The current Windows owner HWND, or zero.</param>
    /// <returns>Whether the user accepted the selection.</returns>
    private protected abstract bool RunNativeDialog(IntPtr hwndOwner);

    /// <summary>Runs an item dialog while its managed owner is protected from input.</summary>
    /// <param name="owner">The managed owner.</param>
    /// <param name="runDialog">The dialog operation.</param>
    /// <returns>Whether the dialog was accepted.</returns>
    private static bool RunWithOwnerModal(Window owner, Func<bool> runDialog)
    {
        using var nativeModal = (owner.NativeHost as RPF.Presentation.IDialogModalHost)?.EnterDialogModal();
        using var inputModal = (owner.NativeHost as RPF.Presentation.IDialogInputModalHost)?.EnterDialogInputModal();
        if (inputModal is not null)
        {
            return runDialog();
        }

        _ownerScopes ??= [];
        _ = _ownerScopes.TryGetValue(owner, out var count);
        _ownerScopes[owner] = count + 1;
        var enabled = owner.IsEnabled;
        try
        {
            owner.SetCurrentValue(UIElement.IsEnabledProperty, false);
            return runDialog();
        }
        finally
        {
            try
            {
                // A local write made during the dialog retires the fallback current value, even
                // when it writes the same effective value. Do not overwrite that application state.
                if (DependencyPropertyHelper.GetValueSource(owner, UIElement.IsEnabledProperty).IsCurrent)
                {
                    owner.SetCurrentValue(UIElement.IsEnabledProperty, enabled);
                }
            }
            finally
            {
                var remaining = _ownerScopes[owner] - 1;
                if (remaining != 0)
                {
                    _ownerScopes[owner] = remaining;
                }
                else
                {
                    _ = _ownerScopes.Remove(owner);
                    System.Windows.Data.BindingOperations.GetBindingExpressionBase(owner, UIElement.IsEnabledProperty)?.UpdateTarget();
                }
            }
        }
    }

    /// <summary>Restores the common item options without clearing application data.</summary>
    private void Initialize()
    {
        Items = null;
        AddToRecent = true;
        ClientGuid = null;
        DefaultDirectory = null;
        DereferenceLinks = true;
        InitialDirectory = null;
        RootDirectory = null;
        ShowHiddenItems = false;
        Title = null;
        ValidateNames = true;
        CustomPlaces = [];
    }
}
#nullable restore annotations
