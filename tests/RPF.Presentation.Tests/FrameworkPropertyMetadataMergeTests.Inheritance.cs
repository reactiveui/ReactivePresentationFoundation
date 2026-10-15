// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks merged inheritance through actual framework ownership before final value reads.</summary>
public sealed partial class FrameworkPropertyMetadataMergeTests
{
    /// <summary>The two real changes from attach and a later owner update.</summary>
    private const int InheritedEventPair = 2;

    /// <summary>Coerce-only FCE overrides retain inheritance; an explicit false can stop the inherited route.</summary>
    /// <param name="disabled">Whether the subclass deliberately disables inheritance.</param>
    /// <returns>The captured assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ActualContentOwnershipDistinguishesOmittedAndExplicitFalseInheritance(bool disabled)
    {
        var initial = new object();
        var next = new object();
        var owner = new ContentControl { DataContext = initial };
        CoercedContent child = disabled ? new NonInheritedContent() : new CoercedContent();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => changes.Add(args);
        owner.Content = child;
        var initialEvents = changes.Count;
        owner.DataContext = next;
        var finalEvents = changes.Count;
        var expected = disabled ? null : next;
        var current = ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.DataContext, expected);
        var coerced = child.Coercions > 0;
        var payload = disabled || IsInheritedPayload(changes, initial, next);
        await Assert.That(initialEvents).IsEqualTo(disabled ? 0 : 1);
        await Assert.That(finalEvents).IsEqualTo(disabled ? 0 : InheritedEventPair);
        await Assert.That(current && coerced && payload).IsTrue();
    }

    /// <summary>Checks the actual second committed event rather than triggering a lazy value read.</summary>
    /// <param name="changes">The already captured events.</param>
    /// <param name="initial">The first owner context.</param>
    /// <param name="next">The later owner context.</param>
    /// <returns>Whether both events carry their real property and value identities.</returns>
    private static bool IsInheritedPayload(List<DependencyPropertyChangedEventArgs> changes, object initial, object next) =>
        changes.Count == InheritedEventPair && changes[0].OldValue is null && ReferenceEquals(changes[0].NewValue, initial) &&
        ReferenceEquals(changes[1].Property, FrameworkContentElement.DataContextProperty) &&
        ReferenceEquals(changes[1].OldValue, initial) && ReferenceEquals(changes[1].NewValue, next);

    /// <summary>Overrides only coercion without explicitly specifying inherited behavior.</summary>
    private class CoercedContent : FrameworkContentElement
    {
        /// <summary>Initializes the documented custom-metadata path before instances are observed.</summary>
        static CoercedContent() => DataContextProperty.OverrideMetadata(
            typeof(CoercedContent),
            new FrameworkPropertyMetadata { CoerceValueCallback = Coerce });

        /// <summary>Gets the count of real metadata coercions.</summary>
        internal int Coercions { get; private set; }

        /// <summary>Records actual callback use while retaining the supplied identity.</summary>
        /// <param name="target">The real owned content element.</param>
        /// <param name="value">The effective proposed identity.</param>
        /// <returns>The unchanged proposed identity.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            ((CoercedContent)target).Coercions++;
            return value;
        }
    }

    /// <summary>Explicitly turns off the documented replaceable inheritance flag.</summary>
    private sealed class NonInheritedContent : CoercedContent
    {
        /// <summary>Initializes explicit false metadata without replacing the inherited coercer.</summary>
        static NonInheritedContent()
        {
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(CoercedContent).TypeHandle);
            DataContextProperty.OverrideMetadata(typeof(NonInheritedContent), new FrameworkPropertyMetadata { Inherits = false });
        }
    }
}
