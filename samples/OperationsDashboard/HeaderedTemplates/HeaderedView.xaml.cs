// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace HeaderedTemplateVisualSample;

/// <summary>Demonstrates WPF-compatible template selection through several composed controls.</summary>
public partial class HeaderedView : System.Windows.Controls.UserControl
{
    /// <summary>The number of items in the deterministic scenario.</summary>
    private const int ItemCount = 3;

    /// <summary>The initial critical progress.</summary>
    private const double CriticalProgress = 92;

    /// <summary>The initial routine progress.</summary>
    private const double RoutineProgress = 48;

    /// <summary>The completed progress.</summary>
    private const double CompletedProgress = 100;

    /// <summary>The replacement critical progress.</summary>
    private const double ReplacementProgress = 73;

    /// <summary>The live item source shared by each selector host.</summary>
    private readonly System.Collections.ObjectModel.ObservableCollection<QueueItem> _items = [];

    /// <summary>The normal resource-backed selector.</summary>
    private readonly QueueItemTemplateSelector _selector;

    /// <summary>A selector with critical and routine views exchanged.</summary>
    private readonly QueueItemTemplateSelector _alternateSelector;

    /// <summary>Initializes a new instance of the <see cref="HeaderedView"/> class.</summary>
    public HeaderedView()
    {
        InitializeComponent();
        _selector = (QueueItemTemplateSelector)Resources["QueueSelector"];
        ConfigureSelector(_selector, reversed: false);
        _alternateSelector = new();
        ConfigureSelector(_alternateSelector, reversed: true);
        Queue.ItemsSource = _items;
        SelectionQueue.ItemsSource = _items;
        QueueChoice.ItemsSource = _items;
        SelectionQueue.SelectionChanged += (_, _) => SelectedPreview.Content = SelectionQueue.SelectedItem;
        Loaded += OnLoaded;
        ResetItems();
    }

    /// <summary>Counts view instances below one visual root.</summary>
    /// <typeparam name="T">The view type.</typeparam>
    /// <param name="root">The visual root.</param>
    /// <returns>The number of matching descendants.</returns>
    private static int CountViews<T>(System.Windows.DependencyObject root)
        where T : System.Windows.DependencyObject
    {
        var count = root is T ? 1 : 0;
        for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            count += CountViews<T>(System.Windows.Media.VisualTreeHelper.GetChild(root, index));
        }

        return count;
    }

    /// <summary>Checks the replacement model and its identity.</summary>
    /// <param name="replacement">The new model.</param>
    /// <param name="original">The replaced model.</param>
    /// <returns>Whether the replacement matches the scenario.</returns>
    private static bool IsReplacementValid(QueueItem replacement, QueueItem original) =>
        !ReferenceEquals(replacement, original) && replacement.State == QueueState.Critical &&
        replacement.Title == "Retest Windows and Linux" && replacement.Owner == "Dee" &&
        BitConverter.DoubleToInt64Bits(replacement.Progress) == BitConverter.DoubleToInt64Bits(ReplacementProgress);

    /// <summary>Checks the identities and titles restored by reset.</summary>
    /// <param name="reset">The reset models.</param>
    /// <param name="initial">The original models.</param>
    /// <returns>Whether reset created matching new models.</returns>
    private static bool IsResetValid(QueueItem[] reset, QueueItem[] initial) =>
        reset.Length == ItemCount && !ReferenceEquals(reset[0], initial[0]) &&
        !ReferenceEquals(reset[1], initial[1]) && !ReferenceEquals(reset[2], initial[2]) &&
        reset[0].Title == initial[0].Title && reset[1].Title == initial[1].Title && reset[2].Title == initial[2].Title;

    /// <summary>Checks whether a visual has the expected state-specific view type.</summary>
    /// <param name="root">The visual to inspect.</param>
    /// <param name="state">The model state.</param>
    /// <param name="reversed">Whether critical and routine views are exchanged.</param>
    /// <returns>Whether the type matches.</returns>
    private static bool MatchesView(System.Windows.DependencyObject root, QueueState state, bool reversed) => state switch
    {
        QueueState.Critical => reversed ? root is RoutineQueueItemView : root is CriticalQueueItemView,
        QueueState.Routine => reversed ? root is CriticalQueueItemView : root is RoutineQueueItemView,
        QueueState.Completed => root is CompletedQueueItemView,
        _ => false,
    };

    /// <summary>Finds the expected state-specific view and its bound title and owner beneath a host.</summary>
    /// <param name="root">A realized item container or selected presentation.</param>
    /// <param name="item">The expected model instance.</param>
    /// <param name="reversed">Whether critical and routine views are exchanged.</param>
    /// <returns>Whether the expected view and bound content are present.</returns>
    private static bool ObserveItem(System.Windows.DependencyObject? root, QueueItem item, bool reversed)
    {
        if (root is null)
        {
            return false;
        }

        var matchesView = MatchesView(root, item.State, reversed);
        if (matchesView && root is System.Windows.FrameworkElement element && ReferenceEquals(element.DataContext, item))
        {
            return ContainsText(root, item.Title) && ContainsText(root, item.Owner);
        }

        for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (ObserveItem(System.Windows.Media.VisualTreeHelper.GetChild(root, index), item, reversed))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds a text block whose rendered text matches an expected value.</summary>
    /// <param name="root">The visual subtree to inspect.</param>
    /// <param name="text">The expected text.</param>
    /// <returns>Whether a matching text block was found.</returns>
    private static bool ContainsText(System.Windows.DependencyObject root, string text)
    {
        if (root is System.Windows.Controls.TextBlock block && block.Text == text)
        {
            return true;
        }

        for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); index++)
        {
            if (ContainsText(System.Windows.Media.VisualTreeHelper.GetChild(root, index), text))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Moves a realized item while retaining its data identity.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void MoveFirst(object sender, System.Windows.RoutedEventArgs args)
    {
        _items.Move(0, _items.Count - 1);
        QueueChoice.SelectedIndex = 0;
        SelectionQueue.SelectedIndex = 0;
        UpdateReceipt("Moved first item");
    }

    /// <summary>Replaces a routine item with a critical item so every selector host re-evaluates it.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void ReplaceRoutine(object sender, System.Windows.RoutedEventArgs args) => ReplaceRoutineItem();

    /// <summary>Replaces the selector instance and refreshes existing generated containers.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void SwapSelector(object sender, System.Windows.RoutedEventArgs args)
    {
        ApplySelector(ReferenceEquals(Queue.ItemTemplateSelector, _selector) ? _alternateSelector : _selector);
        UpdateReceipt("Replaced selector");
    }

    /// <summary>Restores the initial mixed-priority queue.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void ResetQueue(object sender, System.Windows.RoutedEventArgs args)
    {
        ApplySelector(_selector);
        ResetItems();
        UpdateReceipt("Reset mixed queue");
    }

    /// <summary>Runs the complete scenario from a known baseline.</summary>
    /// <param name="sender">The invoking button.</param>
    /// <param name="args">The routed click event.</param>
    private void RunFullScenarioClick(object sender, System.Windows.RoutedEventArgs args)
    {
        ApplySelector(_selector);
        ResetItems();
        RunFullScenario();
    }

    /// <summary>Runs the automatic parity scenario after the initial visual tree is loaded.</summary>
    /// <param name="sender">The loaded view.</param>
    /// <param name="args">The routed event.</param>
    private void OnLoaded(object sender, System.Windows.RoutedEventArgs args)
    {
        Loaded -= OnLoaded;
        var full = string.Equals(Environment.GetEnvironmentVariable("RPF_TEMPLATE_SELECTOR_SCENARIO"), "full", StringComparison.OrdinalIgnoreCase) ||
            Environment.GetCommandLineArgs().Contains("--full", StringComparer.OrdinalIgnoreCase);
        if (!full)
        {
            UpdateReceipt("Initial selector layout");
            return;
        }

        RunFullScenario();
    }

    /// <summary>Configures a selector from XAML-created DataTemplate resources.</summary>
    /// <param name="selector">The selector to configure.</param>
    /// <param name="reversed">Whether critical and routine templates are exchanged.</param>
    private void ConfigureSelector(QueueItemTemplateSelector selector, bool reversed)
    {
        var critical = (System.Windows.DataTemplate)Resources["CriticalTemplate"];
        var routine = (System.Windows.DataTemplate)Resources["RoutineTemplate"];
        selector.CriticalTemplate = reversed ? routine : critical;
        selector.RoutineTemplate = reversed ? critical : routine;
        selector.CompletedTemplate = (System.Windows.DataTemplate)Resources["CompletedTemplate"];
    }

    /// <summary>Applies one selector to the items, selected preview, and combo face.</summary>
    /// <param name="selector">The shared selector.</param>
    private void ApplySelector(QueueItemTemplateSelector selector)
    {
        Queue.ItemTemplateSelector = selector;
        SelectionQueue.ItemTemplateSelector = selector;
        SelectedPreview.ContentTemplateSelector = selector;
        QueueChoice.ItemTemplateSelector = selector;
    }

    /// <summary>Restores three stable model states and initial selection.</summary>
    private void ResetItems()
    {
        _items.Clear();
        _items.Add(new("Restore Linux renderer", "Ari", CriticalProgress, QueueState.Critical));
        _items.Add(new("Exercise selector fallback", "Bea", RoutineProgress, QueueState.Routine));
        _items.Add(new("Publish compatibility receipt", "Cam", CompletedProgress, QueueState.Completed));
        SelectionQueue.SelectedIndex = 0;
        QueueChoice.SelectedIndex = 0;
        SelectedPreview.Content = _items[0];
    }

    /// <summary>Replaces the routine occurrence without mutating selector inputs in place.</summary>
    private void ReplaceRoutineItem()
    {
        for (var index = 0; index < _items.Count; index++)
        {
            if (_items[index].State != QueueState.Routine)
            {
                continue;
            }

            _items[index] = new("Retest Windows and Linux", "Dee", ReplacementProgress, QueueState.Critical);
            UpdateReceipt("Replaced routine item");
            return;
        }
    }

    /// <summary>Exercises move, replace, selector replacement, reset, and composed selection paths.</summary>
    private void RunFullScenario()
    {
        var initial = new QueueItem[_items.Count];
        _items.CopyTo(initial, 0);
        var pass = ObserveHosts(initial, reversed: false, observeComboFace: true);
        _items.Move(0, _items.Count - 1);
        SelectionQueue.SelectedIndex = 0;
        QueueChoice.SelectedIndex = 0;
        SelectedPreview.Content = _items[0];
        QueueItem[] moved = [initial[1], initial[2], initial[0]];
        pass &= ObserveHosts(moved, reversed: false, observeComboFace: true);

        ReplaceRoutineItem();
        var replacement = _items[0];
        SelectionQueue.SelectedIndex = 0;
        QueueChoice.SelectedIndex = 0;
        SelectedPreview.Content = replacement;
        QueueItem[] replaced = [replacement, initial[2], initial[0]];
        pass &= IsReplacementValid(replacement, initial[1]);
        pass &= ObserveHosts(replaced, reversed: false, observeComboFace: true);

        ApplySelector(_alternateSelector);
        pass &= ObserveHosts(replaced, reversed: true, observeComboFace: false);

        ApplySelector(_selector);
        ResetItems();
        var reset = new QueueItem[_items.Count];
        _items.CopyTo(reset, 0);
        pass &= IsResetValid(reset, initial);
        pass &= ObserveHosts(reset, reversed: false, observeComboFace: true);
        UpdateReceipt(pass ? "Full move, replace, selector swap, reset, and composed-host scenario" : "Full scenario mismatch", pass);
    }

    /// <summary>Checks each realized item host and the selected presentations against the expected identities.</summary>
    /// <param name="expected">Items in their expected order.</param>
    /// <param name="reversed">Whether the alternate selector is active.</param>
    /// <param name="observeComboFace">Whether to check the combo's closed selection face.</param>
    /// <returns>Whether every observed host presents the expected data and view.</returns>
    private bool ObserveHosts(QueueItem[] expected, bool reversed, bool observeComboFace)
    {
        UpdateLayout();
        if (!HasExpectedCounts(expected.Length))
        {
            return false;
        }

        for (var index = 0; index < expected.Length; index++)
        {
            if (!ObserveHostItem(index, expected[index], reversed))
            {
                return false;
            }
        }

        return ReferenceEquals(SelectionQueue.SelectedItem, expected[0]) &&
            ReferenceEquals(QueueChoice.SelectedItem, expected[0]) &&
            ReferenceEquals(SelectedPreview.Content, expected[0]) &&
            ObserveItem(SelectedPreview, expected[0], reversed) &&
            (!observeComboFace || ObserveItem(QueueChoice, expected[0], reversed));
    }

    /// <summary>Checks the number of items across all hosts.</summary>
    /// <param name="count">The expected count.</param>
    /// <returns>Whether all counts match.</returns>
    private bool HasExpectedCounts(int count) =>
        count == ItemCount && _items.Count == count && Queue.Items.Count == count &&
        SelectionQueue.Items.Count == count && QueueChoice.Items.Count == count;

    /// <summary>Checks one item across the composed hosts.</summary>
    /// <param name="index">The item index.</param>
    /// <param name="item">The expected model.</param>
    /// <param name="reversed">Whether the alternate selector is active.</param>
    /// <returns>Whether all hosts present the expected item.</returns>
    private bool ObserveHostItem(int index, QueueItem item, bool reversed) =>
        ReferenceEquals(_items[index], item) && ReferenceEquals(Queue.Items[index], item) &&
        ReferenceEquals(SelectionQueue.Items[index], item) && ReferenceEquals(QueueChoice.Items[index], item) &&
        ObserveItem(Queue.ItemContainerGenerator.ContainerFromIndex(index), item, reversed) &&
        ObserveItem(SelectionQueue.ItemContainerGenerator.ContainerFromIndex(index), item, reversed);

    /// <summary>Counts reusable view instances in this sample's visual tree.</summary>
    /// <typeparam name="T">The view type.</typeparam>
    /// <returns>The number of realized descendants.</returns>
    private int CountViews<T>()
        where T : System.Windows.DependencyObject => CountViews<T>(this);

    /// <summary>Publishes a semantic receipt for interactive and automated runs.</summary>
    /// <param name="operation">The last operation.</param>
    /// <param name="pass">Whether the accumulated scenario passed.</param>
    private void UpdateReceipt(string operation, bool pass = true)
    {
        UpdateLayout();
        var critical = CountViews<CriticalQueueItemView>();
        var routine = CountViews<RoutineQueueItemView>();
        var completed = CountViews<CompletedQueueItemView>();
        Status.Text = $"{operation}: {(pass ? "PASS" : "FAIL")} | items={_items.Count} | critical={critical} | routine={routine} | completed={completed}";
    }
}
