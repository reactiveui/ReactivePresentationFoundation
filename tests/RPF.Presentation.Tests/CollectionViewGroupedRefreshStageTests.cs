// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native callback-visible grouped refresh stages and accepted reentrancy.</summary>
public sealed class CollectionViewGroupedRefreshStageTests
{
    /// <summary>A complete normal-refresh trace verified against native WPF on both target frameworks.</summary>
    private const string NormalTrace = """
changing:False|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False
old[A]:count|0:A1,A2,B1:A:0/2[A1,A2];B:1/1[B1]:-1:A2:False:False
old[A]:Reset|0:B1:A:0/0[];B:1/1[B1]:-1:A2:False:False
old[B]:count|0:B1:A:0/0[];B:0/1[B1]:-1:A2:False:False
old[B]:Reset|0::A:0/0[];B:0/0[]:-1:A2:False:False
root:Reset|0:::-1:A2:False:False
root:Add|0::A:0/0[]:-1:A2:False:False
new[A]:count|0::A:1/0[]:-1:A2:False:False
new[A]:Add|1:A1:A:1/1[A1]:-1:A2:False:False
root:Add|1:A1:A:1/1[A1];B:0/0[]:-1:A2:False:False
new[B]:count|1:A1:A:1/1[A1];B:1/0[]:-1:A2:False:False
new[B]:Add|2:A1,B1:A:1/1[A1];B:1/1[B1]:-1:A2:False:False
new[A]:count|2:A1,B1:A:2/1[A1];B:1/1[B1]:-1:A2:False:False
new[A]:Add|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:-1:A2:False:False
view:Reset|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:1:A2:False:False
prop:Count|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:1:A2:False:False
changed|3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:1:A2:False:False
""";

    /// <summary>Refresh exposes partially cleared and partially rebuilt groups to observers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupedRefreshPublishesEachIntermediateStage()
    {
        var scenario = new Scenario("none");
        scenario.View.Refresh();
        await Assert.That(string.Join('\n', scenario.Trace)).IsEqualTo(NormalTrace);
    }

    /// <summary>Source additions and nested refreshes use the currently published partial group tree.</summary>
    /// <param name="mode">The callback and mutation to exercise.</param>
    /// <param name="mutationState">The state immediately after the callback mutation.</param>
    /// <param name="finalState">The final callback-visible state.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("reset-add", "1:C1:RAW:C1:-1::True:False", "5:C1,A1,A2,B1,C1:RAW:C1;A:2/2[A1,A2];B:1/1[B1];C:1/1[C1]:2:A2:False:False")]
    [Arguments("add-add", "1:C1:A:0/0[];C:1/1[C1]:-1::True:False", "4:A1,A2,C1,B1:A:2/2[A1,A2];C:1/1[C1];B:1/1[B1]:1:A2:False:False")]
    [Arguments("oldcount-add", "1:A1,A2,B1,C1:A:0/2[A1,A2];B:1/1[B1];RAW:C1:-1::True:False", "5:A1,A2,B1,C1:A:2/2[A1,A2];B:1/1[B1];C:1/1[C1]:1:A2:False:False")]
    [Arguments("newcount-add", "1:C1:A:1/0[];C:1/1[C1]:-1::True:False", "4:A1,A2,C1,B1:A:2/2[A1,A2];C:1/1[C1];B:1/1[B1]:1:A2:False:False")]
    [Arguments("reset-refresh", "3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:1:A2:False:False", "6:A1,A2,A1,A2,B1,B1:A:4/4[A1,A2,A1,A2];B:2/2[B1,B1]:1:A2:False:False")]
    [Arguments("add-refresh", "3:A1,A2,B1:A:2/2[A1,A2];B:1/1[B1]:1:A2:False:False", "6:A1,A2,B1,B1:A:2/2[A1,A2];B:2/2[B1,B1]:1:A2:False:False")]
    public async Task GroupedRefreshAcceptsReentrantMutation(string mode, string mutationState, string finalState)
    {
        var scenario = new Scenario(mode);
        scenario.View.Refresh();
        await Assert.That(scenario.MutationState).IsEqualTo(mutationState);
        await Assert.That(scenario.Snapshot()).IsEqualTo(finalState);
    }

    /// <summary>Owns an independent grouped view and records callback snapshots.</summary>
    private sealed class Scenario
    {
        /// <summary>The callback mutation mode.</summary>
        private readonly string _mode;

        /// <summary>The mutable source.</summary>
        private readonly ObservableCollection<Item> _source = [new("A1", "A"), new("B1", "B"), new("A2", "A")];

        /// <summary>Whether the one-shot mutation is still pending.</summary>
        private bool _armed = true;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="mode">The callback mutation mode.</param>
        public Scenario(string mode)
        {
            _mode = mode;
            View = new(_source);
            View.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Item.Key)));
            _ = View.MoveCurrentToPosition(1);
            foreach (var item in View.Groups!)
            {
                Watch((CollectionViewGroup)item, "old");
            }

            ((INotifyCollectionChanged)View.Groups!).CollectionChanged += (_, args) =>
            {
                Record($"root:{args.Action}");
                if (args.NewItems is not null)
                {
                    foreach (var item in args.NewItems)
                    {
                        if (item is CollectionViewGroup group)
                        {
                            Watch(group, "new");
                        }
                    }
                }

                Mutate(args.Action == NotifyCollectionChangedAction.Reset ? "reset" : "add");
            };
            ((INotifyCollectionChanged)View).CollectionChanged += (_, args) => Record($"view:{args.Action}");
            View.CurrentChanging += (_, args) => Record($"changing:{args.IsCancelable}");
            View.CurrentChanged += (_, _) => Record("changed");
            ((INotifyPropertyChanged)View).PropertyChanged += (_, args) => Record($"prop:{args.PropertyName}");
        }

        /// <summary>Gets the observed view.</summary>
        public ListCollectionView View { get; }

        /// <summary>Gets the ordered callback snapshots.</summary>
        public List<string> Trace { get; } = [];

        /// <summary>Gets the state immediately after the one-shot mutation.</summary>
        public string? MutationState { get; private set; }

        /// <summary>Captures count, enumeration, tree, and currency independently.</summary>
        /// <returns>The native callback snapshot.</returns>
        public string Snapshot()
        {
            var groups = new List<string>();
            foreach (var item in View.Groups!)
            {
                groups.Add(item is CollectionViewGroup group
                    ? $"{group.Name}:{group.ItemCount}/{group.Items.Count}[{string.Join(',', group.Items)}]"
                    : $"RAW:{item}");
            }

            var items = new List<object>();
            foreach (var item in View)
            {
                items.Add(item);
            }

            return $"{View.Count}:{string.Join(',', items)}:{string.Join(';', groups)}:{View.CurrentPosition}:{View.CurrentItem}:{View.IsCurrentBeforeFirst}:{View.IsCurrentAfterLast}";
        }

        /// <summary>Subscribes to the independently published group counters and item collections.</summary>
        /// <param name="group">The group to observe.</param>
        /// <param name="age">Whether the group predates refresh.</param>
        private void Watch(CollectionViewGroup group, string age)
        {
            ((INotifyPropertyChanged)group).PropertyChanged += (_, args) =>
            {
                if (args.PropertyName != nameof(CollectionViewGroup.ItemCount))
                {
                    return;
                }

                Record($"{age}[{group.Name}]:count");
                Mutate($"{age}count");
            };
            ((INotifyCollectionChanged)group.Items).CollectionChanged += (_, args) => Record($"{age}[{group.Name}]:{args.Action}");
        }

        /// <summary>Runs the selected mutation once inside the selected callback.</summary>
        /// <param name="stage">The callback currently running.</param>
        private void Mutate(string stage)
        {
            if (!_armed || !_mode.StartsWith($"{stage}-", StringComparison.Ordinal))
            {
                return;
            }

            _armed = false;
            if (_mode.EndsWith("-add", StringComparison.Ordinal))
            {
                _source.Add(new("C1", "C"));
            }
            else
            {
                View.Refresh();
            }

            MutationState = Snapshot();
        }

        /// <summary>Records an event and its complete callback-visible state.</summary>
        /// <param name="name">The callback name.</param>
        private void Record(string name) => Trace.Add($"{name}|{Snapshot()}");
    }

    /// <summary>A named source item with a stable grouping key.</summary>
    /// <param name="Name">The display name.</param>
    /// <param name="Key">The grouping key.</param>
    private sealed record Item(string Name, string Key)
    {
        /// <summary>Returns the source item's display name.</summary>
        /// <returns>The display name.</returns>
        public override string ToString() => Name;
    }
}
