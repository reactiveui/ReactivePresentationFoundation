// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using MS.Internal.Printing;
using RPF.Presentation;

namespace RPF.Printing.Tests;

/// <summary>
/// Lets a test use the window of the print dialog the way a user does: the real window is shown on a window host that draws nothing,
/// and a driver finds its controls by name.
/// </summary>
internal static class PrintDialogDriver
{
    /// <summary>The name of the list of printers.</summary>
    internal const string PrinterList = "PrinterList";

    /// <summary>The name of the field of the copies.</summary>
    internal const string CopyCount = "CopyCount";

    /// <summary>The name of the field of the page range.</summary>
    internal const string PageRangeText = "PageRangeText";

    /// <summary>The name of the button that prints.</summary>
    internal const string PrintButton = "PrintButton";

    /// <summary>The name of the button that gives the dialog up.</summary>
    internal const string CancelButton = "CancelButton";

    /// <summary>Runs work that shows print dialogs on a machine with the given printers, and lets a driver use each dialog window.</summary>
    /// <typeparam name="T">The type of the result of the work.</typeparam>
    /// <param name="printers">The names of the printers of the machine.</param>
    /// <param name="drive">The driver, which must end the dialog.</param>
    /// <param name="work">The work, which gets the print system of the machine.</param>
    /// <returns>What the driver threw, or null, and the result of the work.</returns>
    internal static (Exception? Failure, T Result) Show<T>(ReadOnlySpan<string> printers, Action<Window> drive, Func<MemoryPrintSpooler, T> work)
    {
        var previousSpooler = PrintSpooler.Current;
        var previousFactory = PresentationRuntime.HostFactory;
        var spooler = PrintSystemProbe.CreateSpooler();
        var factory = new DrivingHostFactory(drive);
        PrintSpooler.Current = spooler;
        PresentationRuntime.HostFactory = factory;
        var previousNative = PrintDialogBackends.NativeDialogEnabled;
        PrintDialogBackends.NativeDialogEnabled = false;
        try
        {
            using var server = PrintSystemProbe.OpenServer(spooler, PrintSystemDesiredAccess.AdministrateServer);
            foreach (var printer in printers)
            {
                PrintSystemProbe.Install(server, printer).Dispose();
            }

            var result = work(spooler);
            return (factory.Failure, result);
        }
        finally
        {
            PrintDialogBackends.NativeDialogEnabled = previousNative;
            PresentationRuntime.HostFactory = previousFactory;
            PrintSpooler.Current = previousSpooler;
        }
    }

    /// <summary>Finds a control of the dialog by its name.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="window">The window of the dialog.</param>
    /// <param name="name">The name of the control.</param>
    /// <returns>The control.</returns>
    internal static T Find<T>(Window window, string name)
        where T : DependencyObject =>
        LogicalTreeHelper.FindLogicalNode(window, name) as T ?? throw new InvalidOperationException($"The dialog has no {typeof(T).Name} named {name}.");

    /// <summary>Clicks a button of the dialog, unless the button is disabled.</summary>
    /// <param name="window">The window of the dialog.</param>
    /// <param name="name">The name of the button.</param>
    internal static void Click(Window window, string name)
    {
        var button = Find<Button>(window, name);
        if (!button.IsEnabled)
        {
            return;
        }

        button.RaiseEvent(new(ButtonBase.ClickEvent));
    }

    /// <summary>Creates window hosts that draw nothing, and lets a driver use each window once it is shown.</summary>
    /// <param name="drive">The driver.</param>
    private sealed class DrivingHostFactory(Action<Window> drive) : IPresentationHostFactory
    {
        /// <summary>Gets what the driver threw; null when it threw nothing.</summary>
        internal Exception? Failure { get; private set; }

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            _ = window.Dispatcher.BeginInvoke(() => Drive(window));
            return new Host();
        }

        /// <summary>Runs the driver, and closes the window when the driver fails, so that the test does not wait forever.</summary>
        /// <param name="window">The window.</param>
        private void Drive(Window window)
        {
            try
            {
                drive(window);
            }
            catch (Exception failure)
            {
                Failure = failure;
                window.Close();
            }
        }
    }

    /// <summary>A window host that draws nothing.</summary>
    private sealed class Host : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }
}
