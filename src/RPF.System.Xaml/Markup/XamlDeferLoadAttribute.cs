// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Markup;

/// <summary>Identifies the loader and content types used for deferred XAML content.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
#nullable disable
public sealed class XamlDeferLoadAttribute : Attribute
{
    /// <summary>Stores the supplied content type.</summary>
    private readonly Type _contentType;

    /// <summary>Stores the supplied content type name.</summary>
    private readonly string _contentTypeName;

    /// <summary>Stores the supplied loader type.</summary>
    private readonly Type _loaderType;

    /// <summary>Stores the supplied loader type name.</summary>
    private readonly string _loaderTypeName;

    /// <summary>Initializes a new instance of the <see cref="XamlDeferLoadAttribute"/> class with type names.</summary>
    /// <param name="loaderType">The deferred loader type name.</param>
    /// <param name="contentType">The deferred content type name.</param>
    public XamlDeferLoadAttribute(string loaderType, string contentType)
    {
        ArgumentNullException.ThrowIfNull(loaderType);
        ArgumentNullException.ThrowIfNull(contentType);
        _loaderTypeName = loaderType;
        _contentTypeName = contentType;
    }

    /// <summary>Initializes a new instance of the <see cref="XamlDeferLoadAttribute"/> class with types.</summary>
    /// <param name="loaderType">The deferred loader type.</param>
    /// <param name="contentType">The deferred content type.</param>
    public XamlDeferLoadAttribute(Type loaderType, Type contentType)
    {
        ArgumentNullException.ThrowIfNull(loaderType);
        ArgumentNullException.ThrowIfNull(contentType);
        _loaderType = loaderType;
        _contentType = contentType;
        _loaderTypeName = loaderType.AssemblyQualifiedName;
        _contentTypeName = contentType.AssemblyQualifiedName;
    }

    /// <summary>Gets the content type supplied to the type constructor.</summary>
    public Type ContentType => _contentType;

    /// <summary>Gets the supplied or assembly-qualified content type name.</summary>
    public string ContentTypeName => _contentTypeName;

    /// <summary>Gets the loader type supplied to the type constructor.</summary>
    public Type LoaderType => _loaderType;

    /// <summary>Gets the supplied or assembly-qualified loader type name.</summary>
    public string LoaderTypeName => _loaderTypeName;
}
#nullable restore
