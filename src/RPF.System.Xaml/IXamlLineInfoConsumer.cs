// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

/// <summary>Receives source line information from a XAML service.</summary>
public interface IXamlLineInfoConsumer
{
    /// <summary>Gets a value indicating whether this consumer uses source line information.</summary>
    bool ShouldProvideLineInfo { get; }

    /// <summary>Provides the line coordinates associated with the current source item.</summary>
    /// <param name="lineNumber">The source line number.</param>
    /// <param name="linePosition">The position within the source line.</param>
    void SetLineInfo(int lineNumber, int linePosition);
}
