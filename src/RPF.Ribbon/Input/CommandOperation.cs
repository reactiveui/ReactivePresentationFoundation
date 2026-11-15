// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Input/CommandHelpers.cs.
namespace Microsoft.Windows.Input;

#nullable disable annotations

/// <summary>What is done with the command of a command source.</summary>
internal enum CommandOperation
{
    /// <summary>The command shows what it would do.</summary>
    Preview,

    /// <summary>The command stops showing what it would do.</summary>
    CancelPreview,

    /// <summary>The command runs.</summary>
    Execute,
}
