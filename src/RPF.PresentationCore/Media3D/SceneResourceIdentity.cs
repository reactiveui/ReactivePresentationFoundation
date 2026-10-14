// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Assigns never-reused process identities without retaining scene resources.</summary>
internal sealed class SceneResourceIdentity
{
    /// <summary>Stores weak resource keys and their stable identities.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<object, SceneResourceIdentity> Identities = new();

    /// <summary>Stores the last minted positive process identity.</summary>
    private static long _nextId;

    /// <summary>Initializes a new instance of the <see cref="SceneResourceIdentity"/> class.</summary>
    private SceneResourceIdentity() => Id = Next();

    /// <summary>Gets the immutable resource identity.</summary>
    internal ulong Id
    {
        get;
    }

    /// <summary>Reads the stable weakly keyed identity of a resource.</summary>
    /// <param name="value">The resource identity key.</param>
    /// <returns>The stable resource identity.</returns>
    internal static ulong Get(object value) => Identities.GetValue(value, static _ => new()).Id;

    /// <summary>Mints a positive identity and preserves the counter on exhaustion.</summary>
    /// <returns>The unique process identity.</returns>
    internal static ulong Next()
    {
        while (true)
        {
            var current = Volatile.Read(ref _nextId);
            var next = checked(current + 1);
            if (Interlocked.CompareExchange(ref _nextId, next, current) == current)
            {
                return checked((ulong)next);
            }
        }
    }
}
