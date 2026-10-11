// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF style serialization contract.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class FrameworkElementStyleSerializationParityTests
{
    /// <summary>The method has the WPF reflection and designer metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MethodHasExpectedPublicSignatureAndMetadata()
    {
        var method = typeof(FrameworkElement).GetMethod(nameof(FrameworkElement.ShouldSerializeStyle), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(method.IsPublic).IsTrue();
        await Assert.That(method.IsVirtual).IsFalse();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(method.GetParameters().Length).IsEqualTo(0);
        await Assert.That(method.GetCustomAttribute<EditorBrowsableAttribute>()?.State).IsEqualTo(EditorBrowsableState.Never);
    }

    /// <summary>Local styles, including an explicit null, serialize until cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalStyleAndNullSerializeUntilCleared()
    {
        var element = new Button();
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
        element.Style = new(typeof(Button));
        await Assert.That(element.ShouldSerializeStyle()).IsTrue();
        element.Style = null!;
        await Assert.That(element.ShouldSerializeStyle()).IsTrue();
        element.ClearValue(FrameworkElement.StyleProperty);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
    }

    /// <summary>Implicit styles do not serialize; a local null overrides them and does serialize.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitStyleDoesNotSerialize()
    {
        var parent = new StackPanel();
        var style = new Style(typeof(Button));
        parent.Resources[typeof(Button)] = style;
        var element = new Button();
        _ = parent.Children.Add(element);
        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
        element.Style = null!;
        await Assert.That(element.ShouldSerializeStyle()).IsTrue();
        element.ClearValue(FrameworkElement.StyleProperty);
        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
    }

    /// <summary>Current values that change the default are serialized and clearing removes them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentStyleIsSerialized()
    {
        var element = new Button();
        element.SetCurrentValue(FrameworkElement.StyleProperty, null!);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
        element.SetCurrentValue(FrameworkElement.StyleProperty, new Style(typeof(Button)));
        await Assert.That(element.ShouldSerializeStyle()).IsTrue();
        element.ClearValue(FrameworkElement.StyleProperty);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
    }

    /// <summary>Local bindings and resource expressions serialize even when their effective style is null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalExpressionsSerialize()
    {
        var bound = new Button();
        _ = BindingOperations.SetBinding(bound, FrameworkElement.StyleProperty, new Binding(nameof(StyleSource.Value)) { Source = new StyleSource() });
        await Assert.That(bound.ShouldSerializeStyle()).IsTrue();
        bound.ClearValue(FrameworkElement.StyleProperty);
        await Assert.That(bound.ShouldSerializeStyle()).IsFalse();

        var resource = new Button();
        resource.SetResourceReference(FrameworkElement.StyleProperty, "missing-style");
        await Assert.That(resource.ShouldSerializeStyle()).IsTrue();
        resource.ClearValue(FrameworkElement.StyleProperty);
        await Assert.That(resource.ShouldSerializeStyle()).IsFalse();
    }

    /// <summary>Supplies a null style to a binding.</summary>
    private sealed class StyleSource
    {
        /// <summary>Gets the bound style.</summary>
        public Style? Value => null;
    }
}
