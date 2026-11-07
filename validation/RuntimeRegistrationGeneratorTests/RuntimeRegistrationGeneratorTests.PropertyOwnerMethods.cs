// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks discovery of dependency-property owner method metadata.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Registers nameable field owners without rooting event-only or fieldless types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyOwnerMethodsAreRegisteredForNameableOwners()
    {
        var result = Generate("""
            using System.Windows;
            public static class AttachedOwner
            {
                public static readonly DependencyProperty ValueProperty = new();
                public static int GetValue(DependencyObject target) => 0;
            }
            public static class EmptyOwner { public static readonly DependencyProperty HiddenProperty = new(); }
            public static class EventOwner { public static readonly RoutedEvent ChangedEvent = new(); }
            public class GenericOwner<T> : DependencyObject { public static readonly DependencyProperty DataProperty = new(); }
            public sealed class ClosedOwner : GenericOwner<int> { }
            public sealed class FieldlessOwner : DependencyObject { }
            public class Container { private class HiddenOwner { public static readonly DependencyProperty DataProperty = new(); } }
            """);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::AttachedOwner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::EmptyOwner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::GenericOwner<int>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::EventOwner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::FieldlessOwner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::Container.HiddenOwner))", StringComparison.Ordinal)).IsFalse();
        var ownerRegistration = result.Source.IndexOf("RegisterPublicMethodLookup(typeof(global::AttachedOwner))", StringComparison.Ordinal);
        var fallbackGuard = result.Source.IndexOf("if (!global::RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)", StringComparison.Ordinal);
        await Assert.That(ownerRegistration < fallbackGuard).IsTrue();
    }

    /// <summary>Older or incompatible registry APIs do not receive uncallable generated registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IncompatibleMethodRegistrationContractIsIgnored()
    {
        var contracts = Contracts.Replace(
            "public static void RegisterPublicMethodLookup(System.Type type) { }",
            "public static void RegisterPublicMethodLookup(int type) { }",
            StringComparison.Ordinal);
        var result = Generate("public static class Owner { public static readonly System.Windows.DependencyProperty Value = new(); }", contractSource: contracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterPublicMethodLookup(typeof(global::Owner))", StringComparison.Ordinal)).IsFalse();
        var genericContracts = Contracts.Replace(
            "public static void RegisterPublicMethodLookup(System.Type type) { }",
            "public static void RegisterPublicMethodLookup<T>(System.Type type) { }",
            StringComparison.Ordinal);
        var generic = Generate("public static class Owner { public static readonly System.Windows.DependencyProperty Value = new(); }", contractSource: genericContracts);
        await Assert.That(generic.Errors).IsEqualTo(string.Empty);
        await Assert.That(generic.Source.Contains("RegisterPublicMethodLookup(typeof(global::Owner))", StringComparison.Ordinal)).IsFalse();
    }
}
