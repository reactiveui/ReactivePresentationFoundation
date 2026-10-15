// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks raw logical authority of fallback initialization for a preowned visual-less child.</summary>
public sealed partial class DecoratorRecoveryTests
{
    /// <summary>A logical-only removal retires outer fallback work without changing the physical slot.</summary>
    /// <param name="removeLogical">Whether the physical callback removes logical ownership before adding a descendant.</param>
    /// <returns>The asynchronous assertions over observations made before layout or value reads.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PreownedFallbackInitializesOnlyWhileItsRawLogicalAuthorityRemainsCurrent(bool removeLogical)
    {
        var owner = new AuthorityDecorator();
        var child = new LateDescendantChild();
        owner.PreOwn(child);
        var prepared = child.IsInitialized && ReferenceEquals(child.Parent, owner) && child.VisualParent is null;
        var descendant = new FrameworkElement();
        var freshDescendant = !descendant.IsInitialized;
        var physical = new EventCount();
        child.AfterBase = () =>
        {
            physical.Value++;
            if (removeLogical)
            {
                owner.ReleaseLogical(child);
            }

            child.AddRaw(descendant);
        };
        owner.Child = child;
        var initializedBeforeAnyLayoutOrValueRead = descendant.IsInitialized;
        var physicalOwner = ReferenceEquals(owner.Child, child) && ReferenceEquals(child.VisualParent, owner) &&
            ReferenceEquals(descendant.VisualParent, child);
        var logicalOwner = removeLogical ? child.Parent is null : ReferenceEquals(child.Parent, owner);
        await Assert.That(prepared && freshDescendant && physical.Value == 1 && physicalOwner && logicalOwner).IsTrue();
        await Assert.That(initializedBeforeAnyLayoutOrValueRead == !removeLogical).IsTrue();
    }

    /// <summary>Stores authoritative logical membership separately from the later visual content slot.</summary>
    private sealed class AuthorityDecorator : Decorator
    {
        /// <summary>Stores the actual derived logical member.</summary>
        private FrameworkElement? _logical;

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => _logical is null
            ? Array.Empty<object>().GetEnumerator()
            : new object[] { _logical }.GetEnumerator();

        /// <summary>Establishes the preowned logical pointer before visual insertion.</summary>
        /// <param name="child">The actual visually unparented member.</param>
        internal void PreOwn(FrameworkElement child)
        {
            _logical = child;
            AddLogicalChild(child);
        }

        /// <summary>Completes the real logical-removal publisher before the late descendant exists.</summary>
        /// <param name="child">The actual current logical member.</param>
        internal void ReleaseLogical(FrameworkElement child)
        {
            _logical = null;
            RemoveLogicalChild(child);
        }
    }

    /// <summary>Adds a new real raw descendant only after the physical base notification completes.</summary>
    private sealed class LateDescendantChild : FrameworkElement
    {
        /// <summary>Gets or sets one physical callback armed after logical preparation.</summary>
        internal Action? AfterBase { get; set; }

        /// <summary>Uses the ordinary protected visual helper without invoking initialization explicitly.</summary>
        /// <param name="child">The newly constructed uninitialized descendant.</param>
        internal void AddRaw(Visual child) => AddVisualChild(child);

        /// <inheritdoc/>
        protected override void OnVisualParentChanged()
        {
            base.OnVisualParentChanged();
            var action = AfterBase;
            AfterBase = null;
            action?.Invoke();
        }
    }
}
