// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks native panel construction and overridable collection authority.</summary>
public sealed class PanelCollectionFactoryTests
{
    /// <summary>The native retry and bounded reentry call count.</summary>
    private const int PairCount = 2;

    /// <summary>Panel is abstract with a protected constructor and native collection hooks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructionAndHookDeclarationsMatchNative()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var type = typeof(Panel);
        var constructors = type.GetConstructors(flags);
        var factory = type.GetMethod("CreateUIElementCollection", flags)!;
        var getter = type.GetProperty("InternalChildren", flags)!.GetMethod!;
        await Assert.That(type.IsAbstract).IsTrue();
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(constructors.Length).IsEqualTo(1);
        await Assert.That(constructors[0].IsFamily && constructors[0].GetParameters().Length == 0).IsTrue();
        await Assert.That(factory is { IsFamily: true, IsVirtual: true, IsFinal: false }).IsTrue();
        await Assert.That(factory.ReturnType == typeof(UIElementCollection)).IsTrue();
        await Assert.That(factory.GetParameters()[0].Name).IsEqualTo("logicalParent");
        await Assert.That(getter is { IsFamilyOrAssembly: true, IsVirtual: false }).IsTrue();
        await Assert.That(new NullabilityInfoContext().Create(factory.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Empty logical enumeration does not invoke the collection factory.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LogicalEnumerationRemainsLazy()
    {
        var panel = new FactoryPanel();
        var cursor = panel.LogicalCursor;
        await Assert.That(cursor.MoveNext()).IsFalse();
        cursor.Reset();
        await Assert.That(cursor.MoveNext()).IsFalse();
        await Assert.That(() => _ = cursor.Current).ThrowsExactly<InvalidOperationException>();
        await Assert.That(panel.Calls).IsEqualTo(0);
        await Assert.That(VisualTreeHelper.GetChildrenCount(panel)).IsEqualTo(0);
        await Assert.That(panel.Children.Count).IsEqualTo(0);
        await Assert.That(panel.Calls).IsEqualTo(1);
        await Assert.That(panel.LogicalCursor.MoveNext()).IsFalse();
        await Assert.That(panel.Calls).IsEqualTo(1);
    }

    /// <summary>Public and protected access retain the exact returned factory instance.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultFactoryCachesItsResult()
    {
        var panel = new FactoryPanel();
        var children = panel.Children;
        var child = new Border();
        _ = children.Add(child);
        await Assert.That(panel.Calls).IsEqualTo(1);
        await Assert.That(panel.LastLogicalParent).IsSameReferenceAs(panel);
        await Assert.That(panel.ExposedChildren).IsSameReferenceAs(children);
        await Assert.That(panel.Children).IsSameReferenceAs(children);
        await Assert.That(child.Parent).IsSameReferenceAs(panel);
        var cursor = panel.LogicalCursor;
        await Assert.That(cursor.MoveNext()).IsTrue();
        await Assert.That(cursor.Current).IsSameReferenceAs(child);
        await Assert.That(cursor.MoveNext()).IsFalse();
    }

    /// <summary>A custom hook's independent logical parent is not replaced by the panel.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomFactoryRetainsSplitParentAuthority()
    {
        var logical = new Border();
        var panel = new FactoryPanel();
        var supplied = new UIElementCollection(panel, logical);
        panel.Factory = (_, _) => supplied;
        var child = new Border();
        _ = panel.Children.Add(child);
        await Assert.That(panel.Children).IsSameReferenceAs(supplied);
        await Assert.That(child.Parent).IsSameReferenceAs(logical);
        await Assert.That(VisualTreeHelper.GetParent(child)).IsSameReferenceAs(panel);
        await Assert.That(panel.Calls).IsEqualTo(1);
    }

    /// <summary>A null factory result is returned and retried, without logical reads forcing creation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullFactoryResultRetriesOnNextAccess()
    {
        var panel = new FactoryPanel { Factory = static (_, _) => null! };
        await Assert.That(panel.Children is null).IsTrue();
        await Assert.That(panel.ExposedChildren is null).IsTrue();
        await Assert.That(panel.LogicalCursor.MoveNext()).IsFalse();
        await Assert.That(panel.Calls).IsEqualTo(PairCount);
    }

    /// <summary>The original factory exception escapes and a later access retries normally.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingFactoryRetriesOnNextAccess()
    {
        var expected = new InvalidOperationException("factory failure");
        var panel = new FactoryPanel { Factory = (_, _) => throw expected };
        var actual = await Assert.That(() => _ = panel.Children).ThrowsExactly<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
        panel.Factory = null;
        await Assert.That(panel.Children.Count).IsEqualTo(0);
        await Assert.That(panel.Calls).IsEqualTo(PairCount);
    }

    /// <summary>Bounded factory reentry publishes the outer result after the inner result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantFactoryCachesTheOuterResult()
    {
        var panel = new FactoryPanel
        {
            Factory = static (owner, logical) =>
            {
                if (owner.Calls == 1)
                {
                    owner.ReentrantResult = owner.Children;
                }

                return owner.CreateDirect(logical);
            },
        };
        var outer = panel.Children;
        await Assert.That(panel.Calls).IsEqualTo(PairCount);
        await Assert.That(panel.Children).IsSameReferenceAs(outer);
        await Assert.That(panel.ReentrantResult).IsNotNull();
        await Assert.That(!ReferenceEquals(panel.ReentrantResult, outer)).IsTrue();
    }

    /// <summary>Calling the base factory directly creates an independent collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectFactoryDoesNotReplaceTheCachedCollection()
    {
        var panel = new FactoryPanel();
        var cached = panel.Children;
        _ = cached.Add(new Border());
        var direct = panel.CreateDirect(null!);
        await Assert.That(!ReferenceEquals(cached, direct)).IsTrue();
        await Assert.That(direct.Count).IsEqualTo(0);
        await Assert.That(panel.Children).IsSameReferenceAs(cached);
        await Assert.That(cached.Count).IsEqualTo(1);
        await Assert.That(panel.Calls).IsEqualTo(1);
    }

    /// <summary>Exposes native protected hooks without introducing alternate ownership storage.</summary>
    private sealed class FactoryPanel : Panel
    {
        /// <summary>Gets the actual virtual factory call count.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the last logical owner supplied by the panel.</summary>
        internal FrameworkElement? LastLogicalParent { get; private set; }

        /// <summary>Gets or sets the collection observed by bounded factory reentry.</summary>
        internal UIElementCollection? ReentrantResult { get; set; }

        /// <summary>Gets or sets the application factory callback.</summary>
        internal Func<FactoryPanel, FrameworkElement, UIElementCollection>? Factory { get; set; }

        /// <summary>Gets the native protected collection view.</summary>
        internal UIElementCollection ExposedChildren => InternalChildren;

        /// <summary>Gets logical enumeration independently of collection creation.</summary>
        internal IEnumerator LogicalCursor => LogicalChildren;

        /// <summary>Invokes only the base collection factory.</summary>
        /// <param name="logicalParent">The optional logical owner.</param>
        /// <returns>The independent collection.</returns>
        internal UIElementCollection CreateDirect(FrameworkElement logicalParent) => base.CreateUIElementCollection(logicalParent);

        /// <inheritdoc/>
        protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent)
        {
            Calls++;
            LastLogicalParent = logicalParent;
            return Factory is { } create ? create(this, logicalParent) : base.CreateUIElementCollection(logicalParent);
        }
    }
}
