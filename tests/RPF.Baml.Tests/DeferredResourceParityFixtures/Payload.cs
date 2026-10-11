// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace DeferredFixture;

/// <summary>Tracks creation of the resource referenced by the compiled fixture.</summary>
public sealed class Payload
{
    /// <summary>Counts constructions during an isolated test.</summary>
    private static int _constructions;

    /// <summary>Initializes a new instance of the <see cref="Payload"/> class.</summary>
    public Payload() => Interlocked.Increment(ref _constructions);

    /// <summary>Gets or sets the construction count.</summary>
    public static int Constructions
    {
        get => Volatile.Read(ref _constructions);
        set => Volatile.Write(ref _constructions, value);
    }
}
