// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Xaml;

/// <summary>Constructs typed writer errors with the captured source coordinates.</summary>
public partial class XamlObjectWriter
{
    /// <summary>The saved runtime target, independent of the live reader coordinates.</summary>
    private (int LineNumber, int LinePosition)? _runtimeLineInfo;

    /// <summary>Temporarily selects saved coordinates for runtime callback failures.</summary>
    /// <param name="lineNumber">The saved source line.</param>
    /// <param name="linePosition">The saved source position.</param>
    /// <returns>A scope that restores the previous runtime target.</returns>
    private RuntimeLineInfoScope OverrideRuntimeLineInfo(int lineNumber, int linePosition) => new(this, lineNumber, linePosition);

    /// <summary>Creates a runtime error using its saved target or the live reader coordinates.</summary>
    /// <param name="message">The diagnostic text.</param>
    /// <param name="inner">The underlying callback failure.</param>
    /// <returns>The exception carrying the runtime target coordinates.</returns>
    private XamlObjectWriterException RuntimeWriterError(string message, Exception inner)
    {
        var error = new XamlObjectWriterException(message, inner);
        var coordinates = _runtimeLineInfo ?? (LineNumber: _lineNumber, LinePosition: _linePosition);
        error.SetLineInfo(coordinates.LineNumber, coordinates.LinePosition);
        return error;
    }

    /// <summary>Creates a writer exception without changing its inner error.</summary>
    /// <param name="message">The diagnostic text.</param>
    /// <param name="inner">The underlying failure, if any.</param>
    /// <returns>The exception carrying the current source coordinates.</returns>
    private XamlObjectWriterException WriterError(string message, Exception inner = null)
    {
        var error = new XamlObjectWriterException(message, inner);
        SetExceptionCoordinates(error);
        return error;
    }

    /// <summary>Attaches the caller's current source coordinates to an exception.</summary>
    /// <param name="error">The typed XAML exception to update.</param>
    private void SetExceptionCoordinates(XamlException error)
    {
        error.SetLineInfo(_lineNumber, _linePosition);
    }

    /// <summary>Restores a runtime target without reverting callback updates to live coordinates.</summary>
    private readonly struct RuntimeLineInfoScope : IDisposable
    {
        /// <summary>The writer whose runtime target is temporarily replaced.</summary>
        private readonly XamlObjectWriter _writer;

        /// <summary>The previous runtime target, including an outer deferred callback target.</summary>
        private readonly (int LineNumber, int LinePosition)? _previous;

        /// <summary>Initializes a new instance of the <see cref="RuntimeLineInfoScope"/> struct.</summary>
        /// <param name="writer">The writer receiving the temporary target.</param>
        /// <param name="lineNumber">The saved source line.</param>
        /// <param name="linePosition">The saved source position.</param>
        internal RuntimeLineInfoScope(XamlObjectWriter writer, int lineNumber, int linePosition)
        {
            _writer = writer;
            _previous = writer._runtimeLineInfo;
            writer._runtimeLineInfo = (lineNumber, linePosition);
        }

        /// <summary>Restores the target selected before this scope.</summary>
        public void Dispose() => _writer._runtimeLineInfo = _previous;
    }
}
