// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks native children-browsability through actual component discovery.</summary>
[NotInParallel]
public sealed class ChildrenBrowsableAttributeTests
{
    /// <summary>Public equality and mutable hashing retain the native attribute contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicAttributeContractMatchesNative()
    {
        var attribute = new AttachedPropertyBrowsableForChildrenAttribute();
        await Assert.That(attribute.IncludeDescendants).IsFalse();
        await Assert.That(attribute.Equals(new AttachedPropertyBrowsableForChildrenAttribute())).IsTrue();
        await Assert.That(attribute.Equals(null)).IsFalse();
        await Assert.That(attribute.GetHashCode()).IsEqualTo(false.GetHashCode());
        attribute.IncludeDescendants = true;
        await Assert.That(attribute.GetHashCode()).IsEqualTo(true.GetHashCode());
        await Assert.That(attribute.Equals(new AttachedPropertyBrowsableForChildrenAttribute())).IsFalse();
        await Assert.That(typeof(AttachedPropertyBrowsableForChildrenAttribute).Assembly.GetName().Name).IsEqualTo("PresentationFramework");
    }

    /// <summary>Immediate and recursive policies follow framework ownership and detach immediately.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalChildrenAndDocumentDescendantsMatchNative()
    {
        _ = ParentOwner.DirectProperty;
        var owner = new ParentOwner();
        var intermediate = new StackPanel();
        var child = new Border();
        owner.OwnLogical(intermediate);
        _ = intermediate.Children.Add(child);
        await Assert.That(Visible(owner)).IsEqualTo((false, false));
        await Assert.That(Visible(intermediate)).IsEqualTo((true, true));
        await Assert.That(Visible(child)).IsEqualTo((false, true));
        intermediate.Children.Remove(child);
        await Assert.That(Visible(child)).IsEqualTo((false, false));
        var text = new TextBlock();
        var run = new Run("content");
        text.Inlines.Add(run);
        owner.OwnLogical(text);
        await Assert.That(Visible(run)).IsEqualTo((false, true));
    }

    /// <summary>Raw visual and content bridge nodes are skipped when selecting the first framework parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoreBridgesResolveNearestFrameworkOwner()
    {
        _ = ParentOwner.DirectProperty;
        var owner = new ParentOwner();
        var container = new ContainerVisual();
        var drawing = new DrawingVisual();
        var child = new Border();
        owner.OwnVisual(container);
        container.Children.Add(drawing);
        container.Children.Add(child);
        await Assert.That(Visible(container)).IsEqualTo((true, true));
        await Assert.That(Visible(drawing)).IsEqualTo((true, true));
        await Assert.That(Visible(child)).IsEqualTo((true, true));
        var bridge = new ContentElement();
        ContentOperations.SetParent(bridge, owner);
        var content = new FrameworkContentElement();
        ContentOperations.SetParent(content, bridge);
        await Assert.That(Visible(bridge)).IsEqualTo((true, true));
        await Assert.That(Visible(content)).IsEqualTo((true, true));
    }

    /// <summary>A framework logical parent wins over a distinct visual owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalOwnershipWinsOverVisualContainment()
    {
        _ = ParentOwner.DirectProperty;
        var logical = new ParentOwner();
        var visual = new Border();
        var child = new Border();
        logical.OwnLogical(child);
        visual.Child = child;
        await Assert.That(Visible(child)).IsEqualTo((true, true));
    }

    /// <summary>A valid UI override supplies the framework parent while a raw dependency object does not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UiOverrideRequiresFrameworkParent()
    {
        _ = ParentOwner.DirectProperty;
        var target = new UiTarget { UiParent = new ParentOwner() };
        await Assert.That(Visible(target)).IsEqualTo((true, true));
        target.UiParent = new DependencyObject();
        await Assert.That(Visible(target)).IsEqualTo((false, false));
    }

    /// <summary>Reads fixture properties with validity only, without including arbitrary local values.</summary>
    /// <param name="owner">The actual component.</param>
    /// <returns>Direct and recursive policy visibility.</returns>
    private static (bool Direct, bool Deep) Visible(DependencyObject owner)
    {
        var properties = TypeDescriptor.GetProvider(owner).GetExtendedTypeDescriptor(owner)!.GetProperties([new PropertyFilterAttribute(PropertyFilterOptions.Valid)]);
        return (properties["ParentOwner.Direct"] is not null, properties["ParentOwner.Deep"] is not null);
    }

    /// <summary>An owner with independent logical and visual ownership.</summary>
    public sealed class ParentOwner : FrameworkElement
    {
        /// <summary>The immediate-child identity.</summary>
        public static readonly DependencyProperty DirectProperty = DependencyProperty.RegisterAttached("Direct", typeof(int), typeof(ParentOwner));

        /// <summary>The recursive-child identity.</summary>
        public static readonly DependencyProperty DeepProperty = DependencyProperty.RegisterAttached("Deep", typeof(int), typeof(ParentOwner));

        /// <summary>Gets the immediate-child value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The stored value.</returns>
        [AttachedPropertyBrowsableForChildren]
        public static int GetDirect(DependencyObject owner) => (int)owner.GetValue(DirectProperty);

        /// <summary>Gets the recursive-child value.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The stored value.</returns>
        [AttachedPropertyBrowsableForChildren(IncludeDescendants = true)]
        public static int GetDeep(DependencyObject owner) => (int)owner.GetValue(DeepProperty);

        /// <summary>Assigns independent framework logical ownership.</summary>
        /// <param name="child">The logical child.</param>
        public void OwnLogical(DependencyObject child) => AddLogicalChild(child);

        /// <summary>Assigns independent visual ownership.</summary>
        /// <param name="child">The visual child.</param>
        public void OwnVisual(Visual child) => AddVisualChild(child);
    }

    /// <summary>A framework element exposing an overridable UI context.</summary>
    private sealed class UiTarget : FrameworkElement
    {
        /// <summary>Gets or sets the UI parent candidate.</summary>
        public DependencyObject? UiParent { get; set; }

        /// <inheritdoc/>
        protected override DependencyObject? GetUIParentCore() => UiParent;
    }
}
