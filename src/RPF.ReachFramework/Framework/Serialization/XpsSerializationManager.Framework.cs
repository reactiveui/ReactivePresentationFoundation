// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <content>Supplies the writer of the document objects, which needs the document types of PresentationFramework.</content>
public partial class XpsSerializationManager
{
    /// <summary>Gets the writer of the font parts.</summary>
    internal XpsFontSubsetter Fonts => Serializer.Fonts;

    /// <summary>Gets the writer of the image parts.</summary>
    internal XpsImageWriter Images => Serializer.Images;

    /// <summary>Gets the writer of the color profile parts.</summary>
    internal XpsColorContextWriter ColorContexts => Serializer.ColorContexts;

    /// <summary>Gets the writer of the document objects.</summary>
    private XpsDocumentSerializer Serializer => (XpsDocumentSerializer)_engine;

    /// <summary>Gets the serialization manager a type converter context provides.</summary>
    /// <param name="context">The context.</param>
    /// <returns>The manager.</returns>
    /// <exception cref="XpsSerializationException">The context provides no serialization manager.</exception>
    internal static XpsSerializationManager From(IServiceProvider context) =>
        context.GetService(typeof(XpsSerializationManager)) as XpsSerializationManager
        ?? throw new XpsSerializationException(XpsSerializationMessages.MustHaveSerializationManager);

    /// <summary>Creates the writer of the document objects.</summary>
    /// <returns>The writer.</returns>
    private partial IXpsSerializationEngine CreateEngine() =>
        PageSink is { } sink ? new PrintPageSerializer(this, sink, IsBatchMode) : new XpsDocumentSerializer(this, _policy, IsBatchMode);
}
