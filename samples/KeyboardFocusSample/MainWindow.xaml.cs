using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace KeyboardFocusSample;

public partial class MainWindow : System.Windows.Window
{
    private const int MaximumEventEntries = 8;

    private readonly List<string> _focusEvents = [];

    private readonly Run _inlineFocusTarget = new("focusable inline content") { Focusable = true };

    private bool _redirectingFocus;

    public MainWindow()
    {
        InitializeComponent();
        ConfigureDocument();
        Track(NameEntry);
        Track(DetailsEntry);
        Track(SubmitButton);
        NameEntry.LostFocus += OnNameLostFocus;
        KeyUp += OnWindowKeyUp;
        Loaded += OnLoaded;
    }

    private void ConfigureDocument()
    {
        var paragraph = new Paragraph();
        paragraph.Inlines.Add(new Run("The document contains a "));
        paragraph.Inlines.Add(_inlineFocusTarget);
        paragraph.Inlines.Add(new Run(" that shares the keyboard focus manager with visual controls."));
        var document = new FlowDocument();
        document.Blocks.Add(paragraph);
        DocumentHost.Document = document;
    }

    private void Track(System.Windows.UIElement element)
    {
        element.GotFocus += OnTrackedGotFocus;
        element.LostFocus += OnTrackedLostFocus;
    }

    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        _ = Keyboard.Focus(NameEntry);
        Record("Loaded -> Keyboard.Focus(NameEntry)");
    }

    private void OnTrackedGotFocus(object sender, System.Windows.RoutedEventArgs e) => Record($"GotFocus {Describe(sender)}");

    private void OnTrackedLostFocus(object sender, System.Windows.RoutedEventArgs e) => Record($"LostFocus {Describe(sender)}");

    private void OnNameLostFocus(object sender, System.Windows.RoutedEventArgs e)
    {
        if (_redirectingFocus || RedirectNameLoss.IsChecked != true || !DetailsEntry.IsEnabled || DetailsEntry.Visibility != System.Windows.Visibility.Visible)
        {
            return;
        }

        _redirectingFocus = true;
        try
        {
            var accepted = DetailsEntry.Focus();
            Record($"Reentrant redirect -> DetailsEntry accepted={accepted}");
        }
        finally
        {
            _redirectingFocus = false;
        }
    }

    private void OnWindowKeyUp(object sender, KeyEventArgs e) => Record($"KeyUp {e.Key} modifiers={Keyboard.Modifiers}");

    private void OnFocusName(object sender, System.Windows.RoutedEventArgs e)
    {
        var selected = Keyboard.Focus(NameEntry);
        Record($"Keyboard.Focus(NameEntry) selected={Describe(selected)}");
    }

    private void OnFocusDetails(object sender, System.Windows.RoutedEventArgs e)
    {
        var accepted = DetailsEntry.Focus();
        Record($"UIElement.Focus(DetailsEntry) accepted={accepted}");
    }

    private void OnFocusInline(object sender, System.Windows.RoutedEventArgs e)
    {
        var accepted = _inlineFocusTarget.Focus();
        Record($"ContentElement.Focus(Run) accepted={accepted}");
    }

    private void OnToggleName(object sender, System.Windows.RoutedEventArgs e)
    {
        NameEntry.IsEnabled = EnableNameEntry.IsChecked == true;
        Record($"NameEntry enabled={NameEntry.IsEnabled}");
        RecordSettled("NameEntry eligibility");
    }

    private void OnToggleDetails(object sender, System.Windows.RoutedEventArgs e)
    {
        DetailsEntry.Visibility = ShowDetailsEntry.IsChecked == true ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        Record($"DetailsEntry visibility={DetailsEntry.Visibility}");
        RecordSettled("DetailsEntry eligibility");
    }

    private void OnSubmit(object sender, System.Windows.RoutedEventArgs e) => Record($"Submit from {Describe(Keyboard.FocusedElement)}");

    private void OnReset(object sender, System.Windows.RoutedEventArgs e)
    {
        EnableNameEntry.IsChecked = true;
        ShowDetailsEntry.IsChecked = true;
        RedirectNameLoss.IsChecked = false;
        NameEntry.IsEnabled = true;
        DetailsEntry.Visibility = System.Windows.Visibility.Visible;
        _focusEvents.Clear();
        _ = Keyboard.Focus(NameEntry);
        Record("Scenario reset -> NameEntry");
    }

    private void Record(string value)
    {
        _focusEvents.Add(value);
        if (_focusEvents.Count > MaximumEventEntries)
        {
            _focusEvents.RemoveAt(0);
        }

        FocusStatus.Text = $"Focused: {Describe(Keyboard.FocusedElement)} | " +
            $"Name={NameEntry.IsKeyboardFocused} | Details={DetailsEntry.IsKeyboardFocused} | " +
            $"Submit={SubmitButton.IsKeyboardFocused} | Inline={_inlineFocusTarget.IsKeyboardFocused}";
        EventLog.Text = "Events: " + string.Join(" -> ", _focusEvents);
    }

    private void RecordSettled(string operation) =>
        _ = Dispatcher.BeginInvoke(
            (Action)(() => Record($"{operation} settled -> {Describe(Keyboard.FocusedElement)}")),
            DispatcherPriority.ContextIdle);

    private string Describe(object? value) =>
        ReferenceEquals(value, NameEntry) ? nameof(NameEntry) :
        ReferenceEquals(value, DetailsEntry) ? nameof(DetailsEntry) :
        ReferenceEquals(value, SubmitButton) ? nameof(SubmitButton) :
        ReferenceEquals(value, _inlineFocusTarget) ? "InlineRun" :
        value?.GetType().Name ?? "none";
}
