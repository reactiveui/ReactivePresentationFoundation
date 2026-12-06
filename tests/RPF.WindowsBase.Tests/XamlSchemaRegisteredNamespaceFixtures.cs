// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests.XamlNsRegistered
{
    /// <summary>A plain type that the registered manifest lists.</summary>
    public sealed class RegisteredAlpha
    {
        /// <summary>Gets or sets a value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>A generic type that the registered manifest lists as an open definition.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    public sealed class RegisteredBeta<T>
    {
        /// <summary>Gets or sets an item.</summary>
        public T? Item { get; set; }
    }
}

namespace RPF.WindowsBase.Tests.XamlNsUnregistered
{
    /// <summary>A type whose CLR namespace has no registered manifest.</summary>
    public sealed class UnregisteredGamma
    {
        /// <summary>Gets or sets a value.</summary>
        public string Value { get; set; } = string.Empty;
    }
}

namespace RPF.WindowsBase.Tests.XamlNsConflict
{
    /// <summary>The first type of a manifest that is registered twice with different contents.</summary>
    public sealed class ConflictFirst
    {
        /// <summary>Gets or sets a value.</summary>
        public string Value { get; set; } = string.Empty;
    }

    /// <summary>The second type of a manifest that is registered twice with different contents.</summary>
    public sealed class ConflictSecond
    {
        /// <summary>Gets or sets a value.</summary>
        public string Value { get; set; } = string.Empty;
    }
}
