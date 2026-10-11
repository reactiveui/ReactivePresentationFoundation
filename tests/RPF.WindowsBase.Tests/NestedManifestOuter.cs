// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests.XamlNsNested;

/// <summary>A top-level type whose nested types are listed in a namespace manifest.</summary>
public static class NestedManifestOuter
{
    /// <summary>A type nested one level deep.</summary>
    public static class Middle
    {
        /// <summary>A type nested two levels deep.</summary>
        public sealed class Inner
        {
            /// <summary>Gets or sets a value.</summary>
            public int Value { get; set; }
        }
    }
}
