// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks native items-host metadata and standalone panel transitions.</summary>
public sealed class PanelItemsHostTests
{
    /// <summary>The number of designation transitions and retained manual children.</summary>
    private const int PairCount = 2;

    /// <summary>The native error for a standalone items host.</summary>
    private const string MissingOwnerMessage = "A panel with IsItemsHost=\"true\" is not nested in an ItemsControl. Panel must be nested in ItemsControl to get and show items.";

    /// <summary>The native error for explicit markup additions to an items host.</summary>
    private const string ExplicitChildrenMessage = "Cannot explicitly modify Children collection of Panel used as ItemsPanel for ItemsControl. ItemsControl generates child elements for Panel.";

    /// <summary>The dependency property uses the native bool default and binding restrictions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataMatchesNativeItemsHostProperty()
    {
        var property = Panel.IsItemsHostProperty;
        var metadata = (FrameworkPropertyMetadata)property.GetMetadata(typeof(Panel));
        await Assert.That(property.Name).IsEqualTo("IsItemsHost");
        await Assert.That(property.PropertyType == typeof(bool) && property.OwnerType == typeof(Panel)).IsTrue();
        await Assert.That((bool)metadata.DefaultValue!).IsFalse();
        await Assert.That(metadata.IsNotDataBindable).IsTrue();
        await Assert.That(metadata.AffectsMeasure || metadata.AffectsArrange || metadata.AffectsRender ||
            metadata.AffectsParentMeasure || metadata.AffectsParentArrange || metadata.Inherits || metadata.BindsTwoWayByDefault).IsFalse();
        await Assert.That(metadata.PropertyChangedCallback).IsNotNull();
        await Assert.That(new ProbePanel().IsItemsHost).IsFalse();
    }

    /// <summary>The CLR wrapper and virtual notification preserve their native declarations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrapperAndHookDeclarationsMatchNative()
    {
        var wrapper = typeof(Panel).GetProperty(nameof(Panel.IsItemsHost))!;
        var hook = typeof(Panel).GetMethod("OnIsItemsHostChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
        var parameters = hook.GetParameters();
        await Assert.That(wrapper.PropertyType == typeof(bool) && wrapper.GetMethod!.IsPublic && wrapper.SetMethod!.IsPublic).IsTrue();
        await Assert.That(wrapper.GetCustomAttribute<BindableAttribute>()!.Bindable).IsFalse();
        await Assert.That(wrapper.GetCustomAttribute<System.ComponentModel.CategoryAttribute>()!.Category).IsEqualTo("Behavior");
        await Assert.That(hook is { IsFamily: true, IsVirtual: true, IsFinal: false }).IsTrue();
        await Assert.That(hook.ReturnType == typeof(void)).IsTrue();
        await Assert.That(parameters.Length).IsEqualTo(PairCount);
        await Assert.That(parameters[0].Name).IsEqualTo("oldIsItemsHost");
        await Assert.That(parameters[1].Name).IsEqualTo("newIsItemsHost");
        await Assert.That(parameters[0].ParameterType == typeof(bool) && parameters[1].ParameterType == typeof(bool)).IsTrue();
    }

    /// <summary>Effective-value transitions publish the flag and logical view before the override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HookSeesNewFlagAndLogicalViewBeforeCallingBase()
    {
        var panel = new ProbePanel();
        _ = panel.Children.Add(new Border());
        panel.IsItemsHost = true;
        panel.SetValue(Panel.IsItemsHostProperty, false);
        await Assert.That(panel.Transitions.Count).IsEqualTo(PairCount);
        await Assert.That(panel.Transitions[0]).IsEqualTo((false, true, true, 0));
        await Assert.That(panel.Transitions[1]).IsEqualTo((true, false, false, 1));
        await Assert.That(panel.FactoryCalls).IsEqualTo(1);
    }

    /// <summary>Setting the current effective value does not notify the virtual hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedEffectiveValueDoesNotInvokeHook()
    {
        var panel = new ProbePanel { IsItemsHost = false };
        panel.IsItemsHost = true;
        panel.SetValue(Panel.IsItemsHostProperty, true);
        panel.IsItemsHost = false;
        panel.IsItemsHost = false;
        await Assert.That(panel.Transitions.Count).IsEqualTo(PairCount);
        await Assert.That(panel.FactoryCalls).IsEqualTo(0);
    }

    /// <summary>A standalone flag rejects collection access without creating child storage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StandaloneHostRejectsChildrenWithoutInvokingFactory()
    {
        var panel = new ProbePanel { IsItemsHost = true };
        var error = await Assert.That(() => _ = panel.Children).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error?.Message).IsEqualTo(MissingOwnerMessage);
        await Assert.That(panel.LogicalCursor.MoveNext()).IsFalse();
        await Assert.That(panel.FactoryCalls).IsEqualTo(0);
        panel.IsItemsHost = false;
        await Assert.That(panel.Children.Count).IsEqualTo(0);
        await Assert.That(panel.FactoryCalls).IsEqualTo(1);
    }

    /// <summary>Held manual storage stays writable while hidden and returns unchanged after disabling the flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StandaloneFlagRetainsManualCollectionAndLogicalParents()
    {
        var panel = new ProbePanel();
        var children = panel.Children;
        var first = new Border();
        var second = new Border();
        _ = children.Add(first);
        panel.IsItemsHost = true;
        var error = await Assert.That(() => _ = panel.Children).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error?.Message).IsEqualTo(MissingOwnerMessage);
        await Assert.That(panel.LogicalCursor.MoveNext()).IsFalse();
        await Assert.That(first.Parent).IsSameReferenceAs(panel);
        _ = children.Add(second);
        await Assert.That(children.Count).IsEqualTo(PairCount);
        await Assert.That(second.Parent).IsSameReferenceAs(panel);
        await Assert.That(VisualTreeHelper.GetChildrenCount(panel)).IsEqualTo(PairCount);
        panel.IsItemsHost = false;
        await Assert.That(panel.Children).IsSameReferenceAs(children);
        var cursor = panel.LogicalCursor;
        await Assert.That(cursor.MoveNext()).IsTrue();
        await Assert.That(cursor.Current).IsSameReferenceAs(first);
        await Assert.That(cursor.MoveNext()).IsTrue();
        await Assert.That(cursor.Current).IsSameReferenceAs(second);
        await Assert.That(cursor.MoveNext()).IsFalse();
        await Assert.That(panel.FactoryCalls).IsEqualTo(1);
    }

    /// <summary>Markup rejects explicit children from the flag alone before collection ownership is resolved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StandaloneHostRejectsMarkupChildWithNativeError()
    {
        var panel = new ProbePanel { IsItemsHost = true };
        var child = new Border();
        var error = await Assert.That(() => ((IAddChild)panel).AddChild(child)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error?.Message).IsEqualTo(ExplicitChildrenMessage);
        await Assert.That(child.Parent is null && child.VisualParent is null).IsTrue();
        await Assert.That(panel.FactoryCalls).IsEqualTo(0);
    }

    /// <summary>Exposes the native logical view and records state before base hook execution.</summary>
    private sealed class ProbePanel : Panel
    {
        /// <summary>Gets the actual factory invocation count.</summary>
        internal int FactoryCalls { get; private set; }

        /// <summary>Gets hook arguments and the flag and logical count observed at entry.</summary>
        internal List<(bool OldValue, bool NewValue, bool Flag, int LogicalCount)> Transitions { get; } = [];

        /// <summary>Gets enumeration without requesting child collection creation.</summary>
        internal IEnumerator LogicalCursor => LogicalChildren;

        /// <inheritdoc/>
        protected override UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent)
        {
            FactoryCalls++;
            return base.CreateUIElementCollection(logicalParent);
        }

        /// <inheritdoc/>
        protected override void OnIsItemsHostChanged(bool oldIsItemsHost, bool newIsItemsHost)
        {
            var count = 0;
            var cursor = LogicalCursor;
            while (cursor.MoveNext())
            {
                count++;
            }

            Transitions.Add((oldIsItemsHost, newIsItemsHost, IsItemsHost, count));
            base.OnIsItemsHostChanged(oldIsItemsHost, newIsItemsHost);
        }
    }
}
