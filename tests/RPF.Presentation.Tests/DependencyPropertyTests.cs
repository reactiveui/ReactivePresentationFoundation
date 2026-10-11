// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies metadata registration shared by concurrently initialized control types.</summary>
public sealed class DependencyPropertyTests
{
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
            var property = DependencyProperty.Register("ConcurrentValue", typeof(double), typeof(object), new(0.0));
            _ = Parallel.For(0, owners.Length, index => property.OverrideMetadata(owners[index], new(index + 1.0)));
            for (var index = 0; index < owners.Length; index++)
            {
                await Assert.That(property.GetMetadata(owners[index]).DefaultValue).IsEqualTo(index + 1.0);
            }
        }
    }
}
