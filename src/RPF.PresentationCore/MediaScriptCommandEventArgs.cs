// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Reports an embedded media script command without executing it.</summary>
public sealed class MediaScriptCommandEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="MediaScriptCommandEventArgs"/> class.</summary>
    /// <param name="type">The type value.</param>
    /// <param name="value">The embedded command contents.</param>
    internal MediaScriptCommandEventArgs(string type, string value)
    {
        ParameterType = type;
        ParameterValue = value;
    }

    /// <summary>Gets the command type.</summary>
    public string ParameterType { get; }

    /// <summary>Gets the command data.</summary>
    public string ParameterValue { get; }
}
