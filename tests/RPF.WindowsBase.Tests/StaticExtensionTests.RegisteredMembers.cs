// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF hierarchy lookup and the registered-only static-member path.</summary>
public sealed partial class StaticExtensionTests
{
    /// <summary>Both lookup modes walk the type hierarchy in WPF field-before-property order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StaticMembersFollowWpfHierarchyInBothModes()
    {
        const string switchName = "RPF.ReflectionFallbackEnabled";
        const int expectedPrivateValue = 42;
        const int expectedFieldValue = 17;
        var hadSwitch = AppContext.TryGetSwitch(switchName, out var original);
        try
        {
            await Assert.That(static () => RPF.XamlStaticMemberRegistry.Register(null!)).Throws<ArgumentNullException>();
            RPF.XamlStaticMemberRegistry.Register(typeof(RegisteredStaticChild));
            RPF.XamlStaticMemberRegistry.Register(typeof(RegisteredStaticChild));
            foreach (var reflection in new[] { true, false })
            {
                ReflectionFallbackCacheIsolation.SetSwitch(switchName, reflection);
                await Assert.That(new StaticExtension(nameof(RegisteredStaticBase.HiddenGetter)) { MemberType = typeof(RegisteredStaticChild) }.ProvideValue(null!)).IsEqualTo(expectedPrivateValue);
                await Assert.That(new StaticExtension(nameof(RegisteredStaticChild.Conflict)) { MemberType = typeof(RegisteredStaticChild) }.ProvideValue(null!)).IsEqualTo(expectedFieldValue);
                await Assert.That(static () =>
                    new StaticExtension(nameof(RegisteredStaticChild.WriteOnlyHiding)) { MemberType = typeof(RegisteredStaticChild) }.ProvideValue(null!)).Throws<ArgumentException>();
            }
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(switchName, hadSwitch ? original : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>WindowsBase registration also makes static metadata available to System.Xaml.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertyLookupRegistrationAlsoRegistersStaticMembers()
    {
        const string switchName = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(switchName, out var original);
        try
        {
            ReflectionFallbackCacheIsolation.SetSwitch(switchName, false);
            RuntimeTypeRegistry.RegisterPropertyLookup(typeof(RegisteredStaticOwner));
            await Assert.That(new StaticExtension(nameof(RegisteredStaticOwner.Value)) { MemberType = typeof(RegisteredStaticOwner) }.ProvideValue(null!)).IsEqualTo("registered");
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(switchName, hadSwitch ? original : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Supplies inherited WPF lookup cases.</summary>
    public class RegisteredStaticBase
    {
        /// <summary>An inherited field beats a derived property of the same name.</summary>
        public static readonly int Conflict = FieldValue;

        /// <summary>The base field value.</summary>
        private const int FieldValue = 17;

        /// <summary>The inherited private getter value.</summary>
        private const int GetterValue = 42;

        /// <summary>The base property value.</summary>
        private const int BasePropertyValue = 9;

        /// <summary>Gets or sets a value through a public setter and private getter.</summary>
        public static int HiddenGetter { private get => GetterValue; set { } }

        /// <summary>Gets the base value hidden by a derived write-only property.</summary>
        public static int WriteOnlyHiding => BasePropertyValue;

        /// <summary>Gets or sets an instance member on the non-static base fixture.</summary>
        public int Instance { get; set; }
    }

    /// <summary>Hides base members with different member kinds.</summary>
    public sealed class RegisteredStaticChild : RegisteredStaticBase
    {
        /// <summary>The hidden derived property value.</summary>
        private const int DerivedPropertyValue = 99;

        /// <summary>Gets a property hidden by the base field for WPF static lookup.</summary>
        public static new int Conflict => DerivedPropertyValue;

        /// <summary>Sets a write-only property which hides the base property.</summary>
        [SuppressMessage("Design", "SST1421", Justification = "WPF lookup must be tested against a write-only property hiding a readable base property.")]
        public static new int WriteOnlyHiding { set { } }
    }

    /// <summary>Supplies a separate owner for WindowsBase integration.</summary>
    public sealed class RegisteredStaticOwner
    {
        /// <summary>Gets the registered test value.</summary>
        public static string Value => "registered";

        /// <summary>Gets or sets an instance member on the owner.</summary>
        public int Instance { get; set; }
    }
}
