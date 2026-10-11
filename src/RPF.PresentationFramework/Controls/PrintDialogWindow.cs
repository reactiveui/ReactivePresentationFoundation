// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Printing;

namespace System.Windows.Controls;

/// <summary>
/// The window of <see cref="PrintDialog"/>. WPF shows the print dialog of Windows; RPF builds its own from its controls, so that the
/// dialog is the same on every platform. The user picks a printer, the pages and the copies, and ends with Print, Apply or Cancel.
/// The controls carry names, so that automation and tests can find them.
/// </summary>
internal sealed class PrintDialogWindow
{
    /// <summary>The space between the parts of the dialog.</summary>
    private const double Spacing = 8;

    /// <summary>The space around the content of the dialog.</summary>
    private const double Border = 12;

    /// <summary>The width of the list of printers.</summary>
    private const double PrinterListWidth = 320;

    /// <summary>The width of the short text fields.</summary>
    private const double FieldWidth = 80;

    /// <summary>The width of the buttons.</summary>
    private const double ButtonWidth = 80;

    /// <summary>The name of the group of the page choices.</summary>
    private const string PageGroup = "PrintDialogPages";

    /// <summary>The status of a printer that cannot be asked.</summary>
    private const string Unavailable = "Unavailable";

    /// <summary>The kinds of print queue the dialog lists.</summary>
    private static readonly EnumeratedPrintQueueTypes[] ListedQueues = [EnumeratedPrintQueueTypes.Local, EnumeratedPrintQueueTypes.Connections];

    /// <summary>The values the dialog starts with and stores the choices in.</summary>
    private readonly PrintDialogSettings _settings;

    /// <summary>The print queue the caller supplied, which is never closed here.</summary>
    private readonly PrintQueue? _suppliedQueue;

    /// <summary>The window.</summary>
    private readonly Window _window = new()
    {
        Title = "Print",
        SizeToContent = SizeToContent.WidthAndHeight,
        ResizeMode = ResizeMode.NoResize,
        ShowInTaskbar = false,
        WindowStartupLocation = WindowStartupLocation.CenterScreen,
    };

    /// <summary>The list of printers.</summary>
    private readonly ComboBox _printers = new() { Name = "PrinterList", Width = PrinterListWidth, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>The status of the selected printer.</summary>
    private readonly TextBlock _status = new() { Name = "PrinterStatus" };

    /// <summary>The location of the selected printer.</summary>
    private readonly TextBlock _location = new() { Name = "PrinterLocation" };

    /// <summary>The comment of the selected printer.</summary>
    private readonly TextBlock _comment = new() { Name = "PrinterComment" };

    /// <summary>The choice of all pages.</summary>
    private readonly RadioButton _allPages = new() { Name = "AllPages", Content = "All", GroupName = PageGroup };

    /// <summary>The choice of the selected pages.</summary>
    private readonly RadioButton _selectedPages = new() { Name = "SelectedPages", Content = "Selection", GroupName = PageGroup };

    /// <summary>The choice of the current page.</summary>
    private readonly RadioButton _currentPage = new() { Name = "CurrentPage", Content = "Current page", GroupName = PageGroup };

    /// <summary>The choice of a range of pages.</summary>
    private readonly RadioButton _userPages = new() { Name = "UserPages", Content = "Pages:", GroupName = PageGroup, VerticalAlignment = VerticalAlignment.Center };

    /// <summary>The range of pages.</summary>
    private readonly TextBox _pageRange = new() { Name = "PageRangeText", Width = FieldWidth, Margin = new(Spacing, 0, 0, 0) };

    /// <summary>The number of copies.</summary>
    private readonly TextBox _copies = new() { Name = "CopyCount", Width = FieldWidth, Margin = new(Spacing, 0, 0, 0) };

    /// <summary>Whether the copies are collated.</summary>
    private readonly CheckBox _collate = new() { Name = "Collate", Content = "Collate", Margin = new(0, Spacing, 0, 0) };

    /// <summary>The reason the choices cannot be taken.</summary>
    private readonly TextBlock _error = new() { Name = "ErrorText", Margin = new(0, Spacing, 0, 0) };

    /// <summary>The button that prints.</summary>
    private readonly Button _print = new() { Name = "PrintButton", Content = "Print", IsDefault = true, MinWidth = ButtonWidth };

    /// <summary>The button that gives the dialog up.</summary>
    private readonly Button _cancel = new() { Name = "CancelButton", Content = "Cancel", IsCancel = true, MinWidth = ButtonWidth, Margin = new(Spacing, 0, 0, 0) };

    /// <summary>The button that takes the choices and keeps the dialog open.</summary>
    private readonly Button _apply = new() { Name = "ApplyButton", Content = "Apply", MinWidth = ButtonWidth, Margin = new(Spacing, 0, 0, 0) };

    /// <summary>The button that opens the page with the options the printer supports.</summary>
    private readonly Button _properties = new()
    {
        Name = "PropertiesButton",
        Content = "Properties...",
        MinWidth = ButtonWidth,
        Margin = new(0, Spacing, 0, 0),
        HorizontalAlignment = HorizontalAlignment.Left,
    };

    /// <summary>Stores the print queue of the selected printer; null when there is none or it cannot be opened.</summary>
    private PrintQueue? _queue;

    /// <summary>Stores the options the user chose on the properties page for the selected printer; null while there are none.</summary>
    private List<PrintDialogFeature>? _features;

    /// <summary>Stores whether the choices were taken.</summary>
    private bool _isApplied;

    /// <summary>Stores whether the user chose to print.</summary>
    private bool _isPrinted;

    /// <summary>Initializes a new instance of the <see cref="PrintDialogWindow"/> class.</summary>
    /// <param name="settings">The values the dialog starts with and stores the choices in.</param>
    internal PrintDialogWindow(PrintDialogSettings settings)
    {
        _settings = settings;
        _suppliedQueue = settings.PrintQueue;
        var content = BuildContent();
        _window.Content = content;
        if (Application.CurrentOrNull?.MainWindow is { IsVisible: true } owner)
        {
            _window.Owner = owner;
            _window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        LoadPrinters();
        LoadChoices();
        FitWindow(content);
        _printers.SelectionChanged += (_, _) => SelectPrinter();
        _pageRange.TextChanged += (_, _) => _userPages.IsChecked = _userPages.IsEnabled;
        _properties.Click += (_, _) => OpenProperties();
        _print.Click += (_, _) => Print();
        _apply.Click += (_, _) => _isApplied |= Accept();
        _cancel.Click += (_, _) => _window.DialogResult = false;
    }

    /// <summary>Shows the dialog and returns when the user ends it.</summary>
    /// <returns>How the dialog ended.</returns>
    internal PrintDialogResult Show()
    {
        _ = _window.ShowDialog();
        if (_isPrinted)
        {
            return PrintDialogResult.Print;
        }

        return _isApplied ? PrintDialogResult.Apply : PrintDialogResult.Cancel;
    }

    /// <summary>Reads the names of the printers of this machine.</summary>
    /// <returns>The names; empty when the print system refuses.</returns>
    private static List<string> ReadPrinterNames()
    {
        List<string> names = [];
        try
        {
            using var server = new LocalPrintServer();
            using var queues = server.GetPrintQueues(ListedQueues);
            foreach (var queue in queues)
            {
                names.Add(queue.FullName);
                queue.Dispose();
            }
        }
        catch (PrintSystemException)
        {
            // Without a print system the list stays empty and nothing can be printed.
        }

        return names;
    }

    /// <summary>Opens the print queue of a printer.</summary>
    /// <param name="name">The name of the printer.</param>
    /// <returns>The print queue; null when the print system refuses.</returns>
    private static PrintQueue? OpenQueue(string name)
    {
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

    /// <summary>Describes the state of a printer in a word.</summary>
    /// <param name="queue">The print queue of the printer.</param>
    /// <returns>The state.</returns>
    private static string DescribeStatus(PrintQueue queue)
    {
        if (queue.IsOffline || queue.IsNotAvailable)
        {
            return "Offline";
        }

        if (queue.IsInError)
        {
            return "Error";
        }

        return queue.IsPaused ? "Paused" : "Ready";
    }

    /// <summary>Puts a labeled part of the dialog in a box.</summary>
    /// <param name="header">The label.</param>
    /// <param name="content">The part.</param>
    /// <returns>The box.</returns>
    private static GroupBox Group(string header, UIElement content) => new() { Header = header, Content = content, Margin = new(0, 0, 0, Spacing) };

    /// <summary>Puts elements next to each other.</summary>
    /// <param name="elements">The elements.</param>
    /// <returns>The row.</returns>
    private static StackPanel Row(params ReadOnlySpan<UIElement> elements)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var element in elements)
        {
            _ = row.Children.Add(element);
        }

        return row;
    }

    /// <summary>Puts elements below each other.</summary>
    /// <param name="elements">The elements.</param>
    /// <returns>The column.</returns>
    private static StackPanel Column(params ReadOnlySpan<UIElement> elements)
    {
        var column = new StackPanel();
        foreach (var element in elements)
        {
            _ = column.Children.Add(element);
        }

        return column;
    }

    /// <summary>Builds the content of the window.</summary>
    /// <returns>The content.</returns>
    private StackPanel BuildContent()
    {
        var copiesLabel = new TextBlock { Text = "Number of copies:", VerticalAlignment = VerticalAlignment.Center };
        var buttons = Row(_print, _cancel, _apply);
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        buttons.Margin = new(0, Spacing, 0, 0);
        var content = Column(
            Group("Select printer", Column(_printers, _status, _location, _comment, _properties)),
            Group("Page range", Column(_allPages, _selectedPages, _currentPage, Row(_userPages, _pageRange))),
            Group("Copies", Column(Row(copiesLabel, _copies), _collate)),
            _error,
            buttons);
        content.Margin = new(Border);
        return content;
    }

    /// <summary>Gives the window the size its content asks for. RPF windows do not size themselves to their content yet.</summary>
    /// <param name="content">The content of the window.</param>
    private void FitWindow(StackPanel content)
    {
        content.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        _window.Width = Math.Ceiling(content.DesiredSize.Width);
        _window.Height = Math.Ceiling(content.DesiredSize.Height);
    }

    /// <summary>Fills the list of printers and selects the supplied printer, else the first one.</summary>
    private void LoadPrinters()
    {
        var names = ReadPrinterNames();
        var supplied = _suppliedQueue?.FullName;
        if (supplied is not null && !names.Contains(supplied))
        {
            names.Insert(0, supplied);
        }

        foreach (var name in names)
        {
            _ = _printers.Items.Add(name);
        }

        _printers.SelectedIndex = names.Count == 0 ? -1 : Math.Max(0, supplied is null ? 0 : names.IndexOf(supplied));
        SelectPrinter();
    }

    /// <summary>Shows the values the dialog starts with.</summary>
    private void LoadChoices()
    {
        _selectedPages.IsEnabled = _settings.SelectedPagesEnabled;
        _currentPage.IsEnabled = _settings.CurrentPageEnabled;
        _userPages.IsEnabled = _settings.PageRangeEnabled;
        _pageRange.IsEnabled = _settings.PageRangeEnabled;
        var range = _settings.PageRange;
        _pageRange.Text = _settings.PageRangeSelection == PageRangeSelection.UserPages && _settings.PageRangeEnabled
            ? string.Create(CultureInfo.CurrentCulture, $"{range.PageFrom}-{range.PageTo}")
            : string.Empty;
        var choice = ChoiceFor(_settings.PageRangeSelection);
        (choice.IsEnabled ? choice : _allPages).IsChecked = true;
        _copies.Text = (_settings.PrintTicket?.CopyCount ?? 1).ToString(CultureInfo.CurrentCulture);
        _collate.IsChecked = _settings.PrintTicket?.Collation == Collation.Collated;
    }

    /// <summary>Gets the choice that stands for a selection of pages.</summary>
    /// <param name="selection">The selection.</param>
    /// <returns>The choice.</returns>
    private RadioButton ChoiceFor(PageRangeSelection selection)
    {
        if (selection == PageRangeSelection.UserPages)
        {
            return _userPages;
        }

        if (selection == PageRangeSelection.SelectedPages)
        {
            return _selectedPages;
        }

        return selection == PageRangeSelection.CurrentPage ? _currentPage : _allPages;
    }

    /// <summary>Gets the selection of pages the user chose.</summary>
    /// <returns>The selection.</returns>
    private PageRangeSelection ChosenSelection()
    {
        if (_userPages.IsChecked == true)
        {
            return PageRangeSelection.UserPages;
        }

        if (_selectedPages.IsChecked == true)
        {
            return PageRangeSelection.SelectedPages;
        }

        return _currentPage.IsChecked == true ? PageRangeSelection.CurrentPage : PageRangeSelection.AllPages;
    }

    /// <summary>Gets the print queue of a printer of the list: the supplied one for its own name, else a newly opened one.</summary>
    /// <param name="name">The name of the printer, or null when the list selects none.</param>
    /// <returns>The print queue; null without a name or when the print system refuses.</returns>
    private PrintQueue? QueueFor(string? name)
    {
        if (name is null)
        {
            return null;
        }

        return string.Equals(name, _suppliedQueue?.FullName, StringComparison.Ordinal) ? _suppliedQueue : OpenQueue(name);
    }

    /// <summary>Opens the print queue of the printer the list selects and shows its state.</summary>
    private void SelectPrinter()
    {
        var previous = _queue;
        var name = _printers.SelectedItem as string;
        _queue = QueueFor(name);
        _features = null;
        if (previous is not null && !ReferenceEquals(previous, _queue) && !ReferenceEquals(previous, _suppliedQueue) && !ReferenceEquals(previous, _settings.PrintQueue))
        {
            previous.Dispose();
        }

        ShowPrinter();
        _print.IsEnabled = _queue is not null;
        _apply.IsEnabled = _queue is not null;
        _properties.IsEnabled = _queue is not null;
    }

    /// <summary>Shows the state, the location and the comment of the selected printer.</summary>
    private void ShowPrinter()
    {
        var (status, location, comment) = (Unavailable, string.Empty, string.Empty);
        try
        {
            if (_queue is { } queue)
            {
                (status, location, comment) = (DescribeStatus(queue), queue.Location ?? string.Empty, queue.Comment ?? string.Empty);
            }
        }
        catch (PrintSystemException)
        {
            // A printer that cannot be asked is shown as unavailable.
        }

        _status.Text = $"Status: {status}";
        _location.Text = $"Location: {location}";
        _comment.Text = $"Comment: {comment}";
    }

    /// <summary>Shows the page with the options the selected printer supports and keeps what the user chose there.</summary>
    private void OpenProperties()
    {
        if (_queue is not { } queue)
        {
            return;
        }

        var copies = int.TryParse(_copies.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var count) && count > 0 ? count : 1;
        try
        {
            var ticket = CreatePrintTicket(queue, copies);
            var features = PrintDialogProperties.Create(queue.GetPrintCapabilities(ticket), ticket);
            _error.Text = string.Empty;
            if (new PrintDialogPropertiesWindow(features, _window).Show())
            {
                _features = features;
            }
        }
        catch (PrintSystemException)
        {
            _error.Text = "The printer cannot be asked for its options.";
        }
    }

    /// <summary>Takes the choices and closes the dialog, unless a choice is not valid.</summary>
    private void Print()
    {
        if (!Accept())
        {
            return;
        }

        _isPrinted = true;
        _window.DialogResult = true;
    }

    /// <summary>Checks the choices of the user and stores them in the settings.</summary>
    /// <returns>Whether the choices were valid and stored; when they are not, the dialog says why.</returns>
    private bool Accept()
    {
        if (_queue is not { } queue)
        {
            return false;
        }

        if (!int.TryParse(_copies.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out var copies) || copies < 1)
        {
            _error.Text = "Enter a number of copies of at least 1.";
            return false;
        }

        var selection = ChosenSelection();
        var range = _settings.PageRange;
        if (selection == PageRangeSelection.UserPages && !TryReadPageRange(out range))
        {
            _error.Text = string.Create(CultureInfo.CurrentCulture, $"Enter a page or a range of pages between {_settings.MinPage} and {_settings.MaxPage}, such as 1-5.");
            return false;
        }

        _error.Text = string.Empty;
        _settings.PrintTicket = CreatePrintTicket(queue, copies);
        _settings.PrintQueue = queue;
        _settings.PageRangeSelection = selection;
        _settings.PageRange = range;
        return true;
    }

    /// <summary>Reads the range of pages the user entered: one page, or the first and the last page with a hyphen between them.</summary>
    /// <param name="range">The range.</param>
    /// <returns>Whether the text is a range inside the limits of the dialog.</returns>
    private bool TryReadPageRange(out PageRange range)
    {
        range = default;
        var text = _pageRange.Text.AsSpan().Trim();
        var separator = text.IndexOf('-');
        var first = separator < 0 ? text : text[..separator];
        var last = separator < 0 ? text : text[(separator + 1)..];
        if (!int.TryParse(first.Trim(), NumberStyles.None, CultureInfo.CurrentCulture, out var from)
            || !int.TryParse(last.Trim(), NumberStyles.None, CultureInfo.CurrentCulture, out var to)
            || from < _settings.MinPage
            || to > _settings.MaxPage
            || from > to)
        {
            return false;
        }

        range = new(from, to);
        return true;
    }

    /// <summary>Creates the print ticket for the chosen printer: the supplied print ticket for the supplied printer, else nothing, with the copies of the user, made valid for the printer.</summary>
    /// <param name="queue">The print queue of the chosen printer.</param>
    /// <param name="copies">The number of copies.</param>
    /// <returns>The print ticket.</returns>
    private PrintTicket CreatePrintTicket(PrintQueue queue, int copies)
    {
        var choices = ReferenceEquals(queue, _suppliedQueue) && _settings.PrintTicket is { } supplied ? supplied.Clone() : new PrintTicket();
        choices.CopyCount = copies;
        choices.Collation = _collate.IsChecked == true ? Collation.Collated : Collation.Uncollated;
        if (_features is not null)
        {
            PrintDialogProperties.Apply(_features, choices);
        }

        try
        {
            var defaults = queue.UserPrintTicket ?? queue.DefaultPrintTicket;
            return defaults is null ? choices : queue.MergeAndValidatePrintTicket(defaults, choices).ValidatedPrintTicket;
        }
        catch (PrintSystemException)
        {
            // A printer that cannot check the print ticket gets the choices as they are.
            return choices;
        }
    }
}
