// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if RPF_STRICT_TYPE_DESCRIPTOR && RPF_DESCRIPTOR_REFLECTION
using System.ComponentModel;
using System.Windows;

namespace DescriptorLazyRegistered;

/// <summary>Checks strict registered queries with ordinary reflection discovery enabled.</summary>
[NotInParallel]
public sealed class StrictAttachedTests
{
    /// <summary>Registered instance queries include browsable and explicitly set attached properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredInstanceIncludesAttachedProperties()
    {
        const int Replacement = 4;
        TypeDescriptor.RegisterType<object>();
        TypeDescriptor.RegisterType<Target>();
        _ = Owner.OpenProperty;
        var target = new Target();
        target.SetValue(Owner.OpenProperty, 0);
        var openName = $"{nameof(Owner)}.{Owner.OpenProperty.Name}";

        var properties = TypeDescriptor.GetPropertiesFromRegisteredType(target);
        await Assert.That(properties[openName]).IsNotNull();
        await Assert.That(properties["Owner.Allowed"]).IsNotNull();
        await Assert.That(properties["Owner.Hidden"]).IsNull();
        target.SetValue(Owner.OpenProperty, Replacement);
        await Assert.That(properties[openName]!.GetValue(target)).IsEqualTo(Replacement);
        target.ClearValue(Owner.OpenProperty);
        var afterClear = TypeDescriptor.GetPropertiesFromRegisteredType(target);
        await Assert.That(afterClear[openName]).IsNull();
        await Assert.That(afterClear["Owner.Allowed"]).IsNotNull();
    }

    /// <summary>The attached property owner.</summary>
    public static class Owner
    {
        /// <summary>The explicitly set attached property.</summary>
        public static readonly DependencyProperty OpenProperty = DependencyProperty.RegisterAttached("Open", typeof(int), typeof(Owner));

        /// <summary>The browsable attached property.</summary>
        public static readonly DependencyProperty AllowedProperty = DependencyProperty.RegisterAttached("Allowed", typeof(int), typeof(Owner));

        /// <summary>The property without a public accessor.</summary>
        public static readonly DependencyProperty HiddenProperty = DependencyProperty.RegisterAttached("Hidden", typeof(int), typeof(Owner));

        /// <summary>Gets the explicitly set property.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The property value.</returns>
        public static int GetOpen(DependencyObject owner) => (int)owner.GetValue(OpenProperty);

        /// <summary>Gets the browsable property.</summary>
        /// <param name="owner">The target.</param>
        /// <returns>The property value.</returns>
        [AttachedPropertyBrowsableForType(typeof(Target))]
        public static int GetAllowed(DependencyObject owner) => (int)owner.GetValue(AllowedProperty);
    }

    /// <summary>A dependency-property target.</summary>
    public sealed class Target : DependencyObject;
}
#endif
