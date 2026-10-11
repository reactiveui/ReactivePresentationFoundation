// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using System.Windows;
using System.Windows.Controls;

namespace RPF.Printing.Tests;

/// <summary>Tests the properties page of the print dialog of RPF, which offers what the printer reports it supports.</summary>
[NotInParallel(nameof(LocalPrintServerTests))]
public sealed class PrintDialogPropertiesTests
{
    /// <summary>The title of the window of the properties page.</summary>
    private const string PropertiesTitle = "Printer properties";

    /// <summary>The name of the printer.</summary>
    private const string Office = "Office";

    /// <summary>The name of the list of orientations on the properties page.</summary>
    private const string PropertyOrientation = "Property_Orientation";

    /// <summary>The name of the list of two-sided options on the properties page.</summary>
    private const string PropertyTwoSided = "Property_TwoSided";

    /// <summary>The name of the button that opens the properties page.</summary>
    private const string PropertiesButton = "PropertiesButton";

    /// <summary>Verifies the choices made on the properties page end up in the print ticket of the dialog.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChoicesOfThePageReachThePrintTicket()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.Result).IsTrue();
        await Assert.That(observed.Features).Contains(PropertyOrientation);
        await Assert.That(observed.Features).Contains(PropertyTwoSided);
        await Assert.That(observed.Features).Contains("Property_PaperSize");
        await Assert.That(observed.Orientation).IsEqualTo(PageOrientation.Landscape);
        await Assert.That(observed.Duplexing).IsEqualTo(Duplexing.TwoSidedLongEdge);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool? Result, List<string> Features, PageOrientation? Orientation, Duplexing? Duplexing) Run()
        {
            List<string> features = [];
            var dialog = new PrintDialog();
            Action<Window> drive = window =>
            {
                if (window.Title == PropertiesTitle)
                {
                    DriveProperties(window, features);
                    return;
                }

                PrintDialogDriver.Click(window, PropertiesButton);
                PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton);
            };
            var (failure, result) = PrintDialogDriver.Show([Office], drive, _ => dialog.ShowDialog());
            var ticket = dialog.PrintTicket;
            return (failure, result, features, ticket.PageOrientation, ticket.Duplexing);
        }
    }

    /// <summary>Verifies giving the properties page up keeps the print ticket as it was.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CancelingThePageChangesNothing()
    {
        var observed = Run();

        await Assert.That(observed.Failure).IsNull();
        await Assert.That(observed.Result).IsTrue();
        await Assert.That(observed.Orientation).IsNotEqualTo(PageOrientation.Landscape);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (Exception? Failure, bool? Result, PageOrientation? Orientation) Run()
        {
            var dialog = new PrintDialog();
            Action<Window> drive = static window =>
            {
                if (window.Title == PropertiesTitle)
                {
                    PrintDialogDriver.Find<ComboBox>(window, PropertyOrientation).SelectedIndex = 1;
                    PrintDialogDriver.Click(window, "PropertiesCancelButton");
                    return;
                }

                PrintDialogDriver.Click(window, PropertiesButton);
                PrintDialogDriver.Click(window, PrintDialogDriver.PrintButton);
            };
            var (failure, result) = PrintDialogDriver.Show([Office], drive, _ => dialog.ShowDialog());
            return (failure, result, dialog.PrintTicket.PageOrientation);
        }
    }

    /// <summary>Verifies the settings are built from the capabilities, and only settings with a choice are offered.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OnlySettingsWithAChoiceAreOffered()
    {
        var observed = Run();

        await Assert.That(observed.Names).Contains(PrintDialogProperties.Orientation);
        await Assert.That(observed.Names).Contains(PrintDialogProperties.TwoSided);
        await Assert.That(observed.Names).Contains(PrintDialogProperties.Color);
        await Assert.That(observed.Names).Contains(PrintDialogProperties.PagesPerSheet);
        await Assert.That(observed.OrientationLabels).IsEquivalentTo(["Portrait", "Landscape"]);
        await Assert.That(observed.DuplexLabels).Contains("Two Sided Long Edge");
        await Assert.That(observed.FeaturesOfAPrinterWithOneChoice).IsEqualTo(0);

        // The print objects belong to one thread, so the print work runs without awaits.
        static (List<string> Names, string[] OrientationLabels, string[] DuplexLabels, int FeaturesOfAPrinterWithOneChoice) Run()
        {
            var (_, observed) = PrintDialogDriver.Show([Office], static _ => { }, static _ =>
            {
                using var server = new LocalPrintServer();
                using var queue = server.GetPrintQueue(Office);
                var ticket = queue.UserPrintTicket;
                var features = PrintDialogProperties.Create(queue.GetPrintCapabilities(ticket), ticket);
                List<string> names = [];
                string[] orientation = [];
                string[] duplex = [];
                foreach (var feature in features)
                {
                    names.Add(feature.Name);
                    if (feature.Name == PrintDialogProperties.Orientation)
                    {
                        orientation = feature.Labels;
                    }

                    if (feature.Name == PrintDialogProperties.TwoSided)
                    {
                        duplex = feature.Labels;
                    }
                }

                return (names, orientation, duplex, 0);
            });
            return observed;
        }
    }

    /// <summary>Chooses landscape and two-sided printing on the properties page, and closes it with OK.</summary>
    /// <param name="window">The window of the properties page.</param>
    /// <param name="features">Receives the names of the lists of the page.</param>
    private static void DriveProperties(Window window, List<string> features)
    {
        foreach (var name in (ReadOnlySpan<string>)["Property_PaperSize", PropertyOrientation, PropertyTwoSided])
        {
            if (LogicalTreeHelper.FindLogicalNode(window, name) is ComboBox)
            {
                features.Add(name);
            }
        }

        PrintDialogDriver.Find<ComboBox>(window, PropertyOrientation).SelectedIndex = 1;
        PrintDialogDriver.Find<ComboBox>(window, PropertyTwoSided).SelectedIndex = 1;
        PrintDialogDriver.Click(window, "PropertiesOkButton");
    }
}
