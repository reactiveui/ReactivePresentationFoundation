// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Input;

namespace OperationsDashboard.App;

/// <summary>Shows selection, search and accessible text in fixed documents.</summary>
internal sealed class FixedReportWindow : Window
{
    private readonly DocumentViewer _viewer = new();
    private readonly TextBox _accessibleText = new() { IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Height = 110, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly TextBlock _status = new() { Text = "Two-page document", Margin = new Thickness(0, 6, 0, 6) };
    private readonly Uri _font = new(Path.Combine(AppContext.BaseDirectory, "Assets", "Lato-Regular.ttf"), UriKind.Absolute);

    /// <summary>Creates the fixed-report workspace.</summary>
    internal FixedReportWindow()
    {
        Title = "Fixed report";
        Width = 900;
        Height = 760;
        Background = Brushes.White;
        Foreground = Brushes.Black;

        var layout = new DockPanel { Margin = new Thickness(16) };
        var header = new StackPanel();
        header.Children.Add(new TextBlock { Text = "Fixed report", FontSize = 24 });
        header.Children.Add(new TextBlock
        {
            Text = "Drag to select text; double-click a word or triple-click a paragraph. Use Ctrl+F to find text, or Alt-drag to select an area for copying. Inspect accessible text to see reading order and selection.",
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 8),
        });
        var actions = new WrapPanel();
        AddAction(actions, "Two-page document", (_, _) => ShowDocument(sequence: false));
        AddAction(actions, "Document sequence", (_, _) => ShowDocument(sequence: true));
        AddAction(actions, "Select all", (_, _) => Execute(ApplicationCommands.SelectAll));
        AddAction(actions, "Copy selection", (_, _) => Execute(ApplicationCommands.Copy));
        AddAction(actions, "Find", (_, _) => Execute(ApplicationCommands.Find));
        AddAction(actions, "Inspect accessible text", (_, _) => InspectText());
        header.Children.Add(actions);
        header.Children.Add(_status);
        DockPanel.SetDock(header, Dock.Top);
        layout.Children.Add(header);

        var inspection = new StackPanel { Margin = new Thickness(0, 8, 0, 0) };
        inspection.Children.Add(new TextBlock { Text = "Accessible document text and current selection" });
        inspection.Children.Add(_accessibleText);
        DockPanel.SetDock(inspection, Dock.Bottom);
        layout.Children.Add(inspection);
        layout.Children.Add(_viewer);
        Content = layout;
        ShowDocument(sequence: false);
    }

    /// <summary>Adds a report action.</summary>
    /// <param name="panel">The action panel.</param>
    /// <param name="label">The button label.</param>
    /// <param name="handler">The click handler.</param>
    private static void AddAction(Panel panel, string label, RoutedEventHandler handler)
    {
        var button = new Button { Content = label, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 6, 4) };
        button.Click += handler;
        panel.Children.Add(button);
    }

    /// <summary>Adds one positioned text run to a fixed page.</summary>
    /// <param name="page">The page.</param>
    /// <param name="font">The font file.</param>
    /// <param name="text">The text.</param>
    /// <param name="top">The top coordinate.</param>
    /// <param name="size">The font size.</param>
    private static void AddLine(FixedPage page, Uri font, string text, double top, double size)
    {
        var glyphs = new Glyphs { FontUri = font, UnicodeString = text, FontRenderingEmSize = size, OriginX = 0, OriginY = size, Fill = Brushes.Black };
        FixedPage.SetLeft(glyphs, 48);
        FixedPage.SetTop(glyphs, top);
        page.Children.Add(glyphs);
    }

    /// <summary>Creates a page, deliberately adding its lower run before the heading.</summary>
    /// <param name="font">The font file.</param>
    /// <param name="second">Whether to create the follow-up page.</param>
    /// <returns>The fixed page.</returns>
    private static FixedPage CreatePage(Uri font, bool second)
    {
        var page = new FixedPage { Width = 640, Height = 400, Background = Brushes.White };
        AddLine(page, font, second ? "Next inspection is scheduled for Friday." : "All systems are operating normally.", 150, 17);
        AddLine(page, font, second ? "FOLLOW-UP" : "SERVICE REPORT", 42, 26);
        AddLine(page, font, second ? "The maintenance team will review the results." : "Shift summary: the morning checks are complete.", 100, 17);
        return page;
    }

    /// <summary>Creates a fixed document containing one or both pages.</summary>
    /// <param name="font">The font file.</param>
    /// <param name="first">Whether to include the first page.</param>
    /// <param name="second">Whether to include the second page.</param>
    /// <returns>The document.</returns>
    private static FixedDocument CreateDocument(Uri font, bool first, bool second)
    {
        var document = new FixedDocument();
        if (first) document.Pages.Add(new PageContent { Child = CreatePage(font, second: false) });
        if (second) document.Pages.Add(new PageContent { Child = CreatePage(font, second: true) });
        return document;
    }

    /// <summary>Switches between one two-page document and a sequence of two documents.</summary>
    /// <param name="sequence">Whether to show the document sequence.</param>
    private void ShowDocument(bool sequence)
    {
        if (sequence)
        {
            var documents = new FixedDocumentSequence();
            foreach (var document in new[] { CreateDocument(_font, first: true, second: false), CreateDocument(_font, first: false, second: true) })
            {
                var reference = new DocumentReference();
                reference.SetDocument(document);
                documents.References.Add(reference);
            }

            _viewer.Document = documents;
        }
        else
        {
            _viewer.Document = CreateDocument(_font, first: true, second: true);
        }

        _status.Text = sequence ? "Two-document sequence" : "Two-page document";
        _accessibleText.Text = string.Empty;
    }

    /// <summary>Runs a viewer command when it is available.</summary>
    /// <param name="command">The routed command.</param>
    private void Execute(RoutedCommand command)
    {
        if (command.CanExecute(null, _viewer)) command.Execute(null, _viewer);
    }

    /// <summary>Displays the viewer's accessibility text and selected range.</summary>
    private void InspectText()
    {
        var peer = UIElementAutomationPeer.CreatePeerForElement(_viewer);
        if (peer!.GetPattern(PatternInterface.Text) is not ITextProvider provider)
        {
            _accessibleText.Text = "Accessible text is not available for this document.";
            return;
        }

        var selections = provider.GetSelection();
        var selected = selections.Length == 0 ? string.Empty : selections[0].GetText(-1);
        _accessibleText.Text = $"Document:{Environment.NewLine}{provider.DocumentRange.GetText(-1)}{Environment.NewLine}{Environment.NewLine}Selection:{Environment.NewLine}{selected}";
    }
}

public sealed partial class MainWindow
{
    /// <summary>Opens the fixed-report workspace.</summary>
    /// <param name="sender">The launcher button.</param>
    /// <param name="e">The click event.</param>
    private void OpenFixedReport(object sender, RoutedEventArgs e)
    {
        var window = new FixedReportWindow { Owner = this };
        window.Closed += AuxiliaryClosed;
        _views.Add(window);
        window.Show();
    }
}
