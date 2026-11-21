// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Data;

namespace RPF.DataGridPropertyRegistration.Tests;

/// <summary>Checks transfer of a shared proposed value between replacement controls.</summary>
public sealed class BindingGroupSharedProposalTests
{
    /// <summary>A replacement two-way binding adopts the proposed value and can commit it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementBindingAdoptsAndCommitsProposal()
    {
        var model = new Model();
        var group = new BindingGroup { SharesProposedValues = true };
        var panel = new StackPanel { DataContext = model, BindingGroup = group };
        var first = new CheckBox();
        _ = panel.Children.Add(first);
        var expression = BindingOperations.SetBinding(first, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });
        group.BeginEdit();
        first.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        await Assert.That(model.Enabled).IsFalse();
        await Assert.That(group.TryGetValue(model, nameof(Model.Enabled), out var pending) && pending is true).IsTrue();

        panel.Children.Remove(first);
        var retainedFound = group.TryGetValue(model, nameof(Model.Enabled), out var retained);
        var detail = $"retained={retained}, dirty={expression.IsDirty}, status={expression.Status}, " +
            $"member={expression.BindingGroup is not null}, count={group.BindingExpressions.Count}, checked={first.IsChecked}";
        await Assert.That(retainedFound && retained is true).IsTrue().Because(detail);
        var second = new CheckBox();
        _ = panel.Children.Add(second);
        var replacement = BindingOperations.SetBinding(second, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });
        await Assert.That(second.IsChecked is true).IsTrue();
        await Assert.That(replacement.IsDirty).IsTrue();
        await Assert.That(model.Enabled).IsFalse();
        await Assert.That(group.CommitEdit()).IsTrue();
        await Assert.That(model.Enabled).IsTrue();
    }

    /// <summary>A binding attached before its control joins the tree also adopts the proposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementBindingAttachedBeforeParentAdoptsProposal()
    {
        var model = new Model();
        var group = new BindingGroup { SharesProposedValues = true };
        var panel = new StackPanel { DataContext = model, BindingGroup = group };
        var first = new CheckBox();
        _ = panel.Children.Add(first);
        _ = BindingOperations.SetBinding(first, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });
        group.BeginEdit();
        first.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        panel.Children.Remove(first);
        var replacement = new CheckBox();
        var expression = BindingOperations.SetBinding(replacement, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });
        _ = panel.Children.Add(replacement);

        await Assert.That(replacement.IsChecked is true).IsTrue();
        await Assert.That(expression.IsDirty).IsTrue();
        await Assert.That(group.CommitEdit()).IsTrue();
        await Assert.That(model.Enabled).IsTrue();
    }

    /// <summary>Unshared proposals do not move to a replacement editor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementDoesNotAdoptWhenSharingIsDisabled()
    {
        var model = new Model();
        var group = new BindingGroup();
        var panel = new StackPanel { DataContext = model, BindingGroup = group };
        var first = new CheckBox();
        _ = panel.Children.Add(first);
        _ = BindingOperations.SetBinding(first, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });
        group.BeginEdit();
        first.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        panel.Children.Remove(first);
        var replacement = new CheckBox();
        _ = panel.Children.Add(replacement);
        _ = BindingOperations.SetBinding(replacement, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });

        await Assert.That(replacement.IsChecked is false).IsTrue();
        await Assert.That(group.CommitEdit()).IsTrue();
        await Assert.That(model.Enabled).IsFalse();
    }

    /// <summary>A proposal belongs to its original item, not another item with the same property.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacementForAnotherItemDoesNotAdoptProposal()
    {
        var firstModel = new Model();
        var secondModel = new Model();
        var group = new BindingGroup { SharesProposedValues = true };
        var panel = new StackPanel { DataContext = firstModel, BindingGroup = group };
        var first = new CheckBox();
        _ = panel.Children.Add(first);
        _ = BindingOperations.SetBinding(first, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });
        group.BeginEdit();
        first.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        panel.Children.Remove(first);
        panel.DataContext = secondModel;
        var replacement = new CheckBox();
        _ = panel.Children.Add(replacement);
        _ = BindingOperations.SetBinding(replacement, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });

        await Assert.That(replacement.IsChecked is false).IsTrue();
        await Assert.That(secondModel.Enabled).IsFalse();
    }

    /// <summary>Cancelling a handed-off proposal restores the unchanged source value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelRestoresReplacementAndSource()
    {
        var model = new Model();
        var group = new BindingGroup { SharesProposedValues = true };
        var panel = new StackPanel { DataContext = model, BindingGroup = group };
        var first = new CheckBox();
        _ = panel.Children.Add(first);
        _ = BindingOperations.SetBinding(first, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });
        group.BeginEdit();
        first.SetCurrentValue(ToggleButton.IsCheckedProperty, true);
        panel.Children.Remove(first);
        var replacement = new CheckBox();
        _ = panel.Children.Add(replacement);
        _ = BindingOperations.SetBinding(replacement, ToggleButton.IsCheckedProperty, new Binding(nameof(Model.Enabled)) { Mode = BindingMode.TwoWay });
        group.CancelEdit();

        await Assert.That(replacement.IsChecked is false).IsTrue();
        await Assert.That(model.Enabled).IsFalse();
    }

    /// <summary>A writable source property.</summary>
    private sealed class Model
    {
        /// <summary>Gets or sets the pending value.</summary>
        public bool Enabled { get; set; }
    }
}
