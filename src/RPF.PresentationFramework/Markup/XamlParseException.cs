// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.0; retained source and provenance:
// validation/COHORTS.md (cohort PresentationXamlParseExceptionParityV1074); license: third-party/dotnet-wpf/LICENSE.TXT.
using System.Runtime.Serialization;

namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Represents an exception encountered while parsing presentation XAML.</summary>
[Serializable]
public class XamlParseException : SystemException
{
    /// <summary>The source line number where the error occurred.</summary>
    private int _lineNumber;

    /// <summary>The source line position where the error occurred.</summary>
    private int _linePosition;

    /// <summary>The dictionary key in the error context.</summary>
    private object _keyContext;

    /// <summary>The XAML Uid in the error context.</summary>
    private string _uidContext;

    /// <summary>The XAML name in the error context.</summary>
    private string _nameContext;

    /// <summary>The base URI in effect where the error occurred.</summary>
    private Uri _baseUri;

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class.</summary>
    public XamlParseException()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class with a message.</summary>
    /// <param name="message">The diagnostic message.</param>
    public XamlParseException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class with a message and cause.</summary>
    /// <param name="message">The diagnostic message.</param>
    /// <param name="innerException">The underlying exception.</param>
    public XamlParseException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class with source coordinates.</summary>
    /// <param name="message">The diagnostic message.</param>
    /// <param name="lineNumber">The source line number.</param>
    /// <param name="linePosition">The source line position.</param>
    public XamlParseException(string message, int lineNumber, int linePosition)
        : this(message)
    {
        LineNumber = lineNumber;
        LinePosition = linePosition;
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class with source coordinates and cause.</summary>
    /// <param name="message">The diagnostic message.</param>
    /// <param name="lineNumber">The source line number.</param>
    /// <param name="linePosition">The source line position.</param>
    /// <param name="innerException">The underlying exception.</param>
    public XamlParseException(string message, int lineNumber, int linePosition, Exception innerException)
        : this(message, innerException)
    {
        LineNumber = lineNumber;
        LinePosition = linePosition;
    }

    /// <summary>Initializes a new instance of the <see cref="XamlParseException"/> class from legacy serialization data.</summary>
    /// <param name="info">The serialized exception information.</param>
    /// <param name="context">The serialization context.</param>
    [SuppressMessage("Style", "SST1426", Justification = "The canonical serialization constructor requires an obsolete warning suppression without adding Obsolete metadata.")]
    [SuppressMessage("Style", "SST1489", Justification = "The protected serialization constructor is required by the canonical public and protected contract.")]
#pragma warning disable SYSLIB0051
    protected XamlParseException(SerializationInfo info, StreamingContext context)
        : base(info, context)
#pragma warning restore SYSLIB0051
    {
        LineNumber = info.GetInt32("Line");
        LinePosition = info.GetInt32("Position");
    }

    /// <summary>Gets the source line number where the error occurred.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessor metadata.")]
    public int LineNumber { get => _lineNumber; internal set => _lineNumber = value; }

    /// <summary>Gets the source line position where the error occurred.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessor metadata.")]
    public int LinePosition { get => _linePosition; internal set => _linePosition = value; }

    /// <summary>Gets the dictionary key in the error context.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessor metadata.")]
    public object KeyContext { get => _keyContext; internal set => _keyContext = value; }

    /// <summary>Gets the XAML Uid in the error context.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessor metadata.")]
    public string UidContext { get => _uidContext; internal set => _uidContext = value; }

    /// <summary>Gets the XAML name in the error context.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessor metadata.")]
    public string NameContext { get => _nameContext; internal set => _nameContext = value; }

    /// <summary>Gets the base URI in effect where the error occurred.</summary>
    [SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the canonical accessor metadata.")]
    public Uri BaseUri { get => _baseUri; internal set => _baseUri = value; }

    /// <summary>Populates serialization information with the exception state and source coordinates.</summary>
    /// <param name="info">The serialization information to populate.</param>
    /// <param name="context">The destination serialization context.</param>
    [SuppressMessage("Style", "SST1426", Justification = "The canonical serialization override requires obsolete warning suppressions without adding Obsolete metadata.")]
    [SuppressMessage("Style", "SST1489", Justification = "The override is required by the canonical public contract.")]
#pragma warning disable CS0672, SYSLIB0051
    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue("Line", LineNumber);
        info.AddValue("Position", LinePosition);
    }
#pragma warning restore CS0672, SYSLIB0051
}
