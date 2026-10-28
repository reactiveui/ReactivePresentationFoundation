// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native WPF content style serialization contract.</summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class FrameworkContentElementStyleSerializationParityTests
{
    /// <summary>The method has the native public signature and designer metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MethodHasExpectedSignatureAndMetadata()
    {
        var method = typeof(FrameworkContentElement).GetMethod(nameof(FrameworkContentElement.ShouldSerializeStyle), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(method.IsPublic).IsTrue();
        await Assert.That(method.IsVirtual).IsFalse();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(bool));
        await Assert.That(method.GetParameters().Length).IsEqualTo(0);
        await Assert.That(method.GetCustomAttribute<EditorBrowsableAttribute>()?.State).IsEqualTo(EditorBrowsableState.Never);
    }

    /// <summary>Local values, including null, serialize until cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalStyleAndNullSerializeUntilCleared()
    {
        var element = new Run();
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
        element.Style = new(typeof(Run));
        await Assert.That(element.ShouldSerializeStyle()).IsTrue();
        element.Style = null;
        await Assert.That(element.ShouldSerializeStyle()).IsTrue();
        element.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
    }

    /// <summary>Implicit styles do not serialize while a local null does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitStyleDoesNotSerialize()
    {
        var element = new Run();
        var style = new Style(typeof(Run));
        element.Resources[typeof(Run)] = style;
        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
        element.Style = null;
        await Assert.That(element.ShouldSerializeStyle()).IsTrue();
        element.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(element.Style).IsSameReferenceAs(style);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
    }

    /// <summary>Current values serialize when they change the default value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentStyleIsSerialized()
    {
        var element = new Run();
        element.SetCurrentValue(FrameworkContentElement.StyleProperty, null!);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
        element.SetCurrentValue(FrameworkContentElement.StyleProperty, new Style(typeof(Run)));
        await Assert.That(element.ShouldSerializeStyle()).IsTrue();
        element.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(element.ShouldSerializeStyle()).IsFalse();
    }

    /// <summary>Local bindings and resource references serialize even when their values are null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocalExpressionsSerialize()
    {
        var bound = new Run();
        _ = BindingOperations.SetBinding(bound, FrameworkContentElement.StyleProperty, new Binding(nameof(StyleSource.Value)) { Source = new StyleSource() });
        await Assert.That(bound.ShouldSerializeStyle()).IsTrue();
        bound.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(bound.ShouldSerializeStyle()).IsFalse();
        var resource = new Run();
        resource.SetResourceReference(FrameworkContentElement.StyleProperty, "missing-style");
        await Assert.That(resource.ShouldSerializeStyle()).IsTrue();
        resource.ClearValue(FrameworkContentElement.StyleProperty);
        await Assert.That(resource.ShouldSerializeStyle()).IsFalse();
    }

    /// <summary>Serialization checks preserve the owning dispatcher thread requirement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadIsRejected()
    {
        var element = new Run();
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = element.ShouldSerializeStyle();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Supplies a null style to a binding.</summary>
    private sealed class StyleSource
    {
        /// <summary>Gets the bound style.</summary>
        public Style? Value => null;
    }
}
