// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Preserves scope interest when coercion changes storage before the prepared equal branch writes.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>A same-request coercer can finish a distinct nested write before the outer raw value actually commits.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SamePreparedIdentityAfterCoerceReentryStillReconcilesTheActualRawWinner()
    {
        var owner = new CoerceNestedContent();
        var original = new ContentNode();
        var nested = new ContentNode();
        owner.Content = original;
        owner.DuringCoerce = () => owner.Content = nested;
        owner.Content = original;
        var current = ReferenceEquals(owner.Content, original) && ReferenceEquals(original.Parent, owner) && IsSingle(owner.Read(), original);
        var retired = nested.Parent is null;
        var hookCount = owner.Log.Changes.Count;
        var actualPayload = ReferenceEquals(owner.Log.Changes[^1].Old, nested) && ReferenceEquals(owner.Log.Changes[^1].New, original);
        var originalChanges = original.ParentChanges;
        var nestedChanges = nested.ParentChanges;
        await Assert.That(current && retired).IsTrue();
        await Assert.That(hookCount).IsEqualTo(ThreeTransitions);
        await Assert.That(actualPayload).IsTrue();
        await Assert.That(originalChanges).IsEqualTo(ThreeTransitions);
        await Assert.That(nestedChanges).IsEqualTo(ParentChangePair);
    }

    /// <summary>Reenters through real metadata coercion, consuming its callback before the nested write.</summary>
    private sealed class CoerceNestedContent : ObservedContent
    {
        /// <summary>Initializes the actual public dependency-property coercion callback.</summary>
        static CoerceNestedContent() => ContentProperty.OverrideMetadata(
            typeof(CoerceNestedContent),
            new FrameworkPropertyMetadata { CoerceValueCallback = Coerce });

        /// <summary>Gets or sets one actual application callback during coercion.</summary>
        internal Action? DuringCoerce { get; set; }

        /// <summary>Leaves the outer proposed identity unchanged after the actual nested write.</summary>
        /// <param name="target">The actual derived owner.</param>
        /// <param name="value">The outer requested value.</param>
        /// <returns>The same proposed value.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            var owner = (CoerceNestedContent)target;
            var callback = owner.DuringCoerce;
            owner.DuringCoerce = null;
            callback?.Invoke();
            return value;
        }
    }
}
