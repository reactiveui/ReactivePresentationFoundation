// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Ink/HighContrastHelper.cs.
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows.Controls;

/// <summary>Receives the changes of the high contrast setting on behalf of an ink presenter.</summary>
internal interface IInkHighContrastCallback
{
    /// <summary>Gets whether the owner is still alive.</summary>
    bool IsAlive { get; }

    /// <summary>Gets the dispatcher of the owner, on which the change is applied, or null when the owner is gone.</summary>
    Dispatcher? Dispatcher { get; }

    /// <summary>Renders ink in the colour of high contrast.</summary>
    /// <param name="highContrastColor">The colour.</param>
    void TurnHighContrastOn(Color highContrastColor);

    /// <summary>Renders ink in its own colours again.</summary>
    void TurnHighContrastOff();
}
