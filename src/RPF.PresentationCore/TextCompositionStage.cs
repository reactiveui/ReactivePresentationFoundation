// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TextComposition.cs.
namespace System.Windows.Input;

/// <summary>Describes how far a text composition has progressed.</summary>
internal enum TextCompositionStage
{
    /// <summary>The composition has not started.</summary>
    None = 0,

    /// <summary>The composition has started.</summary>
    Started = 1,

    /// <summary>The composition has completed or was canceled.</summary>
    Done = 2,
}
