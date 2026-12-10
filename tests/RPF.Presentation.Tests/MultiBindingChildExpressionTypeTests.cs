// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the children of a multi-binding are <see cref="BindingExpression"/> instances as in WPF.</summary>
public sealed class MultiBindingChildExpressionTypeTests
{
    /// <summary>The first source value.</summary>
    private const string FirstValue = "a";

    /// <summary>The second source value.</summary>
    private const string SecondValue = "b";

    /// <summary>The number of children of the multi-binding.</summary>
    private const int ChildCount = 2;

    /// <summary>Covers MultiBindingExpression.BindingExpressions: each child is a single-source expression with its own definition and source.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ChildrenAreBindingExpressionsWithTheirOwnDefinitionAndSource()
    {
        var first = new Holder(FirstValue);
        var second = new Holder(SecondValue);
        var firstBinding = new Binding(nameof(Holder.Value)) { Source = first };
        var secondBinding = new Binding(nameof(Holder.Value)) { Source = second };
        var definition = new MultiBinding { Converter = new JoinConverter() };
        definition.Bindings.Add(firstBinding);
        definition.Bindings.Add(secondBinding);
        var target = new TextBlock();

        using var expression = (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, definition);

        await Assert.That(expression.BindingExpressions.Count).IsEqualTo(ChildCount);
        await Assert.That(expression.BindingExpressions[0]).IsTypeOf<BindingExpression>();
        var child = (BindingExpression)expression.BindingExpressions[1];
        await Assert.That(child.ParentBinding).IsSameReferenceAs(secondBinding);
        await Assert.That(child.DataItem).IsSameReferenceAs(second);
        await Assert.That(child.ResolvedSource).IsSameReferenceAs(second);
        await Assert.That(child.ResolvedSourcePropertyName).IsEqualTo(nameof(Holder.Value));
        await Assert.That(child.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(child.BindingGroup).IsNull();
        await Assert.That(target.Text).IsEqualTo("a|b");
    }

    /// <summary>Covers BindingExpression.UpdateTarget: refreshing a child expression refreshes the multi-binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UpdatingTheTargetOfAChildRefreshesTheMultiBinding()
    {
        var first = new Holder(FirstValue);
        var second = new Holder(SecondValue);
        var definition = new MultiBinding { Converter = new JoinConverter() };
        definition.Bindings.Add(new Binding(nameof(Holder.Value)) { Source = first, Mode = BindingMode.OneTime });
        definition.Bindings.Add(new Binding(nameof(Holder.Value)) { Source = second });
        var target = new TextBlock();
        using var expression = (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, definition);
        first.Value = "c";
        var before = target.Text;

        ((BindingExpression)expression.BindingExpressions[0]).UpdateTarget();

        await Assert.That(before).IsEqualTo("a|b");
        await Assert.That(target.Text).IsEqualTo("c|b");
    }

    /// <summary>Covers MultiBindingExpression.Dispose: disposing the multi-binding detaches its child expressions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DisposingTheMultiBindingDetachesTheChildren()
    {
        var definition = new MultiBinding { Converter = new JoinConverter() };
        definition.Bindings.Add(new Binding(nameof(Holder.Value)) { Source = new Holder(FirstValue) });
        definition.Bindings.Add(new Binding(nameof(Holder.Value)) { Source = new Holder(SecondValue) });
        var target = new TextBlock();
        var expression = (MultiBindingExpression)target.SetBinding(TextBlock.TextProperty, definition);
        var child = (BindingExpression)expression.BindingExpressions[0];

        expression.Dispose();

        await Assert.That(child.Status).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>Holds one value and reports changes of it.</summary>
    /// <param name="initial">The first value.</param>
    private sealed class Holder(string initial) : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the value.</summary>
        public string Value
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = initial;
    }

    /// <summary>Joins two values with a bar.</summary>
    private sealed class JoinConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
