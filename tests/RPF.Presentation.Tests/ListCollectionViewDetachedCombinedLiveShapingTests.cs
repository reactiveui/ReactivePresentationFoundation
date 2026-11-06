// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks combined live-shaping modes after source detachment.</summary>
public sealed partial class ListCollectionViewDetachedLiveShapingTests
{
    /// <summary>Matches native combined-mode live-shaping results.</summary>
    /// <param name="modes">The enabled mode initials.</param>
    /// <param name="synchronized">Whether the source is synchronized.</param>
    /// <param name="admit">Whether the changed item enters the filter.</param>
    /// <param name="error">The expected exception type name.</param>
    /// <param name="items">The expected item names.</param>
    /// <param name="groups">The expected group count, or minus one.</param>
    /// <param name="events">The expected collection notifications.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("sf", false, true, "", "ba", -1, "Add:0:-1")]
    [Arguments("sf", true, true, "", "ba", -1, "Add:0:-1")]
    [Arguments("sg", false, true, "", "ba", 2, "Add:0:-1;Remove:-1:2")]
    [Arguments("sg", true, true, "", "ba", 2, "Add:0:-1;Remove:-1:2")]
    [Arguments("fg", false, true, "NullReferenceException", "a", 1, "")]
    [Arguments("fg", true, true, "", "ab", 2, "Add:1:-1")]
    [Arguments("sfg", false, true, "", "ba", 2, "Add:0:-1")]
    [Arguments("sfg", true, true, "", "ba", 2, "Add:0:-1")]
    [Arguments("sf", false, false, "", "a", -1, "Move:1:0;Remove:-1:1")]
    [Arguments("sf", true, false, "", "a", -1, "Move:1:0;Remove:-1:1")]
    [Arguments("sg", false, false, "", "ab", 2, "Add:2:-1;Remove:-1:0")]
    [Arguments("sg", true, false, "", "ab", 2, "Add:2:-1;Remove:-1:0")]
    [Arguments("fg", false, false, "", "a", 1, "Remove:-1:1")]
    [Arguments("fg", true, false, "", "a", 1, "Remove:-1:1")]
    [Arguments("sfg", false, false, "", "a", 1, "Remove:-1:0")]
    [Arguments("sfg", true, false, "", "a", 1, "Remove:-1:0")]
    public Task DetachedCombinedModesMatchNative(string modes, bool synchronized, bool admit, string error, string items, int groups, string events) =>
        CheckCombinedModes(modes, synchronized, admit, (error, items, groups, events), true);

    /// <summary>Matches native combined-mode live-shaping results.</summary>
    /// <param name="modes">The enabled mode initials.</param>
    /// <param name="synchronized">Whether the source is synchronized.</param>
    /// <param name="admit">Whether the changed item enters the filter.</param>
    /// <param name="error">The expected exception type name.</param>
    /// <param name="items">The expected item names.</param>
    /// <param name="groups">The expected group count, or minus one.</param>
    /// <param name="events">The expected collection notifications.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("sf", false, true, "", "ba", -1, "Add:0:-1")]
    [Arguments("sf", true, true, "", "ba", -1, "Add:0:-1")]
    [Arguments("sg", false, true, "", "ba", 2, "Add:0:-1;Remove:-1:2")]
    [Arguments("sg", true, true, "", "ba", 2, "Add:0:-1;Remove:-1:2")]
    [Arguments("fg", false, true, "", "ab", 2, "Add:1:-1")]
    [Arguments("fg", true, true, "", "ab", 2, "Add:1:-1")]
    [Arguments("sfg", false, true, "", "ba", 2, "Add:0:-1")]
    [Arguments("sfg", true, true, "", "ba", 2, "Add:0:-1")]
    [Arguments("sf", false, false, "", "a", -1, "Move:1:0;Remove:-1:1")]
    [Arguments("sf", true, false, "", "a", -1, "Move:1:0;Remove:-1:1")]
    [Arguments("sg", false, false, "", "ab", 2, "Add:2:-1;Remove:-1:0")]
    [Arguments("sg", true, false, "", "ab", 2, "Add:2:-1;Remove:-1:0")]
    [Arguments("fg", false, false, "", "a", 1, "Remove:-1:1")]
    [Arguments("fg", true, false, "", "a", 1, "Remove:-1:1")]
    [Arguments("sfg", false, false, "", "a", 1, "Remove:-1:0")]
    [Arguments("sfg", true, false, "", "a", 1, "Remove:-1:0")]
    public Task AttachedCombinedModesMatchNative(string modes, bool synchronized, bool admit, string error, string items, int groups, string events) =>
        CheckCombinedModes(modes, synchronized, admit, (error, items, groups, events), false);

    /// <summary>Runs the selected combined-mode scenario.</summary>
    /// <param name="modes">The enabled mode initials.</param>
    /// <param name="synchronized">Whether the source is synchronized.</param>
    /// <param name="admit">Whether the item enters the filter.</param>
    /// <param name="expected">The native result and notifications.</param>
    /// <param name="detached">Whether the view is detached first.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckCombinedModes(string modes, bool synchronized, bool admit, (string Error, string Items, int Groups, string Events) expected, bool detached)
    {
        var first = new Row("a", 1);
        var second = new Row("b", admit ? SecondValue : 0);
        var source = new ObservableCollection<Row> { first, second };
        var gate = new object();
        if (synchronized)
        {
            BindingOperations.EnableCollectionSynchronization(source, gate);
        }

        var view = new ListCollectionView(source);
        ConfigureCombined(view, modes);
        var changes = new List<string>();
        ((INotifyCollectionChanged)view).CollectionChanged += (_, args) => changes.Add($"{args.Action}:{args.NewStartingIndex}:{args.OldStartingIndex}");
        try
        {
            if (detached)
            {
                view.DetachFromSourceCollection();
            }

            var failure = Capture(() =>
            {
                second.Value = admit ? 0 : SecondValue;
                view.Dispatcher.Pump();
            });
            await Assert.That(failure?.GetType().Name ?? string.Empty).IsEqualTo(expected.Error);
            await Assert.That(first.Subscribers).IsEqualTo(1);
            await Assert.That(second.Subscribers).IsEqualTo(1);
            await Assert.That(Names(view)).IsEqualTo(expected.Items);
            await Assert.That(view.Groups?.Count ?? -1).IsEqualTo(expected.Groups);
            await Assert.That(string.Join(';', changes)).IsEqualTo(expected.Events);
        }
        finally
        {
            view.DetachFromSourceCollection();
            BindingOperations.DisableCollectionSynchronization(source);
            GC.KeepAlive(gate);
        }
    }

    /// <summary>Configures each selected live-shaping mode in native probe order.</summary>
    /// <param name="view">The collection view.</param>
    /// <param name="modes">The enabled mode initials.</param>
    private static void ConfigureCombined(ListCollectionView view, string modes)
    {
        if (modes.Contains('s'))
        {
            view.SortDescriptions.Add(new(nameof(Row.Value), ListSortDirection.Ascending));
            view.IsLiveSorting = true;
        }

        if (modes.Contains('f'))
        {
            view.Filter = static item => ((Row)item).Value < SecondValue;
            view.LiveFilteringProperties.Add(nameof(Row.Value));
            view.IsLiveFiltering = true;
        }

        if (!modes.Contains('g'))
        {
            return;
        }

        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Row.Value)));
        view.IsLiveGrouping = true;
    }
}
