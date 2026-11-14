// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Printing.Spooling;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using RPF.Presentation;

namespace RPF.Printing.Tests;

/// <summary>
/// Tests the window of the print dialog. The tests show the real window on a window host that draws nothing, find its controls by name
/// and use them the way a user does.
/// </summary>
[NotInParallel(nameof(LocalPrintServerTests))]
public sealed class PrintDialogWindowTests
{
    /// <summary>The name of the first printer.</summary>
    private const string Office = "Office";

    /// <summary>The name of the second printer.</summary>
    private const string Lab = "Lab";

    /// <summary>The name of the list of printers.</summary>
    private const string PrinterList = "PrinterList";

    /// <summary>The name of the field of the copies.</summary>
    private const string CopyCount = "CopyCount";

    /// <summary>The name of the field of the page range.</summary>
    private const string PageRangeText = "PageRangeText";

    /// <summary>The name of the text that says why the choices are not taken.</summary>
    private const string ErrorText = "ErrorText";

    /// <summary>The name of the button that prints.</summary>
    private const string PrintButton = "PrintButton";

    /// <summary>The name of the button that gives the dialog up.</summary>
    private const string CancelButton = "CancelButton";

    /// <summary>The highest page of the test document.</summary>
    private const uint LastPage = 20;

    /// <summary>A number of copies.</summary>
    private const int Copies = 3;

    /// <summary>The first page of a range.</summary>
    private const int FromPage = 2;

    /// <summary>The last page of a range.</summary>
    private const int ToPage = 5;

    /// <summary>Verifies printing takes the printer, the copies and the pages the user chose.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PrintTakesTheChoicesOfTheUser()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.Result).IsTrue();
        await Assert.That(observed.Printers).IsEquivalentTo([Office, Lab]);
        await Assert.That(observed.FirstPrinter).IsEqualTo(Office);
        await Assert.That(observed.Status).IsEqualTo("Status: Ready");
        await Assert.That(observed.Queue).IsEqualTo(Lab);
        await Assert.That(observed.Copies).IsEqualTo(Copies);
        await Assert.That(observed.Collation).IsEqualTo(Collation.Collated);
        await Assert.That(observed.Selection).IsEqualTo(PageRangeSelection.UserPages);
        await Assert.That(observed.Range).IsEqualTo(new(FromPage, ToPage));

        // The print objects belong to one thread, so the print work runs without awaits.
        static (
            Exception? Failure,
            bool? Result,
            List<string> Printers,
            string? FirstPrinter,
            string Status,
            string? Queue,
            int? Copies,
            Collation? Collation,
            PageRangeSelection Selection,
            PageRange Range) Run()
        {
            List<string> printers = [];
            string? firstPrinter = null;
            var status = string.Empty;
            var dialog = new PrintDialog { UserPageRangeEnabled = true, MaxPage = LastPage };
            var (failure, result) = Show(dialog, [Office, Lab], window =>
            {
                var list = Find<ComboBox>(window, PrinterList);
                foreach (var item in list.Items)
                {
                    printers.Add((string)item);
                }

                firstPrinter = list.SelectedItem as string;
                list.SelectedItem = Lab;
                status = Find<TextBlock>(window, "PrinterStatus").Text;
                Find<TextBox>(window, CopyCount).Text = "3";
                Find<CheckBox>(window, "Collate").IsChecked = true;
                Find<TextBox>(window, PageRangeText).Text = " 2 - 5 ";
                Click(window, PrintButton);
            });
            var ticket = dialog.PrintTicket;
            return (failure, result, printers, firstPrinter, status, dialog.PrintQueue?.FullName, ticket.CopyCount, ticket.Collation, dialog.PageRangeSelection, dialog.PageRange);
        }
    }

    /// <summary>Verifies canceling changes nothing, and applying before canceling keeps the choices without printing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CancelKeepsOnlyAppliedChoices()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.Results).IsEquivalentTo([false, false]);
        await Assert.That(observed.CanceledCopies).IsNull();
        await Assert.That(observed.CanceledSelection).IsEqualTo(PageRangeSelection.AllPages);
        await Assert.That(observed.AppliedCopies).IsEqualTo(Copies);
        await Assert.That(observed.AppliedSelection).IsEqualTo(PageRangeSelection.CurrentPage);
        await Assert.That(observed.DisabledChoices).IsEquivalentTo([false, true, false]);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (
            Exception? Failure,
            List<bool> Results,
            int? CanceledCopies,
            PageRangeSelection CanceledSelection,
            int? AppliedCopies,
            PageRangeSelection AppliedSelection,
            List<bool> DisabledChoices) Run()
        {
            List<bool> enabled = [];
            var canceled = new PrintDialog { PrintTicket = new() };
            var (firstFailure, first) = Show(canceled, [Office], static window =>
            {
                Find<TextBox>(window, CopyCount).Text = "3";
                Click(window, CancelButton);
            });
            var applied = new PrintDialog { CurrentPageEnabled = true };
            var (secondFailure, second) = Show(applied, [Office], window =>
            {
                enabled.Add(Find<RadioButton>(window, "SelectedPages").IsEnabled);
                enabled.Add(Find<RadioButton>(window, "CurrentPage").IsEnabled);
                enabled.Add(Find<TextBox>(window, PageRangeText).IsEnabled);
                Find<TextBox>(window, CopyCount).Text = "3";
                Find<RadioButton>(window, "CurrentPage").IsChecked = true;
                Click(window, "ApplyButton");
                Find<TextBox>(window, CopyCount).Text = "7";
                Click(window, CancelButton);
            });
            return (
                firstFailure ?? secondFailure,
                [first == true, second == true],
                canceled.PrintTicket.CopyCount,
                canceled.PageRangeSelection,
                applied.PrintTicket.CopyCount,
                applied.PageRangeSelection,
                enabled);
        }
    }

    /// <summary>Verifies choices that are not valid keep the dialog open and say why, and a machine without printers cannot print.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvalidChoicesKeepTheDialogOpen()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.Result).IsTrue();
        await Assert.That(observed.Errors).DoesNotContain(string.Empty);
        await Assert.That(observed.Errors.Count).IsEqualTo(Copies);
        await Assert.That(observed.Range).IsEqualTo(new(ToPage, ToPage));
        await Assert.That(observed.StartsWithRange).IsEqualTo("2-5");
        await Assert.That(observed.CanPrintWithoutPrinters).IsFalse();
        await Assert.That(observed.ResultWithoutPrinters).IsFalse();

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool? Result, List<string> Errors, PageRange Range, string StartsWithRange, bool CanPrintWithoutPrinters, bool? ResultWithoutPrinters) Run()
        {
            List<string> errors = [];
            var startsWith = string.Empty;
            var dialog = new PrintDialog
            {
                UserPageRangeEnabled = true,
                MaxPage = LastPage,
                PageRangeSelection = PageRangeSelection.UserPages,
                PageRange = new(FromPage, ToPage),
            };
            var (failure, result) = Show(dialog, [Office], window =>
            {
                var copies = Find<TextBox>(window, CopyCount);
                var range = Find<TextBox>(window, PageRangeText);
                var error = Find<TextBlock>(window, ErrorText);
                startsWith = range.Text;
                foreach (var (copyText, rangeText) in (ReadOnlySpan<(string, string)>)[("0", "2"), ("1", "30-40"), ("1", "5-2")])
                {
                    copies.Text = copyText;
                    range.Text = rangeText;
                    Click(window, PrintButton);
                    errors.Add(error.Text);
                }

                range.Text = "5";
                Click(window, PrintButton);
            });
            var canPrint = true;
            var (emptyFailure, emptyResult) = Show(new(), [], window =>
            {
                canPrint = Find<Button>(window, PrintButton).IsEnabled;
                Click(window, PrintButton);
                Click(window, CancelButton);
            });
            return (failure ?? emptyFailure, result, errors, dialog.PageRange, startsWith, canPrint, emptyResult);
        }
    }

    /// <summary>Shows a dialog on a machine with the given printers and lets a driver use its window.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="printers">The names of the printers of the machine.</param>
    /// <param name="drive">The driver, which must end the dialog.</param>
    /// <returns>What the driver threw, or null, and the result of the dialog.</returns>
    private static (Exception? Failure, bool? Result) Show(PrintDialog dialog, ReadOnlySpan<string> printers, Action<Window> drive)
    {
        var previousSpooler = PrintSpooler.Current;
        var previousFactory = PresentationRuntime.HostFactory;
        var spooler = PrintSystemProbe.CreateSpooler();
        var factory = new DrivingHostFactory(drive);
        PrintSpooler.Current = spooler;
        PresentationRuntime.HostFactory = factory;
        try
        {
            using var server = PrintSystemProbe.OpenServer(spooler, PrintSystemDesiredAccess.AdministrateServer);
            foreach (var printer in printers)
            {
                PrintSystemProbe.Install(server, printer).Dispose();
            }

            var result = dialog.ShowDialog();
            return (factory.Failure, result);
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            PrintSpooler.Current = previousSpooler;
        }
    }

    /// <summary>Finds a control of the dialog by its name.</summary>
    /// <typeparam name="T">The type of the control.</typeparam>
    /// <param name="window">The window of the dialog.</param>
    /// <param name="name">The name of the control.</param>
    /// <returns>The control.</returns>
    private static T Find<T>(Window window, string name)
        where T : DependencyObject =>
        LogicalTreeHelper.FindLogicalNode(window, name) as T ?? throw new InvalidOperationException($"The dialog has no {typeof(T).Name} named {name}.");

    /// <summary>Clicks a button of the dialog, unless the button is disabled.</summary>
    /// <param name="window">The window of the dialog.</param>
    /// <param name="name">The name of the button.</param>
    private static void Click(Window window, string name)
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
