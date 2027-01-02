// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation;

/// <summary>Provides presentation runtime behavior.</summary>
public static class PresentationRuntime
{
    /// <summary>
    /// Installs the portable splash screen presenter. The platform bootstrap reaches this type before any application exists, so a splash
    /// screen shown first still has a presenter.
    /// </summary>
    static PresentationRuntime()
    {
        SplashScreenPresentation.Presenter ??= new PortableSplashScreenPresenter();
    }

    /// <summary>Gets or sets the compiled component loader.</summary>
    public static ICompiledComponentLoader? ComponentLoader { get; set; }

    /// <summary>Gets or sets the host factory.</summary>
    public static IPresentationHostFactory? HostFactory { get; set; }

    /// <summary>Gets or sets the factory that creates independent embedded browser views.</summary>
    public static IBrowserBackendFactory? BrowserBackendFactory { get; set; }

    /// <summary>Gets or sets the native open and save dialog service.</summary>
    public static IFileDialogService? FileDialogService { get; set; }

    /// <summary>Gets or sets the native folder-dialog service installed by the current platform host.</summary>
    public static IFolderDialogService? FolderDialogService { get; set; }

    /// <summary>Gets or sets the taskbar, dock or launcher integration that <c>Window.TaskbarItemInfo</c> applies to. Null, the default, means the platform has none.</summary>
    public static ITaskbarItemBackend? TaskbarItemBackend { get; set; }

    /// <summary>Gets or sets the factory of the platform spell checker, which spell checking text controls use before the managed Hunspell engine. Null, the default, means none.</summary>
    public static ISpellCheckBackendFactory? SpellCheckBackendFactory { get; set; }

    /// <summary>Gets or sets the taskbar, dock or launcher integration that <c>JumpList</c> applies to. Null, the default, means the platform has none.</summary>
    public static IJumpListBackend? JumpListBackend { get; set; }

    /// <summary>Gets or sets the print dialog service of a host, such as the one of macOS. Null, the default, means Windows shows its own dialog and the others the dialog of RPF.</summary>
    public static IPrintDialogService? PrintDialogService { get; set; }

    /// <summary>Gets or sets the native message box service of a platform whose message box the framework does not show itself, such as macOS.</summary>
    public static IMessageBoxService? MessageBoxService { get; set; }

    /// <summary>Gets or sets the session manager integration that raises <see cref="Application.SessionEnding"/>; null leaves the signals of the desktop.</summary>
    public static ISessionEndingBackend? SessionEndingBackend { get; set; }

    /// <summary>
    /// Gets or sets the source of the high contrast setting. Null, the default, reads the setting of the running desktop: Windows, GNOME
    /// or macOS. A host for another desktop, or a test, supplies its own.
    /// </summary>
    public static IHighContrastSource? HighContrastSource
    {
        get => SystemHighContrast.Source;
        set
        {
            SystemHighContrast.Source = value;
            SystemParameterChanges.NotifySettingsChanged();
        }
    }

    /// <summary>
    /// Gets or sets the source of the screen, input and font metrics that <see cref="SystemParameters"/> and <see cref="SystemFonts"/> expose.
    /// Null, the default, reads the running desktop: Windows, macOS, or GNOME, KDE and GTK settings. A platform host or a test supplies its own,
    /// which replaces the desktop; a host that only knows some metrics, such as the screens of its compositor, answers the others from
    /// <see cref="DesktopMetricsSource"/>. Setting it announces what differs.
    /// </summary>
    public static ISystemMetricsSource? SystemMetricsSource
    {
        get => SystemMetrics.Source;
        set
        {
            SystemMetrics.Source = value;
            SystemParameterChanges.NotifySettingsChanged();
            SystemMetrics.Apply();
        }
    }

    /// <summary>Gets the source that reads the running desktop, for a host that adds its own metrics and leaves the others to it.</summary>
    public static ISystemMetricsSource DesktopMetricsSource => SystemMetrics.Desktop;

    /// <summary>Gets or sets the desktop palette source. Installation captures the source on the calling thread.</summary>
    /// <remarks>This RPF extension lets a native host provide desktop colors. Call <see cref="NotifySystemSettingsChanged"/> on the source's owning thread when its palette changes.
    /// Getters read a frozen snapshot.</remarks>
    public static ISystemColorSource? SystemColorSource
    {
        get => SystemColorPalette.Source;
        set => SystemColorPalette.Source = value;
    }

    /// <summary>Gets the current thread's dispatcher-frame nesting depth for native modal integration.</summary>
    /// <remarks>This RPF-specific value changes while a nested dispatcher frame is active.</remarks>
    public static int DispatcherFrameDepth => System.Windows.Threading.Dispatcher.CurrentDispatcher.FrameDepth;

    /// <summary>Gets whether the current dispatcher has admitted shutdown, including during its starting callbacks.</summary>
    /// <remarks>This RPF-specific value is intended for native modal-service admission.</remarks>
    public static bool IsDispatcherStopping => System.Windows.Threading.Dispatcher.CurrentDispatcher.IsShutdownStarting;

    /// <summary>Gets whether the running application owns the Windows session-ending notification window.</summary>
    /// <remarks>Windows hosts use this additive RPF integration property to avoid raising the same session event from each presentation window.</remarks>
    public static bool WindowsApplicationHandlesSessionEnding => OperatingSystem.IsWindows() && Application.CurrentOrNull is { ParkingWindow: not 0 };

    /// <summary>Completes an accepted folder selection after the platform persists its history.</summary>
    /// <param name="dialog">The dialog whose acceptance callback has succeeded.</param>
    /// <param name="commit">The history operation, which may pump the dispatcher before returning.</param>
    /// <returns>Whether the history operation completed successfully.</returns>
    /// <remarks>Call on the dialog's dispatcher thread. If <paramref name="commit"/> returns true, the selection present when this method was called is restored after any reentrant work.</remarks>
    /// <exception cref="ArgumentNullException"><paramref name="dialog"/> or <paramref name="commit"/> is null.</exception>
    public static bool CompleteFolderDialogSelection(Microsoft.Win32.OpenFolderDialog dialog, Func<bool> commit)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(commit);
        return dialog.CompleteAcceptedSelection(commit);
    }

    /// <summary>
    /// Tells the framework that a setting of the desktop changed, so that the system parameters are read again at once and
    /// <see cref="SystemParameters.StaticPropertyChanged"/> is raised for the ones that differ. A host calls it when the desktop reports
    /// a change; without the call a change is noticed within a second while anyone listens.
    /// </summary>
    public static void NotifySystemSettingsChanged()
    {
        SystemParameterChanges.NotifySettingsChanged();
        SystemColorPalette.Refresh();
    }

    /// <summary>Tells the application that the operating system is ending the session, so that its <see cref="Application.SessionEnding"/> handlers run.</summary>
    /// <param name="reason">The reason the session ends.</param>
    /// <returns>False when a handler canceled the end of the session. True when the session may end, which includes an application that is not running.</returns>
    /// <remarks>
    /// This RPF extension is called by a platform host on the thread of the application, as the Windows host does for WM_QUERYENDSESSION.
    /// The application shuts down when no handler cancels.
    /// </remarks>
    public static bool NotifySessionEnding(ReasonSessionEnding reason) => Application.CurrentOrNull?.HandleSessionEnding(reason) ?? true;

    /// <summary>Pumps the current application's windows from a nested native event loop.</summary>
    /// <remarks>Call this on the application dispatcher thread while a native modal service is active.</remarks>
    public static void PumpApplicationWindows()
    {
        if (Application.CurrentOrNull is not { } application || !application.CheckAccess())
        {
            return;
        }

        application.PumpWindows();
    }

    /// <summary>Processes a bounded amount of dispatcher work inside a native modal event loop.</summary>
    /// <param name="maxOperations">The maximum number of dispatcher operations to execute.</param>
    /// <remarks>Call on the dialog's dispatcher thread. The native loop remains responsible for filtering native events.</remarks>
    public static void PumpNativeModalDispatcher(int maxOperations) =>
        System.Windows.Threading.Dispatcher.CurrentDispatcher.PumpNativeModalSlice(maxOperations);

    /// <summary>Processes dispatcher work until the native modal owner closes or the operation limit is reached.</summary>
    /// <param name="maxOperations">The maximum number of dispatcher operations to execute.</param>
    /// <param name="stopToken">Signals that no further operations should be started in this slice.</param>
    /// <remarks>Call on the dialog's dispatcher thread. An operation already executing is allowed to finish.</remarks>
    public static void PumpNativeModalDispatcher(int maxOperations, CancellationToken stopToken) =>
        System.Windows.Threading.Dispatcher.CurrentDispatcher.PumpNativeModalSlice(maxOperations, stopToken);

    /// <summary>Processes a native modal dispatcher slice while checking callback state between operations.</summary>
    /// <param name="maxOperations">The maximum number of dispatcher operations to execute.</param>
    /// <param name="checkpoint">Checks native callback state before each operation and may throw to stop the slice.</param>
    /// <param name="stopToken">Signals that no further operations should start in this slice.</param>
    /// <remarks>Call on the dialog's dispatcher thread. An operation already executing is allowed to finish.</remarks>
    public static void PumpNativeModalDispatcher(int maxOperations, Action checkpoint, CancellationToken stopToken)
    {
        ArgumentNullException.ThrowIfNull(checkpoint);
        System.Windows.Threading.Dispatcher.CurrentDispatcher.PumpNativeModalSlice(maxOperations, checkpoint, stopToken);
    }

    /// <summary>Publishes a completed application on its owner thread before resources and pages are initialized.</summary>
    /// <param name="application">The application whose constructor has completed.</param>
    public static void ActivateApplication(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        System.Windows.Application.SetCurrent(application);
    }

    /// <summary>Admits an owner-bound factory attempt only while no application has been activated.</summary>
    /// <returns>The construction scope that owns only its completed factory result.</returns>
    /// <exception cref="InvalidOperationException">An application already exists or the owner dispatcher has started shutdown.</exception>
    public static ApplicationConstruction BeginApplicationConstruction()
    {
        var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
        dispatcher.VerifyAccess();
        if (dispatcher.HasShutdownStarted || System.Windows.Application.CurrentOrNull is not null)
        {
            throw new InvalidOperationException("Application startup requires an empty application domain and a live owner dispatcher.");
        }

        return new(dispatcher);
    }

    /// <summary>Starts an application driven by a mobile or browser frame loop.</summary>
    /// <param name="application">The constructed and initialized application.</param>
    /// <returns>The thread-affine session to pump and dispose from the platform UI loop.</returns>
    public static ApplicationSession StartExternalApplication(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);
        application.AdmitHost();
        var session = new ApplicationSession(application);
        try
        {
            session.Start();
            return session;
        }
        catch (Exception exception)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            Application.CaptureCleanup(session.Dispose, ref failure);
            throw;
        }
    }

    /// <summary>Updates a window's logical client dimensions from its platform surface.</summary>
    /// <param name="window">The window associated with the platform surface.</param>
    /// <param name="size">The finite positive logical client dimensions.</param>
    public static void ResizeWindow(Window window, Size size)
    {
        ArgumentNullException.ThrowIfNull(window);
        if (!double.IsFinite(size.Width) || !double.IsFinite(size.Height) || size.Width <= 0 || size.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(size));
        }

        window.VerifyAccess();
        window.SetClientSize(size);
    }
}
