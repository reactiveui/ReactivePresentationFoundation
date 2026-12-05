// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an unnamed multi-binding joins the implicit group of its data context the way WPF decides it: child by child, with the direction of each child.</summary>
public sealed class MultiBindingImplicitGroupTests
{
    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: a two-way child that resolves through the data context joins the group of the data context.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task WritingChildThroughTheDataContextJoinsTheGroup()
    {
        var (group, expression) = Create(BindingMode.TwoWay, BindingMode.TwoWay, BindingMode.TwoWay);

        await Assert.That(expression.BindingGroup).IsSameReferenceAs(group);
        await Assert.That(group.BindingExpressions.Contains(expression)).IsTrue();
    }

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: a child is reflective only when the multi-binding is too, so a one-way multi-binding does not join.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TwoWayChildrenOfAOneWayMultiBindingDoNotJoin()
    {
        var (group, expression) = Create(BindingMode.OneWay, BindingMode.TwoWay, BindingMode.TwoWay);

        await Assert.That(expression.BindingGroup).IsNull();
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(0);
    }

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: a child whose direction is Default follows the metadata of the target property, not the mode of the multi-binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultChildFollowsTheTargetPropertyMetadata()
    {
        var (group, expression) = Create(BindingMode.TwoWay, BindingMode.Default, BindingMode.Default, FrameworkElement.TagProperty);

        await Assert.That(expression.BindingGroup).IsNull();
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(0);
    }

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: one-way children never decide, even beside a two-way multi-binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task OneWayChildrenDoNotJoin()
    {
        var (group, expression) = Create(BindingMode.TwoWay, BindingMode.OneWay, BindingMode.OneWay);

        await Assert.That(expression.BindingGroup).IsNull();
        await Assert.That(group.BindingExpressions.Count).IsEqualTo(0);
    }

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: a child with its own source does not decide, a later child through the data context does.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LaterChildThroughTheDataContextDecides()
    {
        var source = new PersonSource();
        var group = new BindingGroup();
        var owner = new Grid { BindingGroup = group, DataContext = source };
        var target = new TextBox();
        _ = owner.Children.Add(target);
        var definition = CreateDefinition(BindingMode.TwoWay);
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Source = new PersonSource(), Mode = BindingMode.TwoWay });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Mode = BindingMode.TwoWay });
        var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        await Assert.That(expression.BindingGroup).IsSameReferenceAs(group);
    }

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: children that all have their own source never join.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildrenWithTheirOwnSourceDoNotJoin()
    {
        var source = new PersonSource();
        var group = new BindingGroup();
        var owner = new Grid { BindingGroup = group, DataContext = source };
        var target = new TextBox();
        _ = owner.Children.Add(target);
        var definition = CreateDefinition(BindingMode.TwoWay);
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Source = source, Mode = BindingMode.TwoWay });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Source = source, Mode = BindingMode.TwoWay });
        var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        await Assert.That(expression.BindingGroup).IsNull();
    }

    /// <summary>Covers MultiBindingExpression.FindImplicitBindingGroup: a target that differs in data context from the owner of the group does not join.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TargetWithAnotherDataContextDoesNotJoin()
    {
        var group = new BindingGroup();
        var owner = new Grid { BindingGroup = group, DataContext = new PersonSource() };
        var target = new TextBox { DataContext = new PersonSource() };
        _ = owner.Children.Add(target);
        var definition = CreateDefinition(BindingMode.TwoWay);
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Mode = BindingMode.TwoWay });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Mode = BindingMode.TwoWay });
        var expression = (MultiBindingExpression)target.SetBinding(TextBox.TextProperty, definition);

        await Assert.That(expression.BindingGroup).IsNull();
    }

    /// <summary>Builds an owner with an implicit group, a target bound to a multi-binding over both names, and returns the group and the expression.</summary>
    /// <param name="multiMode">The mode of the multi-binding.</param>
    /// <param name="firstMode">The mode of the first child.</param>
    /// <param name="lastMode">The mode of the second child.</param>
    /// <param name="property">The target property, or null for the text of a text box.</param>
    /// <returns>The group and the expression.</returns>
    private static (BindingGroup Group, MultiBindingExpression Expression) Create(
        BindingMode multiMode,
        BindingMode firstMode,
        BindingMode lastMode,
        DependencyProperty? property = null)
    {
        var group = new BindingGroup();
        var owner = new Grid { BindingGroup = group, DataContext = new PersonSource() };
        var target = new TextBox();
        _ = owner.Children.Add(target);
        var definition = CreateDefinition(multiMode);
        definition.Bindings.Add(new Binding(nameof(PersonSource.FirstName)) { Mode = firstMode });
        definition.Bindings.Add(new Binding(nameof(PersonSource.LastName)) { Mode = lastMode });
        var expression = (MultiBindingExpression)target.SetBinding(property ?? TextBox.TextProperty, definition);
        return (group, expression);
    }

    /// <summary>Creates a multi-binding without children.</summary>
    /// <param name="mode">The mode of the multi-binding.</param>
    /// <returns>The definition.</returns>
    private static MultiBinding CreateDefinition(BindingMode mode) => new() { Converter = new NameConverter(), Mode = mode };

    /// <summary>Holds a first name and a last name.</summary>
    private sealed class PersonSource
    {
        /// <summary>Gets or sets the first name.</summary>
        public string FirstName { get; set; } = "Ada";

        /// <summary>Gets or sets the last name.</summary>
        public string LastName { get; set; } = "Lovelace";
    }

    /// <summary>Joins and splits a name with a bar.</summary>
    private sealed class NameConverter : IMultiValueConverter
    {
        /// <summary>The number of parts of a name.</summary>
        private const int NameParts = 2;

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            var parts = ((string)value).Split('|', NameParts);
            return parts.Length == NameParts ? [parts[0], parts[1]] : [Binding.DoNothing, Binding.DoNothing];
        }
    }
}
