// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.StaticExtensionGeneratorAot.Tests;

/// <summary>Exercises generated static-owner registration in standalone System.Xaml.</summary>
public sealed class StaticExtensionGeneratorAotTests
{
    /// <summary>Supplies named flags without directly referencing their fields in a test.</summary>
    [Flags]
    public enum GeneratedOptions
    {
        /// <summary>No selected flags.</summary>
        None = 0,

        /// <summary>The first flag.</summary>
        First = 1,

        /// <summary>The second flag.</summary>
        Second = 2,
    }

    /// <summary>Generated registration retains selected members without initializing the owner early.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedOwnerResolvesWithoutManualRegistration()
    {
        const int expectedValue = 37;
        await Assert.That(InitializationProbe.Count).IsEqualTo(0);
        var extension = new StaticExtension("Number") { MemberType = typeof(GeneratedOwner) };
        await Assert.That(InitializationProbe.Count).IsEqualTo(0);
        await Assert.That(extension.ProvideValue(null!)).IsEqualTo(expectedValue);
        await Assert.That(InitializationProbe.Count).IsEqualTo(1);
        extension.Member = "Inherited";
        await Assert.That(extension.ProvideValue(null!)).IsEqualTo("base");
    }

    /// <summary>Indirect owner values still require explicit registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndirectOwnerStillNeedsRegistration()
    {
        var extension = new StaticExtension("Value") { MemberType = GetUnregisteredOwner() };
        await Assert.That(() => extension.ProvideValue(null!)).Throws<InvalidOperationException>();
    }

    /// <summary>Generated metadata retains enum names used only by XAML text.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedEnumNamesRemainAvailable()
    {
        const int combinedValue = 3;
        var extension = new StaticExtension("First, Second") { MemberType = typeof(GeneratedOptions) };
        await Assert.That(Convert.ToInt32(extension.ProvideValue(null!), System.Globalization.CultureInfo.InvariantCulture)).IsEqualTo(combinedValue);
    }

    /// <summary>Supplies an owner type through a runtime method.</summary>
    /// <returns>The deliberately unregistered type.</returns>
    private static Type GetUnregisteredOwner() => typeof(UnregisteredOwner);

    /// <summary>Provides an inherited static property.</summary>
    public class GeneratedBase
    {
        /// <summary>Gets a value through the base type.</summary>
        public static string Inherited => "base";

        /// <summary>Gets or sets an instance value.</summary>
        public int Instance { get; set; }
    }

    /// <summary>Provides static fields to the generated registration.</summary>
    public sealed class GeneratedOwner : GeneratedBase
    {
        /// <summary>The value read through the static extension.</summary>
        public static readonly int Number = Initialize();

        /// <summary>The value returned after owner initialization.</summary>
        private const int InitializedValue = 37;

        /// <summary>Prevents the runtime from initializing this owner before its first static member access.</summary>
        static GeneratedOwner()
        {
        }

        /// <summary>Runs only when the static field is requested.</summary>
        /// <returns>The test value.</returns>
        private static int Initialize()
        {
            InitializationProbe.Count++;
            return InitializedValue;
        }
    }

    /// <summary>Records whether the generated registration initialized the owner.</summary>
    public sealed class InitializationProbe
    {
        /// <summary>Gets or sets the owner initialization count.</summary>
        public static int Count { get; set; }

        /// <summary>Gets or sets an instance value.</summary>
        public int Instance { get; set; }
    }

    /// <summary>Is reachable only through the indirect type method.</summary>
    public sealed class UnregisteredOwner
    {
        /// <summary>Gets an unregistered value.</summary>
        public static string Value => "unused";

        /// <summary>Gets or sets an instance value.</summary>
        public int Instance { get; set; }
    }
}
