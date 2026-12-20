// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using static RPF.Presentation.Tests.ControlTemplateFactoryReentryTests.VisualObservations;

namespace RPF.Presentation.Tests;

/// <summary>Checks header resource precedence and current public template lifecycle.</summary>
[NotInParallel]
public sealed class HeaderedTemplateCurrentLifecycleTests
{
    /// <summary>The actual nested private template part name.</summary>
    private const string PrivatePartName = "PART_Private";

    /// <summary>The actual retiring owned part name.</summary>
    private const string OwnedPartName = "PART_Owned";

    /// <summary>The available layout extent.</summary>
    private const double LayoutExtent = 100;

    /// <summary>The small measured header or item extent.</summary>
    private const double SmallExtent = 10;

    /// <summary>The replacement header extent.</summary>
    private const double MediumExtent = 20;

    /// <summary>The wide replacement header extent.</summary>
    private const double LargeExtent = 30;

    /// <summary>The initial wide header extent.</summary>
    private const double HeaderExtent = 50;

    /// <summary>The real inherited context supplied by the current visual owner.</summary>
    private const string OwnerContext = "template owner context";

    /// <summary>Implicit header templates receive original data before composite formatting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImplicitHeaderTemplateReceivesOriginalDataBeforeFormatting()
    {
        var data = new object();
        var part = new Border { Width = LargeExtent, Height = SmallExtent };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, HeaderStringFormat = "Header: {0}" };
        control.Resources[typeof(object)] = new DataTemplate { Factory = _ => part };
        control.Header = data;
        control.Measure(new(LayoutExtent, LayoutExtent));
        var presenter = (ContentPresenter)control.VisualChildren[1];
        var actualContent = presenter.Content;
        var actualPart = SingleVisual(presenter.VisualChildren);
        var context = part.DataContext;
        await Assert.That(actualContent).IsSameReferenceAs(data);
        await Assert.That(actualPart).IsSameReferenceAs(part);
        await Assert.That(context).IsSameReferenceAs(data);
    }

    /// <summary>Public resource mutation retires the previous implicit header tree and invalidates cached measurement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ImplicitHeaderResourceReplacementInvalidatesMeasuredTree()
    {
        var oldPart = new Border { Width = SmallExtent, Height = SmallExtent };
        var newPart = new Border { Width = LargeExtent, Height = MediumExtent };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = new() };
        control.Resources[typeof(object)] = new DataTemplate { Factory = _ => oldPart };
        control.Measure(new(LayoutExtent, LayoutExtent));
        control.Resources[typeof(object)] = new DataTemplate { Factory = _ => newPart };
        var invalid = !control.IsMeasureValid;
        control.Measure(new(LayoutExtent, LayoutExtent));
        var actual = SingleVisual(((ContentPresenter)control.VisualChildren[1]).VisualChildren);
        var size = control.DesiredSize;
        var oldParent = oldPart.VisualParent;
        await Assert.That(invalid).IsTrue();
        await Assert.That(actual).IsSameReferenceAs(newPart);
        await Assert.That(size).IsEqualTo(new(LargeExtent, MediumExtent));
        await Assert.That(oldParent).IsNull();
    }

    /// <summary>Moving the actual control to another ancestor scope changes the implicit header template.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActualReparentResolvesNewAncestorHeaderTemplate()
    {
        var first = new Border();
        var second = new Border();
        var oldPart = new Border { Width = SmallExtent, Height = SmallExtent };
        var newPart = new Border { Width = MediumExtent, Height = MediumExtent };
        first.Resources[typeof(object)] = new DataTemplate { Factory = _ => oldPart };
        second.Resources[typeof(object)] = new DataTemplate { Factory = _ => newPart };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = new() };
        first.Child = control;
        first.Measure(new(LayoutExtent, LayoutExtent));
        first.Child = null;
        second.Child = control;
        second.Measure(new(LayoutExtent, LayoutExtent));
        var actual = SingleVisual(((ContentPresenter)control.VisualChildren[1]).VisualChildren);
        var oldParent = oldPart.VisualParent;
        await Assert.That(actual).IsSameReferenceAs(newPart);
        await Assert.That(oldParent).IsNull();
    }

    /// <summary>Null header removes all header extent after a valid cached measurement.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RemovingMeasuredHeaderLeavesOnlyItemExtent()
    {
        var header = new Border { Width = HeaderExtent, Height = MediumExtent };
        var item = new Border { Width = SmallExtent, Height = SmallExtent };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = header };
        _ = control.Items.Add(item);
        control.Measure(new(LayoutExtent, LayoutExtent));
        control.Header = null;
        var invalid = !control.IsMeasureValid;
        control.Measure(new(LayoutExtent, LayoutExtent));
        var size = control.DesiredSize;
        var parent = header.VisualParent;
        var hasHeader = control.HasHeader;
        await Assert.That(invalid && !hasHeader).IsTrue();
        await Assert.That(size).IsEqualTo(new(SmallExtent, SmallExtent));
        await Assert.That(parent).IsNull();
    }

    /// <summary>Retirement releases actual ownership and subsequent template reuse establishes its new owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetiredTemplateSubtreeReleasesOwnerBeforeReuse()
    {
        var part = new Border { Name = OwnedPartName };
        var root = new Border { Child = part };
        var first = new TemplateProbe { Template = new ControlTemplate { Factory = _ => root } };
        _ = first.ApplyTemplate();
        first.Template = null;
        var rootOwner = root.TemplatedParent;
        var partOwner = part.TemplatedParent;
        var retiredLookup = first.Lookup(OwnedPartName);
        var second = new TemplateProbe { Template = new ControlTemplate { Factory = _ => root } };
        var applied = second.ApplyTemplate();
        var lookup = second.Lookup(OwnedPartName);
        await Assert.That(rootOwner).IsNull();
        await Assert.That(partOwner).IsNull();
        await Assert.That(retiredLookup).IsNull();
        await Assert.That(applied).IsTrue();
        await Assert.That(lookup).IsSameReferenceAs(part);
        await Assert.That(part.TemplatedParent).IsSameReferenceAs(second);
    }

    /// <summary>Outer template lookup and ownership do not enter an already applied nested template.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OuterTemplatePreservesNestedOwnerAndNamescope()
    {
        var hidden = new Border { Name = PrivatePartName };
        var nested = new TemplateProbe { Template = new ControlTemplate { Factory = _ => hidden } };
        _ = nested.ApplyTemplate();
        var outer = new TemplateProbe { Template = new ControlTemplate { Factory = _ => new Border { Child = nested } } };
        _ = outer.ApplyTemplate();
        var owner = hidden.TemplatedParent;
        var outerLookup = outer.Lookup(PrivatePartName);
        var innerLookup = nested.Lookup(PrivatePartName);
        outer.Template = null;
        var retainedOwner = hidden.TemplatedParent;
        await Assert.That(owner).IsSameReferenceAs(nested);
        await Assert.That(outerLookup).IsNull();
        await Assert.That(innerLookup).IsSameReferenceAs(hidden);
        await Assert.That(retainedOwner).IsSameReferenceAs(nested);
    }

    /// <summary>Actual Initialized replacement runs after attachment and preserves a newer root.</summary>
    /// <param name="throws">Whether user initialization throws after installing the replacement.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TemplateInitializationReplacementRetainsNewTreeAndFirstError(bool throws)
    {
        var oldRoot = new Border();
        var newRoot = new Border();
        var expected = new InvalidOperationException("Original Initialized failure");
        var control = new TemplateProbe { Template = new ControlTemplate { Factory = _ => oldRoot } };
        oldRoot.Initialized += (_, _) =>
        {
            control.Template = new ControlTemplate { Factory = _ => newRoot };
            _ = control.ApplyTemplate();
            if (!throws)
            {
                return;
            }

            throw expected;
        };
        Exception? actual = null;
        var applied = false;
        try
        {
            applied = control.ApplyTemplate();
        }
        catch (Exception exception)
        {
            actual = exception;
        }

        var child = SingleVisual(control.VisualChildren);
        var initialized = newRoot.IsInitialized;
        var oldParent = oldRoot.VisualParent;
        var oldOwner = oldRoot.TemplatedParent;
        await Assert.That(applied).IsFalse();
        await Assert.That(actual).IsSameReferenceAs(throws ? expected : null);
        await Assert.That(child).IsSameReferenceAs(newRoot);
        await Assert.That(initialized).IsTrue();
        await Assert.That(oldParent).IsNull();
        await Assert.That(oldOwner).IsNull();
    }

    /// <summary>A parent-context error still refreshes the implicit header tree against committed ancestry.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentContextFailurePreservesOriginalErrorAndCurrentHeaderResource()
    {
        var part = new Border();
        var parent = new Border { DataContext = OwnerContext };
        parent.Resources[typeof(object)] = new DataTemplate { Factory = _ => part };
        var control = new HeaderedItemsControl { OverridesDefaultStyle = true, Header = new() };
        var expected = new InvalidOperationException("Original parent-context failure");
        var initialContext = control.DataContext;
        var parentContext = parent.DataContext;
        DependencyPropertyChangedEventHandler callback = (_, _) => throw expected;
        control.DataContextChanged += callback;
        Exception? actual = null;
        try
        {
            parent.Child = control;
        }
        catch (Exception exception)
        {
            actual = exception;
        }

        control.DataContextChanged -= callback;
        control.Measure(new(LayoutExtent, LayoutExtent));
        var actualPart = SingleVisual(((ContentPresenter)control.VisualChildren[1]).VisualChildren);
        var actualParent = control.VisualParent;
        var actualContext = control.DataContext;
        await Assert.That(initialContext).IsNull();
        await Assert.That(parentContext).IsEqualTo(OwnerContext);
        await Assert.That(actualContext).IsEqualTo(OwnerContext);
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(actualParent).IsSameReferenceAs(parent);
        await Assert.That(actualPart).IsSameReferenceAs(part);
    }

    /// <summary>Actual detach callbacks can reuse the same root without later retirement clearing its new ownership.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetirementCallbackReusePreservesCurrentRootOwnership()
    {
        var part = new Border { Name = "PART_Reused" };
        var root = new Border { Child = part };
        var control = new TemplateProbe { DataContext = OwnerContext, Template = new ControlTemplate { Factory = _ => root } };
        _ = control.ApplyTemplate();
        var initialContext = root.DataContext;
        object? detachedContext = OwnerContext;
        DependencyPropertyChangedEventHandler? callback = null;
        callback = (_, _) =>
        {
            if (root.VisualParent is not null)
            {
                return;
            }

            root.DataContextChanged -= callback;
            detachedContext = root.DataContext;
            control.Template = new ControlTemplate { Factory = _ => root };
            _ = control.ApplyTemplate();
        };
        root.DataContextChanged += callback;
        control.Template = null;
        var actualRoot = SingleVisual(control.VisualChildren);
        var actualPart = control.Lookup("PART_Reused");
        var actualOwner = part.TemplatedParent;
        await Assert.That(initialContext).IsEqualTo(OwnerContext);
        await Assert.That(detachedContext).IsNull();
        await Assert.That(actualRoot).IsSameReferenceAs(root);
        await Assert.That(actualPart).IsSameReferenceAs(part);
        await Assert.That(actualOwner).IsSameReferenceAs(control);
    }

    /// <summary>Exposes the actual inherited protected template lookup.</summary>
    private sealed class TemplateProbe : Control
    {
        /// <summary>Finds a child within this owner's applied template scope.</summary>
        /// <param name="name">The requested name.</param>
        /// <returns>The actual template dependency object.</returns>
        public DependencyObject? Lookup(string name) => GetTemplateChild(name);
    }
}
