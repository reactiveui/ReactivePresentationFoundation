// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d, XPSS0ValidatingLoader.cs and WpfWebRequestHelper.cs.
// File failure wrapping follows dotnet/runtime v10.0.13 FileWebRequest.cs and FileWebResponse.cs.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
using System.IO;
using System.Net;
using System.Runtime.CompilerServices;
using System.Windows.Markup;
using System.Xaml;
using System.Xml;
using NodeReader = System.Xaml.XamlReader;

namespace System.Windows.Documents;

/// <summary>Materializes filesystem loose XAML with restrictive node filtering and no XPS schema assumptions.</summary>
/// <remarks>
/// File URIs can access filesystem-supported UNC shares. HTTP, BAML, non-XAML file extensions,
/// and dictionary Source loading are unsupported.
/// </remarks>
internal static class XpsLooseFileMaterializer
{
    /// <summary>The local stream buffer used by the pinned runtime file-response implementation.</summary>
    private const int FileBufferSize = 8192;

    /// <summary>Loads a local .xaml file while retaining its original URI as the object base.</summary>
    /// <param name="source">The resolved absolute file URI.</param>
    /// <returns>The root object produced by the restrictive writer.</returns>
    internal static object? Load(Uri source)
    {
        Uri requestUri = new(source.GetLeftPart(UriPartial.Path));
        using Stream stream = OpenLocalFile(requestUri);
        if (!Path.GetExtension(requestUri.LocalPath).Equals(".xaml", StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Loose document sources support only local .xaml files.");
        }

        try
        {
            ParserContext context = new() { BaseUri = source };
            using XmlReader xml = XmlReader.Create(stream, null, context);
            XamlXmlReaderSettings settings = new()
            {
                BaseUri = source,
                ProvideLineInfo = true,
                IgnoreUidsOnPropertyElements = true,
            };
            using XamlXmlReader nodes = new(xml, Markup.XamlReader.GetWpfSchemaContext(), settings);
            using NodeReader restricted = RestrictiveXamlNodeReader.Create(nodes);
            using SourceGuard guarded = new(restricted);
            RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
            return WpfXamlLoader.Load(guarded, source, true);
        }
        catch (Exception exception) when (!PresentationXamlErrors.IsCritical(exception) && PresentationXamlErrors.ShouldRewrap(exception, source))
        {
            Markup.XamlParseException wrapped = PresentationXamlErrors.Wrap(exception, null!, source);
            wrapped.BaseUri ??= source;
            throw wrapped;
        }
    }

    /// <summary>Preserves the runtime file web-response error chain without obsolete request APIs.</summary>
    /// <param name="source">The file URI stripped of genuine query and fragment components.</param>
    /// <returns>The owned read stream.</returns>
    private static FileStream OpenLocalFile(Uri source)
    {
        try
        {
            return new(source.LocalPath, FileMode.Open, FileAccess.Read, FileShare.Read, FileBufferSize, FileOptions.None);
        }
        catch (Exception exception)
        {
            WebException responseError = new(exception.Message, exception, WebExceptionStatus.ConnectFailure, null);
            throw new WebException(responseError.Message, responseError);
        }
    }

    /// <summary>Rejects dictionary sources before they can invoke the compiled-source registry.</summary>
    /// <param name="reader">The owned restrictive node stream.</param>
    private sealed class SourceGuard(NodeReader reader) : NodeReader, IXamlLineInfo
    {
        /// <inheritdoc/>
        public override XamlNodeType NodeType => reader.NodeType;

        /// <inheritdoc/>
        public override bool IsEof => reader.IsEof;

        /// <inheritdoc/>
        public override NamespaceDeclaration Namespace => reader.Namespace;

        /// <inheritdoc/>
        public override XamlType Type => reader.Type;

        /// <inheritdoc/>
        public override object Value => reader.Value;

        /// <inheritdoc/>
        public override XamlMember Member => reader.Member;

        /// <inheritdoc/>
        public override XamlSchemaContext SchemaContext => reader.SchemaContext;

        /// <inheritdoc/>
        public bool HasLineInfo => (reader as IXamlLineInfo)?.HasLineInfo ?? false;

        /// <inheritdoc/>
        public int LineNumber => (reader as IXamlLineInfo)?.LineNumber ?? 0;

        /// <inheritdoc/>
        public int LinePosition => (reader as IXamlLineInfo)?.LinePosition ?? 0;

        /// <inheritdoc/>
        public override bool Read()
        {
            bool result = reader.Read();
            if (result && NodeType == XamlNodeType.StartMember && Member.Name == nameof(ResourceDictionary.Source) &&
                Member.DeclaringType?.UnderlyingType == typeof(ResourceDictionary))
            {
                throw new NotSupportedException("Loose document resource dictionary Source loading is not implemented.");
            }

            return result;
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                reader.Close();
            }

            base.Dispose(disposing);
        }
    }
}
