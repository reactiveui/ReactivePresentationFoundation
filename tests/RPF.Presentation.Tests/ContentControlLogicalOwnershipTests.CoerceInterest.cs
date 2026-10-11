// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks native same-identity coercion completion independently of logical adoption callbacks.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>The admitted setter restores its original identity without replaying an equal metadata change.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SamePreparedIdentityCompletesWithoutReplayingLogicalAdoption()
    {
        const int completedWrites = 3;
        const int finalWriteIndex = 2;
        var owner = new CoerceNestedContent();
        var original = new ContentNode();
        var nested = new ContentNode();
        var written = new List<object?>();
        using var subscription = owner.ObserveChanges(ContentControl.ContentProperty).Subscribe(new ChangeObserver(change => written.Add(change.NewValue)));
        owner.Content = original;
        owner.DuringCoerce = () => owner.Content = nested;
        owner.Content = original;
        var current = ReferenceEquals(owner.ReadLocalValue(ContentControl.ContentProperty), original) && ReferenceEquals(owner.Content, original) &&
            ReferenceEquals(nested.Parent, owner) && IsSingle(owner.Read(), original);
        var retired = original.Parent is null;
        var hookCount = owner.Log.Changes.Count;
        var firstPayload = owner.Log.Changes[0].Old is null && ReferenceEquals(owner.Log.Changes[0].New, original);
        var nestedPayload = ReferenceEquals(owner.Log.Changes[1].Old, original) && ReferenceEquals(owner.Log.Changes[1].New, nested);
        var writeOrder = written.Count == completedWrites && ReferenceEquals(written[0], original) && ReferenceEquals(written[1], nested) && ReferenceEquals(written[finalWriteIndex], original);
        var originalChanges = original.ParentChanges;
        var nestedChanges = nested.ParentChanges;
        await Assert.That(current && retired).IsTrue();
        await Assert.That(hookCount).IsEqualTo(ParentChangePair);
        await Assert.That(firstPayload).IsTrue();
        await Assert.That(nestedPayload).IsTrue();
        await Assert.That(writeOrder).IsTrue();
        await Assert.That(originalChanges).IsEqualTo(ParentChangePair);
        await Assert.That(nestedChanges).IsEqualTo(1);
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
