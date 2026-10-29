// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace DeferredFixture;

/// <summary>A deferred constructor that always fails.</summary>
public sealed class ThrowingPayload
{
    /// <summary>Initializes a new instance of the <see cref="ThrowingPayload"/> class.</summary>
    public ThrowingPayload()
    {
        Attempts++;
        throw new InvalidOperationException("Deferred construction failed.");
    }

    /// <summary>Gets or sets the number of constructor attempts.</summary>
    public static int Attempts { get; set; }
}
