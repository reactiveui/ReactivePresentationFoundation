// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the canonical typed event against committed framework element contexts.</summary>
public sealed class FrameworkElementDataContextChangedTests
{
    /// <summary>Counts local assignment, replacement, and clear transitions.</summary>
    private const int LocalTransitionCount = 3;

    /// <summary>Counts inherited replacement, local mask, local clear, and detach transitions.</summary>
    private const int InheritedTransitionCount = 4;

    /// <summary>Counts the two distinct effective context transitions.</summary>
    private const int PairTransitionCount = 2;

    /// <summary>Equal assignments and equal source changes do not invent effective-value events.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CanonicalHandlerReportsOnlyActualEffectiveChanges()
    {
        var element = new FrameworkElement();
        var first = new object();
        var next = new object();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        var senders = new List<object>();
        DependencyPropertyChangedEventHandler handler = (sender, args) =>
        {
            senders.Add(sender);
            changes.Add(args);
        };
        element.DataContextChanged += handler;
        element.DataContext = null;
        element.ClearValue(FrameworkElement.DataContextProperty);
        element.DataContext = first;
        element.DataContext = first;
        element.SetValue(FrameworkElement.DataContextProperty, next);
        element.ClearValue(FrameworkElement.DataContextProperty);
        element.DataContextChanged -= handler;
        element.DataContext = first;
        await Assert.That(changes.Count).IsEqualTo(LocalTransitionCount);
        await Assert.That(IsChange(changes[0], null, first)).IsTrue();
        await Assert.That(IsChange(changes[1], first, next)).IsTrue();
        await Assert.That(IsChange(changes[2], next, null)).IsTrue();
        await Assert.That(senders.TrueForAll(sender => ReferenceEquals(sender, element))).IsTrue();
        await Assert.That(typeof(FrameworkElement).GetEvent(nameof(FrameworkElement.DataContextChanged))!.EventHandlerType)
            .IsEqualTo(typeof(DependencyPropertyChangedEventHandler));
    }

    /// <summary>First subscription captures an unread inherited value before its owner changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InheritedContextPayloadsFollowLocalMaskAndClear()
    {
        var first = new object();
        var next = new object();
        var local = new object();
        var hidden = new object();
        var child = new FrameworkElement();
        var owner = new ContentControl { DataContext = first, Content = child };
        var changes = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => changes.Add(args);
        owner.DataContext = next;
        child.DataContext = local;
        owner.DataContext = hidden;
        child.ClearValue(FrameworkElement.DataContextProperty);
        child.DataContext = hidden;
        child.ClearValue(FrameworkElement.DataContextProperty);
        owner.Content = null;
        await Assert.That(changes.Count).IsEqualTo(InheritedTransitionCount);
        await Assert.That(IsChange(changes[0], first, next)).IsTrue();
        await Assert.That(IsChange(changes[1], next, local)).IsTrue();
        await Assert.That(IsChange(changes[2], local, hidden)).IsTrue();
        await Assert.That(IsChange(changes[3], hidden, null)).IsTrue();
    }

    /// <summary>An interrupted owner notification preserves native inherited aliases without invalidating descendant bindings.</summary>
    /// <param name="priorContext">Whether a successful inherited context established the native alias first.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingHandlerPreservesInheritedAliasAndPriorBinding(bool priorContext)
    {
        var child = new TextBlock();
        _ = child.SetBinding(TextBlock.TextProperty, new Binding(nameof(ContextModel.Text)));
        var owner = new ContentControl { Content = child };
        if (priorContext)
        {
            owner.DataContext = new ContextModel("old");
        }

        var childChanges = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => childChanges.Add(args);
        var next = new ContextModel("updated");
        var expected = new InvalidOperationException("context subscriber");
        owner.DataContextChanged += (_, _) => throw expected;
        Exception? actual = null;
        try
        {
            owner.DataContext = next;
        }
        catch (Exception exception)
        {
            actual = exception;
        }

        var inherited = ReferenceEquals(child.DataContext, next);
        var text = child.Text;
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(ReferenceEquals(owner.DataContext, next)).IsTrue();
        await Assert.That(inherited).IsEqualTo(priorContext);
        await Assert.That(childChanges.Count).IsEqualTo(0);
        await Assert.That(text).IsEqualTo(priorContext ? "old" : string.Empty);
    }

    /// <summary>Reentrant writes retain each event's original payload and the latest effective descendant context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReentrantWritePreservesPayloadAndLatestBinding()
    {
        var first = new ContextModel("first");
        var next = new ContextModel("latest");
        var child = new TextBlock();
        _ = child.SetBinding(TextBlock.TextProperty, new Binding(nameof(ContextModel.Text)));
        var owner = new ContentControl { Content = child };
        var changes = new List<DependencyPropertyChangedEventArgs>();
        owner.DataContextChanged += (_, args) =>
        {
            changes.Add(args);
            if (!ReferenceEquals(args.NewValue, first))
            {
                return;
            }

            owner.DataContext = next;
        };
        owner.DataContext = first;
        var current = ReferenceEquals(owner.DataContext, next) && ReferenceEquals(child.DataContext, next);
        var text = child.Text;
        await Assert.That(changes.Count).IsEqualTo(PairTransitionCount);
        await Assert.That(IsChange(changes[0], null, first)).IsTrue();
        await Assert.That(IsChange(changes[1], first, next)).IsTrue();
        await Assert.That(current).IsTrue();
        await Assert.That(text).IsEqualTo(next.Text);
    }

    /// <summary>Derived failures preserve native public event ordering around the base property callback.</summary>
    /// <param name="afterBase">Whether the derived callback throws after invoking the base callback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PropertyCallbackFailurePreservesBaseNotificationOrder(bool afterBase)
    {
        var element = new FailingElement(afterBase);
        var next = new object();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        element.DataContextChanged += (_, args) => changes.Add(args);
        Exception? actual = null;
        try
        {
            element.DataContext = next;
        }
        catch (Exception exception)
        {
            actual = exception;
        }

        await Assert.That(actual).IsSameReferenceAs(element.Failure);
        await Assert.That(ReferenceEquals(element.DataContext, next)).IsTrue();
        await Assert.That(changes.Count).IsEqualTo(afterBase ? 1 : 0);
        if (!afterBase)
        {
            return;
        }

        await Assert.That(IsChange(changes[0], null, next)).IsTrue();
    }

    /// <summary>Coercion reports its effective winner and suppresses an unchanged effective result.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CoercedContextReportsEffectiveValueRatherThanProposedInput()
    {
        var element = new CoercedElement();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        element.DataContextChanged += (_, args) => changes.Add(args);
        element.DataContext = new();
        element.DataContext = new();
        element.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(changes.Count).IsEqualTo(PairTransitionCount);
        await Assert.That(IsChange(changes[0], null, element.Winner)).IsTrue();
        await Assert.That(IsChange(changes[1], element.Winner, null)).IsTrue();
    }

    /// <summary>Checks committed property and value identities without invoking getters.</summary>
    /// <param name="args">The captured event.</param>
    /// <param name="previous">The prior value.</param>
    /// <param name="next">The committed value.</param>
    /// <returns>Whether all identities match.</returns>
    private static bool IsChange(DependencyPropertyChangedEventArgs args, object? previous, object? next) =>
        ReferenceEquals(args.Property, FrameworkElement.DataContextProperty) && ReferenceEquals(args.OldValue, previous) && ReferenceEquals(args.NewValue, next);

    /// <summary>Resolves all proposed nonnull contexts to one effective identity.</summary>
    private sealed class CoercedElement : FrameworkElement
    {
        /// <summary>Installs the effective-value coercion callback.</summary>
        static CoercedElement() => DataContextProperty.OverrideMetadata(
            typeof(CoercedElement),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, null, CoerceContext));

        /// <summary>Gets the committed nonnull context.</summary>
        internal object Winner { get; } = new();

        /// <summary>Resolves a proposal without changing its null default.</summary>
        /// <param name="owner">The context target.</param>
        /// <param name="value">The proposed value.</param>
        /// <returns>The actual effective identity.</returns>
        private static object? CoerceContext(DependencyObject owner, object? value) => value is null ? null : ((CoercedElement)owner).Winner;
    }

    /// <summary>Fails before the ordinary framework property notification phase.</summary>
    /// <param name="afterBase">Whether to throw after the ordinary base callback completes.</param>
    private sealed class FailingElement(bool afterBase) : FrameworkElement
    {
        /// <summary>Gets the original callback exception.</summary>
        internal InvalidOperationException Failure { get; } = new("property callback");

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (!afterBase && ReferenceEquals(e.Property, DataContextProperty))
            {
                throw Failure;
            }

            base.OnPropertyChanged(e);
            if (!afterBase || !ReferenceEquals(e.Property, DataContextProperty))
            {
                return;
            }

            throw Failure;
        }
    }

    /// <summary>Supplies binding values without external subscriptions.</summary>
    /// <param name="Text">The displayed value.</param>
    private sealed record ContextModel(string Text);
}
