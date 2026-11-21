// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>The result of looking up a family name: an installed family, a system composite font, or nothing.</summary>
/// <param name="Physical">The installed family, or null.</param>
/// <param name="Composite">The system composite font, or null.</param>
internal readonly record struct SystemFontMatch(SystemFontFamily? Physical, SystemCompositeFont? Composite)
{
    /// <summary>Gets a value indicating whether the lookup found a family.</summary>
    internal bool IsFound => Physical is not null || Composite is not null;
}
