// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using RPF.CompiledBindings;
using RPF.Core.CompiledBindings;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a compiled binding as the value of a style setter is evaluated for each element the style applies to, like a binding with a path.</summary>
public sealed class CompiledSetterBindingTests
{
    /// <summary>The index of the last of the items of the list box.</summary>
    private const int Last = 2;

    /// <summary>Verifies each element reads its own data context, follows its changes, and follows a new data context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EachElementFollowsItsDataContext()
    {
        var style = CreateStyle(CreateBinding(BindingMode.OneWay));
        var firstSource = new SelectableItem { IsSelected = true };
        var first = new ListBoxItem { DataContext = firstSource, Style = style };
        var second = new ListBoxItem { DataContext = new SelectableItem(), Style = style };
        var initial = (first.IsSelected, second.IsSelected);

        firstSource.IsSelected = false;
        var changed = first.IsSelected;
        first.DataContext = new SelectableItem { IsSelected = true };
        var replaced = first.IsSelected;
        first.DataContext = null;
        var withoutSource = first.IsSelected;

        await Assert.That(initial).IsEqualTo((true, false));
        await Assert.That(changed).IsFalse();
        await Assert.That(replaced).IsTrue();
        await Assert.That(withoutSource).IsFalse();
    }

    /// <summary>Verifies a two-way compiled binding writes a value the element gives itself back to the source, and a one-way one does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWayBindingWritesTheSource()
    {
        var twoWaySource = new SelectableItem { IsSelected = true };
        var twoWay = new ListBoxItem { DataContext = twoWaySource, Style = CreateStyle(CreateBinding(BindingMode.TwoWay)) };
        var oneWaySource = new SelectableItem { IsSelected = true };
        var oneWay = new ListBoxItem { DataContext = oneWaySource, Style = CreateStyle(CreateBinding(BindingMode.OneWay)) };
        var initial = (twoWay.IsSelected, oneWay.IsSelected);

        twoWay.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        oneWay.SetCurrentValue(ListBoxItem.IsSelectedProperty, false);
        var written = (twoWaySource.IsSelected, oneWaySource.IsSelected);
        twoWaySource.IsSelected = true;
        var fromSource = twoWay.IsSelected;

        await Assert.That(initial).IsEqualTo((true, true));
        await Assert.That(written).IsEqualTo((false, true));
        await Assert.That(fromSource).IsTrue();
    }

    /// <summary>Verifies a binding that names its source uses it for every element, whatever their data context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamedSourceIsUsedForEveryElement()
    {
        var shared = new SelectableItem { IsSelected = true };
        var binding = CreateBinding(BindingMode.OneWay);
        binding.Source = shared;
        var style = CreateStyle(binding);
        var first = new ListBoxItem { DataContext = new SelectableItem(), Style = style };
        var second = new ListBoxItem { Style = style };
        var initial = (first.IsSelected, second.IsSelected);
        shared.IsSelected = false;
        var changed = (first.IsSelected, second.IsSelected);

        await Assert.That(initial).IsEqualTo((true, true));
        await Assert.That(changed).IsEqualTo((false, false));
    }

    /// <summary>Verifies the selection of a list box and its items follow each other through a compiled binding in the item container style.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelectionOfAListBoxReachesItsItems()
    {
        SelectableItem[] items = [new(), new(), new()];
        var list = new ListBox { ItemsSource = items, ItemContainerStyle = CreateStyle(CreateBinding(BindingMode.TwoWay)) };
        _ = list.ItemContainerGenerator.ContainerFromIndex(0);
        list.SelectedIndex = 1;
        var first = (items[0].IsSelected, items[1].IsSelected, items[Last].IsSelected);
        list.SelectedIndex = Last;
        var second = (items[0].IsSelected, items[1].IsSelected, items[Last].IsSelected);
        items[0].IsSelected = true;
        var fromItem = list.SelectedIndex;

        await Assert.That(first).IsEqualTo((false, true, false));
        await Assert.That(second).IsEqualTo((false, false, true));
        await Assert.That(fromItem).IsEqualTo(0);
    }

    /// <summary>Creates a compiled binding to whether an item is selected.</summary>
    /// <param name="mode">The direction of the binding.</param>
    /// <returns>The binding.</returns>
    private static CompiledBinding<bool> CreateBinding(BindingMode mode)
    {
        var binding = CompiledBinding.Create<SelectableItem, bool>(
            static item => CompiledBindingValue.From(item.IsSelected),
            static (item, value) =>
            {
                item.IsSelected = value;
                return true;
            },
            static (item, observer) => observer.Observe(item, nameof(SelectableItem.IsSelected)));
        binding.Mode = mode;
        return binding;
    }

    /// <summary>Creates a style for a list box item that binds whether it is selected.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(BindingBase binding)
    {
        var style = new Style(typeof(ListBoxItem));
        style.Setters.Add(new Setter(ListBoxItem.IsSelectedProperty, binding));
        return style;
    }
}
