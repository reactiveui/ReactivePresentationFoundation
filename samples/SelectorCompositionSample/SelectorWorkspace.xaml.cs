// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace SelectorCompositionSample;

/// <summary>Composes three reusable selector views around one independent data model.</summary>
public partial class SelectorWorkspace : UserControl
{
    /// <summary>The initial selected item index.</summary>
    private const int InitialIndex = 0;

    /// <summary>The second item index used for reverse value and reset checks.</summary>
    private const int SecondIndex = 1;

    /// <summary>The third item index used for model and keyboard checks.</summary>
    private const int ThirdIndex = 2;

    /// <summary>The index reached after inserting before the third item.</summary>
    private const int ShiftedThirdIndex = 3;

    /// <summary>The identifier assigned to the deterministic inserted item.</summary>
    private const int InsertedId = 4;

    /// <summary>The identifier assigned to the deterministic replacement item.</summary>
    private const int ReplacementId = 5;

    /// <summary>The repeated-item identifier.</summary>
    private const int RepeatedId = 10;

    /// <summary>The distinct item between duplicate occurrences.</summary>
    private const int MiddleId = 11;

    /// <summary>The item inserted before duplicate occurrences.</summary>
    private const int PrefixId = 12;

    /// <summary>The item replacing an unselected duplicate occurrence.</summary>
    private const int DuplicateReplacementId = 13;

    /// <summary>The first identifier available to interactive inserts.</summary>
    private const int LiveInsertBaseId = 100;

    /// <summary>The number of selection binding expressions captured per selector.</summary>
    private const int BindingExpressionsPerSelector = 3;

    /// <summary>The initial plan item identifier.</summary>
    private const int PlanId = 1;

    /// <summary>The build item identifier.</summary>
    private const int BuildId = 2;

    /// <summary>The verification item identifier.</summary>
    private const int VerifyId = 3;

    /// <summary>Stores the independent state inherited by the nested views.</summary>
    private readonly SelectionWorkspaceModel _model = new();

    /// <summary>Initializes a new instance of the <see cref="SelectorWorkspace"/> class.</summary>
    public SelectorWorkspace()
    {
        InitializeComponent();
        DataContext = _model;
        ResetData();
    }

    /// <summary>Gets the independent workspace state.</summary>
    public SelectionWorkspaceModel Model => _model;

    /// <summary>Gets the detailed most recent compatibility receipt.</summary>
    public string LastReceipt { get; private set; } = "Not run";

    /// <summary>Names the independently composed workspace.</summary>
    /// <param name="name">The visible label.</param>
    public void Configure(string name) => WorkspaceTitle.Text = name;

    /// <summary>Returns keyboard focus to the data-backed combo for physical input validation.</summary>
    /// <returns>Whether the focus request succeeded.</returns>
    public bool FocusCombo() => ComboView.Selection.Focus();

    /// <summary>Verifies bindings, collection mutation, explicit containers and repeated data occurrences.</summary>
    /// <param name="name">The stable receipt name.</param>
    /// <returns>Whether all independently recorded checks passed.</returns>
    public async Task<bool> RunScenarioAsync(string name)
    {
        var checks = new List<(string Name, bool Passed)>();
        var expressions = await VerifyInitialAndMutationAsync(checks);
        await VerifyInputAndDuplicatesAsync(checks);
        await VerifyResetAndBindingsAsync(checks, expressions);
        var pass = SelectorScenarioChecks.AllPassed(checks);
        LastReceipt = SelectorScenarioChecks.BuildReceipt(name, pass, checks);
        ScenarioStatus.Text = LastReceipt;
        return pass;
    }

    /// <summary>Verifies initial containers, two-way selection and live collection mutation.</summary>
    /// <param name="checks">The accumulated semantic checks.</param>
    /// <returns>The binding expressions that must survive later operations.</returns>
    private async Task<BindingExpression?[]> VerifyInitialAndMutationAsync(List<(string Name, bool Passed)> checks)
    {
        ResetData();
        ListView.Containers.SetCurrentValue(Selector.SelectedIndexProperty, InitialIndex);
        ComboView.Containers.SetCurrentValue(Selector.SelectedIndexProperty, InitialIndex);
        TabView.Containers.SetCurrentValue(Selector.SelectedIndexProperty, InitialIndex);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var expressions = CaptureBindings();
        checks.Add(("initial-containers", InitialContainersSelected()));

        _model.SelectedItem = _model.Entries[ThirdIndex];
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("reverse-item", Matches(_model.Entries[ThirdIndex], ThirdIndex)));

        _model.ComboValue = _model.Entries[SecondIndex].Id;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("reverse-value", Matches(_model.Entries[SecondIndex], SecondIndex)));

        _model.ListIndex = InitialIndex;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("reverse-index", Matches(_model.Entries[InitialIndex], InitialIndex)));

        await VerifyCollectionMutationAsync(checks);
        return expressions;
    }

    /// <summary>Verifies that the selected occurrence follows insert, move, remove and replace notifications.</summary>
    /// <param name="checks">The accumulated semantic checks.</param>
    /// <returns>The asynchronous verification operation.</returns>
    private async Task VerifyCollectionMutationAsync(List<(string Name, bool Passed)> checks)
    {
        ComboView.Selection.SetCurrentValue(Selector.SelectedIndexProperty, ThirdIndex);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var selected = _model.Entries[ThirdIndex];
        checks.Add(("control-to-model", Matches(selected, ThirdIndex)));

        _model.Entries.Insert(InitialIndex, new(InsertedId, "Inserted", "Inserted before the selected occurrence."));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("insert", Matches(selected, ShiftedThirdIndex)));

        _model.Entries.Move(ShiftedThirdIndex, SecondIndex);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("move", Matches(selected, SecondIndex)));

        _model.Entries.RemoveAt(InitialIndex);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("remove", Matches(selected, InitialIndex)));

        _model.Entries[ThirdIndex] = new(ReplacementId, "Replacement", "Replaces an unselected item without changing the selected row.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("replace", Matches(selected, InitialIndex)));
    }

    /// <summary>Verifies routed navigation, eligibility filtering and duplicate occurrence tracking.</summary>
    /// <param name="checks">The accumulated semantic checks.</param>
    /// <returns>The asynchronous verification operation.</returns>
    private async Task VerifyInputAndDuplicatesAsync(List<(string Name, bool Passed)> checks)
    {
        var keyboard = SelectorScenarioChecks.SendKey(ComboView.Selection, Key.End);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("routed-keyboard", keyboard && Matches(_model.Entries[ThirdIndex], ThirdIndex)));

        var listKey = SelectorScenarioChecks.SendKey(ListView.Containers, Key.End);
        var comboKey = SelectorScenarioChecks.SendKey(ComboView.Containers, Key.End);
        var tabTarget = TabView.Containers.Items[InitialIndex] as UIElement ??
            throw new InvalidOperationException("The explicit tab item must be a UIElement.");
        var tabKey = SelectorScenarioChecks.SendKey(tabTarget, Key.End);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("list-container-navigation", listKey && ListView.LastContainerSelected));
        checks.Add(("combo-container-navigation", comboKey && ComboView.LastContainerSelected));
        checks.Add(("tab-container-navigation", tabKey && TabView.LastContainerSelected));
        checks.Add(("duplicate-occurrence", await VerifyDuplicateOccurrenceAsync()));
    }

    /// <summary>Verifies empty/reset notifications and binding-expression retention.</summary>
    /// <param name="checks">The accumulated semantic checks.</param>
    /// <param name="expressions">The original binding expressions.</param>
    /// <returns>The asynchronous verification operation.</returns>
    private async Task VerifyResetAndBindingsAsync(
        List<(string Name, bool Passed)> checks,
        BindingExpression?[] expressions)
    {
        _model.Entries.Clear();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("reset-empty", ListView.Selection.Items.Count is 0 && ComboView.Selection.Items.Count is 0 && TabView.Selection.Items.Count is 0));
        ResetData();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        _model.SelectedItem = _model.Entries[SecondIndex];
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        checks.Add(("reset-rebind", Matches(_model.Entries[SecondIndex], SecondIndex)));

        checks.Add(("binding-retention", SelectorScenarioChecks.BindingsRetained(expressions, CaptureBindings())));
    }

    /// <summary>Captures the actual expression instances to detect replacement by selector interactions.</summary>
    /// <returns>All nine selection expressions.</returns>
    private BindingExpression?[] CaptureBindings()
    {
        Selector[] selectors = [ListView.Selection, ComboView.Selection, TabView.Selection];
        var expressions = new BindingExpression?[selectors.Length * BindingExpressionsPerSelector];
        var expressionIndex = 0;
        foreach (var selector in selectors)
        {
            expressions[expressionIndex] = BindingOperations.GetBindingExpression(selector, Selector.SelectedItemProperty);
            expressionIndex++;
            expressions[expressionIndex] = BindingOperations.GetBindingExpression(selector, Selector.SelectedIndexProperty);
            expressionIndex++;
            expressions[expressionIndex] = BindingOperations.GetBindingExpression(selector, Selector.SelectedValueProperty);
            expressionIndex++;
        }

        return expressions;
    }

    /// <summary>Gets whether all initially selected explicit containers are active.</summary>
    /// <returns>Whether every reusable view reports its first container selected.</returns>
    private bool InitialContainersSelected() =>
        ListView.InitialContainerSelected && ComboView.InitialContainerSelected && TabView.InitialContainerSelected;

    /// <summary>Checks shared item identity and each independent value/index binding projection.</summary>
    /// <param name="entry">The required selected data object.</param>
    /// <param name="index">Its required position.</param>
    /// <returns>Whether all three actual selectors and source projections agree.</returns>
    private bool Matches(SelectionEntry entry, int index) =>
        ReferenceEquals(_model.SelectedItem, entry) &&
        SelectorScenarioChecks.SelectorMatches(ListView.Selection, entry, index) &&
        SelectorScenarioChecks.SelectorMatches(ComboView.Selection, entry, index) &&
        SelectorScenarioChecks.SelectorMatches(TabView.Selection, entry, index) &&
        ProjectionMatches(entry, index);

    /// <summary>Checks every independent model index and value projection.</summary>
    /// <param name="entry">The required selected item.</param>
    /// <param name="index">The required index.</param>
    /// <returns>Whether all two-way projections agree.</returns>
    private bool ProjectionMatches(SelectionEntry entry, int index) =>
        _model.ListIndex == index && _model.ComboIndex == index && _model.TabIndex == index &&
        Equals(_model.ListValue, entry.Id) && Equals(_model.ComboValue, entry.Id) && Equals(_model.TabValue, entry.Id);

    /// <summary>Tracks one repeated object occurrence rather than looking up its first equal value.</summary>
    /// <returns>Whether the selected duplicate survives each source operation.</returns>
    private async Task<bool> VerifyDuplicateOccurrenceAsync()
    {
        var repeated = new SelectionEntry(RepeatedId, "Repeated", "The same object appears twice.");
        System.Collections.ObjectModel.ObservableCollection<SelectionEntry> entries =
            [repeated, new(MiddleId, "Middle", "A distinct object."), repeated];
        var combo = ComboView.Duplicates;
        combo.ItemsSource = entries;
        combo.SetCurrentValue(Selector.SelectedIndexProperty, ThirdIndex);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var pass = SelectorScenarioChecks.DuplicateMatches(combo, repeated, ThirdIndex);
        entries.Insert(InitialIndex, new(PrefixId, "Prefix", "Inserted before both duplicates."));
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        pass &= SelectorScenarioChecks.DuplicateMatches(combo, repeated, ShiftedThirdIndex);
        entries.Move(ShiftedThirdIndex, SecondIndex);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        pass &= SelectorScenarioChecks.DuplicateMatches(combo, repeated, SecondIndex);
        entries.RemoveAt(InitialIndex);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        pass &= SelectorScenarioChecks.DuplicateMatches(combo, repeated, InitialIndex);
        entries[ThirdIndex] = new(DuplicateReplacementId, "Replaced", "An unselected occurrence was replaced.");
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        return pass && SelectorScenarioChecks.DuplicateMatches(combo, repeated, InitialIndex);
    }

    /// <summary>Restores data while keeping the observable source object and every binding alive.</summary>
    private void ResetData()
    {
        _model.Entries.Clear();
        _model.Entries.Add(new(PlanId, "Plan", "Plan the work with one shared selected data object."));
        _model.Entries.Add(new(BuildId, "Build", "Build the same source for Windows WPF, Windows RPF and Linux RPF."));
        _model.Entries.Add(new(VerifyId, "Verify", "Verify advanced templates, mutation, input and isolated reusable controls."));
        _model.SelectedItem = _model.Entries[InitialIndex];
    }

    /// <summary>Demonstrates selection initiated by the shared view model.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnSelectLast(object sender, RoutedEventArgs args)
    {
        if (_model.Entries.Count == 0)
        {
            return;
        }

        _model.SelectedItem = _model.Entries[^1];
    }

    /// <summary>Demonstrates a live insertion before the current selection.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnInsertRow(object sender, RoutedEventArgs args) =>
        _model.Entries.Insert(InitialIndex, new(LiveInsertBaseId + _model.Entries.Count, "Live insert", "Inserted by the user."));

    /// <summary>Restores the initial data.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed event.</param>
    private void OnReset(object sender, RoutedEventArgs args) => ResetData();
}
