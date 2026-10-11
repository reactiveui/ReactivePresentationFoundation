// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace System.Windows.Xps.Serialization;

/// <summary>Holds the messages of the XPS serialization failures. The wording follows the WPF resources.</summary>
internal static class XpsSerializationMessages
{
    /// <summary>A writer or a resource stream was released more often than it was acquired.</summary>
    internal const string CannotReleaseXmlWriter = "Cannot release XmlWriter because it was already released.";

    /// <summary>A page resource was requested while no page is being written.</summary>
    internal const string NoFixedPageWriter = "No fixed page is being written to.";

    /// <summary>A page writer was requested while no page is being written.</summary>
    internal const string CurrentFixedPageWriterUninitialized = "CurrentFixedPageWriter uninitialized";

    /// <summary>Serialization was asked of the first-stage assembly, which cannot write document objects.</summary>
    internal const string CompleteAssemblyRequired = "XPS serialization needs the complete ReachFramework assembly, which is built after PresentationFramework.";

    /// <summary>A converter was asked to convert from a type it does not support.</summary>
    internal const string ConvertFromNotSupported = "Cannot convert from type.";

    /// <summary>A converter was asked to convert to a type it does not support.</summary>
    internal const string ConvertToNotSupported = "Cannot convert to type.";

    /// <summary>A document was started inside another document.</summary>
    internal const string FixedDocumentInDocument = "FixedDocument cannot contain another FixedDocument.";

    /// <summary>A document was started inside a page.</summary>
    internal const string FixedDocumentInPage = "FixedPage cannot contain a FixedDocument.";

    /// <summary>A page was started inside another page.</summary>
    internal const string FixedPageInPage = "FixedPage cannot contain another FixedPage.";

    /// <summary>A converter context provides no serialization manager.</summary>
    internal const string MustHaveSerializationManager = "Must have serialization manager.";

    /// <summary>A sequence ended without a document that has pages.</summary>
    internal const string NoFixedDocuments = "FixedDocumentSequence must contain at least one FixedDocument.";

    /// <summary>A document ended without a page.</summary>
    internal const string NoFixedPages = "FixedDocument must contain at least one FixedPage.";

    /// <summary>An object of a kind that cannot be serialized was passed.</summary>
    internal const string NotSupported = "Serialization of this type of object is not supported.";

    /// <summary>The whole sequence is the commit boundary while the commit count is not one.</summary>
    internal const string SequenceCountMustBeOne = "Count must be 1 when CommitPolicies is set to CommitEntireSequence.";

    /// <summary>A serializer writer was used after its package was closed.</summary>
    internal const string WriterIsClosed = "SerializerWriter was closed.";

    /// <summary>The format of the message for a value of the wrong type.</summary>
    private static readonly CompositeFormat MustBeOfTypeFormat = CompositeFormat.Parse("'{0}' must be of type '{1}'.");

    /// <summary>Creates the message for a value of the wrong type.</summary>
    /// <param name="name">The name of the value.</param>
    /// <param name="typeName">The name of the type the value must have.</param>
    /// <returns>The message.</returns>
    internal static string MustBeOfType(string name, string typeName) => string.Format(CultureInfo.CurrentCulture, MustBeOfTypeFormat, name, typeName);
}
