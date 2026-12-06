// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextStore.cs.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Text Services Framework side of the text input of one window: its text store, its document, the state compartments of the keyboard and the reconversion.</summary>
internal sealed class TsfSession : IDisposable
{
    /// <summary>The thread manager.</summary>
    private readonly ITsfApi _api;

    /// <summary>The queue of notifications for the text control.</summary>
    private readonly Action<NativeTextInputEvent> _emit;

    /// <summary>Converts a rectangle of the client area to screen pixels.</summary>
    private readonly Func<NativeRect, NativeRect> _clientToScreen;

    /// <summary>The registration of the compartment listener, or null.</summary>
    private IDisposable? _advice;

    /// <summary>Initializes a new instance of the <see cref="TsfSession"/> class.</summary>
    /// <param name="api">The thread manager.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="emit">Queues a notification for the text control.</param>
    /// <param name="clientToScreen">Converts a rectangle of the client area to screen pixels.</param>
    /// <param name="clientArea">Gets the client area of the window in screen pixels.</param>
    private TsfSession(ITsfApi api, nint window, Action<NativeTextInputEvent> emit, Func<NativeRect, NativeRect> clientToScreen, Func<NativeRect> clientArea)
    {
        _api = api;
        _emit = emit;
        _clientToScreen = clientToScreen;
        Model = new(emit);
        Store = new(Model, window) { ClientScreenRectangle = clientArea() };
        Document = api.CreateDocument(Store, window);
    }

    /// <summary>Gets the document that the text store shows.</summary>
    internal TsfTextStoreModel Model { get; }

    /// <summary>Gets the text store.</summary>
    internal TsfTextStore Store { get; }

    /// <summary>Gets the document of the text services, or null when they refused to create it.</summary>
    internal ITsfDocument? Document { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        _advice?.Dispose();
        Document?.Dispose();
        Store.Dispose();
    }

    /// <summary>Creates the session of a window.</summary>
    /// <param name="api">The thread manager.</param>
    /// <param name="window">The window handle.</param>
    /// <param name="emit">Queues a notification for the text control.</param>
    /// <param name="clientToScreen">Converts a rectangle of the client area to screen pixels.</param>
    /// <param name="clientArea">Gets the client area of the window in screen pixels.</param>
    /// <returns>The session, or null when the text services could not create a document.</returns>
    internal static TsfSession? TryCreate(ITsfApi api, nint window, Action<NativeTextInputEvent> emit, Func<NativeRect, NativeRect> clientToScreen, Func<NativeRect> clientArea)
    {
        TsfSession session = new(api, window, emit, clientToScreen, clientArea);
        if (session.Document is null)
        {
            session.Dispose();
            return null;
        }

        session.Model.RunsReader = session.Document.ReadRuns;
        session._advice = api.AdviseCompartments(session.OnCompartmentChanged);
        return session;
    }

    /// <summary>Lets the text services use the window, or takes the window away from them.</summary>
    /// <param name="enabled">Whether the focused control accepts composition.</param>
    /// <param name="readOnly">Whether the control is read only, which the text services see as the status of the document.</param>
    internal void SetEnabled(bool enabled, bool readOnly)
    {
        Model.IsReadOnly = readOnly;
        Document?.SetFocus(enabled);
    }

    /// <summary>Takes the text around the caret that the control reports.</summary>
    /// <param name="text">The text around the caret.</param>
    /// <param name="cursor">The index of the caret.</param>
    /// <param name="anchor">The index of the other end of the selection.</param>
    internal void SetSurroundingText(string text, int cursor, int anchor)
    {
        var oldLength = Model.Length;
        if (Model.Synchronize(text, cursor, anchor))
        {
            Store.NotifyReplaced(oldLength);
        }
    }

    /// <summary>Takes the caret rectangle that the control reports.</summary>
    /// <param name="client">The caret rectangle in client pixels.</param>
    internal void SetCaret(NativeRect client)
    {
        Store.CaretScreenRectangle = _clientToScreen(client);
        Store.NotifyLayoutChanged();
    }

    /// <summary>Writes the state that the control asks for into the compartments of the keyboard.</summary>
    /// <param name="mode">The request; the parts that are <see cref="NativeTextInputMode.Unchanged"/> stay as they are.</param>
    internal void ApplyMode(NativeTextInputMode mode)
    {
        WriteIfChanged(TsfConstants.CompartmentOpenClose, mode.Open);
        WriteIfChanged(TsfConstants.CompartmentConversion, mode.Conversion);
        WriteIfChanged(TsfConstants.CompartmentSentence, mode.Sentence);
    }

    /// <summary>Ends the composition after the host completed it with its preedit text.</summary>
    internal void Reset()
    {
        Model.Reset();
        Document?.TerminateComposition();
    }

    /// <summary>Asks whether the selection can be reconverted, and reconverts it.</summary>
    /// <param name="reconvert">Whether to start the reconversion, or only to ask.</param>
    /// <returns>True when the text services can reconvert the selection.</returns>
    internal bool QueryReconversion(bool reconvert)
    {
        if (Document is null)
        {
            return false;
        }

        // A composition that covers the selection is reconvertible without asking, as TextStore.QueryRangeOrReconvertSelection answers.
        if (!reconvert && Model.IsComposing && Model.CompositionStart <= Model.SelectionStart && Model.CompositionEnd >= Model.SelectionEnd)
        {
            return true;
        }

        return Document.QueryReconversion(Model.SelectionStart, Model.SelectionEnd, reconvert);
    }

    /// <summary>Writes a compartment when the value differs, as <c>InputMethod</c> does.</summary>
    /// <param name="compartment">The compartment.</param>
    /// <param name="value">The value, or <see cref="NativeTextInputMode.Unchanged"/>.</param>
    private void WriteIfChanged(Guid compartment, int value)
    {
        if (value == NativeTextInputMode.Unchanged)
        {
            return;
        }

        if (_api.TryReadCompartment(compartment, out var current) && current == value)
        {
            return;
        }

        _ = _api.TryWriteCompartment(compartment, value);
    }

    /// <summary>Reads back a compartment that the user changed in the text services.</summary>
    /// <param name="compartment">The compartment that changed.</param>
    private void OnCompartmentChanged(Guid compartment)
    {
        if (!_api.TryReadCompartment(compartment, out var value))
        {
            return;
        }

        if (compartment == TsfConstants.CompartmentOpenClose)
        {
            _emit(NativeTextInputEvent.ModeChanged(value != 0 ? 1 : 0, NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged));
        }
        else if (compartment == TsfConstants.CompartmentConversion)
        {
            _emit(NativeTextInputEvent.ModeChanged(NativeTextInputMode.Unchanged, value, NativeTextInputMode.Unchanged));
        }
        else if (compartment == TsfConstants.CompartmentSentence)
        {
            _emit(NativeTextInputEvent.ModeChanged(NativeTextInputMode.Unchanged, NativeTextInputMode.Unchanged, value));
        }
    }
}
