// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>A desktop window manager that records the calls of the backdrop and answers with a result the test chooses.</summary>
/// <param name="buildNumber">The build number of the operating system the fake pretends to run on.</param>
internal sealed class FakeDwmApi(int buildNumber) : IWindowsDwmApi
{
    /// <inheritdoc />
    public int BuildNumber => buildNumber;

    /// <summary>Gets the attribute calls in the order they were made: the window, the attribute and the value.</summary>
    internal List<(nint Window, uint Attribute, int Value)> Attributes { get; } = [];

    /// <summary>Gets the frame extensions in the order they were made.</summary>
    internal List<(nint Window, DwmMargins Margins)> Frames { get; } = [];

    /// <summary>Gets or sets the <c>HRESULT</c> the calls answer with.</summary>
    internal int Result { get; set; }

    /// <inheritdoc />
    public int SetWindowAttribute(nint window, uint attribute, int value)
    {
        Attributes.Add((window, attribute, value));
        return Result;
    }

    /// <inheritdoc />
    public int ExtendFrameIntoClientArea(nint window, DwmMargins margins)
    {
        Frames.Add((window, margins));
        return Result;
    }
}
