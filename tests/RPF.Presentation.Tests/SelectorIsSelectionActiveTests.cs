// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Checks <see cref="Selector.IsSelectionActiveProperty"/>, which a selector sets while the keyboard focus is within it, as in WPF.</summary>
[NotInParallel]
public sealed class SelectorIsSelectionActiveTests
{
    /// <summary>The side of the button that takes the focus away from the list box.</summary>
    private const double ProbeSize = 10;

    /// <summary>The property is read-only, as in WPF, and a new selector sets it to false itself so that it does not inherit the value of an outer selector.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PropertyIsReadOnlyAndSetLocallyToFalse()
    {
        var list = new ListBox();

        await Assert.That(Selector.IsSelectionActiveProperty.ReadOnly).IsTrue();
        await Assert.That(DependencyPropertyHelper.GetValueSource(list, Selector.IsSelectionActiveProperty).BaseValueSource).IsEqualTo(BaseValueSource.Local);
        await Assert.That(Selector.GetIsSelectionActive(list)).IsFalse();
    }

    /// <summary>The value is true while the keyboard focus is within the selector, reaches its items, and is false again when the focus leaves.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task FocusWithinTheSelectorActivatesItsSelection()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            TextServices.Measurer ??= new BrowserTestTextMeasurer();
            var list = new ListBox { ItemsSource = new[] { "one", "two" } };
            var other = new Button { Width = ProbeSize, Height = ProbeSize };
            var panel = new StackPanel();
            _ = panel.Children.Add(list);
            _ = panel.Children.Add(other);
            var owner = new Window { Content = panel };
            owner.Show();
            ItemsLayout.Run(list);
            var item = (ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0)!;
            var before = Selector.GetIsSelectionActive(item);
            var focused = item.Focus();
            var within = (Selector.GetIsSelectionActive(list), Selector.GetIsSelectionActive(item));
            var moved = other.Focus();
            var after = (Selector.GetIsSelectionActive(list), Selector.GetIsSelectionActive(item));
            owner.Close();
            return (before, focused, within, moved, after);
        });

        await Assert.That(result.before).IsFalse();
        await Assert.That(result.focused).IsTrue();
        await Assert.That(result.within).IsEqualTo((true, true));
        await Assert.That(result.moved).IsTrue();
        await Assert.That(result.after).IsEqualTo((false, false));
    }
}
