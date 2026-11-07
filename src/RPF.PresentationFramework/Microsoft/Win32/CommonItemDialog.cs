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
    private static Dictionary<Window, OwnerModalScope> _ownerScopes;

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
        _ = _ownerScopes.TryGetValue(owner, out var parent);
        var enabled = owner.IsEnabled;
        var write = new DependencyObject.TrackedCurrentWrite(owner, UIElement.IsEnabledProperty);
        var parentOwned = parent is not null && owner.OwnsTrackedCurrentValue(UIElement.IsEnabledProperty, parent.Write);
        var scope = new OwnerModalScope(parent, write, parentOwned);
        _ownerScopes[owner] = scope;
        try
        {
            owner.SetTrackedCurrentValue(UIElement.IsEnabledProperty, false, write);
            return runDialog();
        }
        finally
        {
            if (parent is null)
            {
                _ = _ownerScopes.Remove(owner);
            }
            else
            {
                _ownerScopes[owner] = parent;
            }

            RestoreOwnerCurrentValue(owner, enabled, scope);
        }
    }

    /// <summary>Restores only the fallback's still-owned value and refreshes only its own restoration.</summary>
    /// <param name="owner">The managed owner.</param>
    /// <param name="enabled">The original enabled value.</param>
    /// <param name="scope">The temporary current write and enclosing scope.</param>
    private static void RestoreOwnerCurrentValue(Window owner, bool enabled, OwnerModalScope scope)
    {
        if (!owner.OwnsTrackedCurrentValue(UIElement.IsEnabledProperty, scope.Write))
        {
            return;
        }

        var restoration = new DependencyObject.TrackedCurrentWrite(owner, UIElement.IsEnabledProperty);
        try
        {
            owner.SetTrackedCurrentValue(UIElement.IsEnabledProperty, enabled, restoration);
        }
        finally
        {
            if (owner.OwnsTrackedCurrentValue(UIElement.IsEnabledProperty, restoration))
            {
                if (scope.Parent is not null && scope.ParentOwned)
                {
                    scope.Parent.Write = restoration;
                }
                else if (scope.Parent is null && !_ownerScopes.ContainsKey(owner))
                {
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

    /// <summary>Tracks nested fallback ownership for one managed owner.</summary>
    /// <param name="parent">The enclosing scope, if any.</param>
    /// <param name="write">The temporary current write.</param>
    /// <param name="parentOwned">Whether the parent owned the value before this scope.</param>
    private sealed class OwnerModalScope(OwnerModalScope parent, DependencyObject.TrackedCurrentWrite write, bool parentOwned)
    {
        /// <summary>Gets the enclosing scope.</summary>
        internal OwnerModalScope Parent { get; } = parent;

        /// <summary>Gets or sets the currently owned write.</summary>
        internal DependencyObject.TrackedCurrentWrite Write { get; set; } = write;

        /// <summary>Gets whether the parent owned the previous value.</summary>
        internal bool ParentOwned { get; } = parentOwned;
    }
}
#nullable restore annotations
