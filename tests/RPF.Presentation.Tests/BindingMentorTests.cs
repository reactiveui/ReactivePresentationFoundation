// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Resolves bindings on targets that are not elements through the framework mentor of their inheritance context.</summary>
[NotInParallel]
public sealed class BindingMentorTests
{
    /// <summary>The name registered for the binding source.</summary>
    private const string SourceName = "mentorSource";

    /// <summary>The first source width.</summary>
    private const double FirstWidth = 11D;

    /// <summary>The second source width.</summary>
    private const double SecondWidth = 23D;

    /// <summary>The width the source takes after a change.</summary>
    private const double ChangedWidth = 37D;

    /// <summary>The number of re-evaluations that the allocation test compares.</summary>
    private const int Rounds = 64;

    /// <summary>The bytes per round that the mentor route may allocate beyond the explicit route.</summary>
    private const long SlackPerRound = 256L;

    /// <summary>The target property that receives the bound value.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
        "MentorValue",
        typeof(object),
        typeof(BindingMentorTests),
        new FrameworkPropertyMetadata(null));

    /// <summary>A name lookup from a brush resolves in the name scope of the element that holds the brush.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementNameResolvesThroughTheMentor()
    {
        var (root, _) = CreateScope(FirstWidth);
        var host = new Border();
        _ = root.Children.Add(host);
        var brush = new SolidColorBrush();
        host.Tag = brush;
        var expression = BindingOperations.SetBinding(brush, ValueProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });
        var initial = brush.GetValue(ValueProperty);
        ((FrameworkElement)root.FindName(SourceName)).Width = ChangedWidth;
        var changed = brush.GetValue(ValueProperty);

        await Assert.That(initial).IsEqualTo(FirstWidth);
        await Assert.That(changed).IsEqualTo(ChangedWidth);
        await Assert.That(BindingOperations.GetBindingExpression(brush, ValueProperty)).IsSameReferenceAs(expression);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A binding that finds no mentor stays inactive and starts when the brush is attached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BindingWaitsForAMentor()
    {
        var (root, _) = CreateScope(FirstWidth);
        var host = new Border();
        _ = root.Children.Add(host);
        var brush = new SolidColorBrush();
        _ = BindingOperations.SetBinding(brush, ValueProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });
        var before = brush.GetValue(ValueProperty);
        host.Tag = brush;
        var attached = brush.GetValue(ValueProperty);
        host.Tag = null;

        await Assert.That(before).IsNull();
        await Assert.That(attached).IsEqualTo(FirstWidth);
    }

    /// <summary>A change of the inheritance context makes the binding resolve again in the scope of the new mentor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementNameResolvesAgainWhenTheMentorChanges()
    {
        var (firstRoot, _) = CreateScope(FirstWidth);
        var (secondRoot, _) = CreateScope(SecondWidth);
        var first = new Border();
        var second = new Border();
        _ = firstRoot.Children.Add(first);
        _ = secondRoot.Children.Add(second);
        var brush = new SolidColorBrush();
        first.Tag = brush;
        _ = BindingOperations.SetBinding(brush, ValueProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });
        var inFirst = brush.GetValue(ValueProperty);
        first.Tag = null;
        second.Tag = brush;
        var inSecond = brush.GetValue(ValueProperty);

        await Assert.That(inFirst).IsEqualTo(FirstWidth);
        await Assert.That(inSecond).IsEqualTo(SecondWidth);
    }

    /// <summary>An ancestor search from a brush starts at its mentor and continues up the tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FindAncestorStartsAtTheMentor()
    {
        var panel = new StackPanel { Width = FirstWidth };
        var host = new Border();
        _ = panel.Children.Add(host);
        var brush = new SolidColorBrush();
        host.Tag = brush;
        _ = BindingOperations.SetBinding(
            brush,
            ValueProperty,
            new Binding(nameof(FrameworkElement.Width)) { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(StackPanel) } });
        var value = brush.GetValue(ValueProperty);

        await Assert.That(value).IsEqualTo(FirstWidth);
    }

    /// <summary>An ancestor search finds the ancestor again after the mentor moves to another tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FindAncestorResolvesAgainWhenTheMentorChanges()
    {
        var firstPanel = new StackPanel { Width = FirstWidth };
        var secondPanel = new StackPanel { Width = SecondWidth };
        var host = new Border();
        var second = new Border();
        _ = firstPanel.Children.Add(host);
        _ = secondPanel.Children.Add(second);
        var brush = new SolidColorBrush();
        host.Tag = brush;
        _ = BindingOperations.SetBinding(
            brush,
            ValueProperty,
            new Binding(nameof(FrameworkElement.Width)) { RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(StackPanel) } });
        var first = brush.GetValue(ValueProperty);
        host.Tag = null;
        second.Tag = brush;
        var moved = brush.GetValue(ValueProperty);

        await Assert.That(first).IsEqualTo(FirstWidth);
        await Assert.That(moved).IsEqualTo(SecondWidth);
    }

    /// <summary>The self source of a brush is the brush and needs no mentor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SelfNeedsNoMentor()
    {
        var brush = new SolidColorBrush(Colors.Red);
        _ = BindingOperations.SetBinding(brush, ValueProperty, new Binding(nameof(SolidColorBrush.Color)) { RelativeSource = RelativeSource.Self });

        await Assert.That(brush.GetValue(ValueProperty)).IsEqualTo(Colors.Red);
    }

    /// <summary>A framework content element mentors a brush through the names of its logical parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentElementMentorUsesItsLogicalParent()
    {
        var (root, _) = CreateScope(FirstWidth);
        var text = new TextBlock();
        _ = root.Children.Add(text);
        var run = new Run();
        text.Inlines.Add(run);
        var brush = new SolidColorBrush();
        run.Tag = brush;
        _ = BindingOperations.SetBinding(brush, ValueProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });

        await Assert.That(brush.GetValue(ValueProperty)).IsEqualTo(FirstWidth);
    }

    /// <summary>The DataContext of the mentor still supplies the source, and changes of it are followed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataContextFollowsTheMentor()
    {
        var host = new Border { DataContext = new Holder(FirstWidth) };
        var brush = new SolidColorBrush();
        host.Tag = brush;
        _ = BindingOperations.SetBinding(brush, ValueProperty, new Binding(nameof(Holder.Amount)));
        var first = brush.GetValue(ValueProperty);
        host.DataContext = new Holder(SecondWidth);
        var second = brush.GetValue(ValueProperty);

        await Assert.That(first).IsEqualTo(FirstWidth);
        await Assert.That(second).IsEqualTo(SecondWidth);
    }

    /// <summary>An input binding resolves a named element through the element that holds it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InputBindingResolvesNamedElementThroughTheMentor()
    {
        var (root, _) = CreateScope(FirstWidth);
        var host = new Border();
        _ = root.Children.Add(host);
        var input = new KeyBinding();
        host.Tag = input;
        _ = BindingOperations.SetBinding(input, InputBinding.CommandParameterProperty, new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });

        await Assert.That(input.CommandParameter).IsEqualTo(FirstWidth);
    }

    /// <summary>A collection view source resolves a named element through the element that holds it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionViewSourceResolvesNamedElementThroughTheMentor()
    {
        var (root, source) = CreateScope(FirstWidth);
        source.Tag = new List<int> { 1 };
        var host = new Border();
        _ = root.Children.Add(host);
        var view = new CollectionViewSource();
        host.Tag = view;
        _ = BindingOperations.SetBinding(view, CollectionViewSource.SourceProperty, new Binding(nameof(FrameworkElement.Tag)) { ElementName = SourceName });

        await Assert.That(view.Source).IsSameReferenceAs(source.Tag);
    }

    /// <summary>A multi-binding on a brush resolves a named child and a data-context child through the mentor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiBindingResolvesItsChildrenThroughTheMentor()
    {
        var (root, source) = CreateScope(FirstWidth);
        var host = new Border { DataContext = new Holder(SecondWidth) };
        _ = root.Children.Add(host);
        var brush = new SolidColorBrush();
        host.Tag = brush;
        var expression = BindingOperations.SetBinding(brush, ValueProperty, CreateSum());
        var initial = brush.GetValue(ValueProperty);
        source.Width = ChangedWidth;
        var named = brush.GetValue(ValueProperty);
        host.DataContext = new Holder(FirstWidth);
        var context = brush.GetValue(ValueProperty);

        await Assert.That(expression).IsTypeOf<MultiBindingExpression>();
        await Assert.That(BindingOperations.GetMultiBindingExpression(brush, ValueProperty)).IsSameReferenceAs(expression);
        await Assert.That(initial).IsEqualTo(FirstWidth + SecondWidth);
        await Assert.That(named).IsEqualTo(ChangedWidth + SecondWidth);
        await Assert.That(context).IsEqualTo(ChangedWidth + FirstWidth);
    }

    /// <summary>A multi-binding on a brush stays inactive until the brush has a mentor and ends with its binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiBindingWaitsForAMentorAndCanBeCleared()
    {
        var (root, _) = CreateScope(FirstWidth);
        var host = new Border { DataContext = new Holder(SecondWidth) };
        _ = root.Children.Add(host);
        var brush = new SolidColorBrush();
        _ = BindingOperations.SetBinding(brush, ValueProperty, CreateSum());
        var before = brush.GetValue(ValueProperty);
        host.Tag = brush;
        var attached = brush.GetValue(ValueProperty);
        BindingOperations.ClearBinding(brush, ValueProperty);

        await Assert.That(before).IsNull();
        await Assert.That(attached).IsEqualTo(FirstWidth + SecondWidth);
        await Assert.That(BindingOperations.GetMultiBindingExpression(brush, ValueProperty)).IsNull();
    }

    /// <summary>A re-evaluation through the mentor allocates no more than a re-evaluation of an explicit source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReevaluationThroughTheMentorDoesNotAllocateMore()
    {
        var holder = new Holder(FirstWidth);
        var host = new Border { DataContext = holder };
        var mentored = new SolidColorBrush();
        host.Tag = mentored;
        var mentoredExpression = (BindingExpression)BindingOperations.SetBinding(mentored, ValueProperty, new Binding(nameof(Holder.Amount)));
        var explicitBrush = new SolidColorBrush();
        var explicitExpression = (BindingExpression)BindingOperations.SetBinding(explicitBrush, ValueProperty, new Binding(nameof(Holder.Amount)) { Source = holder });
        mentoredExpression.UpdateTarget();
        explicitExpression.UpdateTarget();
        var explicitBytes = Measure(explicitExpression);
        var mentoredBytes = Measure(mentoredExpression);

        await Assert.That(mentoredBytes).IsLessThanOrEqualTo(explicitBytes + (Rounds * SlackPerRound));
    }

    /// <summary>Measures the bytes that a number of target updates allocate.</summary>
    /// <param name="expression">The expression to update.</param>
    /// <returns>The allocated bytes.</returns>
    private static long Measure(BindingExpression expression)
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var round = 0; round < Rounds; round++)
        {
            expression.UpdateTarget();
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Creates a panel that owns a name scope and a named source element.</summary>
    /// <param name="width">The width of the named element.</param>
    /// <returns>The panel and the named element.</returns>
    private static (StackPanel Root, Border Source) CreateScope(double width)
    {
        var root = new StackPanel();
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        var source = new Border { Width = width };
        _ = root.Children.Add(source);
        scope.RegisterName(SourceName, source);
        return (root, source);
    }

    /// <summary>Creates a multi-binding that adds a named width and the amount of the data context.</summary>
    /// <returns>The definition.</returns>
    private static MultiBinding CreateSum()
    {
        var multi = new MultiBinding { Converter = new SumConverter() };
        multi.Bindings.Add(new Binding(nameof(FrameworkElement.Width)) { ElementName = SourceName });
        multi.Bindings.Add(new Binding(nameof(Holder.Amount)));
        return multi;
    }

    /// <summary>Adds its inputs.</summary>
    private sealed class SumConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            var sum = 0D;
            foreach (var value in values)
            {
                if (value is not double number)
                {
                    return DependencyProperty.UnsetValue;
                }

                sum += number;
            }

            return sum;
        }

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>A source object with one number.</summary>
    /// <param name="Amount">The number.</param>
    private sealed record Holder(double Amount);
}
