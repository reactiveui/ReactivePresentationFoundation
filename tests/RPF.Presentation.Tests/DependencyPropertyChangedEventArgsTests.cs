// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the native dependency property change value contract and delivery.</summary>
public sealed class DependencyPropertyChangedEventArgsTests
{
    /// <summary>The expected property change count.</summary>
    private const int ExpectedChanges = 2;

    /// <summary>The initial value and two subsequent changes.</summary>
    private const int ExpectedObservedValues = 3;

    /// <summary>A default change carries null fields and is a value type without added interfaces.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultChangeMatchesNativeValueContract()
    {
        var change = default(DependencyPropertyChangedEventArgs);
        await Assert.That(typeof(DependencyPropertyChangedEventArgs).IsValueType).IsTrue();
        await Assert.That(typeof(DependencyPropertyChangedEventArgs).GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(change.Property).IsNull();
        await Assert.That(change.OldValue).IsNull();
        await Assert.That(change.NewValue).IsNull();
        await Assert.That(change.Equals(default(DependencyPropertyChangedEventArgs))).IsTrue();
    }

    /// <summary>Change equality uses property and value identities, including boxed values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EqualityComparesPropertyAndValueIdentities()
    {
        object previous = 1;
        object current = ExpectedChanges;
        object equalPrevious = 1;
        var change = new DependencyPropertyChangedEventArgs(TextBlock.TextProperty, previous, current);
        var copy = change;
        var distinct = new DependencyPropertyChangedEventArgs(TextBlock.TextProperty, equalPrevious, current);
        var otherProperty = new DependencyPropertyChangedEventArgs(FrameworkElement.DataContextProperty, previous, current);
        await Assert.That(copy.Property).IsEqualTo(TextBlock.TextProperty);
        await Assert.That(ReferenceEquals(copy.OldValue, previous)).IsTrue();
        await Assert.That(ReferenceEquals(copy.NewValue, current)).IsTrue();
        await Assert.That(change.Equals(copy)).IsTrue();
        await Assert.That(change.Equals((object)copy)).IsTrue();
        await Assert.That(change == copy).IsTrue();
        await Assert.That(change != distinct).IsTrue();
        await Assert.That(change.Equals(otherProperty)).IsFalse();
        await Assert.That(change.GetHashCode()).IsEqualTo(copy.GetHashCode());
    }

    /// <summary>Boxed equality and null construction preserve the native exception contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidArgumentsMatchNativeExceptions()
    {
        var change = default(DependencyPropertyChangedEventArgs);
        await Assert.That(() => change.Equals((object?)null)).Throws<NullReferenceException>();
        await Assert.That(() => change.Equals(new object())).Throws<InvalidCastException>();
        await Assert.That(static () => new DependencyPropertyChangedEventArgs(null!, null, null)).Throws<NullReferenceException>();
    }

    /// <summary>Copied callback arguments retain their values after subsequent property changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MetadataCallbacksRetainIndependentChanges()
    {
        const string FirstValue = "first";
        const string SecondValue = "second";
        var changes = new List<DependencyPropertyChangedEventArgs>();
        var property = DependencyProperty.Register("CallbackValue", typeof(string), typeof(DependencyObject), new(string.Empty, (_, change) => changes.Add(change)));
        var owner = new DependencyObject();
        owner.SetValue(property, FirstValue);
        owner.SetValue(property, SecondValue);
        await Assert.That(changes.Count).IsEqualTo(ExpectedChanges);
        await Assert.That(changes[0].Property).IsEqualTo(property);
        await Assert.That(changes[0].OldValue).IsEqualTo(string.Empty);
        await Assert.That(changes[0].NewValue).IsEqualTo(FirstValue);
        await Assert.That(changes[1].OldValue).IsEqualTo(FirstValue);
        await Assert.That(changes[1].NewValue).IsEqualTo(SecondValue);
    }

    /// <summary>Reactive observers and dependency property bindings deliver each effective change.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourceChangesReachReactiveObserversAndBindings()
    {
        const string FirstValue = "first";
        const string SecondValue = "second";
        var source = new TextBlock();
        var target = new TextBlock();
        var values = new List<object?>();
        using var subscription = source.ObserveValue(TextBlock.TextProperty).Subscribe(new Observer<object?>(values.Add));
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = source });
        source.Text = FirstValue;
        var firstTarget = target.Text;
        source.Text = SecondValue;
        await Assert.That(firstTarget).IsEqualTo(FirstValue);
        await Assert.That(target.Text).IsEqualTo(SecondValue);
        await Assert.That(values.Count).IsEqualTo(ExpectedObservedValues);
        await Assert.That(values[0]).IsEqualTo(string.Empty);
        await Assert.That(values[1]).IsEqualTo(FirstValue);
        await Assert.That(values[ExpectedChanges]).IsEqualTo(SecondValue);
    }
}
