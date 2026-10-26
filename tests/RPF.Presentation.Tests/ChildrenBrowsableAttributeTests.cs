// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Media3D;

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
        Func<object?, bool> equals = attribute.Equals;
        await Assert.That(equals(null)).IsFalse();
        await Assert.That(attribute.GetHashCode()).IsEqualTo(false.GetHashCode());
        attribute.IncludeDescendants = true;
        await Assert.That(attribute.GetHashCode()).IsEqualTo(true.GetHashCode());
        await Assert.That(attribute.Equals(new AttachedPropertyBrowsableForChildrenAttribute())).IsFalse();
        await Assert.That(typeof(AttachedPropertyBrowsableForChildrenAttribute).Assembly.GetName().Name).IsEqualTo("PresentationFramework");
        var property = typeof(AttachedPropertyBrowsableForChildrenAttribute).GetProperty(nameof(AttachedPropertyBrowsableForChildrenAttribute.IncludeDescendants))!;
        await Assert.That(property.GetMethod!.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)).IsFalse();
        await Assert.That(property.SetMethod!.IsDefined(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false)).IsFalse();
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
        _ = intermediate.Children.Remove(child);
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
        _ = container.Children.Add(drawing);
        _ = container.Children.Add(child);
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
        var visual = new VisualOnlyOwner();
        var child = new Border();
        logical.OwnLogical(child);
        visual.OwnVisual(child);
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
        target.UiParent = new();
        await Assert.That(Visible(target)).IsEqualTo((false, false));
    }

    /// <summary>Native nearest-framework selection skips both 3D and raw viewport bridge nodes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThreeDimensionalBridgeUsesFrameworkOwner()
    {
        _ = ParentOwner.DirectProperty;
        var owner = new ParentOwner();
        var viewport = new Viewport3DVisual();
        var model = new ModelVisual3D();
        viewport.Children.Add(model);
        owner.OwnVisual(viewport);
        await Assert.That(Visible(model)).IsEqualTo((true, true));
    }

    /// <summary>A detached visual in an owned VisualBrush reaches its real inheritance mentor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualBrushMentorMatchesNative()
    {
        _ = ParentOwner.DirectProperty;
        var owner = new ParentOwner();
        var child = new Border();
        var brush = new VisualBrush(child);
        owner.SetValue(ParentOwner.BrushProperty, brush);
        await Assert.That(Visible(child)).IsEqualTo((true, true));
    }

    /// <summary>Both native visual brush properties establish and withdraw actual context before later queries.</summary>
    /// <param name="bitmap">Whether to use BitmapCacheBrush.Target.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task BrushRemovalWithdrawsMentor(bool bitmap)
    {
        var owner = new ParentOwner();
        var child = new Border();
        Brush brush = bitmap ? new BitmapCacheBrush(child) : new VisualBrush(child);
        owner.SetValue(ParentOwner.BrushProperty, brush);
        await Assert.That(Visible(child)).IsEqualTo((true, true));
        if (brush is BitmapCacheBrush cached)
        {
            cached.Target = null;
        }
        else
        {
            ((VisualBrush)brush).Visual = null;
        }

        await Assert.That(Visible(child)).IsEqualTo((false, false));
    }

    /// <summary>Visuals shared before either brush gets a mentor retain native sticky ambiguity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnownedBrushSharingRemainsAmbiguousAfterRemoval()
    {
        var child = new Border();
        var first = new VisualBrush(child);
        var second = new VisualBrush(child);
        var owner = new ParentOwner();
        owner.SetValue(ParentOwner.BrushProperty, first);
        var other = new ParentOwner();
        other.SetValue(ParentOwner.BrushProperty, second);
        await Assert.That(Visible(child)).IsEqualTo((false, false));
        second.Visual = null;
        first.Visual = null;
        first.Visual = child;
        await Assert.That(Visible(child)).IsEqualTo((false, false));
    }

    /// <summary>Acquiring a logical or compound parent retires the old brush context permanently.</summary>
    /// <param name="compound">Whether actual panel membership supplies both parent routes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RealParentRetiresBrushContext(bool compound)
    {
        var owner = new ParentOwner();
        var child = new Border();
        var brush = new VisualBrush(child);
        owner.SetValue(ParentOwner.BrushProperty, brush);
        var parent = new ParentOwner();
        if (compound)
        {
            _ = parent.Children.Add(child);
            _ = parent.Children.Remove(child);
        }
        else
        {
            parent.OwnLogical(child);
            parent.DisownLogical(child);
        }

        await Assert.That(Visible(child)).IsEqualTo((false, false));
        await Assert.That(brush.Visual).IsSameReferenceAs(child);
    }

    /// <summary>Native initialization reentry retains both accepted context offers while the latest visual owns the value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializationReentryRetainsNativeContextOffers()
    {
        var owner = new ParentOwner();
        var brush = new VisualBrush();
        owner.SetValue(ParentOwner.BrushProperty, brush);
        var candidate = new Border();
        var latest = new Border();
        candidate.Initialized += (_, _) => brush.Visual = latest;
        brush.Visual = candidate;
        await Assert.That(brush.Visual).IsSameReferenceAs(latest);
        await Assert.That(candidate.IsInitialized).IsTrue();
        await Assert.That(latest.IsInitialized).IsTrue();
        await Assert.That(Visible(candidate)).IsEqualTo((true, true));
        await Assert.That(Visible(latest)).IsEqualTo((true, true));
    }

    /// <summary>A context already beneath the target cannot introduce an effective ancestor cycle.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EffectiveAncestorCycleIsRejected()
    {
        var root = new ParentOwner();
        var descendant = new ParentOwner();
        _ = root.Children.Add(descendant);
        var brush = new VisualBrush();
        descendant.SetValue(ParentOwner.BrushProperty, brush);
        brush.Visual = root;
        await Assert.That(Visible(root)).IsEqualTo((false, false));
    }

    /// <summary>Framework and content owners decline context offers to framework values.</summary>
    /// <param name="content">Whether the owner is a FrameworkContentElement.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrameworkOwnersDoNotInitializeUnrelatedFrameworkValues(bool content)
    {
        DependencyObject owner = content ? new FrameworkContentElement() : new FrameworkElement();
        var child = new Border();
        owner.SetValue(ParentOwner.ObjectProperty, child);
        await Assert.That(child.IsInitialized).IsFalse();
    }

    /// <summary>A plain dependency owner offers context and initializes a framework value even when its property cannot mentor it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainOwnerRetainsNativeInitializationOffer()
    {
        var owner = new DependencyObject();
        var child = new Border();
        owner.SetValue(ParentOwner.ObjectProperty, child);
        await Assert.That(child.IsInitialized).IsTrue();
        await Assert.That(Visible(child)).IsEqualTo((false, false));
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
    public sealed class ParentOwner : StackPanel
    {
        /// <summary>The actual property supplying inheritance context to the brush.</summary>
        public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(nameof(Brush), typeof(Brush), typeof(ParentOwner));

        /// <summary>A non-visual link used to check framework context-offer eligibility.</summary>
        public static readonly DependencyProperty ObjectProperty = DependencyProperty.Register(nameof(Object), typeof(DependencyObject), typeof(ParentOwner));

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

        /// <summary>Withdraws independent framework logical ownership.</summary>
        /// <param name="child">The logical child.</param>
        public void DisownLogical(DependencyObject child) => RemoveLogicalChild(child);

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

    /// <summary>An independent visual owner without framework logical ownership.</summary>
    private sealed class VisualOnlyOwner : FrameworkElement
    {
        /// <summary>Attaches a visual without changing logical ownership.</summary>
        /// <param name="child">The visual child.</param>
        public void OwnVisual(Visual child) => AddVisualChild(child);
    }
}
