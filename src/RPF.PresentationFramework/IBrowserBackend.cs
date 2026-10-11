// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Connects a browser frontend to an engine without exposing engine implementation types.</summary>
/// <remarks>All members and notifications run on the owning UI thread.
/// Pump finishes native processing before delivering notifications, so handlers can navigate or invoke scripts.</remarks>
public interface IBrowserBackend : IDisposable
{
    /// <summary>Occurs before an engine-originated navigation that the backend can cancel.</summary>
    event EventHandler<BrowserNavigatingEventArgs>? Navigating;

    /// <summary>Occurs when a navigation commits.</summary>
    event EventHandler<BrowserNavigationEventArgs>? Navigated;

    /// <summary>Occurs when a document completes loading.</summary>
    event EventHandler<BrowserNavigationEventArgs>? LoadCompleted;

    /// <summary>Occurs when the cached immutable frame changes.</summary>
    event EventHandler? FrameChanged;

    /// <summary>Gets the last committed document URI.</summary>
    Uri? Source { get; }

    /// <summary>Gets whether a previous history entry exists.</summary>
    bool CanGoBack { get; }

    /// <summary>Gets whether a following history entry exists.</summary>
    bool CanGoForward { get; }

    /// <summary>Gets the engine's document object, or throws when its object model is unavailable.</summary>
    object? Document { get; }

    /// <summary>Gets or sets the script-visible host object when the engine supports host-object binding.</summary>
    object? ObjectForScripting { get; set; }

    /// <summary>Gets the cached immutable frame without copying its pixels.</summary>
    ImageSource? Frame { get; }

    /// <summary>Progresses the engine and then delivers queued notifications.</summary>
    void Pump();

    /// <summary>Starts a frontend-approved navigation without raising Navigating again.</summary>
    /// <param name="request">The navigation request.</param>
    void Navigate(BrowserNavigationRequest request);

    /// <summary>Loads HTML from a stream without taking ownership of the stream.</summary>
    /// <param name="stream">The readable stream.</param>
    void NavigateToStream(Stream stream);

    /// <summary>Loads an HTML document.</summary>
    /// <param name="text">The document markup.</param>
    void NavigateToString(string text);

    /// <summary>Navigates to the previous history entry.</summary>
    void GoBack();

    /// <summary>Navigates to the next history entry.</summary>
    void GoForward();

    /// <summary>Reloads the document.</summary>
    /// <param name="noCache">Whether to bypass cached responses.</param>
    void Refresh(bool noCache);

    /// <summary>Invokes a global script function through the engine's synchronous owner-loop bridge.</summary>
    /// <param name="scriptName">The function name.</param>
    /// <param name="arguments">The function arguments.</param>
    /// <returns>The engine-marshalled result.</returns>
    object? InvokeScript(string scriptName, object[] arguments);

    /// <summary>Updates the logical viewport and device scale.</summary>
    /// <param name="size">The logical viewport size.</param>
    /// <param name="scale">The device pixels per logical pixel.</param>
    void Resize(Size size, double scale);

    /// <summary>Updates focus for this view.</summary>
    /// <param name="focused">Whether this view has keyboard focus.</param>
    void SetFocus(bool focused);

    /// <summary>Delivers a pointer transition in logical view coordinates.</summary>
    /// <param name="input">The transition.</param>
    void SendPointer(BrowserPointerEvent input);

    /// <summary>Delivers a physical key transition.</summary>
    /// <param name="input">The transition.</param>
    /// <returns>Whether the engine accepted the input.</returns>
    bool SendKey(BrowserKeyEvent input);

    /// <summary>Delivers committed Unicode text.</summary>
    /// <param name="text">The committed text.</param>
    /// <returns>Whether the engine accepted the input.</returns>
    bool SendText(string text);

    /// <summary>Delivers wheel input.</summary>
    /// <param name="input">The wheel packet.</param>
    /// <returns>Whether the engine accepted the input.</returns>
    bool SendWheel(BrowserWheelEvent input);
}
