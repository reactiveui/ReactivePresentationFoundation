// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies metadata registration shared by concurrently initialized control types.</summary>
public sealed class DependencyPropertyTests
{
    /// <summary>Late ancestor and owner registrations update previously resolved defaults.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LateOverridesRefreshPreviouslyResolvedMetadata()
    {
        const double InitialDefault = 1;
        const double AncestorDefault = 2;
        const double OwnerDefault = 3;
        var property = DependencyProperty.Register("LateValue", typeof(double), typeof(FrameworkElement), new(InitialDefault));
        var initial = property.GetMetadata(typeof(Button)).DefaultValue;
        property.OverrideMetadata(typeof(Control), new(AncestorDefault));
        var inherited = property.GetMetadata(typeof(Button)).DefaultValue;
        property.OverrideMetadata(typeof(Button), new(OwnerDefault));
        var own = property.GetMetadata(typeof(Button)).DefaultValue;
        var sibling = property.GetMetadata(typeof(ContentControl)).DefaultValue;
        await Assert.That(initial).IsEqualTo(InitialDefault);
        await Assert.That(inherited).IsEqualTo(AncestorDefault);
        await Assert.That(own).IsEqualTo(OwnerDefault);
        await Assert.That(sibling).IsEqualTo(AncestorDefault);
    }

    /// <summary>Concurrent owner registrations retain every owner-specific default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConcurrentOwnerMetadataRetainsEveryDefault()
    {
        const int Rounds = 32;
        Type[] components = [typeof(string), typeof(int), typeof(long), typeof(bool), typeof(double), typeof(decimal), typeof(DateTime), typeof(Guid), typeof(Uri), typeof(object)];
        var owners = new Type[components.Length * components.Length];
        for (var index = 0; index < owners.Length; index++)
        {
            owners[index] = typeof(ValueTuple<,>).MakeGenericType(components[index / components.Length], components[index % components.Length]);
        }

        for (var round = 0; round < Rounds; round++)
        {
            var property = DependencyProperty.Register($"ConcurrentValue{round}", typeof(double), typeof(object), new(0.0));
            _ = Parallel.For(0, owners.Length, index => property.OverrideMetadata(owners[index], new(index + 1.0)));
            for (var index = 0; index < owners.Length; index++)
            {
                await Assert.That(property.GetMetadata(owners[index]).DefaultValue).IsEqualTo(index + 1.0);
            }
        }
    }
}
