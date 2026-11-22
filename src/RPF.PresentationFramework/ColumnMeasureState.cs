// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/GridViewColumn.cs.
namespace System.Windows.Controls;

/// <summary>Describes how far the width of a <see cref="GridViewColumn"/> has been determined.</summary>
internal enum ColumnMeasureState
{
    /// <summary>The width is automatic and nothing has been measured yet.</summary>
    Init = 0,

    /// <summary>The width is automatic and the header has been measured.</summary>
    Headered = 1,

    /// <summary>The width is automatic and the header and the cells have been measured.</summary>
    Data = 2,

    /// <summary>The width was set to a number.</summary>
    SpecificWidth = 3,
}
