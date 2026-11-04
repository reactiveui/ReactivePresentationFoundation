// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Microsoft.Win32;

#nullable disable annotations
/// <summary>Provides the canonical base contract for modal system dialogs.</summary>
public abstract class CommonDialog
{
    /// <summary>Tracks nested modal use of managed owners on their dispatcher thread.</summary>
    [ThreadStatic]
    private static Dictionary<Window, int> _ownerScopes;

    /// <summary>The thread that constructed this dialog.</summary>
    private readonly Thread _thread = Thread.CurrentThread;

    /// <summary>The most recently supplied native owner, used by the legacy hook.</summary>
    private IntPtr _hwndOwnerWindow;

    /// <summary>Gets or sets application data attached to this dialog.</summary>
    public object Tag { get; set; }

    /// <summary>Gets the managed owner for the current presentation, if any.</summary>
    internal Window DialogOwner { get; private set; }

    /// <summary>Resets the dialog options.</summary>
    public abstract void Reset();

    /// <summary>Shows a dialog using the platform's default owner.</summary>
    /// <returns>True on acceptance; false on cancellation.</returns>
    public virtual bool? ShowDialog()
    {
        CheckPermissionsToShowDialog();
        EnsureInteractive(Environment.UserInteractive);
        if (OperatingSystem.IsWindows())
        {
            return ShowWithWindowsDefaultOwner();
        }

        var app = Application.CurrentOrNull;
        return ShowCore(app?.CheckAccess() == true ? FindDefaultManagedOwner(app) : null);
    }

    /// <summary>Shows a dialog associated with an existing window.</summary>
    /// <param name="owner">The owner window, or null to select the default owner.</param>
    /// <returns>True on acceptance; false on cancellation.</returns>
    public bool? ShowDialog(Window owner)
    {
        CheckPermissionsToShowDialog();
        if (owner is null)
        {
            return ShowDialog();
        }

        EnsureInteractive(Environment.UserInteractive);
        owner.VerifyAccess();
        IntPtr? capturedHandle = null;
        if (owner.NativeHost is RPF.Presentation.IWin32WindowHost { IsOpen: true } host)
        {
            capturedHandle = host.WindowHandle;
        }

        if (capturedHandle.GetValueOrDefault() == IntPtr.Zero && OperatingSystem.IsWindows())
        {
            throw new InvalidOperationException();
        }

        if (!owner.IsVisible && capturedHandle.GetValueOrDefault() == IntPtr.Zero)
        {
            throw new InvalidOperationException("The dialog owner must have an available native window.");
        }

        return ShowCore(owner, capturedHandle);
    }

    /// <summary>Provides the legacy common-dialog hook contract.</summary>
    /// <param name="hwnd">The native dialog handle.</param>
    /// <param name="msg">The native message identifier.</param>
    /// <param name="wParam">The first message parameter.</param>
    /// <param name="lParam">The second message parameter.</param>
    /// <returns>One for initialization, otherwise zero.</returns>
    [SuppressMessage("Naming", "SST1305", Justification = "Preserve canonical WPF hook parameter names.")]
    protected virtual IntPtr HookProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam)
    {
        const int InitializeDialog = 0x0110;
        if (msg != InitializeDialog)
        {
            return IntPtr.Zero;
        }

        if (OperatingSystem.IsWindows() && _hwndOwnerWindow != IntPtr.Zero)
        {
            WindowsDialogCentering.Center(hwnd, _hwndOwnerWindow);
        }

        return new(1);
    }

    /// <summary>Runs the platform-specific dialog.</summary>
    /// <param name="hwndOwner">The platform owner handle.</param>
    /// <returns>Whether the user accepted the dialog.</returns>
    protected abstract bool RunDialog(IntPtr hwndOwner);

    /// <summary>Checks that the dialog is presented on its construction thread.</summary>
    protected virtual void CheckPermissionsToShowDialog()
    {
        if (_thread == Thread.CurrentThread)
        {
            return;
        }

        throw new InvalidOperationException("Show the dialog on its construction thread.");
    }

    /// <summary>Rejects modal presentation from a noninteractive process.</summary>
    /// <param name="userInteractive">Whether the process is interactive.</param>
    private static void EnsureInteractive(bool userInteractive)
    {
        if (userInteractive)
        {
            return;
        }

        throw new InvalidOperationException("Cannot show a file dialog unless the application is running in UserInteractive mode.");
    }

    /// <summary>Finds the active managed owner or a compatible main-window fallback.</summary>
    /// <param name="app">The application on the current dispatcher.</param>
    /// <returns>The selected owner, or null when no active owner is known.</returns>
    private static Window FindDefaultManagedOwner(Application app)
    {
        var canReportActivation = false;
        var active = new List<(Window Window, RPF.Presentation.IActiveWindowHost Host)>();
        foreach (var window in app.Windows.Snapshot())
        {
            if (!window.CheckAccess() || !window.IsVisible || window.NativeHost is not RPF.Presentation.IActiveWindowHost { IsOpen: true } host)
            {
                continue;
            }

            canReportActivation = true;
            if (host.IsActive)
            {
                active.Add((window, host));
            }
        }

        if (!canReportActivation)
        {
            return FindCompatibleMainOwner(app);
        }

        if (active.Count <= 1)
        {
            return active.Count == 1 ? active[0].Window : null;
        }

        return FindFocusedOwner(active);
    }

    /// <summary>Disambiguates active owners when each host knows its keyboard focus state.</summary>
    /// <param name="active">The active managed windows and their hosts.</param>
    /// <returns>The single focused owner, or null if focus is ambiguous or unknown.</returns>
    private static Window FindFocusedOwner(List<(Window Window, RPF.Presentation.IActiveWindowHost Host)> active)
    {
        Window focused = null;
        foreach (var (window, host) in active)
        {
            if (host is not RPF.Presentation.IDialogOwnerFocusHost focusHost || focusHost.HasDialogOwnerFocus is not bool hasFocus)
            {
                return null;
            }

            if (hasFocus)
            {
                if (focused is not null)
                {
                    return null;
                }

                focused = window;
            }
        }

        return focused;
    }

    /// <summary>Uses the visible main window when hosts do not report activation.</summary>
    /// <param name="app">The application on the current dispatcher.</param>
    /// <returns>The compatible fallback, or null.</returns>
    private static Window FindCompatibleMainOwner(Application app)
    {
        var main = app.MainWindow;
        return main?.CheckAccess() == true && main.IsVisible ? main : null;
    }

    /// <summary>Finds the RPF window, if any, represented by an active native handle.</summary>
    /// <param name="handle">The active native window.</param>
    /// <returns>The managed window, or null for foreign and temporary windows.</returns>
    private static Window FindManagedOwner(IntPtr handle)
    {
        var app = Application.CurrentOrNull;
        if (app?.CheckAccess() != true)
        {
            return null;
        }

        foreach (var window in app.Windows.Snapshot())
        {
            if (window.NativeHost is RPF.Presentation.IWin32WindowHost { IsOpen: true } host && host.WindowHandle == handle)
            {
                return window;
            }
        }

        return null;
    }

    /// <summary>Records a modal owner before disabling it can invoke application callbacks.</summary>
    /// <param name="owner">The managed owner.</param>
    private static void EnterOwnerScope(Window owner)
    {
        _ownerScopes ??= [];
        _ = _ownerScopes.TryGetValue(owner, out var count);
        _ownerScopes[owner] = count + 1;
    }

    /// <summary>Refreshes an owner's binding only when its last modal scope has ended.</summary>
    /// <param name="owner">The managed owner.</param>
    private static void ExitOwnerScope(Window owner)
    {
        var remaining = _ownerScopes[owner] - 1;
        if (remaining != 0)
        {
            _ownerScopes[owner] = remaining;
            return;
        }

        _ = _ownerScopes.Remove(owner);
        System.Windows.Data.BindingOperations.GetBindingExpressionBase(owner, UIElement.IsEnabledProperty)?.UpdateTarget();
    }

    /// <summary>Uses the active HWND or a temporary hidden window for an ownerless Windows dialog.</summary>
    /// <returns>The platform result.</returns>
    private bool ShowWithWindowsDefaultOwner()
    {
        var handle = NativeMethods.GetActiveWindow();
        var temporary = handle == IntPtr.Zero;
        if (temporary)
        {
            handle = NativeMethods.CreateDialogOwner();
            if (handle == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }
        }

        try
        {
            return ShowCore(FindManagedOwner(handle), handle);
        }
        finally
        {
            if (temporary)
            {
                _ = NativeMethods.DestroyDialogOwner(handle);
            }
        }
    }

    /// <summary>Coordinates owner input and restores it even when user callbacks throw.</summary>
    /// <param name="owner">The optional managed owner.</param>
    /// <param name="capturedHandle">A handle captured for an explicit owner, or null.</param>
    /// <returns>The platform result.</returns>
    private bool ShowCore(Window owner, IntPtr? capturedHandle = null)
    {
        using var lifetime = RPF.Threading.DispatcherLifetime.PreventShutdown(Dispatcher.CurrentDispatcher);
        var manageOwnerInput = owner is not null && !OperatingSystem.IsWindows();
        var enabled = manageOwnerInput && owner!.IsEnabled;
        var previousOwner = DialogOwner;
        if (manageOwnerInput)
        {
            EnterOwnerScope(owner!);
        }

        DialogOwner = owner;
        try
        {
            if (manageOwnerInput)
            {
                owner!.SetCurrentValue(UIElement.IsEnabledProperty, false);
            }

            var hwndOwner = capturedHandle ?? (owner?.NativeHost is RPF.Presentation.IWin32WindowHost { IsOpen: true } host
                ? host.WindowHandle
                : IntPtr.Zero);
            _hwndOwnerWindow = hwndOwner;
            try
            {
                ComponentDispatcher.PushModal();
                return RunDialog(hwndOwner);
            }
            finally
            {
                ComponentDispatcher.PopModal();
            }
        }
        finally
        {
            DialogOwner = previousOwner;
            if (manageOwnerInput)
            {
                try
                {
                    owner!.SetCurrentValue(UIElement.IsEnabledProperty, enabled);
                }
                finally
                {
                    ExitOwnerScope(owner!);
                }
            }
        }
    }
}
#nullable restore annotations
