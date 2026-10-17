// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml.Permissions;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Specifies settings for constructing an object graph from XAML nodes.</summary>
public class XamlObjectWriterSettings : XamlWriterSettings
{
    /// <summary>The access level used when constructing objects.</summary>
    private XamlAccessLevel _accessLevel;

    /// <summary>The callback after an object's initialization begins.</summary>
    private EventHandler<XamlObjectEventArgs> _afterBeginInitHandler;

    /// <summary>The callback after an object's initialization ends.</summary>
    private EventHandler<XamlObjectEventArgs> _afterEndInitHandler;

    /// <summary>The callback after an object's properties are written.</summary>
    private EventHandler<XamlObjectEventArgs> _afterPropertiesHandler;

    /// <summary>The callback before an object's properties are written.</summary>
    private EventHandler<XamlObjectEventArgs> _beforePropertiesHandler;

    /// <summary>The external scope used to resolve names.</summary>
    private INameScope _externalNameScope;

    /// <summary>Whether conversion bypasses the converter's capability query.</summary>
    private bool _ignoreCanConvert;

    /// <summary>Whether dictionary keys should remain unconverted when possible.</summary>
    private bool _preferUnconvertedDictionaryKeys;

    /// <summary>Whether names are registered with the external scope.</summary>
    private bool _registerNamesOnExternalNamescope;

    /// <summary>The existing object to use as the graph's root.</summary>
    private object _rootObjectInstance;

    /// <summary>Whether repeated property assignments are permitted.</summary>
    private bool _skipDuplicatePropertyCheck;

    /// <summary>Whether the root markup extension remains unevaluated.</summary>
    private bool _skipProvideValueOnRoot;

    /// <summary>The source BAML location supplied to initialization callbacks.</summary>
    private Uri _sourceBamlUri;

    /// <summary>The callback that can handle a member assignment.</summary>
    private EventHandler<XamlSetValueEventArgs> _xamlSetValueHandler;

    /// <summary>Initializes a new instance of the <see cref="XamlObjectWriterSettings"/> class.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1433", Justification = "The explicit constructor preserves the canonical public constructor metadata.")]
    public XamlObjectWriterSettings()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectWriterSettings"/> class using existing settings.</summary>
    /// <param name="settings">The settings to copy.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is null.</exception>
    public XamlObjectWriterSettings(XamlObjectWriterSettings settings)
        : base(settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _accessLevel = settings.AccessLevel;
        _afterBeginInitHandler = settings.AfterBeginInitHandler;
        _afterEndInitHandler = settings.AfterEndInitHandler;
        _afterPropertiesHandler = settings.AfterPropertiesHandler;
        _beforePropertiesHandler = settings.BeforePropertiesHandler;
        _externalNameScope = settings.ExternalNameScope;
        _ignoreCanConvert = settings.IgnoreCanConvert;
        _preferUnconvertedDictionaryKeys = settings.PreferUnconvertedDictionaryKeys;
        _registerNamesOnExternalNamescope = settings.RegisterNamesOnExternalNamescope;
        _rootObjectInstance = settings.RootObjectInstance;
        _skipDuplicatePropertyCheck = settings.SkipDuplicatePropertyCheck;
        _skipProvideValueOnRoot = settings.SkipProvideValueOnRoot;
        _sourceBamlUri = settings.SourceBamlUri;
        _xamlSetValueHandler = settings.XamlSetValueHandler;
    }

    /// <summary>Gets or sets the access level used when constructing objects.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public XamlAccessLevel AccessLevel
    {
        get => _accessLevel;
        set => _accessLevel = value;
    }

    /// <summary>Gets or sets the callback invoked after an object's initialization begins.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public EventHandler<XamlObjectEventArgs> AfterBeginInitHandler
    {
        get => _afterBeginInitHandler;
        set => _afterBeginInitHandler = value;
    }

    /// <summary>Gets or sets the callback invoked after an object's initialization ends.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public EventHandler<XamlObjectEventArgs> AfterEndInitHandler
    {
        get => _afterEndInitHandler;
        set => _afterEndInitHandler = value;
    }

    /// <summary>Gets or sets the callback invoked after an object's properties are written.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public EventHandler<XamlObjectEventArgs> AfterPropertiesHandler
    {
        get => _afterPropertiesHandler;
        set => _afterPropertiesHandler = value;
    }

    /// <summary>Gets or sets the callback invoked before an object's properties are written.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public EventHandler<XamlObjectEventArgs> BeforePropertiesHandler
    {
        get => _beforePropertiesHandler;
        set => _beforePropertiesHandler = value;
    }

    /// <summary>Gets or sets the external scope used to resolve names.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public INameScope ExternalNameScope
    {
        get => _externalNameScope;
        set => _externalNameScope = value;
    }

    /// <summary>Gets or sets a value indicating whether conversion bypasses the converter's capability query.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public bool IgnoreCanConvert
    {
        get => _ignoreCanConvert;
        set => _ignoreCanConvert = value;
    }

    /// <summary>Gets or sets a value indicating whether dictionary keys should remain unconverted when possible.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public bool PreferUnconvertedDictionaryKeys
    {
        get => _preferUnconvertedDictionaryKeys;
        set => _preferUnconvertedDictionaryKeys = value;
    }

    /// <summary>Gets or sets a value indicating whether names are registered with the external scope.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public bool RegisterNamesOnExternalNamescope
    {
        get => _registerNamesOnExternalNamescope;
        set => _registerNamesOnExternalNamescope = value;
    }

    /// <summary>Gets or sets the existing object to use as the graph's root.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public object RootObjectInstance
    {
        get => _rootObjectInstance;
        set => _rootObjectInstance = value;
    }

    /// <summary>Gets or sets a value indicating whether repeated property assignments are permitted.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public bool SkipDuplicatePropertyCheck
    {
        get => _skipDuplicatePropertyCheck;
        set => _skipDuplicatePropertyCheck = value;
    }

    /// <summary>Gets or sets a value indicating whether the root markup extension remains unevaluated.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public bool SkipProvideValueOnRoot
    {
        get => _skipProvideValueOnRoot;
        set => _skipProvideValueOnRoot = value;
    }

    /// <summary>Gets or sets the source BAML location supplied to initialization callbacks.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public Uri SourceBamlUri
    {
        get => _sourceBamlUri;
        set => _sourceBamlUri = value;
    }

    /// <summary>Gets or sets the callback that can handle a member assignment.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit accessors preserve canonical metadata without compiler-generated accessor attributes.")]
    public EventHandler<XamlSetValueEventArgs> XamlSetValueHandler
    {
        get => _xamlSetValueHandler;
        set => _xamlSetValueHandler = value;
    }
}
