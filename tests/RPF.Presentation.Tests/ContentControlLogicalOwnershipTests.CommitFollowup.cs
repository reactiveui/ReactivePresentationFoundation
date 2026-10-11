// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Retains actual commit-entry ordering and independent visual and selected-owner progress.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>The initial content assignment followed by the accepted nested replacement.</summary>
    private const int NestedWritePair = 2;

    /// <summary>The prior arranged width whose cache must be invalidated.</summary>
    private const int PreviousWidth = 17;

    /// <summary>The prior arranged height.</summary>
    private const int PreviousHeight = 11;

    /// <summary>The replacement width that distinguishes the new measured tree.</summary>
    private const int ReplacementWidth = 29;

    /// <summary>The replacement height.</summary>
    private const int ReplacementHeight = 23;

    /// <summary>A successful nested Begin assignment obsoletes the older effective attempt and retains its own logical adoption.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SuccessfulNestedBeginKeepsNestedRawAndLogicalWinner()
    {
        var owner = new BeginReentrantContent();
        var nested = new ContentNode();
        var outer = new ContentNode();
        var written = new List<object?>();
        using var subscription = owner.ObserveChanges(ContentControl.ContentProperty).Subscribe(new ChangeObserver(change => written.Add(change.NewValue)));
        owner.AfterBegin = () => owner.Content = nested;
        owner.Content = outer;
        var order = written.Count == 1 && ReferenceEquals(written[0], nested);
        var current = ReferenceEquals(owner.ReadLocalValue(ContentControl.ContentProperty), nested) && ReferenceEquals(owner.Content, nested) &&
            ReferenceEquals(nested.Parent, owner) && IsSingle(owner.Read(), nested);
        var retired = outer.Parent is null && outer.ParentChanges == 0 && nested.ParentChanges == 1;
        var actualPayload = owner.Log.Changes.Count == 1 && owner.Log.Changes[0].Old is null && ReferenceEquals(owner.Log.Changes[0].New, nested);
        await Assert.That(order).IsTrue();
        await Assert.That(current && retired).IsTrue();
        await Assert.That(actualPayload).IsTrue();
    }

    /// <summary>An outer same-object write cannot fabricate a second hook or repair a nested application's omitted base.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SuccessfulNestedBeginWithTheSameObjectDoesNotRepeatOrRepairItsHook()
    {
        var owner = new BeginReentrantContent();
        var content = new ContentNode();
        owner.Log.OmitBase = true;
        owner.AfterBegin = () =>
        {
            owner.Content = content;
            owner.Log.OmitBase = false;
        };
        owner.Content = content;
        var unchanged = ReferenceEquals(owner.Content, content) && content.Parent is null && IsSingle(owner.Read(), content);
        var hookCalls = owner.Log.Changes.Count;
        var parentChanges = content.ParentChanges;
        await Assert.That(unchanged).IsTrue();
        await Assert.That(hookCalls).IsEqualTo(1);
        await Assert.That(parentChanges).IsEqualTo(0);
    }

    /// <summary>A throwing old physical notification and new initialization cannot skip current attachment or layout invalidation.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task PhysicalRetirementFailureStillAttachesInitializesAndMeasuresTheCurrentContent()
    {
        var owner = new ObservedContent();
        var previous = new FailingPhysicalLeaf { Width = PreviousWidth, Height = PreviousHeight };
        owner.Content = previous;
        owner.Measure(Available);
        owner.Arrange(new(default, Available));
        var wasValid = owner.IsMeasureValid;
        var first = new InvalidOperationException("old physical retirement");
        var secondary = new InvalidOperationException("new initialization");
        previous.DetachFailure = first;
        var next = new LifecycleLeaf { Width = ReplacementWidth, Height = ReplacementHeight };
        var descendant = new FrameworkElement();
        next.AfterPhysical = () => next.AddRaw(descendant);
        descendant.Initialized += (_, _) => ThrowFailure(secondary);
        var actual = Capture(() => owner.Content = next);
        var invalidated = !owner.IsMeasureValid;
        var initializedBeforeLayout = next.IsInitialized && descendant.IsInitialized;
        var retired = previous.Parent is null && previous.VisualParent is null;
        var current = ReferenceEquals(next.Parent, owner) && ReferenceEquals(next.VisualParent, owner) && IsSingle(owner.Read(), next);
        owner.Measure(Available);
        var desired = owner.DesiredSize;
        await Assert.That(actual).IsSameReferenceAs(first);
        await Assert.That(wasValid && invalidated).IsTrue();
        await Assert.That(initializedBeforeLayout && retired && current).IsTrue();
        await Assert.That(desired).IsEqualTo(new(ReplacementWidth, ReplacementHeight));
    }

    /// <summary>A logical base error cannot suppress the selected TabItem's independent owner-copy continuation.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SelectedTabCopyProgressesAfterBaseLogicalCallbackThrows()
    {
        var previous = new ContentNode();
        var next = new ContentNode();
        var factory = new FactoryObservation();
        var tab = new TabItem
        {
            Header = new Border(),
            Content = previous,
            ContentTemplate = new()
            {
                Factory = value =>
                {
                    factory.Value = value;
                    factory.Calls++;
                    return new Border { Width = ReplacementWidth, Height = ReplacementHeight };
                }
            },
        };
        var tabs = SelectTab(tab);
        var first = new InvalidOperationException("selected old logical child");
        previous.ParentChanged = () =>
        {
            if (previous.Parent is not null)
            {
                return;
            }

            ThrowFailure(first);
        };
        var actual = Capture(() => tab.Content = next);
        var published = ReferenceEquals(tabs.SelectedContent, next);
        var logical = previous.Parent is null && next.Parent is null;
        tabs.Measure(Available);
        tabs.UpdateLayout();
        var materialized = ReferenceEquals(factory.Value, next);
        await Assert.That(actual).IsSameReferenceAs(first);
        await Assert.That(published && logical && materialized).IsTrue();
    }

    /// <summary>A superseded outer TabItem hook cannot perform a redundant selector-backed owner refresh.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SupersededTabHookSkipsItsOldOwnerRefresh()
    {
        var previous = new ContentNode();
        var obsolete = new ContentNode();
        var winner = new ContentNode();
        var selector = new WinnerSelector(winner);
        var tab = new TabItem { Header = new Border(), Content = previous, ContentTemplateSelector = selector };
        var tabs = SelectTab(tab);
        var reentered = new Counter();
        previous.ParentChanged = () =>
        {
            if (previous.Parent is not null || reentered.Value != 0)
            {
                return;
            }

            reentered.Value++;
            tab.Content = winner;
        };
        tab.Content = obsolete;
        var published = ReferenceEquals(tab.Content, winner) && ReferenceEquals(tabs.SelectedContent, winner);
        var logical = previous.Parent is null && ReferenceEquals(obsolete.Parent, tab) && ReferenceEquals(winner.Parent, tab);
        tabs.UpdateLayout();
        var winnerRefreshes = selector.WinnerCalls;
        await Assert.That(published && logical && reentered.Value == 1).IsTrue();
        await Assert.That(winnerRefreshes).IsEqualTo(1);
    }

    /// <summary>Creates the actual selected owner and measures its real initial presentation.</summary>
    /// <param name="tab">The actual tab container.</param>
    /// <returns>The real selected owner.</returns>
    private static TabControl SelectTab(TabItem tab)
    {
        var tabs = new TabControl();
        _ = tabs.Items.Add(tab);
        tabs.SelectedIndex = 0;
        tabs.Measure(Available);
        tabs.Arrange(new(default, Available));
        return tabs;
    }

    /// <summary>Runs one actual nested mutation only after the public base Begin has returned.</summary>
    private sealed class BeginReentrantContent : ObservedContent
    {
        /// <summary>Gets or sets the one-shot nested application callback.</summary>
        internal Action? AfterBegin { get; set; }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            var state = base.BeginPropertyChange(args);
            if (ReferenceEquals(args.Property, ContentProperty))
            {
                var callback = AfterBegin;
                AfterBegin = null;
                callback?.Invoke();
            }

            return state;
        }
    }

    /// <summary>Throws at the real old visual callback after its physical pointer is removed.</summary>
    private sealed class FailingPhysicalLeaf : FrameworkElement
    {
        /// <summary>Gets or sets an actual application error armed after initial layout.</summary>
        internal Exception? DetachFailure { get; set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            if (oldParent is null || VisualParent is not null || DetachFailure is not { } failure)
            {
                return;
            }

            ThrowFailure(failure);
        }
    }

    /// <summary>Counts actual template selection of the newest winner rather than inferred property notifications.</summary>
    /// <param name="winner">The independently selected current content identity.</param>
    private sealed class WinnerSelector(object winner) : DataTemplateSelector
    {
        /// <summary>Stores the real selected template.</summary>
        private readonly DataTemplate _template = new() { Factory = static _ => new Border() };

        /// <summary>Gets the actual owner refreshes that select the winner.</summary>
        internal int WinnerCalls { get; private set; }

        /// <inheritdoc/>
        public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
        {
            if (ReferenceEquals(item, winner))
            {
                WinnerCalls++;
            }

            return _template;
        }
    }
}
