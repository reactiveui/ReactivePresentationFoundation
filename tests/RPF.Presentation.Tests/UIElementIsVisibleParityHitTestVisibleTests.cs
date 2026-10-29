// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF hit-test visibility API and visual-tree coercion contract.</summary>
public sealed class UIElementIsVisibleParityHitTestVisibleTests
{
    /// <summary>Checks the dependency-property registration and declared CLR API.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PropertyAndEventExposeWpfMetadata()
    {
        const int callbackParameterCount = 2;
        const int accessorParameterCount = 1;
        var field = typeof(UIElement).GetField(nameof(UIElement.IsHitTestVisibleProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var property = typeof(UIElement).GetProperty(nameof(UIElement.IsHitTestVisible), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var eventInfo = typeof(UIElement).GetEvent(nameof(UIElement.IsHitTestVisibleChanged), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var dependencyProperty = UIElement.IsHitTestVisibleProperty;
        var metadata = dependencyProperty.GetMetadata(typeof(UIElement));

        await Assert.That(field).IsNotNull();
        await Assert.That(field!.IsInitOnly).IsTrue();
        await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(dependencyProperty.OwnerType).IsEqualTo(typeof(UIElement));
        await Assert.That(dependencyProperty.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(dependencyProperty.ReadOnly).IsFalse();
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.SetMethod!.IsPublic).IsTrue();
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        await Assert.That((bool)metadata.DefaultValue!).IsTrue();
        var changed = metadata.PropertyChangedCallback;
        var coerce = metadata.CoerceValueCallback;
        await Assert.That(changed).IsNotNull();
        await Assert.That(coerce).IsNotNull();
        await Assert.That(changed!.Target).IsNull();
        await Assert.That(changed.Method.Name).IsEqualTo("OnIsHitTestVisibleChanged");
        await Assert.That(changed.Method.DeclaringType).IsEqualTo(typeof(UIElement));
        await Assert.That(changed.Method.GetParameters().Length).IsEqualTo(callbackParameterCount);
        await Assert.That(coerce!.Target).IsNull();
        await Assert.That(coerce.Method.Name).IsEqualTo("CoerceIsHitTestVisible");
        await Assert.That(coerce.Method.DeclaringType).IsEqualTo(typeof(UIElement));
        await Assert.That(coerce.Method.GetParameters().Length).IsEqualTo(callbackParameterCount);
        await Assert.That(eventInfo).IsNotNull();
        await Assert.That(eventInfo!.EventHandlerType).IsEqualTo(typeof(DependencyPropertyChangedEventHandler));
        foreach (var accessor in new[] { eventInfo.GetAddMethod()!, eventInfo.GetRemoveMethod()! })
        {
            await Assert.That(accessor.IsPublic).IsTrue();
            await Assert.That(accessor.IsSpecialName).IsTrue();
            await Assert.That(accessor.ReturnType).IsEqualTo(typeof(void));
            await Assert.That(accessor.GetParameters().Length).IsEqualTo(accessorParameterCount);
            await Assert.That(accessor.GetParameters()[0].ParameterType).IsEqualTo(typeof(DependencyPropertyChangedEventHandler));
        }
    }

    /// <summary>Notifications precede descendant coercion, including through a raw visual.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ParentTransitionsCoerceRawVisualDescendantAfterParentEvent()
    {
        var root = new VisualRoot();
        var bridge = new RawVisual();
        var child = new UIElement();
        root.Add(bridge);
        bridge.Add(child);
        var calls = new List<string>();
        var payloadsMatch = true;
        root.IsHitTestVisibleChanged += (sender, args) =>
        {
            payloadsMatch &= ReferenceEquals(sender, root) && ReferenceEquals(args.Property, UIElement.IsHitTestVisibleProperty);
            calls.Add($"parent:{args.OldValue}:{args.NewValue}:child={child.IsHitTestVisible}");
        };
        child.IsHitTestVisibleChanged += (sender, args) =>
        {
            payloadsMatch &= ReferenceEquals(sender, child) && ReferenceEquals(args.Property, UIElement.IsHitTestVisibleProperty);
            calls.Add($"child:{args.OldValue}:{args.NewValue}:parent={root.IsHitTestVisible}");
        };

        root.IsHitTestVisible = false;
        var disabled = child.IsHitTestVisible;
        root.IsHitTestVisible = true;
        var enabled = child.IsHitTestVisible;

        await Assert.That(disabled).IsFalse();
        await Assert.That(enabled).IsTrue();
        await Assert.That(payloadsMatch).IsTrue();
        await Assert.That(string.Join(",", calls)).IsEqualTo(
            "parent:True:False:child=True,child:True:False:parent=False,parent:False:True:child=False,child:False:True:parent=True");
    }

    /// <summary>A local true survives parent coercion while a local false remains disabled after recovery.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ParentCoercionPreservesRequestedLocalValue()
    {
        var root = new VisualRoot();
        var child = new UIElement { IsHitTestVisible = true };
        root.Add(child);
        root.IsHitTestVisible = false;
        var coerced = child.IsHitTestVisible;
        var requested = (bool)child.ReadLocalValue(UIElement.IsHitTestVisibleProperty);
        root.IsHitTestVisible = true;
        var restored = child.IsHitTestVisible;
        child.IsHitTestVisible = false;
        root.IsHitTestVisible = false;
        root.IsHitTestVisible = true;
        var locallyDisabled = child.IsHitTestVisible;
        var finalRequested = (bool)child.ReadLocalValue(UIElement.IsHitTestVisibleProperty);

        await Assert.That(coerced).IsFalse();
        await Assert.That(requested).IsTrue();
        await Assert.That(restored).IsTrue();
        await Assert.That(locallyDisabled).IsFalse();
        await Assert.That(finalRequested).IsFalse();
    }

    /// <summary>Attachment and detachment reevaluate the nearest visual UIElement constraint.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AttachDetachAndReparentThroughRawVisualReevaluate()
    {
        var disabled = new VisualRoot { IsHitTestVisible = false };
        var enabled = new VisualRoot();
        var bridge = new RawVisual();
        var child = new UIElement { IsHitTestVisible = true };
        bridge.Add(child);
        var transitions = new List<string>();
        child.IsHitTestVisibleChanged += (_, args) => transitions.Add($"{args.OldValue}:{args.NewValue}");

        disabled.Add(bridge);
        var attachedDisabled = child.IsHitTestVisible;
        disabled.Remove(bridge);
        var detached = child.IsHitTestVisible;
        enabled.Add(bridge);
        var attachedEnabled = child.IsHitTestVisible;
        enabled.Remove(bridge);
        disabled.Add(bridge);
        var reattachedDisabled = child.IsHitTestVisible;
        var requested = (bool)child.ReadLocalValue(UIElement.IsHitTestVisibleProperty);

        await Assert.That(attachedDisabled).IsFalse();
        await Assert.That(detached).IsTrue();
        await Assert.That(attachedEnabled).IsTrue();
        await Assert.That(reattachedDisabled).IsFalse();
        await Assert.That(requested).IsTrue();
        await Assert.That(string.Join(",", transitions)).IsEqualTo("True:False,False:True,True:False");
    }

    /// <summary>A derived parent hook that omits base skips the direct force-inheritance synchronization.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task OmittedBaseParentHookDoesNotSynchronizeHitTestVisibility()
    {
        const int expectedParentCalls = 1;
        var parent = new VisualRoot { IsHitTestVisible = false };
        var child = new IgnoreParentNotificationElement { IsHitTestVisible = true };
        var initiallyVisible = child.IsHitTestVisible;
        var changes = 0;
        child.IsHitTestVisibleChanged += (_, _) => changes++;
        parent.Add(child);
        var afterAttach = child.IsHitTestVisible;
        var parentCalls = child.ParentCalls;
        var localValue = (bool)child.ReadLocalValue(UIElement.IsHitTestVisibleProperty);

        await Assert.That(initiallyVisible).IsTrue();
        await Assert.That(afterAttach).IsTrue();
        await Assert.That(localValue).IsTrue();
        await Assert.That(parentCalls).IsEqualTo(expectedParentCalls);
        await Assert.That(changes).IsEqualTo(0);
    }

    /// <summary>Nested parent changes settle before the outer descendant invalidation resumes.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReentrantParentChangeKeepsDescendantAtSettledValue()
    {
        var root = new VisualRoot();
        var child = new UIElement();
        root.Add(child);
        var calls = new List<string>();
        root.IsHitTestVisibleChanged += (_, args) =>
        {
            calls.Add($"parent:{args.NewValue}:child={child.IsHitTestVisible}");
            if (args.NewValue is not false)
            {
                return;
            }

            root.IsHitTestVisible = true;
        };
        child.IsHitTestVisibleChanged += (_, args) => calls.Add($"child:{args.NewValue}");
        root.IsHitTestVisible = false;
        var parentVisible = root.IsHitTestVisible;
        var childVisible = child.IsHitTestVisible;

        await Assert.That(parentVisible).IsTrue();
        await Assert.That(childVisible).IsTrue();
        await Assert.That(string.Join(",", calls)).IsEqualTo("parent:False:child=True,parent:True:child=True");
    }

    /// <summary>Null removal depends on the shared event store rather than this event alone.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NullHandlerRemovalFollowsSharedStoreLifetime()
    {
        var element = new UIElement();
        var freshRemoval = CaptureFailure(() => element.IsHitTestVisibleChanged -= null!);
        var failedAdd = CaptureFailure(() => element.IsHitTestVisibleChanged += null!);
        var allocatedRemoval = CaptureFailure(() => element.IsHitTestVisibleChanged -= null!);
        DependencyPropertyChangedEventHandler absent = static (_, _) => { };
        element.IsHitTestVisibleChanged -= absent;
        var reclaimedRemoval = CaptureFailure(() => element.IsHitTestVisibleChanged -= null!);
        DependencyPropertyChangedEventHandler visible = static (_, _) => { };
        element.IsVisibleChanged += visible;
        var sharedRemoval = CaptureFailure(() => element.IsHitTestVisibleChanged -= null!);
        element.IsVisibleChanged -= visible;
        var finalRemoval = CaptureFailure(() => element.IsHitTestVisibleChanged -= null!);

        await Assert.That(freshRemoval).IsNull();
        await Assert.That(failedAdd).IsTypeOf<ArgumentNullException>();
        await Assert.That(((ArgumentNullException)failedAdd!).ParamName).IsEqualTo("handler");
        await Assert.That(allocatedRemoval).IsTypeOf<ArgumentNullException>();
        await Assert.That(reclaimedRemoval).IsNull();
        await Assert.That(sharedRemoval).IsTypeOf<ArgumentNullException>();
        await Assert.That(finalRemoval).IsNull();
    }

    /// <summary>Captures the synchronous exception, if any, from an event accessor.</summary>
    /// <param name="action">The accessor operation.</param>
    /// <returns>The failure or null.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Deliberately bypasses UIElement's parent-change synchronization.</summary>
    private sealed class IgnoreParentNotificationElement : UIElement
    {
        /// <summary>Gets the number of parent-change callbacks.</summary>
        internal int ParentCalls { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject oldParent) => ParentCalls++;
    }

    /// <summary>Declares its immediate visual children for the property invalidation walk.</summary>
    private sealed class VisualRoot : UIElement
    {
        /// <summary>Retains the visual children.</summary>
        private readonly List<Visual> _children = [];

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _children.Count;

        /// <summary>Attaches a declared visual child.</summary>
        /// <param name="child">The visual to attach.</param>
        internal void Add(Visual child)
        {
            _children.Add(child);
            AddVisualChild(child);
        }

        /// <summary>Detaches a declared visual child.</summary>
        /// <param name="child">The visual to detach.</param>
        internal void Remove(Visual child)
        {
            RemoveVisualChild(child);
            _ = _children.Remove(child);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => _children[index];
    }

    /// <summary>A non-UIElement node between containing and contained UIElements.</summary>
    private sealed class RawVisual : Visual
    {
        /// <summary>Retains the visual children.</summary>
        private readonly List<Visual> _children = [];

        /// <inheritdoc/>
        protected override int VisualChildrenCount => _children.Count;

        /// <summary>Attaches a declared visual child.</summary>
        /// <param name="child">The visual to attach.</param>
        internal void Add(Visual child)
        {
            _children.Add(child);
            AddVisualChild(child);
        }

        /// <inheritdoc/>
        protected override Visual GetVisualChild(int index) => _children[index];
    }
}
