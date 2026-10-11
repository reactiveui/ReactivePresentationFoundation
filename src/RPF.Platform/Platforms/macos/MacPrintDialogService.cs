// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Printing;
using AppKit;
using CoreGraphics;
using Foundation;
using ObjCRuntime;

namespace RPF.Platform.MacOS;

/// <summary>Shows the print panel of AppKit for a print dialog: an <c>NSPrintInfo</c> is built from the print queue and the print ticket, and what the user chose is mapped back.</summary>
internal sealed class MacPrintDialogService : IPrintDialogService
{
    /// <summary>The path of the AppKit framework, whose constants name the keys of the print settings.</summary>
    private const string AppKitPath = "/System/Library/Frameworks/AppKit.framework/AppKit";

    /// <summary>The value of the response of a print panel that the user ended with the Print button.</summary>
    private const long PrintResponse = 1;

    /// <inheritdoc />
    public PrintDialogOutcome? Show(Window? owner, PrintDialogRequest request)
    {
        if (!NSThread.IsMain)
        {
            throw new InvalidOperationException("A macOS print dialog must be shown on the main thread.");
        }

        var before = MacPrintPlan.FromRequest(request);
        var info = (NSPrintInfo)NSPrintInfo.SharedPrintInfo.Copy();
        try
        {
            Write(info, before);
            var panel = NSPrintPanel.PrintPanel;
            panel.Options = Options(request);
            if (panel.RunModalWithPrintInfo(info) != PrintResponse)
            {
                return PrintDialogOutcome.Cancel;
            }

            var after = Read(info, before);
            MacPrintPlan.Apply(request, before, after);
            request.PrintQueue = FindQueue(after.PrinterName) ?? request.PrintQueue;
            return PrintDialogOutcome.Print;
        }
        finally
        {
            info.Dispose();
        }
    }

    /// <summary>Gets the options of the print panel for a request.</summary>
    /// <param name="request">The request of the print dialog.</param>
    /// <returns>The options.</returns>
    private static NSPrintPanelOptions Options(PrintDialogRequest request)
    {
        var options = NSPrintPanelOptions.ShowsCopies | NSPrintPanelOptions.ShowsPaperSize | NSPrintPanelOptions.ShowsOrientation | NSPrintPanelOptions.ShowsPreview;
        if (request.UserPageRangeEnabled)
        {
            options |= NSPrintPanelOptions.ShowsPageRange;
        }

        if (request.SelectedPagesEnabled)
        {
            options |= NSPrintPanelOptions.ShowsPrintSelection;
        }

        return options;
    }

    /// <summary>Gets the key of a print setting from the constant of AppKit that names it.</summary>
    /// <param name="symbol">The name of the constant, such as <c>NSPrintCopies</c>.</param>
    /// <returns>The key.</returns>
    private static NSString Key(string symbol)
    {
        var handle = Dlfcn.dlopen(AppKitPath, 0);
        return Dlfcn.GetStringConstant(handle, symbol) ?? throw new InvalidOperationException($"AppKit has no constant named {symbol}.");
    }

    /// <summary>Opens the print queue of a printer the user chose.</summary>
    /// <param name="name">The name of the printer.</param>
    /// <returns>The queue; null when the print system does not know the printer.</returns>
    private static PrintQueue? FindQueue(string? name)
    {
        if (name is null)
        {
            return null;
        }

        try
        {
            // The queue keeps using the server, so the server is not disposed here.
            return new LocalPrintServer().GetPrintQueue(name);
        }
        catch (PrintSystemException)
        {
            return null;
        }
    }

    /// <summary>Writes the values of the print dialog into the print info.</summary>
    /// <param name="info">The print info.</param>
    /// <param name="settings">The values.</param>
    private static void Write(NSPrintInfo info, MacPrintSettings settings)
    {
        if (settings.PrinterName is { } name && NSPrinter.PrinterWithName(name) is { } printer)
        {
            info.Printer = printer;
        }

        info.Orientation = settings.Landscape ? NSPrintingOrientation.Landscape : NSPrintingOrientation.Portrait;
        if (settings.PaperWidth > 0 && settings.PaperHeight > 0)
        {
            info.PaperSize = new(settings.PaperWidth, settings.PaperHeight);
        }

        var values = info.PrintSettings;
        values[Key("NSPrintCopies")] = NSNumber.FromInt32(settings.Copies);
        values[Key("NSPrintMustCollate")] = NSNumber.FromBoolean(settings.Collate);
        values[Key("NSPrintAllPages")] = NSNumber.FromBoolean(settings.AllPages);
        values[Key("NSPrintFirstPage")] = NSNumber.FromInt32(settings.FirstPage);
        values[Key("NSPrintLastPage")] = NSNumber.FromInt32(settings.LastPage);
        values[Key("NSPrintSelectionOnly")] = NSNumber.FromBoolean(settings.SelectionOnly);
    }

    /// <summary>Reads a number of the print settings.</summary>
    /// <param name="value">The value of the setting, or null when the panel did not return it.</param>
    /// <param name="fallback">The number used when the setting is absent.</param>
    /// <returns>The number.</returns>
    private static int Number(NSObject? value, int fallback) => (value as NSNumber)?.Int32Value ?? fallback;

    /// <summary>Reads a switch of the print settings.</summary>
    /// <param name="value">The value of the setting, or null when the panel did not return it.</param>
    /// <param name="fallback">The state used when the setting is absent.</param>
    /// <returns>The state.</returns>
    private static bool Flag(NSObject? value, bool fallback) => (value as NSNumber)?.BoolValue ?? fallback;

    /// <summary>Reads the values the user chose from the print info.</summary>
    /// <param name="info">The print info.</param>
    /// <param name="before">The values the print panel started with, which stay for what the panel does not return.</param>
    /// <returns>The values.</returns>
    private static MacPrintSettings Read(NSPrintInfo info, MacPrintSettings before)
    {
        var values = info.PrintSettings;
        var size = info.PaperSize;
        return new MacPrintSettings
        {
            PrinterName = info.Printer?.Name ?? before.PrinterName,
            Copies = Number(values[Key("NSPrintCopies")], before.Copies),
            Collate = Flag(values[Key("NSPrintMustCollate")], before.Collate),
            AllPages = Flag(values[Key("NSPrintAllPages")], before.AllPages),
            FirstPage = Number(values[Key("NSPrintFirstPage")], before.FirstPage),
            LastPage = Number(values[Key("NSPrintLastPage")], before.LastPage),
            SelectionOnly = Flag(values[Key("NSPrintSelectionOnly")], before.SelectionOnly),
            Landscape = info.Orientation == NSPrintingOrientation.Landscape,
            PaperWidth = size.Width,
            PaperHeight = size.Height,
        };
    }
}
