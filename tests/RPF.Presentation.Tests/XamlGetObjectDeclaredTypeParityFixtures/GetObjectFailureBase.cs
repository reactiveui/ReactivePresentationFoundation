// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Supplies null and failing getters for object retrieval.</summary>
public class GetObjectFailureBase
{
    /// <summary>Gets or sets the failure raised by the getter.</summary>
    public Exception? Failure { get; set; }

    /// <summary>Gets a null value or raises the configured failure.</summary>
    public object? Value
    {
        get
        {
            return Failure is { } failure ? ThrowFailure(failure) : null;
        }
    }

    /// <summary>Raises the configured test failure during retrieval.</summary>
    /// <param name="failure">The original failure.</param>
    /// <returns>Never returns.</returns>
    private static object ThrowFailure(Exception failure) => throw failure;
}
