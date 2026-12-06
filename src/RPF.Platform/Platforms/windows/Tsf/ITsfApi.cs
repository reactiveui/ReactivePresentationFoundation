// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Windows;

/// <summary>The thread manager of the Text Services Framework as the text input of a window uses it. Tests replace it with a fake that records the calls.</summary>
internal interface ITsfApi : IDisposable
{
    /// <summary>Creates a document for a text store, with a context that has the store as its owner, and pushes the context.</summary>
    /// <param name="store">The text store.</param>
    /// <param name="window">The window that the document belongs to.</param>
    /// <returns>The document, or null when the text services refused.</returns>
    ITsfDocument? CreateDocument(TsfTextStore store, nint window);

    /// <summary>Reads a compartment of the keyboard that holds a number: the open status, the conversion mode or the sentence mode.</summary>
    /// <param name="compartment">The compartment.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>True when the compartment holds a value.</returns>
    bool TryReadCompartment(Guid compartment, out int value);

    /// <summary>Writes a compartment of the keyboard.</summary>
    /// <param name="compartment">The compartment.</param>
    /// <param name="value">The value.</param>
    /// <returns>True when the text services accepted the value.</returns>
    bool TryWriteCompartment(Guid compartment, int value);

    /// <summary>Starts listening to the changes of the compartments of the keyboard.</summary>
    /// <param name="changed">Called with the compartment that changed.</param>
    /// <returns>The registration, which ends the listening when disposed, or null when the text services refused.</returns>
    IDisposable? AdviseCompartments(Action<Guid> changed);
}
