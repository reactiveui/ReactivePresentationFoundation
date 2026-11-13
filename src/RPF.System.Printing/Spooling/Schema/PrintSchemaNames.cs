// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Schema;

/// <summary>The namespaces, elements and keywords of the Print Schema that print tickets and print capabilities are written in.</summary>
internal static class PrintSchemaNames
{
    /// <summary>The namespace of the elements of a print ticket and of print capabilities.</summary>
    internal const string Framework = "http://schemas.microsoft.com/windows/2003/08/printing/printschemaframework";

    /// <summary>The namespace of the standard feature, option and parameter names.</summary>
    internal const string Keywords = "http://schemas.microsoft.com/windows/2003/08/printing/printschemakeywords";

    /// <summary>The namespace of the type attribute of a value.</summary>
    internal const string Instance = "http://www.w3.org/2001/XMLSchema-instance";

    /// <summary>The namespace of the value types.</summary>
    internal const string XmlSchema = "http://www.w3.org/2001/XMLSchema";

    /// <summary>The prefix of the framework namespace.</summary>
    internal const string FrameworkPrefix = "psf";

    /// <summary>The prefix of the keyword namespace.</summary>
    internal const string KeywordPrefix = "psk";

    /// <summary>The prefix of the instance namespace.</summary>
    internal const string InstancePrefix = "xsi";

    /// <summary>The prefix of the value type namespace.</summary>
    internal const string XmlSchemaPrefix = "xsd";

    /// <summary>The type of a whole number value.</summary>
    internal const string IntegerType = "xsd:integer";

    /// <summary>The type of a keyword value.</summary>
    internal const string QNameType = "xsd:QName";

    /// <summary>The element of a feature.</summary>
    internal const string Feature = nameof(Feature);

    /// <summary>The element of an option of a feature.</summary>
    internal const string Option = nameof(Option);

    /// <summary>The element of a property.</summary>
    internal const string Property = nameof(Property);

    /// <summary>The element of a property that identifies an option.</summary>
    internal const string ScoredProperty = nameof(ScoredProperty);

    /// <summary>The element of a value.</summary>
    internal const string Value = nameof(Value);

    /// <summary>The element of a parameter value in a print ticket.</summary>
    internal const string ParameterInit = nameof(ParameterInit);

    /// <summary>The element of a parameter definition in print capabilities.</summary>
    internal const string ParameterDef = nameof(ParameterDef);

    /// <summary>The prefix of a namespace declaration.</summary>
    internal const string NamespaceDeclaration = "xmlns";

    /// <summary>The attribute of the instance namespace that states the type of a value.</summary>
    internal const string TypeAttribute = "type";

    /// <summary>The attribute that names a feature, an option, a property or a parameter.</summary>
    internal const string NameAttribute = "name";

    /// <summary>The feature that selects the media size.</summary>
    internal const string PageMediaSize = nameof(PageMediaSize);

    /// <summary>The feature that selects the orientation.</summary>
    internal const string PageOrientation = nameof(PageOrientation);

    /// <summary>The scored property with the width of a media size, in microns.</summary>
    internal const string MediaSizeWidth = nameof(MediaSizeWidth);

    /// <summary>The scored property with the height of a media size, in microns.</summary>
    internal const string MediaSizeHeight = nameof(MediaSizeHeight);

    /// <summary>The parameter with the number of copies.</summary>
    internal const string JobCopiesAllDocuments = nameof(JobCopiesAllDocuments);
}
