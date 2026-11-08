// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;

namespace DescriptorGeneratedAccessor;

/// <summary>Exercises generated attached-accessor metadata with reflection fallback disabled.</summary>
public sealed class GeneratedAccessorTests
{
    /// <summary>An external registration provides the owner and value types to the generator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExternalRegistrationDiscoversGetterAndSetter()
    {
        await Assert.That(AppContext.TryGetSwitch("RPF.ReflectionFallbackEnabled", out var enabled) && !enabled).IsTrue();
        var target = new DependencyObject();
        var descriptor = DependencyPropertyDescriptor.FromProperty(Registrar.ValueProperty, typeof(DependencyObject));
        await Assert.That(descriptor).IsNotNull();
        await Assert.That(descriptor.IsAttached).IsTrue();
        await Assert.That(descriptor.DisplayName).IsEqualTo("Generated getter");
        await Assert.That(descriptor.IsReadOnly).IsFalse();
        var value = new AccessorValue();
        descriptor.SetValue(target, value);
        await Assert.That(descriptor.GetValue(target)).IsSameReferenceAs(value);
        await Assert.That(Owner.GetValue(target)).IsSameReferenceAs(value);
    }

    /// <summary>Declares the property outside its fieldless owner.</summary>
    public static class Registrar
    {
        /// <summary>The attached property identity.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(AccessorValue), typeof(Owner));
    }

    /// <summary>Exposes the attached accessor conventions.</summary>
    public static class Owner
    {
        /// <summary>Gets the attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <returns>The attached value.</returns>
        [System.ComponentModel.DisplayName("Generated getter")]
        public static AccessorValue? GetValue(DependencyObject target) => (AccessorValue?)target.GetValue(Registrar.ValueProperty);

        /// <summary>Sets the attached value.</summary>
        /// <param name="target">The target object.</param>
        /// <param name="value">The value.</param>
        public static void SetValue(DependencyObject target, AccessorValue value) => target.SetValue(Registrar.ValueProperty, value);
    }

    /// <summary>A distinct property value type.</summary>
    public sealed class AccessorValue
    {
        /// <summary>Gets or sets the value payload.</summary>
        public int Payload { get; set; }
    }
}
