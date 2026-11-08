// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks generated dependency-property convention method registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The baseline public method registry contract.</summary>
    private const string PublicMethodContract = "public static void RegisterPublicMethodLookup(System.Type type) { }";

    /// <summary>The optional special method input contract.</summary>
    private const string SpecialInputContract = "public static void RegisterSpecialMethodInput(System.Type type) { }";

    /// <summary>Registers closed dependency-object types and property owners before a runtime switch can change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpecialMethodsRegisterDiscoveredOwnersBeforeFallbackGuard()
    {
        var contracts = Contracts.Replace(
            PublicMethodContract,
            $"{PublicMethodContract}\n{SpecialInputContract}\npublic static void RegisterSpecialMethodLookup(System.Type type) {{ }}",
            StringComparison.Ordinal);
        var result = Generate(
            """
            using System.Windows;
            public static class AttachedOwner { public static readonly DependencyProperty ValueProperty = new(); }
            public static class KeyOwner { public static readonly DependencyPropertyKey ValuePropertyKey = new(); }
            public static class EventOwner { public static readonly RoutedEvent ChangedEvent = new(); }
            public class GenericOwner<T> : DependencyObject { }
            public sealed class ClosedOwner : GenericOwner<int> { }
            public sealed class FieldlessOwner : DependencyObject { }
            public class Container { private class HiddenOwner : DependencyObject { } }
            """,
            contractSource: contracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        var guard = result.Source.IndexOf("if (!global::RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)", StringComparison.Ordinal);
        foreach (var owner in new[] { "AttachedOwner", "KeyOwner", "GenericOwner<int>", "ClosedOwner", "FieldlessOwner" })
        {
            var input = result.Source.IndexOf($"RegisterSpecialMethodInput(typeof(global::{owner}))", StringComparison.Ordinal);
            var lookup = result.Source.IndexOf($"RegisterSpecialMethodLookup(typeof(global::{owner}))", StringComparison.Ordinal);
            await Assert.That(input >= 0 && input < guard).IsTrue();
            await Assert.That(lookup >= 0 && lookup < guard).IsTrue();
        }

        await Assert.That(result.Source.Contains("RegisterSpecialMethodInput(typeof(global::EventOwner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterSpecialMethodLookup(typeof(global::Container.HiddenOwner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterSpecialMethodInput(typeof(global::GenericOwner<T>))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Missing and incompatible registration APIs do not break older runtimes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SpecialMethodRegistrationDetectsEachCompatibleContract()
    {
        const string owner = "public class Owner : System.Windows.DependencyObject { }";
        var older = Generate(owner);
        await Assert.That(older.Errors).IsEqualTo(string.Empty);
        await Assert.That(older.Source.Contains("RegisterSpecialMethodInput(", StringComparison.Ordinal)).IsFalse();
        await Assert.That(older.Source.Contains("RegisterSpecialMethodLookup(", StringComparison.Ordinal)).IsFalse();

        var contracts = Contracts.Replace(
            PublicMethodContract,
            $"{PublicMethodContract}\n{SpecialInputContract}\npublic static void RegisterSpecialMethodLookup<T>(System.Type type) {{ }}",
            StringComparison.Ordinal);
        var partial = Generate(owner, contractSource: contracts);
        await Assert.That(partial.Errors).IsEqualTo(string.Empty);
        await Assert.That(partial.Source.Contains("RegisterSpecialMethodInput(typeof(global::Owner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(partial.Source.Contains("RegisterSpecialMethodLookup(", StringComparison.Ordinal)).IsFalse();

        var reverseContracts = contracts.Replace(
            "RegisterSpecialMethodInput(System.Type type)",
            "RegisterSpecialMethodInput(int type)",
            StringComparison.Ordinal).Replace(
            "RegisterSpecialMethodLookup<T>(System.Type type)",
            "RegisterSpecialMethodLookup(System.Type type)",
            StringComparison.Ordinal);
        var reverse = Generate(owner, contractSource: reverseContracts);
        await Assert.That(reverse.Errors).IsEqualTo(string.Empty);
        await Assert.That(reverse.Source.Contains("RegisterSpecialMethodInput(", StringComparison.Ordinal)).IsFalse();
        await Assert.That(reverse.Source.Contains("RegisterSpecialMethodLookup(typeof(global::Owner))", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Only exact types without potentially relevant convention methods use the empty registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptySpecialMethodRegistrationChecksMethodShapesAndInheritance()
    {
        var contracts = Contracts.Replace(
            PublicMethodContract,
            $"{PublicMethodContract}\n{SpecialInputContract}\n" +
            "public static void RegisterSpecialMethodLookup(System.Type type) { }\n" +
            "public static void RegisterNoSpecialMethods(System.Type type) { }",
            StringComparison.Ordinal);
        var result = Generate(
            """
            using System.Windows;
            public class Empty : DependencyObject { }
            public class IrrelevantArguments : DependencyObject
            {
                public void ResetValue(int value) { }
                public static void ShouldSerializeValue() { }
                public static void ResetValue(int a, int b) { }
            }
            public class InstanceBase : DependencyObject { private void ResetValue() { } }
            public class InheritedInstance : InstanceBase { }
            public class StaticBase : DependencyObject { public static void ResetValue(object value) { } }
            public class InheritedStatic : StaticBase { }
            public class DeclaredStatic : DependencyObject { private static int ShouldSerializeValue(object value) => 0; }
            public class GenericConvention : DependencyObject { public void ResetValue<T>() { } }
            public class Projection : DependencyObject { public bool ShouldSerializeValue() => true; }
            """,
            contractSource: contracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var owner in new[] { "Empty", "IrrelevantArguments", "InheritedStatic" })
        {
            await Assert.That(result.Source.Contains($"RegisterSpecialMethodInput(typeof(global::{owner}))", StringComparison.Ordinal)).IsTrue();
            await Assert.That(result.Source.Contains($"RegisterNoSpecialMethods(typeof(global::{owner}))", StringComparison.Ordinal)).IsTrue();
            await Assert.That(result.Source.Contains($"RegisterSpecialMethodLookup(typeof(global::{owner}))", StringComparison.Ordinal)).IsFalse();
        }

        foreach (var owner in new[] { "InstanceBase", "InheritedInstance", "StaticBase", "DeclaredStatic", "GenericConvention", "Projection" })
        {
            await Assert.That(result.Source.Contains($"RegisterSpecialMethodLookup(typeof(global::{owner}))", StringComparison.Ordinal)).IsTrue();
            await Assert.That(result.Source.Contains($"RegisterNoSpecialMethods(typeof(global::{owner}))", StringComparison.Ordinal)).IsFalse();
        }
    }

    /// <summary>Incompatible empty registrations retain the older full lookup path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptySpecialMethodRegistrationRequiresCompatibleContract()
    {
        var contracts = Contracts.Replace(
            PublicMethodContract,
            $"{PublicMethodContract}\npublic static void RegisterSpecialMethodLookup(System.Type type) {{ }}\npublic static void RegisterNoSpecialMethods<T>(System.Type type) {{ }}",
            StringComparison.Ordinal);
        var result = Generate("public class Owner : System.Windows.DependencyObject { }", contractSource: contracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterSpecialMethodLookup(typeof(global::Owner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterNoSpecialMethods(", StringComparison.Ordinal)).IsFalse();

        var emptyOnlyContracts = contracts.Replace(
            "public static void RegisterSpecialMethodLookup(System.Type type) { }\n",
            string.Empty,
            StringComparison.Ordinal).Replace("RegisterNoSpecialMethods<T>", "RegisterNoSpecialMethods", StringComparison.Ordinal);
        var emptyOnly = Generate(
            "public class Owner : System.Windows.DependencyObject { } public class WithMethod : System.Windows.DependencyObject { public void ResetValue() { } }",
            contractSource: emptyOnlyContracts);
        await Assert.That(emptyOnly.Errors).IsEqualTo(string.Empty);
        await Assert.That(emptyOnly.Source.Contains("RegisterNoSpecialMethods(typeof(global::Owner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(emptyOnly.Source.Contains("RegisterNoSpecialMethods(typeof(global::WithMethod))", StringComparison.Ordinal)).IsFalse();
    }
}
