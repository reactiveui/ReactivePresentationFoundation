// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Verifies UI parent core hooks across presentation elements.</summary>
public sealed class UIParentCoreTests
{
    /// <summary>Verifies core hooks are protected internal, oblivious, and virtual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoreTypesExposeProtectedInternalObliviousVirtualParentHooks()
    {
        foreach (var type in (Type[])[typeof(UIElement), typeof(ContentElement)])
        {
            var method = type.GetMethod(UIElementProbe.ParentHookName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
            var nullability = new NullabilityInfoContext();

            await Assert.That(method.ReturnType).IsEqualTo(typeof(DependencyObject));
            await Assert.That(method.IsFamilyOrAssembly).IsTrue();
            await Assert.That(method.IsVirtual).IsTrue();
            await Assert.That(nullability.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Verifies base hooks default to null despite a content parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoreParentHooksDefaultToNullAndContentParentDoesNotChangeTheHook()
    {
        var uiElement = new UIElementProbe();
        var contentElement = new ContentElementProbe();
        var contentParent = new ContentElement();
        ContentOperations.SetParent(contentElement, contentParent);

        await Assert.That(uiElement.ReadBaseParent()).IsNull();
        await Assert.That(contentElement.ReadBaseParent()).IsNull();
    }

    /// <summary>Verifies framework overrides return their single logical parent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrameworkOverridesReturnTheirSingleLogicalParent()
    {
        var parent = new ParentOwner();
        var element = new FrameworkElementProbe();
        var content = new FrameworkContentElementProbe();
        parent.AddLogical(element);
        parent.AddLogical(content);

        await Assert.That(element.ReadBaseParent()).IsSameReferenceAs(parent);
        await Assert.That(content.ReadBaseParent()).IsSameReferenceAs(parent);
    }

    /// <summary>Verifies an external override supplies the parent used for base URI lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExternalUIElementOverrideSuppliesParentCoreForBaseUriLookup()
    {
        var owner = new VisualOwner();
        var intermediateVisual = new DrawingVisual();
        var child = new CustomParentElement(intermediateVisual);
        Uri parentUri = new("https://example.test/parent/", UriKind.Absolute);
        owner.SetValue(BaseUriHelper.BaseUriProperty, parentUri);
        owner.AddVisual(intermediateVisual);

        await Assert.That(child.ReadConfiguredParent()).IsSameReferenceAs(intermediateVisual);
        await Assert.That(BaseUriHelper.GetBaseUri(child)).IsEqualTo(parentUri);
    }

    /// <summary>Exposes the base UI element parent hook to the test.</summary>
    private sealed class UIElementProbe : UIElement
    {
        /// <summary>The reflected parent hook name.</summary>
        internal const string ParentHookName = nameof(GetUIParentCore);

        /// <summary>Reads the base parent hook.</summary>
        /// <returns>The base parent, if any.</returns>
        internal DependencyObject? ReadBaseParent() => GetUIParentCore();
    }

    /// <summary>Exposes the base content element parent hook to the test.</summary>
    private sealed class ContentElementProbe : ContentElement
    {
        /// <summary>Reads the base parent hook.</summary>
        /// <returns>The base parent, if any.</returns>
        internal DependencyObject? ReadBaseParent() => GetUIParentCore();
    }

    /// <summary>Exposes the framework element parent hook to the test.</summary>
    private sealed class FrameworkElementProbe : FrameworkElement
    {
        /// <summary>Reads the base parent hook.</summary>
        /// <returns>The logical parent, if any.</returns>
        internal DependencyObject? ReadBaseParent() => GetUIParentCore();
    }

    /// <summary>Exposes the framework content element parent hook to the test.</summary>
    private sealed class FrameworkContentElementProbe : FrameworkContentElement
    {
        /// <summary>Reads the base parent hook.</summary>
        /// <returns>The logical parent, if any.</returns>
        internal DependencyObject? ReadBaseParent() => GetUIParentCore();
    }

    /// <summary>Supplies an externally selected parent through the UI parent hook.</summary>
    /// <param name="parent">The parent returned by the override.</param>
    private sealed class CustomParentElement(DependencyObject parent) : UIElement
    {
        /// <summary>Reads the configured parent hook.</summary>
        /// <returns>The configured parent.</returns>
        internal DependencyObject ReadConfiguredParent() => GetUIParentCore();

        /// <summary>Returns the configured parent.</summary>
        /// <returns>The configured parent.</returns>
        protected override DependencyObject GetUIParentCore() => parent;
    }

    /// <summary>Provides access to adding logical children.</summary>
    private sealed class ParentOwner : FrameworkElement
    {
        /// <summary>Adds a logical child.</summary>
        /// <param name="child">The child to add.</param>
        internal void AddLogical(object child) => AddLogicalChild(child);
    }

    /// <summary>Provides access to adding visual children.</summary>
    private sealed class VisualOwner : FrameworkElement
    {
        /// <summary>Adds a visual child.</summary>
        /// <param name="child">The child to add.</param>
        internal void AddVisual(Visual child) => AddVisualChild(child);
    }
}
