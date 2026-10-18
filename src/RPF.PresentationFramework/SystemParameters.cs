// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace System.Windows;

/// <summary>Exposes portable system presentation settings and resource keys.</summary>
public static class SystemParameters
{
    /// <summary>Gets the resource key used for the theme-wide keyboard focus style.</summary>
    public static ResourceKey FocusVisualStyleKey { get; } = new SystemResourceKey(nameof(FocusVisualStyleKey));

    /// <summary>Gets whether focus cues should remain visible independently of the latest input device.</summary>
    /// <remarks>Portable backends default to input-modality behavior because no Windows system setting exists on Linux.</remarks>
    public static bool KeyboardCues => false;

    /// <summary>Provides one stable resource identity without exposing mutable component-key state.</summary>
    private sealed class SystemResourceKey : ResourceKey
    {
        /// <summary>The diagnostic identity.</summary>
        private readonly string _name;

        /// <summary>Initializes a new instance of the <see cref="SystemResourceKey"/> class.</summary>
        /// <param name="name">The diagnostic identity.</param>
        internal SystemResourceKey(string name) => _name = name;

        /// <inheritdoc/>
        public override Assembly Assembly => typeof(SystemParameters).Assembly;

        /// <inheritdoc/>
        public override string ToString() => _name;
    }
}
