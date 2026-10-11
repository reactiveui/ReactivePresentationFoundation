// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>The delegate of the application, which hands the menu of the jump list to the dock when the user opens the menu of the application icon and reports the end of the session.</summary>
[Register("RpfApplicationDelegate")]
internal sealed class MacApplicationDelegate : NSApplicationDelegate
{
    /// <summary>The delegate that is attached to the application, shared by the dock menu and the session ending notification.</summary>
    private static MacApplicationDelegate? _shared;

    /// <summary>Maps the termination query to the session ending event.</summary>
    private readonly MacSessionEndQuery _query;

    /// <summary>Keeps the observer of the power off notification alive.</summary>
    private readonly NSObject _powerOffObserver;

    /// <summary>Initializes a new instance of the <see cref="MacApplicationDelegate"/> class and starts listening for the power off notification of the workspace.</summary>
    internal MacApplicationDelegate()
    {
        _query = new(PresentationRuntime.NotifySessionEnding);
        _powerOffObserver = NSWorkspace.SharedWorkspace.NotificationCenter.AddObserver(NSWorkspace.WillPowerOffNotification, _ => _query.NotePowerOff());
    }

    /// <summary>Gets or sets the rows that the dock shows above its own commands, or null when the application has no jump list.</summary>
    internal NSMenu? DockMenu { get; set; }

    /// <summary>Gets the observer of the power off notification.</summary>
    internal NSObject PowerOffObserver => _powerOffObserver;

    /// <summary>Handles <c>applicationDockMenu:</c>.</summary>
    /// <param name="sender">The application.</param>
    /// <returns>The menu of the jump list, or nil for the standard dock menu, which is what AppKit expects when the application has no list.</returns>
    public override NSMenu ApplicationDockMenu(NSApplication sender) => DockMenu ?? null!;

    /// <summary>Handles <c>applicationShouldTerminate:</c>: raises the session ending event and lets the application shut down, or stays open when a handler cancels.</summary>
    /// <param name="sender">The application.</param>
    /// <returns><c>NSTerminateNow</c> after the application shut down, <c>NSTerminateCancel</c> when a handler canceled the end of the session.</returns>
    public override NSApplicationTerminateReply ApplicationShouldTerminate(NSApplication sender)
    {
        _ = _query.Answer(out var reply);
        return reply == MacSessionEndQuery.TerminateNow ? NSApplicationTerminateReply.Now : NSApplicationTerminateReply.Cancel;
    }

    /// <summary>Attaches the shared delegate to the application unless the host application set a delegate of its own.</summary>
    /// <returns>The attached delegate, or null when the host application has its own delegate, because then no method can be added to it.</returns>
    internal static MacApplicationDelegate? Attach()
    {
        var application = NSApplication.SharedApplication;
        if (application.Delegate is not null)
        {
            return ReferenceEquals(application.Delegate, _shared) ? _shared : null;
        }

        _shared ??= new();
        application.Delegate = _shared;
        return _shared;
    }

    /// <summary>Stops listening for the power off notification.</summary>
    /// <param name="disposing">Whether managed objects are released.</param>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            NSWorkspace.SharedWorkspace.NotificationCenter.RemoveObserver(_powerOffObserver);
            _powerOffObserver.Dispose();
        }

        base.Dispose(disposing);
    }
}
