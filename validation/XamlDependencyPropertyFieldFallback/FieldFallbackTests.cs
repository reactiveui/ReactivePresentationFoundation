// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF;

namespace RPF.XamlDependencyPropertyFieldFallback.Tests;

/// <summary>Checks the default dependency-property field reflection path.</summary>
public sealed class FieldFallbackTests
{
    /// <summary>An unregistered owner is discoverable by default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReflectionIsEnabledByDefault()
    {
        await Assert.That(XamlDependencyPropertyFieldRegistry.ReflectionFallbackEnabled).IsTrue();
        await Assert.That(XamlDependencyPropertyFieldRegistry.GetField(typeof(Owner), nameof(Owner.ValueProperty))?.GetValue(null))
            .IsSameReferenceAs(Owner.ValueProperty);
    }

    /// <summary>An unregistered owner.</summary>
    public sealed class Owner
    {
        /// <summary>Identifies the field.</summary>
        public static readonly object ValueProperty = new();

        /// <summary>Gets an instance value.</summary>
        public bool Value => true;
    }
}
