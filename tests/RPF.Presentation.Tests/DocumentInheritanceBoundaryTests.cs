// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF document inheritance boundaries against the native oracle.</summary>
public sealed class DocumentInheritanceBoundaryTests
{
    /// <summary>The initial owner value used by the tests.</summary>
    private const string OwnerValue = "owner";

    /// <summary>The value allowed to cross a boundary.</summary>
    private const string AllowedValue = "allowed";

    /// <summary>The registered default value.</summary>
    private const string DefaultValue = "default";

    /// <summary>The original owner's value.</summary>
    private const string OldOwnerValue = "old-owner";

    /// <summary>The initial owner's value in the descendant edge test.</summary>
    private const string EdgeOwnerValue = "edge-owner";

    /// <summary>The initial crossing value in the descendant edge test.</summary>
    private const string EdgeCrossOwnerValue = "edge-cross-owner";

    /// <summary>The local boundary value in the descendant edge test.</summary>
    private const string EdgeBoundaryValue = "edge-boundary-local";

    /// <summary>The local crossing value in the descendant edge test.</summary>
    private const string EdgeCrossLocalValue = "edge-cross-local";

    /// <summary>The local child value in the descendant edge test.</summary>
    private const string EdgeChildValue = "edge-child-local";

    /// <summary>The replacement owner's value in the descendant edge test.</summary>
    private const string EdgeSecondOwnerValue = "edge-second-owner";

    /// <summary>The replacement crossing value in the descendant edge test.</summary>
    private const string EdgeCrossSecondValue = "edge-cross-second";

    /// <summary>The initial owner's value in the direct child test.</summary>
    private const string DirectOwnerValue = "direct-owner";

    /// <summary>The crossing value in the direct child test.</summary>
    private const string DirectCrossValue = "direct-cross";

    /// <summary>The local child value in the direct child test.</summary>
    private const string DirectChildValue = "direct-child";

    /// <summary>The replacement owner's value in the direct child test.</summary>
    private const string DirectSecondValue = "direct-second";

    /// <summary>The non-null metadata default for the retained-property test.</summary>
    private const string NonNullDefaultValue = "non-null-default";

    /// <summary>Identifies a property that crosses inheritance boundaries.</summary>
    private static readonly DependencyProperty CrossProperty = DependencyProperty.RegisterAttached(
        "Cross",
        typeof(string),
        typeof(DocumentInheritanceBoundaryTests),
        new FrameworkPropertyMetadata(DefaultValue, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));

    /// <summary>Identifies a property whose parent metadata overrides inheritance boundaries.</summary>
    private static readonly DependencyProperty ParentOverrideProperty = CreateAsymmetricProperty("ParentOverride", true, false);

    /// <summary>Identifies a property whose child metadata overrides inheritance boundaries.</summary>
    private static readonly DependencyProperty ChildOverrideProperty = CreateAsymmetricProperty("ChildOverride", false, true);

    /// <summary>Identifies an inherited property with a non-null default and change callback.</summary>
    private static readonly DependencyProperty NonNullDefaultProperty = DependencyProperty.RegisterAttached(
        "NonNullDefault",
        typeof(string),
        typeof(DocumentInheritanceBoundaryTests),
        new FrameworkPropertyMetadata(NonNullDefaultValue, FrameworkPropertyMetadataOptions.Inherits, OnNonNullDefaultChanged));

    /// <summary>Tracks change callbacks for selected children without retaining them.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DependencyObject, List<(object? OldValue, object? NewValue)>> NonNullChanges = new();

    /// <summary>Checks page isolation, overriding metadata and subsequent owner changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PageBoundaryBlocksDataContextButAllowsExplicitOverride()
    {
        var owner = new StackPanel { DataContext = OwnerValue };
        var content = new PageContent();
        var page = new FixedPage();
        content.Child = page;
        _ = owner.Children.Add(content);
        await Assert.That(content.DataContext).IsEqualTo(OwnerValue);
        await Assert.That(page.DataContext).IsNull();
        content.DataContext = "boundary";
        await Assert.That(page.DataContext).IsNull();
        owner.SetValue(CrossProperty, "cross-owner");
        await Assert.That(page.GetValue(CrossProperty)).IsEqualTo("cross-owner");
        content.SetValue(CrossProperty, "cross-boundary");
        await Assert.That(page.GetValue(CrossProperty)).IsEqualTo("cross-boundary");
        owner.Children.Remove(content);
        content.ClearValue(FrameworkElement.DataContextProperty);
        var replacement = new StackPanel { DataContext = "replacement" };
        _ = replacement.Children.Add(content);
        await Assert.That(content.DataContext).IsEqualTo("replacement");
        await Assert.That(page.DataContext).IsNull();
        var child = new Border();
        _ = page.Children.Add(child);
        page.DataContext = "page";
        await Assert.That(child.DataContext).IsEqualTo("page");
    }

    /// <summary>Checks that retrieved documents attach to the reference owner, not the boundary itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReferenceAndRetrievedDocumentInheritFromTheirOwner()
    {
        var owner = new StackPanel { DataContext = OwnerValue };
        var reference = new DocumentReference();
        _ = owner.Children.Add(reference);
        var document = new FixedDocument();
        reference.SetDocument(document);
        await Assert.That(reference.DataContext).IsEqualTo(OwnerValue);
        await Assert.That(reference.GetDocument(false)).IsSameReferenceAs(document);
        await Assert.That(document.Parent).IsSameReferenceAs(owner);
        await Assert.That(document.DataContext).IsEqualTo(OwnerValue);
    }

    /// <summary>Verifies metadata belongs to the scope at which each boundary stops inheritance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundaryUsesMetadataOfTheStoppingScope()
    {
        var content = new PageContent();
        content.SetValue(ParentOverrideProperty, AllowedValue);
        content.SetValue(ChildOverrideProperty, "blocked");
        var page = new FixedPage();
        content.Child = page;
        await Assert.That(page.GetValue(ParentOverrideProperty)).IsEqualTo(AllowedValue);
        await Assert.That(page.GetValue(ChildOverrideProperty)).IsEqualTo(DefaultValue);
        content.SetValue(ParentOverrideProperty, "updated");
        await Assert.That(page.GetValue(ParentOverrideProperty)).IsEqualTo("updated");

        var owner = new StackPanel();
        owner.SetValue(ParentOverrideProperty, "blocked");
        owner.SetValue(ChildOverrideProperty, AllowedValue);
        var boundary = new BoundaryElement { Behavior = InheritanceBehavior.SkipToAppNext };
        _ = owner.Children.Add(boundary);
        await Assert.That(boundary.GetValue(ParentOverrideProperty)).IsEqualTo(DefaultValue);
        await Assert.That(boundary.GetValue(ChildOverrideProperty)).IsEqualTo(AllowedValue);
    }

    /// <summary>Checks WPF's enum and initialization validation for derived elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BoundaryBehaviorCanOnlyBeSetBeforeInitialization()
    {
        const InheritanceBehavior InvalidBehavior = (InheritanceBehavior)7;
        var element = new BoundaryElement();
        await Assert.That(element.Behavior).IsEqualTo(InheritanceBehavior.Default);
        await Assert.That(() => element.Behavior = InvalidBehavior).Throws<InvalidEnumArgumentException>();
        element.Behavior = InheritanceBehavior.SkipToAppNext;
        element.BeginInit();
        element.EndInit();
        await Assert.That(() => element.Behavior = InheritanceBehavior.Default).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies WPF retains an accepted value when an attached pending element adds a boundary.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedBoundaryChangeRetainsAcceptedInheritedValue()
    {
        var owner = new StackPanel { DataContext = OldOwnerValue };
        var boundary = new BoundaryElement();
        boundary.BeginInit();
        _ = owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo(OldOwnerValue);
        var changes = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        await Assert.That(boundary.DataContext).IsEqualTo(OldOwnerValue);
        owner.DataContext = "new-owner";
        await Assert.That(boundary.DataContext).IsEqualTo(OldOwnerValue);
        await Assert.That(changes.Count).IsEqualTo(0);
        boundary.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(boundary.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].OldValue).IsEqualTo(OldOwnerValue);
        await Assert.That(changes[0].NewValue).IsNull();
        boundary.EndInit();
    }

    /// <summary>Checks retained inherited values through initialization and reparenting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RetainedInheritanceWithoutClearAcrossReparenting()
    {
        const string RetainedValue = "retained-owner";
        var owner = new StackPanel { DataContext = RetainedValue };
        var boundary = new ReentrantBoundary();
        boundary.BeginInit();
        _ = owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo(RetainedValue);
        var changes = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        await Assert.That(boundary.DataContext).IsEqualTo(RetainedValue);
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(RetainedValue);
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.DataContext = "changed-owner";
        await Assert.That(boundary.DataContext).IsEqualTo(RetainedValue);
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(RetainedValue);
        await Assert.That(changes.Count).IsEqualTo(0);
        boundary.EndInit();
        await Assert.That(boundary.DataContext).IsEqualTo(RetainedValue);
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(RetainedValue);
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.Children.Remove(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo(RetainedValue);
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(RetainedValue);
        await Assert.That(changes.Count).IsEqualTo(0);
        var second = new StackPanel { DataContext = "second-owner" };
        _ = second.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo(RetainedValue);
        await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(RetainedValue);
        await Assert.That(changes.Count).IsEqualTo(0);
    }

    /// <summary>Checks a newly applied SkipAllNow boundary and its existing descendant.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedSkipAllNowRetainsBoundaryAndDescendantValues()
    {
        const string InitialValue = "all-old";
        const string NewValue = "all-new";
        const string SecondValue = "all-second";
        const string InitialCross = "cross-old";
        const string NewCross = "cross-new";
        const string SecondCross = "cross-second";
        const int DetachedBoundaryChanges = 2;
        const int ReattachedBoundaryChanges = 3;
        var owner = new StackPanel { DataContext = InitialValue };
        owner.SetValue(CrossProperty, InitialCross);
        var boundary = new ReentrantBoundary();
        boundary.BeginInit();
        var child = new Border();
        boundary.Child = child;
        _ = owner.Children.Add(boundary);
        await Assert.That(boundary.IsInitialized).IsFalse();
        await Assert.That(boundary.DataContext).IsEqualTo(InitialValue);
        await Assert.That(child.DataContext).IsEqualTo(InitialValue);
        var boundaryChanges = new List<(object? OldValue, object? NewValue)>();
        var childChanges = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => boundaryChanges.Add((e.OldValue, e.NewValue));
        child.DataContextChanged += (_, e) => childChanges.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Check(InitialValue, InitialValue, InitialCross, 0, 0);
        owner.DataContext = NewValue;
        owner.SetValue(CrossProperty, NewCross);
        await Check(NewValue, NewValue, NewCross, 1, 1);
        await Assert.That(boundaryChanges[0]).IsEqualTo(((object?)InitialValue, (object?)NewValue));
        await Assert.That(childChanges[0]).IsEqualTo(((object?)InitialValue, (object?)NewValue));
        boundary.EndInit();
        await Check(NewValue, NewValue, NewCross, 1, 1);
        owner.Children.Remove(boundary);
        await Check(null, NewValue, DefaultValue, DetachedBoundaryChanges, 1);
        await Assert.That(boundaryChanges[1]).IsEqualTo(((object?)NewValue, (object?)null));
        var second = new StackPanel { DataContext = SecondValue };
        second.SetValue(CrossProperty, SecondCross);
        _ = second.Children.Add(boundary);
        await Check(SecondValue, NewValue, SecondCross, ReattachedBoundaryChanges, 1);
        await Assert.That(boundaryChanges[DetachedBoundaryChanges]).IsEqualTo(((object?)null, (object?)SecondValue));

        async Task Check(string? boundaryValue, string? childValue, string crossValue, int boundaryCount, int childCount)
        {
            await Assert.That(boundary.DataContext).IsEqualTo(boundaryValue);
            await Assert.That(boundary.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(boundaryValue);
            await Assert.That(child.DataContext).IsEqualTo(childValue);
            await Assert.That(child.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(childValue);
            await Assert.That(boundary.GetValue(CrossProperty)).IsEqualTo(crossValue);
            await Assert.That(child.GetValue(CrossProperty)).IsEqualTo(crossValue);
            await Assert.That(boundaryChanges.Count).IsEqualTo(boundaryCount);
            await Assert.That(childChanges.Count).IsEqualTo(childCount);
        }
    }

    /// <summary>Checks existing and new descendants when a SkipAllNow boundary changes values and owners.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipAllNowExistingAndNewDescendantEdges()
    {
        var owner = new StackPanel { DataContext = EdgeOwnerValue };
        owner.SetValue(CrossProperty, EdgeCrossOwnerValue);
        var boundary = new ReentrantBoundary();
        boundary.BeginInit();
        var branch = new StackPanel();
        var existing = new Border();
        _ = branch.Children.Add(existing);
        boundary.Child = branch;
        _ = owner.Children.Add(boundary);
        await Assert.That(existing.DataContext).IsEqualTo(EdgeOwnerValue);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        var added = new Border();
        _ = branch.Children.Add(added);
        await Check(EdgeOwnerValue, EdgeOwnerValue, EdgeCrossOwnerValue);
        boundary.DataContext = EdgeBoundaryValue;
        boundary.SetValue(CrossProperty, EdgeCrossLocalValue);
        await Check(EdgeBoundaryValue, EdgeOwnerValue, EdgeCrossLocalValue);
        existing.DataContext = EdgeChildValue;
        await Assert.That(existing.DataContext).IsEqualTo(EdgeChildValue);
        existing.ClearValue(FrameworkElement.DataContextProperty);
        await Check(EdgeBoundaryValue, EdgeOwnerValue, EdgeCrossLocalValue);
        boundary.EndInit();
        owner.Children.Remove(boundary);
        var second = new StackPanel { DataContext = EdgeSecondOwnerValue };
        second.SetValue(CrossProperty, EdgeCrossSecondValue);
        _ = second.Children.Add(boundary);
        await Check(EdgeBoundaryValue, EdgeOwnerValue, EdgeCrossLocalValue);
        boundary.ClearValue(FrameworkElement.DataContextProperty);
        boundary.ClearValue(CrossProperty);
        await Check(EdgeSecondOwnerValue, EdgeOwnerValue, EdgeCrossSecondValue);
        branch.Children.Remove(added);
        _ = branch.Children.Add(added);
        await Check(EdgeSecondOwnerValue, EdgeOwnerValue, EdgeCrossSecondValue);

        async Task Check(string boundaryValue, string descendantValue, string crossValue)
        {
            await Assert.That(boundary.DataContext).IsEqualTo(boundaryValue);
            foreach (var descendant in new FrameworkElement[] { branch, existing, added })
            {
                await Assert.That(descendant.DataContext).IsEqualTo(descendantValue);
                await Assert.That(descendant.GetValue(CrossProperty)).IsEqualTo(crossValue);
            }

            await Assert.That(boundary.GetValue(CrossProperty)).IsEqualTo(crossValue);
        }
    }

    /// <summary>Checks a new direct child does not inherit a retained SkipAllNow boundary value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SkipAllNowNewDirectChildDoesNotBorrowRetainedBoundaryValue()
    {
        var owner = new StackPanel { DataContext = DirectOwnerValue };
        var boundary = new ReentrantBoundary();
        boundary.BeginInit();
        _ = owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo(DirectOwnerValue);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        boundary.DataContext = "direct-boundary";
        boundary.SetValue(CrossProperty, DirectCrossValue);
        var child = new Border();
        boundary.Child = child;
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo(DirectCrossValue);
        child.DataContext = DirectChildValue;
        await Assert.That(child.DataContext).IsEqualTo(DirectChildValue);
        child.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(child.DataContext).IsNull();
        boundary.DataContext = "direct-boundary-changed";
        await Assert.That(child.DataContext).IsNull();
        boundary.EndInit();
        owner.Children.Remove(boundary);
        var second = new StackPanel { DataContext = DirectSecondValue };
        _ = second.Children.Add(boundary);
        boundary.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(boundary.DataContext).IsEqualTo(DirectSecondValue);
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo(DirectCrossValue);
    }

    /// <summary>Checks that clearing retained inheritance reveals a non-null default through reopening.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearNonNullDefaultRetainedPropertyThenReopen(bool contentChild)
    {
        const string ParentValue = "non-null-parent";
        var owner = new StackPanel();
        var boundary = new CallbackBoundary();
        boundary.SetValue(NonNullDefaultProperty, ParentValue);
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        _ = owner.Children.Add(boundary);
        await Assert.That(child.GetValue(NonNullDefaultProperty)).IsEqualTo(ParentValue);
        var changes = NonNullChanges.GetOrCreateValue(child);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        child.ClearValue(NonNullDefaultProperty);
        await Check();
        boundary.Behavior = InheritanceBehavior.Default;
        await Check();
        boundary.EndInit();

        async Task Check()
        {
            var value = child.GetValue(NonNullDefaultProperty);
            var source = DependencyPropertyHelper.GetValueSource(child, NonNullDefaultProperty);
            await Assert.That(value).IsEqualTo(NonNullDefaultValue);
            await Assert.That(source.BaseValueSource).IsEqualTo(BaseValueSource.Default);
            await Assert.That(source.IsExpression).IsFalse();
            await Assert.That(source.IsCurrent).IsFalse();
            await Assert.That(changes.Count).IsEqualTo(1);
            await Assert.That(changes[0]).IsEqualTo(((object?)ParentValue, (object?)NonNullDefaultValue));
        }
    }

    /// <summary>Checks direct clearing of a retained inherited value and later parent changes.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DirectClearOfRetainedInheritedValue(bool contentChild)
    {
        const string BeforeValue = "direct-clear-before";
        var owner = new StackPanel();
        var boundary = new CallbackBoundary { DataContext = BeforeValue };
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        _ = owner.Children.Add(boundary);
        await Assert.That(child.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(BeforeValue);
        var changes = new List<(object? OldValue, object? NewValue)>();
        SubscribeToDataContextChanges(child, changes);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Check(BeforeValue, BaseValueSource.Inherited, 0);
        child.ClearValue(FrameworkElement.DataContextProperty);
        await Check(null, BaseValueSource.Default, 1);
        await Assert.That(changes[0]).IsEqualTo(((object?)BeforeValue, (object?)null));
        boundary.DataContext = "direct-clear-after";
        await Check(null, BaseValueSource.Default, 1);
        boundary.EndInit();

        async Task Check(string? expected, BaseValueSource expectedSource, int count)
        {
            var value = child.GetValue(FrameworkElement.DataContextProperty);
            var source = DependencyPropertyHelper.GetValueSource(child, FrameworkElement.DataContextProperty);
            await Assert.That(value).IsEqualTo(expected);
            await Assert.That(source.BaseValueSource).IsEqualTo(expectedSource);
            await Assert.That(source.IsExpression).IsFalse();
            await Assert.That(source.IsCurrent).IsFalse();
            await Assert.That(changes.Count).IsEqualTo(count);
        }
    }

    /// <summary>Checks retained inheritance when a local expression or current value is cleared.</summary>
    /// <param name="contentChild">Whether the child is a framework content element.</param>
    /// <param name="currentValue">Whether to set a current value instead of a resource expression.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task RetainedValueLocalExpressionAndCurrentValue(bool contentChild, bool currentValue)
    {
        const string ExpressionOwner = "expression-owner";
        const string ExpressionCurrent = "expression-current";
        const int CurrentClearChanges = 2;
        var owner = new StackPanel { DataContext = ExpressionOwner };
        var boundary = new CallbackBoundary();
        boundary.BeginInit();
        DependencyObject child = contentChild ? new FlowDocument() : new Border();
        boundary.Add(child);
        _ = owner.Children.Add(boundary);
        var changes = new List<(object? OldValue, object? NewValue)>();
        SubscribeToDataContextChanges(child, changes);
        await Assert.That(child.GetValue(FrameworkElement.DataContextProperty)).IsEqualTo(ExpressionOwner);
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Check(ExpressionOwner, BaseValueSource.Inherited, false, false, 0);
        SetRetainedChildValue(child, currentValue, ExpressionCurrent);
        await Check(currentValue ? ExpressionCurrent : null, currentValue ? BaseValueSource.Inherited : BaseValueSource.Local, !currentValue, currentValue, 1);
        await Assert.That(changes[0]).IsEqualTo(((object?)ExpressionOwner, currentValue ? (object?)ExpressionCurrent : null));
        child.ClearValue(FrameworkElement.DataContextProperty);
        await Check(null, BaseValueSource.Default, false, false, currentValue ? CurrentClearChanges : 1);
        if (currentValue)
        {
            await Assert.That(changes[1]).IsEqualTo(((object?)ExpressionCurrent, (object?)null));
        }

        boundary.EndInit();

        async Task Check(string? expected, BaseValueSource expectedSource, bool expression, bool current, int count)
        {
            var value = child.GetValue(FrameworkElement.DataContextProperty);
            var source = DependencyPropertyHelper.GetValueSource(child, FrameworkElement.DataContextProperty);
            await Assert.That(value).IsEqualTo(expected);
            await Assert.That(source.BaseValueSource).IsEqualTo(expectedSource);
            await Assert.That(source.IsExpression).IsEqualTo(expression);
            await Assert.That(source.IsCurrent).IsEqualTo(current);
            await Assert.That(changes.Count).IsEqualTo(count);
        }
    }

    /// <summary>Checks content-element inheritance retention and local overrides at a boundary.</summary>
    /// <param name="attached">Whether the boundary is attached during initialization.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrameworkContentChildRetention(bool attached)
    {
        const string InitialOwnerValue = "fce-owner";
        const string OwnerNewValue = "fce-owner-new";
        const string LocalBefore = "fce-local-before";
        var owner = new StackPanel { DataContext = InitialOwnerValue };
        var boundary = new CallbackBoundary();
        boundary.BeginInit();
        if (!attached)
        {
            boundary.DataContext = LocalBefore;
        }

        boundary.SetValue(CrossProperty, "fce-cross-before");
        var child = new FlowDocument();
        boundary.Add(child);
        if (attached)
        {
            _ = owner.Children.Add(boundary);
        }

        await Assert.That(child.DataContext).IsEqualTo(attached ? InitialOwnerValue : LocalBefore);
        var changes = new List<(object? OldValue, object? NewValue)>();
        child.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        var beforeAssignment = boundary.Enumerations;
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Assert.That(boundary.Enumerations - beforeAssignment).IsEqualTo(attached ? 1 : 0);
        await Assert.That(changes.Count).IsEqualTo(0);
        var initial = attached ? InitialOwnerValue : LocalBefore;
        await Assert.That(child.DataContext).IsEqualTo(initial);
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.DataContext = OwnerNewValue;
        var retained = attached ? OwnerNewValue : LocalBefore;
        await Assert.That(child.DataContext).IsEqualTo(retained);
        await Assert.That(changes.Count).IsEqualTo(attached ? 1 : 0);
        if (attached)
        {
            await Assert.That(changes[0]).IsEqualTo(((object?)InitialOwnerValue, (object?)OwnerNewValue));
        }

        await VerifyContentChildOverrideAndReparent(owner, boundary, child, changes, retained, attached);
    }

    /// <summary>Checks a nested SkipAllNow setter with an existing child through reparenting.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedSetterIntroducesSkipNowWithExistingChild()
    {
        const string InitialValue = "nested-old";
        const string NewValue = "nested-new";
        const string SecondValue = "nested-second";
        var owner = new StackPanel { DataContext = InitialValue };
        var boundary = new CallbackBoundary();
        boundary.BeginInit();
        var child = new Border();
        boundary.Add(child);
        _ = owner.Children.Add(boundary);
        await Assert.That(child.DataContext).IsEqualTo(InitialValue);
        var changes = new List<(object? OldValue, object? NewValue)>();
        child.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        var before = boundary.Enumerations;
        var callbacks = 0;
        boundary.OnEnumerating = () =>
        {
            callbacks++;
            boundary.OnEnumerating = null;
            boundary.Behavior = InheritanceBehavior.SkipAllNow;
        };
        boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        await Assert.That(boundary.Enumerations - before).IsEqualTo(1);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(boundary.Behavior).IsEqualTo(InheritanceBehavior.SkipAllNow);
        await Assert.That(boundary.DataContext).IsEqualTo(InitialValue);
        await Assert.That(child.DataContext).IsEqualTo(InitialValue);
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.DataContext = NewValue;
        await Assert.That(boundary.DataContext).IsEqualTo(NewValue);
        await Assert.That(child.DataContext).IsEqualTo(NewValue);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(((object?)InitialValue, (object?)NewValue));
        boundary.EndInit();
        owner.Children.Remove(boundary);
        await Assert.That(boundary.DataContext).IsNull();
        await Assert.That(child.DataContext).IsEqualTo(NewValue);
        await Assert.That(changes.Count).IsEqualTo(1);
        var second = new StackPanel { DataContext = SecondValue };
        _ = second.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo(SecondValue);
        await Assert.That(child.DataContext).IsEqualTo(NewValue);
        await Assert.That(changes.Count).IsEqualTo(1);
    }

    /// <summary>Checks reentrant initialization and behavior changes during logical child enumeration.</summary>
    /// <param name="initialize">Whether the callback completes initialization.</param>
    /// <param name="outerBehavior">The behavior set by the outer operation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, InheritanceBehavior.SkipToAppNext)]
    [Arguments(true, InheritanceBehavior.SkipToAppNext)]
    [Arguments(false, InheritanceBehavior.SkipAllNow)]
    [Arguments(true, InheritanceBehavior.SkipAllNow)]
    public async Task BehaviorSetterLogicalChildrenReentrancy(bool initialize, InheritanceBehavior outerBehavior)
    {
        const string EnumerationOwner = "enumeration-owner";
        var owner = new StackPanel { DataContext = EnumerationOwner };
        var boundary = new CallbackBoundary();
        boundary.BeginInit();
        boundary.Add(new Border());
        _ = owner.Children.Add(boundary);
        var before = boundary.Enumerations;
        var callbacks = 0;
        boundary.OnEnumerating = () =>
        {
            callbacks++;
            boundary.OnEnumerating = null;
            if (initialize)
            {
                boundary.EndInit();
            }
            else
            {
                boundary.Behavior = InheritanceBehavior.SkipAllNext;
            }
        };
        boundary.Behavior = outerBehavior;
        await Assert.That(boundary.Enumerations - before).IsEqualTo(1);
        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(boundary.Behavior).IsEqualTo(initialize ? outerBehavior : InheritanceBehavior.SkipAllNext);
        await Assert.That(boundary.IsInitialized).IsEqualTo(initialize);
        await Assert.That(boundary.DataContext).IsEqualTo(EnumerationOwner);
        if (boundary.IsInitialized)
        {
            return;
        }

        boundary.EndInit();
    }

    /// <summary>Checks clearing a direct child's local override after an inheritance boundary changes.</summary>
    /// <param name="attached">Whether the boundary is attached during initialization.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExistingDirectChildLocalOverrideClearsRetainedInheritance(bool attached)
    {
        const string BeforeValue = "before-flip-local";
        const string AfterValue = "after-flip-local";
        const string ChildValue = "child-local";
        const string AfterCross = "after-cross";
        const string LastCross = "last-cross";
        const int ExpectedChanges = 2;
        var boundary = new ReentrantBoundary { DataContext = BeforeValue };
        boundary.SetValue(CrossProperty, "before-cross");
        boundary.BeginInit();
        if (attached)
        {
            _ = new StackPanel().Children.Add(boundary);
        }

        var child = new Border();
        boundary.Child = child;
        await Assert.That(child.DataContext).IsEqualTo(BeforeValue);
        var changes = new List<(object? OldValue, object? NewValue)>();
        child.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        boundary.Behavior = InheritanceBehavior.SkipAllNow;
        await Assert.That(child.DataContext).IsEqualTo(BeforeValue);
        await Assert.That(changes.Count).IsEqualTo(0);
        boundary.DataContext = AfterValue;
        boundary.SetValue(CrossProperty, AfterCross);
        var retained = attached ? BeforeValue : AfterValue;
        await Assert.That(child.DataContext).IsEqualTo(retained);
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo(AfterCross);
        await Assert.That(changes.Count).IsEqualTo(0);
        child.DataContext = ChildValue;
        await Assert.That(child.DataContext).IsEqualTo(ChildValue);
        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0]).IsEqualTo(((object?)retained, (object?)ChildValue));
        child.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(ExpectedChanges);
        await Assert.That(changes[1]).IsEqualTo(((object?)ChildValue, (object?)null));
        boundary.DataContext = "last-parent-local";
        boundary.SetValue(CrossProperty, LastCross);
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo(LastCross);
        await Assert.That(changes.Count).IsEqualTo(ExpectedChanges);
        boundary.EndInit();
    }

    /// <summary>Checks reentrant changes to an attached boundary during parent coercion.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ParentCoercionCanChangeAttachedInitializationBoundary()
    {
        const string InitialValue = "reentrant-old";
        const string NewValue = "reentrant-new";
        const string LastValue = "reentrant-last";
        const int ExpectedChanges = 2;
        var owner = new ReentrantOwner { DataContext = InitialValue };
        var boundary = new ReentrantBoundary();
        boundary.BeginInit();
        _ = owner.Children.Add(boundary);
        await Assert.That(boundary.DataContext).IsEqualTo(InitialValue);
        var changes = new List<(object? OldValue, object? NewValue)>();
        boundary.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        owner.DuringCoercion = () => boundary.Behavior = InheritanceBehavior.SkipToAppNext;
        owner.DataContext = NewValue;
        await Assert.That(owner.DataContext).IsEqualTo(NewValue);
        await Assert.That(boundary.DataContext).IsEqualTo(InitialValue);
        await Assert.That(boundary.Behavior).IsEqualTo(InheritanceBehavior.SkipToAppNext);
        await Assert.That(changes.Count).IsEqualTo(0);
        owner.DuringCoercion = () => boundary.Behavior = InheritanceBehavior.Default;
        owner.DataContext = LastValue;
        await Assert.That(owner.DataContext).IsEqualTo(LastValue);
        await Assert.That(boundary.DataContext).IsEqualTo(LastValue);
        await Assert.That(boundary.Behavior).IsEqualTo(InheritanceBehavior.Default);
        await Assert.That(changes.Count).IsEqualTo(ExpectedChanges);
        await Assert.That(changes[0].OldValue).IsEqualTo(InitialValue);
        await Assert.That(changes[0].NewValue).IsEqualTo(NewValue);
        await Assert.That(changes[1].OldValue).IsEqualTo(NewValue);
        await Assert.That(changes[1].NewValue).IsEqualTo(LastValue);
        owner.DuringCoercion = null;
        boundary.EndInit();
    }

    /// <summary>Records changes for children being observed by the non-null default test.</summary>
    /// <param name="owner">The object whose value changed.</param>
    /// <param name="args">The change payload.</param>
    private static void OnNonNullDefaultChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (!NonNullChanges.TryGetValue(owner, out var changes))
        {
            return;
        }

        changes.Add((args.OldValue, args.NewValue));
    }

    /// <summary>Subscribes to data context changes on either kind of framework child.</summary>
    /// <param name="child">The framework child.</param>
    /// <param name="changes">The event payload collection.</param>
    private static void SubscribeToDataContextChanges(DependencyObject child, List<(object? OldValue, object? NewValue)> changes)
    {
        if (child is FrameworkContentElement content)
        {
            content.DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        }
        else
        {
            ((FrameworkElement)child).DataContextChanged += (_, e) => changes.Add((e.OldValue, e.NewValue));
        }
    }

    /// <summary>Sets the oracle's current value or missing-resource expression on the child.</summary>
    /// <param name="child">The framework child.</param>
    /// <param name="currentValue">Whether to set a current value.</param>
    /// <param name="value">The value to set when requested.</param>
    private static void SetRetainedChildValue(DependencyObject child, bool currentValue, string value)
    {
        const string MissingKey = "missing-retention-oracle-key";
        if (currentValue)
        {
            child.SetCurrentValue(FrameworkElement.DataContextProperty, value);
        }
        else if (child is FrameworkContentElement content)
        {
            content.SetResourceReference(FrameworkElement.DataContextProperty, MissingKey);
        }
        else
        {
            ((FrameworkElement)child).SetResourceReference(FrameworkElement.DataContextProperty, MissingKey);
        }
    }

    /// <summary>Checks the content child's local override and subsequent boundary reparenting.</summary>
    /// <param name="owner">The original owner.</param>
    /// <param name="boundary">The inheritance boundary.</param>
    /// <param name="child">The content child.</param>
    /// <param name="changes">The child's recorded data context changes.</param>
    /// <param name="retained">The expected retained value.</param>
    /// <param name="attached">Whether the boundary began attached.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyContentChildOverrideAndReparent(
        StackPanel owner,
        CallbackBoundary boundary,
        FlowDocument child,
        List<(object? OldValue, object? NewValue)> changes,
        string retained,
        bool attached)
    {
        const string CrossAfter = "fce-cross-after";
        const string ChildLocal = "fce-child-local";
        const string SecondValue = "fce-second";
        const int DetachedChanges = 2;
        const int AttachedChanges = 3;
        boundary.DataContext = "fce-local-after";
        boundary.SetValue(CrossProperty, CrossAfter);
        await Assert.That(child.DataContext).IsEqualTo(retained);
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo(CrossAfter);
        await Assert.That(changes.Count).IsEqualTo(attached ? 1 : 0);
        child.DataContext = ChildLocal;
        child.ClearValue(FrameworkContentElement.DataContextProperty);
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(changes.Count).IsEqualTo(attached ? AttachedChanges : DetachedChanges);
        await Assert.That(changes[^DetachedChanges]).IsEqualTo(((object?)retained, (object?)ChildLocal));
        await Assert.That(changes[^1]).IsEqualTo(((object?)ChildLocal, (object?)null));
        boundary.EndInit();
        if (attached)
        {
            owner.Children.Remove(boundary);
        }

        var second = new StackPanel { DataContext = SecondValue };
        _ = second.Children.Add(boundary);
        boundary.ClearValue(FrameworkElement.DataContextProperty);
        await Assert.That(boundary.DataContext).IsEqualTo(SecondValue);
        await Assert.That(child.DataContext).IsNull();
        await Assert.That(child.GetValue(CrossProperty)).IsEqualTo(CrossAfter);
        await Assert.That(changes.Count).IsEqualTo(attached ? AttachedChanges : DetachedChanges);
    }

    /// <summary>Creates a property with distinct inheritance behavior on parent and child scopes.</summary>
    /// <param name="name">The property name.</param>
    /// <param name="parentOverride">Whether parent metadata overrides inheritance boundaries.</param>
    /// <param name="childOverride">Whether child metadata overrides inheritance boundaries.</param>
    /// <returns>The registered property.</returns>
    private static DependencyProperty CreateAsymmetricProperty(string name, bool parentOverride, bool childOverride)
    {
        var property = DependencyProperty.RegisterAttached(
            name,
            typeof(string),
            typeof(DocumentInheritanceBoundaryTests),
            new FrameworkPropertyMetadata(DefaultValue, FrameworkPropertyMetadataOptions.Inherits));
        property.OverrideMetadata(typeof(PageContent), new FrameworkPropertyMetadata(DefaultValue, FrameworkPropertyMetadataOptions.Inherits |
            (parentOverride ? FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior : 0)));
        property.OverrideMetadata(typeof(FixedPage), new FrameworkPropertyMetadata(DefaultValue, FrameworkPropertyMetadataOptions.Inherits |
            (childOverride ? FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior : 0)));
        property.OverrideMetadata(typeof(StackPanel), new FrameworkPropertyMetadata(DefaultValue, FrameworkPropertyMetadataOptions.Inherits |
            (parentOverride ? FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior : 0)));
        property.OverrideMetadata(typeof(BoundaryElement), new FrameworkPropertyMetadata(DefaultValue, FrameworkPropertyMetadataOptions.Inherits |
            (childOverride ? FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior : 0)));
        return property;
    }

    /// <summary>Exposes inheritance behavior for boundary tests.</summary>
    private sealed class BoundaryElement : FrameworkElement
    {
        /// <summary>Gets or sets the inheritance boundary behavior.</summary>
        public InheritanceBehavior Behavior { get => InheritanceBehavior; set => InheritanceBehavior = value; }
    }

    /// <summary>Exposes logical-child enumeration to a reentrant boundary callback.</summary>
    private sealed class CallbackBoundary : FrameworkElement
    {
        /// <summary>Stores the published logical child.</summary>
        private DependencyObject? _child;

        /// <summary>Gets or sets the callback invoked during logical-child enumeration.</summary>
        public Action? OnEnumerating { get; set; }

        /// <summary>Gets the number of logical-child enumerations.</summary>
        public int Enumerations { get; private set; }

        /// <summary>Gets or sets the inheritance boundary behavior.</summary>
        public InheritanceBehavior Behavior { get => InheritanceBehavior; set => InheritanceBehavior = value; }

        /// <inheritdoc/>
        protected override System.Collections.IEnumerator LogicalChildren
        {
            get
            {
                Enumerations++;
                OnEnumerating?.Invoke();
                return (_child is null ? Array.Empty<DependencyObject>() : new[] { _child }).GetEnumerator();
            }
        }

        /// <summary>Attaches a logical child for the enumeration test.</summary>
        /// <param name="child">The child to attach.</param>
        public void Add(DependencyObject child)
        {
            _child = child;
            AddLogicalChild(child);
        }
    }

    /// <summary>Runs a callback while the owner's data context is coerced.</summary>
    private sealed class ReentrantOwner : StackPanel
    {
        /// <summary>Installs the data context coercion callback.</summary>
        static ReentrantOwner() => DataContextProperty.OverrideMetadata(
            typeof(ReentrantOwner),
            new FrameworkPropertyMetadata(
                null,
                null,
                static (owner, value) =>
                {
                    ((ReentrantOwner)owner).DuringCoercion?.Invoke();
                    return value;
                }));

        /// <summary>Gets or sets the operation to run during coercion.</summary>
        public Action? DuringCoercion { get; set; }
    }

    /// <summary>Exposes inheritance behavior on the decorator used by the WPF oracle.</summary>
    private sealed class ReentrantBoundary : Decorator
    {
        /// <summary>Gets or sets the inheritance boundary behavior.</summary>
        public InheritanceBehavior Behavior { get => InheritanceBehavior; set => InheritanceBehavior = value; }
    }
}
