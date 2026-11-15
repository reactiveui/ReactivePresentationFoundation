// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.UIAutomationClient.Tests;

/// <summary>A shown window with content a test supplies.</summary>
internal sealed class UiaContentScene : IDisposable
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>Initializes a new instance of the <see cref="UiaContentScene"/> class and shows its window.</summary>
    /// <param name="content">The content of the window.</param>
    internal UiaContentScene(UIElement content)
    {
        Window = new() { Title = "Content", Content = content, Width = WindowWidth, Height = WindowHeight };
        Window.Show();
        Handle = new WindowInteropHelper(Window).Handle;
    }

    /// <summary>Gets the window.</summary>
    internal Window Window { get; }

    /// <summary>Gets the native handle of the window.</summary>
    internal IntPtr Handle { get; }

    /// <summary>Closes the window.</summary>
    public void Dispose() => Window.Close();
}
