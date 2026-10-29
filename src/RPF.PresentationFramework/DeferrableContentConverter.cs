// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf DeferrableContentConverter.cs at main.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Baml2006;
using System.Windows.Markup;
using System.Xaml;

namespace System.Windows;
#nullable disable annotations

/// <summary>Converts binary XAML content to <see cref="DeferrableContent"/>.</summary>
public class DeferrableContentConverter : TypeConverter
{
    /// <summary>The required-service error message format.</summary>
    private static readonly CompositeFormat DeferringLoaderNoContextFormat = CompositeFormat.Parse(
        "Deferring loader '{0}' requires that '{1}' be implemented in the IServiceProvider.");

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType)
    {
        if (typeof(Stream).IsAssignableFrom(sourceType) || sourceType == typeof(byte[]))
        {
            return true;
        }

        return base.CanConvertFrom(context, sourceType);
    }

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is null)
        {
            return base.ConvertFrom(context, culture, value!);
        }

        ArgumentNullException.ThrowIfNull(context);

        XamlSchemaContext xamlSchemaContext =
            RequireService<IXamlSchemaContextProvider>(context).SchemaContext;
        if (xamlSchemaContext is not Baml2006SchemaContext schemaContext)
        {
            throw new InvalidOperationException(
                "DeferrableContentConverter requires that the SchemaContext be of type System.Windows.Baml2006.Baml2006SchemaContext.");
        }

        IXamlObjectWriterFactory objectWriterFactory =
            RequireService<IXamlObjectWriterFactory>(context);
        IProvideValueTarget provideValueTarget = RequireService<IProvideValueTarget>(context);
        IRootObjectProvider rootObjectProvider = RequireService<IRootObjectProvider>(context);

        if (provideValueTarget.TargetObject is not ResourceDictionary)
        {
            throw new InvalidOperationException("DeferrableContent is only allowed on ResourceDictionaries.");
        }

        Stream stream = value switch
        {
            Stream contentStream => contentStream,
            byte[] bytes => new MemoryStream(bytes),
            _ => throw new InvalidOperationException(
                "Unexpected value. Deferrable content must be provided as a System.Stream or System.Byte[].")
        };

        // The provider is valid only for the lifetime of the current load operation.
        return new DeferrableContent(
            stream,
            schemaContext,
            objectWriterFactory,
            context,
            rootObjectProvider.RootObject);
    }

    /// <summary>Gets a required service from an XAML loading service provider.</summary>
    /// <typeparam name="T">The required service type.</typeparam>
    /// <param name="provider">The service provider to query.</param>
    /// <returns>The service instance.</returns>
    /// <exception cref="InvalidOperationException">The service provider does not expose the requested service.</exception>
    private static T RequireService<T>(IServiceProvider provider)
        where T : class
    {
        if (provider.GetService(typeof(T)) is not T result)
        {
            throw new InvalidOperationException(string.Format(
                CultureInfo.CurrentCulture,
                DeferringLoaderNoContextFormat,
                nameof(DeferrableContentConverter),
                typeof(T).Name));
        }

        return result;
    }
}
