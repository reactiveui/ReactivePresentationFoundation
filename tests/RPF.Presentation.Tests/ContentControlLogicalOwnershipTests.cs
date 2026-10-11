// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises actual content hooks and logical adoption under the bounded RPF post-commit policy.</summary>
public sealed partial class ContentControlLogicalOwnershipTests
{
    /// <summary>The three effective content transitions in the ordinary override control.</summary>
    private const int ThreeTransitions = 3;

    /// <summary>The two actual parent changes for adoption followed by removal.</summary>
    private const int ParentChangePair = 2;

    /// <summary>The exact resource identity used before any layout.</summary>
    private const string ScopeKey = "content-scope";

    /// <summary>The initial materialized inherited value.</summary>
    private const int InitialInherited = 17;

    /// <summary>The replacement inherited value.</summary>
    private const int UpdatedInherited = 42;

    /// <summary>CC and UC callbacks carry effective old/new values and real data logical membership.</summary>
    /// <param name="userControl">Whether the hook and logical getter are inherited through UserControl.</param>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HookPayloadsAndDataMembershipFollowActualEffectiveChanges(bool userControl)
    {
        var (owner, log, read) = CreateOwner(userControl);
        var first = new object();
        var next = new object();
        owner.Content = first;
        var firstMember = IsSingle(read(), first);
        owner.SetCurrentValue(ContentControl.ContentProperty, next);
        var nextMember = IsSingle(read(), next);
        owner.ClearValue(ContentControl.ContentProperty);
        var cleared = read().Length == 0 && owner.Content is null;
        var exact = HasThreeChanges(log, first, next);
        await Assert.That(firstMember).IsTrue();
        await Assert.That(nextMember).IsTrue();
        await Assert.That(cleared).IsTrue();
        await Assert.That(exact).IsTrue();
    }

    /// <summary>A direct FE is a real logical member with inherited resources and materialized values before measure.</summary>
    /// <param name="userControl">Whether UserControl supplies the content pipeline.</param>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrameworkElementContextAndResourcesAreCurrentBeforeLayout(bool userControl)
    {
        var (owner, _, read) = CreateOwner(userControl);
        var context = new object();
        var resource = new object();
        owner.DataContext = context;
        owner.Resources[ScopeKey] = resource;
        owner.SetValue(ProbeLeaf.InheritedProperty, InitialInherited);
        var child = new ProbeLeaf();
        owner.Content = child;
        child.CoerceValue(ProbeLeaf.InheritedProperty);
        var initial = (int)child.GetValue(ProbeLeaf.InheritedProperty)!;
        var before = child.Coercions;
        owner.SetValue(ProbeLeaf.InheritedProperty, UpdatedInherited);
        var refreshedBeforeRead = child.Coercions > before;
        var inherited = (int)child.GetValue(ProbeLeaf.InheritedProperty)!;
        var logical = ReferenceEquals(child.Parent, owner) && IsSingle(read(), child);
        var scope = ReferenceEquals(child.DataContext, context) && ReferenceEquals(child.TryFindResource(ScopeKey), resource);
        owner.Content = null;
        var removed = child.Parent is null && child.VisualParent is null && read().Length == 0;
        await Assert.That(initial).IsEqualTo(InitialInherited);
        await Assert.That(refreshedBeforeRead).IsTrue();
        await Assert.That(inherited).IsEqualTo(UpdatedInherited);
        await Assert.That(logical && scope && removed).IsTrue();
    }

    /// <summary>A nonvisual FCE uses its actual canonical DataContext property and parent lifecycle.</summary>
    /// <param name="userControl">Whether the inherited UserControl implementation is exercised.</param>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrameworkContentElementContextRefreshesAndClearsWithoutAVisual(bool userControl)
    {
        var (owner, _, read) = CreateOwner(userControl);
        var first = new object();
        var next = new object();
        var local = new object();
        var hidden = new object();
        owner.DataContext = first;
        var child = new ContentNode();
        child.CoerceValue(FrameworkContentElement.DataContextProperty);
        var beforeAttachment = child.DataContext is null;
        var observed = new ContextObserver();
        using var subscription = child.ObserveValue(FrameworkContentElement.DataContextProperty).Subscribe(observed);
        var payloads = new List<DependencyPropertyChangedEventArgs>();
        child.DataContextChanged += (_, args) => payloads.Add(args);
        owner.Content = child;
        var initial = ReferenceEquals(child.DataContext, first);
        var firstPayload = IsContextChange(payloads[^1], null, first);
        owner.DataContext = next;
        var notifiedBeforeRead = ReferenceEquals(observed.Values[^1], next);
        var updated = ReferenceEquals(child.DataContext, next);
        var adopted = ReferenceEquals(child.Parent, owner) && IsSingle(read(), child) && owner.VisualChildren.Count == 0;
        child.DataContext = local;
        var beforeHidden = observed.Values.Count;
        owner.DataContext = hidden;
        var localRetained = ReferenceEquals(child.DataContext, local) && observed.Values.Count == beforeHidden;
        child.ClearValue(FrameworkContentElement.DataContextProperty);
        var clearedLocal = ReferenceEquals(observed.Values[^1], hidden) && ReferenceEquals(child.DataContext, hidden);
        owner.Content = null;
        var removed = child.Parent is null && child.DataContext is null && read().Length == 0;
        var lastPayload = IsContextChange(payloads[^1], hidden, null);
        var parentChanges = child.ParentChanges;
        await Assert.That(beforeAttachment).IsTrue();
        await Assert.That(initial).IsTrue();
        await Assert.That(firstPayload).IsTrue();
        await Assert.That(notifiedBeforeRead).IsTrue();
        await Assert.That(updated).IsTrue();
        await Assert.That(localRetained).IsTrue();
        await Assert.That(clearedLocal).IsTrue();
        await Assert.That(lastPayload).IsTrue();
        await Assert.That(adopted).IsTrue();
        await Assert.That(removed).IsTrue();
        await Assert.That(parentChanges).IsEqualTo(ParentChangePair);
    }

    /// <summary>Template changes and an equal effective object do not synthesize content hook callbacks.</summary>
    /// <returns>The captured asynchronous assertions.</returns>
    [Test]
    public async Task EqualContentAndTemplateOnlyChangesDoNotRaiseTheContentHook()
    {
        var owner = new ObservedContent();
        var data = new object();
        owner.Content = data;
        var before = owner.Log.Changes.Count;
        owner.Content = data;
        owner.ContentTemplate = new() { Factory = static _ => new Border() };
        owner.Template = new() { Factory = static _ => new Border() };
        owner.ContentTemplate = null;
        owner.Template = null;
        var after = owner.Log.Changes.Count;
        var retained = IsSingle(owner.Read(), data);
        await Assert.That(before).IsEqualTo(1);
        await Assert.That(after).IsEqualTo(before);
        await Assert.That(retained).IsTrue();
    }

    /// <summary>Compares captured payload identities without invoking content equality.</summary>
    /// <param name="log">The actual callback log.</param>
    /// <param name="first">The first effective object.</param>
    /// <param name="next">The replacement effective object.</param>
    /// <returns>Whether all three payload pairs are exact.</returns>
    private static bool HasThreeChanges(HookLog log, object first, object next) => log.Changes.Count == ThreeTransitions &&
        log.Changes[0].Old is null && ReferenceEquals(log.Changes[0].New, first) && ReferenceEquals(log.Changes[1].Old, first) &&
        ReferenceEquals(log.Changes[1].New, next) && ReferenceEquals(log.Changes[2].Old, next) && log.Changes[2].New is null;

    /// <summary>Records real inherited-property coercion independently of later lazy reads.</summary>
    private sealed class ProbeLeaf : FrameworkElement
    {
        /// <summary>Identifies the actual materialized inherited probe.</summary>
        internal static readonly DependencyProperty InheritedProperty = DependencyProperty.RegisterAttached(
            "ContentLogicalInherited",
            typeof(int),
            typeof(ProbeLeaf),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        /// <summary>Gets actual materialized inherited evaluations.</summary>
        internal int Coercions { get; private set; }

        /// <summary>Observes the actual value without substituting another value.</summary>
        /// <param name="target">The actual inherited target.</param>
        /// <param name="value">The proposed inherited value.</param>
        /// <returns>The same value.</returns>
        private static object? Coerce(DependencyObject target, object? value)
        {
            if (target is ProbeLeaf leaf)
            {
                leaf.Coercions++;
            }

            return value;
        }
    }
}
