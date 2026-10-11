// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace KeyboardFocusSample;

/// <summary>Hosts shared WPF and RPF keyboard focus and navigation scenarios.</summary>
public partial class MainWindow : System.Windows.Window
{
    /// <summary>The number of recent focus events retained in the visible receipt.</summary>
    private const int MaximumEventEntries = 8;

    /// <summary>The recent routed focus-event descriptions.</summary>
    private readonly List<string> _focusEvents = [];

    /// <summary>The focusable nonvisual content target.</summary>
    private readonly Run _inlineFocusTarget = new("focusable inline content") { Focusable = true };

    /// <summary>Indicates that the reentrant lost-focus redirect is active.</summary>
    private bool _redirectingFocus;

    /// <summary>Initializes a new instance of the <see cref="MainWindow"/> class.</summary>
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

    /// <summary>Creates a document containing a focusable content element.</summary>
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

    /// <summary>Subscribes one visual element to the focus event receipt.</summary>
    /// <param name="element">The element to observe.</param>
    private void Track(System.Windows.UIElement element)
    {
        element.GotFocus += OnTrackedGotFocus;
        element.LostFocus += OnTrackedLostFocus;
    }

    /// <summary>Establishes initial focus and starts the requested deterministic scenario.</summary>
    /// <param name="sender">The loaded window.</param>
    /// <param name="args">The routed event data.</param>
    private void OnLoaded(object sender, System.Windows.RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        _ = Keyboard.Focus(NameEntry);
        Record("Loaded -> Keyboard.Focus(NameEntry)");
        var runFull = string.Equals(
            Environment.GetEnvironmentVariable("RPF_KEYBOARD_NAVIGATION_SCENARIO"),
            "full",
            StringComparison.OrdinalIgnoreCase) ||
            Environment.GetCommandLineArgs().Contains("--full", StringComparer.OrdinalIgnoreCase);
        if (!runFull)
        {
            return;
        }

        _ = Dispatcher.BeginInvoke((Action)RunFullScenario, DispatcherPriority.ApplicationIdle);
    }

    /// <summary>Records acquisition of focus by a tracked element.</summary>
    /// <param name="sender">The focused element.</param>
    /// <param name="args">The routed event data.</param>
    private void OnTrackedGotFocus(object sender, System.Windows.RoutedEventArgs args) =>
        Record($"GotFocus {Describe(sender)}");

    /// <summary>Records loss of focus by a tracked element.</summary>
    /// <param name="sender">The element losing focus.</param>
    /// <param name="args">The routed event data.</param>
    private void OnTrackedLostFocus(object sender, System.Windows.RoutedEventArgs args) =>
        Record($"LostFocus {Describe(sender)}");

    /// <summary>Optionally redirects a name-field focus loss to the details field.</summary>
    /// <param name="sender">The name field.</param>
    /// <param name="args">The routed event data.</param>
    private void OnNameLostFocus(object sender, System.Windows.RoutedEventArgs args)
    {
        if (_redirectingFocus || RedirectNameLoss.IsChecked != true ||
            !DetailsEntry.IsEnabled || DetailsEntry.Visibility != System.Windows.Visibility.Visible)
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

    /// <summary>Records physical key release and modifier state.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="args">The keyboard event data.</param>
    private void OnWindowKeyUp(object sender, KeyEventArgs args) =>
        Record($"KeyUp {args.Key} modifiers={Keyboard.Modifiers}");

    /// <summary>Requests focus through the static keyboard API.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnFocusName(object sender, System.Windows.RoutedEventArgs args)
    {
        var selected = Keyboard.Focus(NameEntry);
        Record($"Keyboard.Focus(NameEntry) selected={Describe(selected)}");
    }

    /// <summary>Requests focus through <see cref="System.Windows.UIElement.Focus"/>.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnFocusDetails(object sender, System.Windows.RoutedEventArgs args)
    {
        var accepted = DetailsEntry.Focus();
        Record($"UIElement.Focus(DetailsEntry) accepted={accepted}");
    }

    /// <summary>Requests focus through <see cref="System.Windows.ContentElement.Focus"/>.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnFocusInline(object sender, System.Windows.RoutedEventArgs args)
    {
        var accepted = _inlineFocusTarget.Focus();
        Record($"ContentElement.Focus(Run) accepted={accepted}");
    }

    /// <summary>Updates name-field eligibility.</summary>
    /// <param name="sender">The option control.</param>
    /// <param name="args">The routed event data.</param>
    private void OnToggleName(object sender, System.Windows.RoutedEventArgs args)
    {
        NameEntry.IsEnabled = EnableNameEntry.IsChecked == true;
        Record($"NameEntry enabled={NameEntry.IsEnabled}");
        RecordSettled("NameEntry eligibility");
    }

    /// <summary>Updates details-field visibility.</summary>
    /// <param name="sender">The option control.</param>
    /// <param name="args">The routed event data.</param>
    private void OnToggleDetails(object sender, System.Windows.RoutedEventArgs args)
    {
        DetailsEntry.Visibility = ShowDetailsEntry.IsChecked == true
            ? System.Windows.Visibility.Visible
            : System.Windows.Visibility.Collapsed;
        Record($"DetailsEntry visibility={DetailsEntry.Visibility}");
        RecordSettled("DetailsEntry eligibility");
    }

    /// <summary>Records the focus target that invoked Submit.</summary>
    /// <param name="sender">The submit button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnSubmit(object sender, System.Windows.RoutedEventArgs args) =>
        Record($"Submit from {Describe(Keyboard.FocusedElement)}");

    /// <summary>Runs every deterministic compatibility scenario.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnRunFullScenario(object sender, System.Windows.RoutedEventArgs args) => RunFullScenario();

    /// <summary>Runs the complete focus and navigation scenario and publishes one receipt.</summary>
    private void RunFullScenario()
    {
        UpdateLayout();
        var lifecyclePass = RunLifecycleScenario();
        var tabOrderPass = TabOrderView.RunScenario();
        var focusScopePass = FocusScopeView.RunScenario();
        var containerPass = ContainerView.RunScenario();
        var directionalPass = DirectionalView.RunScenario();
        var pass = lifecyclePass && tabOrderPass && focusScopePass && containerPass && directionalPass;
        var state = pass ? "PASS" : "FAIL";
        FullScenarioStatus.Text = string.Join(
            " | ",
            $"Full keyboard navigation scenario: {state}",
            $"lifecycle={lifecyclePass}",
            $"tab-order={tabOrderPass}",
            $"focus-scopes={focusScopePass}",
            $"containers={containerPass}",
            $"directional={directionalPass}");
        Record($"Full parity scenario -> {state}");
    }

    /// <summary>Verifies visual, content, eligibility and tab focus paths.</summary>
    /// <returns>Whether each focus path reached the expected element.</returns>
    private bool RunLifecycleScenario()
    {
        var nameAccepted = NameEntry.Focus();
        var detailsMoved = NameEntry.MoveFocus(new(FocusNavigationDirection.Next));
        var detailsSelected = DetailsEntry.IsKeyboardFocused;
        var submitMoved = DetailsEntry.MoveFocus(new(FocusNavigationDirection.Next));
        var submitSelected = SubmitButton.IsKeyboardFocused;
        var inlineAccepted = _inlineFocusTarget.Focus();
        var inlineSelected = _inlineFocusTarget.IsKeyboardFocused;
        return nameAccepted && detailsMoved && detailsSelected && submitMoved &&
            submitSelected && inlineAccepted && inlineSelected;
    }

    /// <summary>Restores the interactive lifecycle scenario.</summary>
    /// <param name="sender">The command button.</param>
    /// <param name="args">The routed event data.</param>
    private void OnReset(object sender, System.Windows.RoutedEventArgs args)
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

    /// <summary>Adds one observation and refreshes the visible focus receipt.</summary>
    /// <param name="value">The observation text.</param>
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
        EventLog.Text = $"Events: {string.Join(" -> ", _focusEvents)}";
    }

    /// <summary>Records eligibility after deferred dispatcher focus cleanup.</summary>
    /// <param name="operation">The operation whose settled state is reported.</param>
    private void RecordSettled(string operation) =>
        _ = Dispatcher.BeginInvoke(
            (Action)(() => Record($"{operation} settled -> {Describe(Keyboard.FocusedElement)}")),
            DispatcherPriority.ContextIdle);

    /// <summary>Returns a stable display name for known sample focus targets.</summary>
    /// <param name="value">The object to identify.</param>
    /// <returns>A stable focus-target description.</returns>
    private string Describe(object? value)
    {
        if (ReferenceEquals(value, NameEntry))
        {
            return nameof(NameEntry);
        }

        if (ReferenceEquals(value, DetailsEntry))
        {
            return nameof(DetailsEntry);
        }

        if (ReferenceEquals(value, SubmitButton))
        {
            return nameof(SubmitButton);
        }

        return ReferenceEquals(value, _inlineFocusTarget) ? "InlineRun" : value?.GetType().Name ?? "none";
    }
}
