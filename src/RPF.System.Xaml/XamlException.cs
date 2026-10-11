// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.Serialization;

namespace System.Xaml;

/// <summary>Represents an error while processing XAML, optionally with source coordinates.</summary>
#nullable disable annotations
public class XamlException : Exception
{
    /// <summary>The source line, or zero when no line is available.</summary>
    private int _lineNumber;

    /// <summary>The position within the source line.</summary>
    private int _linePosition;

    /// <summary>Initializes a new instance of the <see cref="XamlException"/> class.</summary>
    public XamlException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlException"/> class with an error message.</summary>
    /// <param name="message">The error message.</param>
    public XamlException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlException"/> class with an error message and cause.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused the error.</param>
    public XamlException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlException"/> class with an error message, cause and source coordinates.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The exception that caused the error.</param>
    /// <param name="lineNumber">The source line number.</param>
    /// <param name="linePosition">The position within the source line.</param>
    public XamlException(string message, Exception innerException, int lineNumber, int linePosition)
        : base(message, innerException)
    {
        _lineNumber = lineNumber;
        _linePosition = linePosition;
    }

    /// <summary>Initializes a new instance of the <see cref="XamlException"/> class from serialized exception data.</summary>
    /// <param name="info">The serialized exception data.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The protected constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051 // Preserve the canonical protected serialization constructor.
    protected XamlException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
        _lineNumber = info.GetInt32("Line");
        _linePosition = info.GetInt32("Offset");
    }

    /// <summary>Gets the source line number.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessor metadata.")]
    public int LineNumber
    {
        get => _lineNumber;
        protected set => _lineNumber = value;
    }

    /// <summary>Gets the position within the source line.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessor metadata.")]
    public int LinePosition
    {
        get => _linePosition;
        protected set => _linePosition = value;
    }

    /// <summary>Gets the error message, including available source coordinates.</summary>
    public override string Message
    {
        get
        {
            if (_lineNumber == 0)
            {
                return base.Message;
            }

            return _linePosition == 0
                ? string.Create(CultureInfo.CurrentCulture, $"'{base.Message}' Line number '{_lineNumber}'.")
                : string.Create(CultureInfo.CurrentCulture, $"'{base.Message}' Line number '{_lineNumber}' and line position '{_linePosition}'.");
        }
    }

    /// <summary>Writes the exception data and source coordinates to a serialization record.</summary>
    /// <param name="info">The serialization record to populate.</param>
    /// <param name="context">The serialization context.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1426", Justification = "Compiler obsolete warnings require pragma suppression to preserve the canonical serialization signature.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1489", Justification = "The override is required by the canonical public contract.")]
#pragma warning disable CS0672 // The canonical override does not declare an Obsolete attribute.
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
#pragma warning restore CS0672
    {
        ArgumentNullException.ThrowIfNull(info);
        info.AddValue("Line", _lineNumber);
        info.AddValue("Offset", _linePosition);
#pragma warning disable SYSLIB0051 // Preserve the canonical serialization contract without adding public attributes.
        base.GetObjectData(info, context);
#pragma warning restore SYSLIB0051
    }

    /// <summary>Attaches the source coordinates captured by a XAML reader or writer.</summary>
    /// <param name="lineNumber">The source line number.</param>
    /// <param name="linePosition">The position within the source line.</param>
    internal void SetLineInfo(int lineNumber, int linePosition)
    {
        _lineNumber = lineNumber;
        _linePosition = linePosition;
    }
}
#nullable restore annotations
