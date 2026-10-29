// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF visibility metadata callback shape.</summary>
public sealed class UIElementIsVisibleParityVisibleCallbackTests
{
    /// <summary>The owner metadata exposes WPF's static visibility-change callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IsVisibleMetadataUsesStaticWpfCallback()
    {
        const int parameterCount = 2;
        var metadata = UIElement.IsVisibleProperty.GetMetadata(typeof(UIElement));
        var callback = metadata.PropertyChangedCallback;
        await Assert.That(callback).IsNotNull();
        var method = callback!.Method;
        var parameters = method.GetParameters();
        await Assert.That(callback.Target).IsNull();
        await Assert.That(method.IsStatic).IsTrue();
        await Assert.That(method.DeclaringType).IsEqualTo(typeof(UIElement));
        await Assert.That(method.Name).IsEqualTo("OnIsVisibleChanged");
        await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(parameterCount);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(parameters[1].ParameterType).IsEqualTo(typeof(DependencyPropertyChangedEventArgs));
    }
}
