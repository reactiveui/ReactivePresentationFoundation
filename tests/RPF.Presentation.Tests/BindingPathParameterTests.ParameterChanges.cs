// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks accessor reuse and re-resolution after mutable path parameters change.</summary>
public sealed partial class BindingPathParameterTests
{
    /// <summary>The replacement dependency-property identity.</summary>
    private static readonly DependencyProperty AlternateProperty = DependencyProperty.RegisterAttached("AlternateNumber", typeof(int), typeof(BindingPathParameterTests), new(Changed));

    /// <summary>DP accessors retain same-type ownership caches and re-resolve parameters for a new runtime type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParameterMutationRetainsSameTypeDependencyAccessorAndResolvesNewType()
    {
        var first = new DependencySource();
        var sameType = new DependencySource { Actual = Edited };
        var differentType = new DependencyObject();
        var root = new DependencyObject();
        root.SetValue(ChildProperty, first);
        var path = new PropertyPath("(0).(1)", ChildProperty, DependencySource.ExactProperty);
        var target = new ContentControl();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding { Source = root, Path = path });
        var initial = target.Content;
        path.PathParameters[1] = AlternateProperty;
        expression.UpdateTarget();
        var unchangedOwner = target.Content;
        root.SetValue(ChildProperty, sameType);
        var unchangedType = target.Content;
        root.SetValue(ChildProperty, differentType);
        var changedType = target.Content;
        var name = expression.ResolvedSourcePropertyName;
        await Assert.That(initial).IsEqualTo(Initial);
        await Assert.That(unchangedOwner).IsEqualTo(Initial);
        await Assert.That(unchangedType).IsEqualTo(Edited);
        await Assert.That(changedType).IsEqualTo(Changed);
        await Assert.That(name).IsEqualTo("AlternateNumber");
    }

    /// <summary>Descriptors re-resolve on owner replacement even when the runtime type remains unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParameterMutationResolvesReplacementDescriptorForSameTypeNewOwner()
    {
        var first = new DescriptorSource();
        var replacement = new DescriptorSource();
        var root = new DependencyObject();
        root.SetValue(ChildProperty, first);
        var path = new PropertyPath("(0).(1)", ChildProperty, first.Accessor);
        var target = new ContentControl();
        var expression = (BindingExpression)BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding { Source = root, Path = path });
        path.PathParameters[1] = new NumberDescriptor(false, Changed);
        expression.UpdateTarget();
        var unchangedOwner = target.Content;
        root.SetValue(ChildProperty, replacement);
        var replacedOwner = target.Content;
        var oldRetained = first.Subscribers;
        var newRetained = replacement.Subscribers;
        BindingOperations.ClearBinding(target, ContentControl.ContentProperty);
        await Assert.That(unchangedOwner).IsEqualTo(Initial);
        await Assert.That(replacedOwner).IsEqualTo(Initial + Changed);
        await Assert.That(oldRetained).IsEqualTo(0);
        await Assert.That(newRetained).IsEqualTo(1);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>An exact accessor on a collection reads that collection rather than its current item.</summary>
    /// <param name="path">The implicit or explicit non-drilling property path.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("(0)")]
    [Arguments(".(0)")]
    public async Task ParameterizedCollectionPropertyDoesNotDrillIntoCurrentItem(string path)
    {
        const int initialCount = 2;
        const int changedCount = 3;
        var rows = new ObservableCollection<TextBlock> { new(), new() };
        var target = new ContentControl();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, ContentControl.ContentProperty, new Binding
        {
            Source = rows,
            Path = new(path, typeof(ObservableCollection<TextBlock>).GetProperty(nameof(ObservableCollection<>.Count))!),
        });
        var initial = target.Content;
        rows.Add(new());
        _ = CollectionViewSource.GetDefaultView(rows).MoveCurrentToNext();
        var changed = target.Content;
        await Assert.That(initial).IsEqualTo(initialCount);
        await Assert.That(changed).IsEqualTo(changedCount);
        await Assert.That(expression.ResolvedSource).IsSameReferenceAs(rows);
        await Assert.That(expression.ResolvedSourcePropertyName).IsEqualTo(nameof(ObservableCollection<>.Count));
    }
}
