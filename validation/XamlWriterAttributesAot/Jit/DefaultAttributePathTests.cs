// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace RPF.XamlWriterAttributesAot.Tests;

/// <summary>Checks that ordinary attribute lookup does not initialize the type registry.</summary>
[NotInParallel]
public sealed class DefaultAttributePathTests
{
    /// <summary>The default path leaves unrelated TypeDescriptor registrations unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DefaultLookupDoesNotRegisterOtherTypes()
    {
        const string GeneralSwitch = "RPF.ReflectionFallbackEnabled";
        const string AttributeSwitch = "RPF.XamlWriterAttributeReflectionFallbackEnabled";
        var previousGeneral = AppContext.TryGetSwitch(GeneralSwitch, out var general) ? general : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported;
        var previousAttribute = !AppContext.TryGetSwitch(AttributeSwitch, out var attribute) || attribute;
        var provider = new RegistrationProbe(TypeDescriptor.GetProvider(typeof(string)));
        TypeDescriptor.AddProvider(provider, typeof(string));
        try
        {
            AppContext.SetSwitch(GeneralSwitch, false);
            AppContext.SetSwitch(AttributeSwitch, true);
            _ = AttributeProbe.GetAttributes(typeof(AttributeProbe.EarlyAttributeValue));
            await Assert.That(provider.Calls).IsEqualTo(0);
            AttributeProbe.RegisterValue();
            await Assert.That(provider.Calls).IsGreaterThan(0);
        }
        finally
        {
            AppContext.SetSwitch(GeneralSwitch, previousGeneral);
            AppContext.SetSwitch(AttributeSwitch, previousAttribute);
            TypeDescriptor.RemoveProvider(provider, typeof(string));
        }
    }

    /// <summary>Records registration attempts while delegating ordinary metadata lookup.</summary>
    /// <param name="parent">The provider being wrapped.</param>
    private sealed class RegistrationProbe(TypeDescriptionProvider parent) : TypeDescriptionProvider(parent)
    {
        /// <summary>Gets the number of registration callbacks.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
        {
            Calls++;
        }
    }
}
