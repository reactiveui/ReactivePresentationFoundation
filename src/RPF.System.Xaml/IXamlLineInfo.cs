// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Reports source line information available from a XAML service.</summary>
public interface IXamlLineInfo
{
    /// <summary>Gets a value indicating whether source line information is available.</summary>
    bool HasLineInfo { get; }

    /// <summary>Gets the source line number.</summary>
    int LineNumber { get; }

    /// <summary>Gets the position within the source line.</summary>
    int LinePosition { get; }
}
