// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows;
using System.Windows.Controls;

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

    /// <summary>The name of the text that says why the choices are not taken.</summary>
    private const string ErrorText = "ErrorText";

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
                var list = PrintDialogDriver.Find<ComboBox>(window, PrintDialogDriver.PrinterList);
                foreach (var item in list.Items)
                {
                    printers.Add((string)item);
                }

                firstPrinter = list.SelectedItem as string;
                list.SelectedItem = Lab;
                status = PrintDialogDriver.Find<TextBlock>(window, "PrinterStatus").Text;
                PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.CopyCount).Text = "3";
                PrintDialogDriver.Find<CheckBox>(window, "Collate").IsChecked = true;
                PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.PageRangeText).Text = " 2 - 5 ";
                PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton);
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
                PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.CopyCount).Text = "3";
                PrintDialogDriver.Click(window, PrintDialogDriver.CancelButton);
            });
            var applied = new PrintDialog { CurrentPageEnabled = true };
            var (secondFailure, second) = Show(applied, [Office], window =>
            {
                enabled.Add(PrintDialogDriver.Find<RadioButton>(window, "SelectedPages").IsEnabled);
                enabled.Add(PrintDialogDriver.Find<RadioButton>(window, "CurrentPage").IsEnabled);
                enabled.Add(PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.PageRangeText).IsEnabled);
                PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.CopyCount).Text = "3";
                PrintDialogDriver.Find<RadioButton>(window, "CurrentPage").IsChecked = true;
                PrintDialogDriver.Click(window, "ApplyButton");
                PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.CopyCount).Text = "7";
                PrintDialogDriver.Click(window, PrintDialogDriver.CancelButton);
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
                var copies = PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.CopyCount);
                var range = PrintDialogDriver.Find<TextBox>(window, PrintDialogDriver.PageRangeText);
                var error = PrintDialogDriver.Find<TextBlock>(window, ErrorText);
                startsWith = range.Text;
                foreach (var (copyText, rangeText) in (ReadOnlySpan<(string, string)>)[("0", "2"), ("1", "30-40"), ("1", "5-2")])
                {
                    copies.Text = copyText;
                    range.Text = rangeText;
                    PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton);
                    errors.Add(error.Text);
                }

                range.Text = "5";
                PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton);
            });
            var canPrint = true;
            var (emptyFailure, emptyResult) = Show(new(), [], window =>
            {
                canPrint = PrintDialogDriver.Find<Button>(window, PrintDialogDriver.PrintButton).IsEnabled;
                PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton);
                PrintDialogDriver.Click(window, PrintDialogDriver.CancelButton);
            });
            return (failure ?? emptyFailure, result, errors, dialog.PageRange, startsWith, canPrint, emptyResult);
        }
    }

    /// <summary>Shows a dialog on a machine with the given printers and lets a driver use its window.</summary>
    /// <param name="dialog">The dialog.</param>
    /// <param name="printers">The names of the printers of the machine.</param>
    /// <param name="drive">The driver, which must end the dialog.</param>
    /// <returns>What the driver threw, or null, and the result of the dialog.</returns>
    private static (Exception? Failure, bool? Result) Show(PrintDialog dialog, ReadOnlySpan<string> printers, Action<Window> drive) =>
        PrintDialogDriver.Show(printers, drive, _ => dialog.ShowDialog());
}
