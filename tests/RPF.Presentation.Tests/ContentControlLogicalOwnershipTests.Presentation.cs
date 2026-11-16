// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Separates the logical content owner from its real visual presentation adapters.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>A real control-template presenter borrows content without stealing the outer logical parent.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task ControlTemplatePresenterKeepsTheOuterLogicalOwner()
    {
        var owner = new ObservedContent();
        var context = new object();
        owner.DataContext = context;
        var child = new Border { Width = InitialInherited, Height = InitialInherited };
        var presenter = new ContentPresenter();
        owner.Template = new() { Factory = _ => presenter };
        owner.Content = child;
        var beforeLayout = ReferenceEquals(child.Parent, owner) && IsSingle(owner.Read(), child);
        var applied = owner.ApplyTemplate();
        owner.Measure(Available);
        owner.Arrange(new(default, Available));
        var actualPresentation = ReferenceEquals(child.VisualParent, presenter) && ReferenceEquals(presenter.TemplatedParent, owner);
        var logical = ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.DataContext, context);
        var sized = child.RenderSize.Width > 0 && child.RenderSize.Height > 0;
        await Assert.That(beforeLayout && applied).IsTrue();
        await Assert.That(actualPresentation && logical && sized).IsTrue();
    }

    /// <summary>Generated data-template visuals do not replace the content object's own logical membership.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task DataTemplateReceivesTheActualLogicallyOwnedContent()
    {
        var owner = new ObservedContent();
        var content = new ContentNode();
        var generated = new Border { Width = InitialInherited, Height = InitialInherited };
        var factory = new FactoryObservation();
        owner.ContentTemplate = new()
        {
            Factory = value =>
            {
                factory.Value = value;
                factory.Calls++;
                return generated;
            }
        };
        owner.Content = content;
        var beforeLayout = ReferenceEquals(content.Parent, owner) && IsSingle(owner.Read(), content);
        owner.Measure(Available);
        owner.Arrange(new(default, Available));
        var actual = ReferenceEquals(factory.Value, content) && factory.Calls == 1 && ReferenceEquals(generated.VisualParent, owner);
        var logical = ReferenceEquals(content.Parent, owner) && IsSingle(owner.Read(), content) && generated.Parent is null;
        await Assert.That(beforeLayout).IsTrue();
        await Assert.That(actual && logical).IsTrue();
    }

    /// <summary>The existing composed HeaderedContentControl presenter retains the outer logical parent.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task HeaderedContentPresenterDoesNotReadoptItsOuterContent()
    {
        var child = new Border { Width = InitialInherited, Height = InitialInherited };
        var owner = new HeaderedContentControl { OverridesDefaultStyle = true, Header = new Border(), Content = child };
        owner.Measure(Available);
        owner.Arrange(new(default, Available));
        var logical = ReferenceEquals(child.Parent, owner);
        var physical = child.VisualParent is ContentPresenter;
        owner.Content = null;
        var removed = child.Parent is null && child.VisualParent is null;
        await Assert.That(logical).IsTrue();
        await Assert.That(physical).IsTrue();
        await Assert.That(removed).IsTrue();
    }

    /// <summary>Selection moves only presentation while each tab remains its actual content's logical owner.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task SelectedTabPresentationPreservesBothTabContentOwners()
    {
        var firstContent = new Border { Width = InitialInherited, Height = InitialInherited };
        var nextContent = new Border { Width = InitialInherited, Height = InitialInherited };
        var first = new ObservedTab { Header = new Border(), Content = firstContent };
        var next = new ObservedTab { Header = new Border(), Content = nextContent };
        var tabs = new TabControl();
        _ = tabs.Items.Add(first);
        _ = tabs.Items.Add(next);
        tabs.SelectedIndex = 0;
        tabs.Measure(Available);
        tabs.Arrange(new(default, Available));
        var initial = ReferenceEquals(firstContent.Parent, first) && firstContent.VisualParent is ContentPresenter;
        tabs.SelectedIndex = 1;
        tabs.Measure(Available);
        tabs.Arrange(new(default, Available));
        var ownership = ReferenceEquals(firstContent.Parent, first) && ReferenceEquals(nextContent.Parent, next);
        var presentation = firstContent.VisualParent is null && nextContent.VisualParent is ContentPresenter && ReferenceEquals(tabs.SelectedContent, nextContent);
        var oneHookEach = first.ContentChanges == 1 && next.ContentChanges == 1;
        await Assert.That(initial && ownership).IsTrue();
        await Assert.That(presentation).IsTrue();
        await Assert.That(oneHookEach).IsTrue();
    }

    /// <summary>A standalone presenter can borrow nonvisual content without removing the actual owner's membership.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task StandalonePresenterClearCannotDetachAnotherOwnersLogicalContent()
    {
        var owner = new ObservedContent();
        var child = new ContentNode();
        owner.Content = child;
        var presenter = new ContentPresenter { Content = child };
        var copied = ReferenceEquals(child.Parent, owner) && ReferenceEquals(presenter.Content, child);
        presenter.Content = null;
        var preserved = ReferenceEquals(child.Parent, owner) && IsSingle(owner.Read(), child) && child.ParentChanges == 1;
        owner.Content = null;
        var removed = child.Parent is null && child.ParentChanges == ParentChangePair;
        await Assert.That(copied && preserved).IsTrue();
        await Assert.That(removed).IsTrue();
    }

    /// <summary>A data template permits independent visual ownership without stealing that visual tree.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task TemplatedContentCanAdoptAVisualOnlyOwnedElementWithoutMovingItsVisualParent()
    {
        var visual = new RawHost();
        var content = new FrameworkElement();
        visual.AddRaw(content);
        var owner = new ObservedContent { ContentTemplate = new() { Factory = static _ => new Border() } };
        owner.Content = content;
        var logical = ReferenceEquals(content.Parent, owner) && IsSingle(owner.Read(), content);
        var physical = ReferenceEquals(content.VisualParent, visual);
        owner.Content = null;
        var removed = content.Parent is null && ReferenceEquals(content.VisualParent, visual);
        await Assert.That(logical && physical && removed).IsTrue();
    }

    /// <summary>A genuine template factory replacing Content cannot attach its obsolete result over a newer logical winner.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task FactoryReentryRetiresTheOldLogicalContentAndKeepsTheCurrentVisual()
    {
        var owner = new ObservedContent();
        var original = new ContentNode();
        var winner = new Border();
        var obsolete = new Border();
        owner.ContentTemplate = new()
        {
            Factory = _ =>
            {
                owner.ContentTemplate = null;
                owner.Content = winner;
                return obsolete;
            }
        };
        owner.Content = original;
        owner.Measure(Available);
        var current = ReferenceEquals(owner.Content, winner) && ReferenceEquals(winner.Parent, owner) && ReferenceEquals(winner.VisualParent, owner);
        var retired = original.Parent is null && obsolete.Parent is null && obsolete.VisualParent is null;
        var members = IsSingle(owner.Read(), winner);
        await Assert.That(current && retired && members).IsTrue();
    }

    /// <summary>Captures genuine factory arguments and invocation counts.</summary>
    private sealed class FactoryObservation
    {
        /// <summary>Gets or sets the actual data argument.</summary>
        internal object? Value { get; set; }

        /// <summary>Gets or sets actual factory invocations.</summary>
        internal int Calls { get; set; }
    }

    /// <summary>Observes the migrated TabItem base hook without adding a second manual dispatch.</summary>
    private sealed class ObservedTab : TabItem
    {
        /// <summary>Gets actual content hook entries.</summary>
        internal int ContentChanges { get; private set; }

        /// <inheritdoc/>
        protected override void OnContentChanged(object oldContent, object newContent)
        {
            ContentChanges++;
            base.OnContentChanged(oldContent, newContent);
        }
    }

    /// <summary>Provides physical membership independently of any logical parent.</summary>
    private sealed class RawHost : FrameworkElement
    {
        /// <summary>Uses the real protected visual attachment helper.</summary>
        /// <param name="child">The actual unparented visual.</param>
        internal void AddRaw(Visual child) => AddVisualChild(child);
    }
}
