// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation.PathNames.First;

/// <summary>Contains a protected type exposed by its metadata name.</summary>
public class NestedContainer
{
    /// <summary>Gets or sets a sample outer value.</summary>
    public int Value { get; set; }

    /// <summary>Creates the private fixture without exposing its type.</summary>
    /// <returns>The private fixture.</returns>
    public static object CreateHidden() => new Hidden();

    /// <summary>Provides a protected mapped type.</summary>
    protected sealed class ProtectedName
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Provides a private mapped type that blocks later exact matches.</summary>
    private sealed class Hidden
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }
}
