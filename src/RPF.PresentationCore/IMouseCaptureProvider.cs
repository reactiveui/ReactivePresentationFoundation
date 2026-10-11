// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Connects a presentation source to its explicit mouse capture ownership.</summary>
/// <remarks>
/// A capable host acquires native capture; other window hosts retain source-scoped managed capture.
/// Release reports the loss
/// through MouseDevice.CancelProviderCapture, including synchronous loss. Providers identify their
/// source when reporting activation and cancellation so late notifications cannot retire a replacement.
/// </remarks>
internal interface IMouseCaptureProvider
{
    /// <summary>Acquires explicit mouse capture for the source using its available host capability.</summary>
    /// <returns>Whether acquisition succeeded.</returns>
    bool CaptureMouse();

    /// <summary>Releases native capture and reports the resulting loss.</summary>
    void ReleaseMouseCapture();
}
