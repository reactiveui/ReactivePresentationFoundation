// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Specifies settings for a XAML writer that produces XML.</summary>
public class XamlXmlWriterSettings : XamlWriterSettings
{
    /// <summary>Stores whether the input may be assumed valid.</summary>
    private bool _assumeValidInput;

    /// <summary>Stores whether the output is closed with the writer.</summary>
    private bool _closeOutput;

    /// <summary>Initializes a new instance of the <see cref="XamlXmlWriterSettings"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1433", Justification = "The explicit constructor retains the canonical constructor and a measurable executable contract.")]
    public XamlXmlWriterSettings()
    {
    }

    /// <summary>Gets or sets a value indicating whether the writer assumes that its input is valid.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool AssumeValidInput
    {
        get => _assumeValidInput;
        set => _assumeValidInput = value;
    }

    /// <summary>Gets or sets a value indicating whether closing the writer also closes its output.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve the reference metadata without compiler-generated accessor attributes.")]
    public bool CloseOutput
    {
        get => _closeOutput;
        set => _closeOutput = value;
    }

    /// <summary>Creates an independent copy of the XML writer settings.</summary>
    /// <returns>A new instance containing the current settings.</returns>
    public XamlXmlWriterSettings Copy() => new()
    {
        AssumeValidInput = _assumeValidInput,
        CloseOutput = _closeOutput,
    };
}
