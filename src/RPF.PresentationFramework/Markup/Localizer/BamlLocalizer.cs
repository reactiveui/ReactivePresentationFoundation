// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/Localizer/BamlLocalizer.cs.
using System.Diagnostics.CodeAnalysis;
using MS.Internal.Globalization;

namespace System.Windows.Markup.Localizer;

#nullable disable annotations

/// <summary>Extracts the localizable resources of a BAML stream and writes the stream again with localized resources applied.</summary>
public class BamlLocalizer
{
    /// <summary>The tree of the BAML stream.</summary>
    private readonly BamlTree _tree;

    /// <summary>The resolver of localizability attributes, or null.</summary>
    private readonly BamlLocalizabilityResolver _resolver;

    /// <summary>The localization comment document, or null.</summary>
    private readonly TextReader _comments;

    /// <summary>The map between the nodes of the tree and the resources, which is created when it is first needed.</summary>
    private BamlTreeMap _bamlTreeMap;

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizer"/> class.</summary>
    /// <param name="source">The BAML stream, which is read from its current position.</param>
    public BamlLocalizer(Stream source)
        : this(source, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizer"/> class.</summary>
    /// <param name="source">The BAML stream, which is read from its current position.</param>
    /// <param name="resolver">The resolver of localizability attributes.</param>
    public BamlLocalizer(Stream source, BamlLocalizabilityResolver resolver)
        : this(source, resolver, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="BamlLocalizer"/> class.</summary>
    /// <param name="source">The BAML stream, which is read from its current position.</param>
    /// <param name="resolver">The resolver of localizability attributes.</param>
    /// <param name="comments">The localization comment document.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    /// <exception cref="XamlParseException">The stream is not valid BAML.</exception>
    public BamlLocalizer(Stream source, BamlLocalizabilityResolver resolver, TextReader comments)
    {
        ArgumentNullException.ThrowIfNull(source);
        _tree = BamlResourceDeserializer.LoadBaml(source);
        _resolver = resolver;
        _comments = comments;
    }

    /// <summary>Occurs when a localization error is found.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF declares this delegate type, so the public contract keeps it.")]
    public event BamlLocalizerErrorNotifyEventHandler ErrorNotify;

    /// <summary>Gets the map between the nodes of the tree and the resources.</summary>
    private BamlTreeMap TreeMap => _bamlTreeMap ??= new(this, _tree, _resolver, _comments);

    /// <summary>Extracts the localizable resources of the BAML stream.</summary>
    /// <returns>The resources keyed by Uid, class and property.</returns>
    public BamlLocalizationDictionary ExtractResources() => TreeMap.LocalizationDictionary.Copy();

    /// <summary>Writes the BAML with the localized resources applied.</summary>
    /// <param name="target">The stream that receives the BAML.</param>
    /// <param name="updates">The localized resources.</param>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public void UpdateBaml(Stream target, BamlLocalizationDictionary updates)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(updates);

        // The tree is changed to generate the BAML, and the method can be called again, so it works on a copy.
        var duplicateTree = _tree.Copy();
        TreeMap.EnsureMap();
        BamlTreeUpdater.UpdateTree(duplicateTree, TreeMap, updates);
        BamlResourceSerializer.Serialize(this, duplicateTree, target);
    }

    /// <summary>Raises the <see cref="ErrorNotify"/> event for the localization.</summary>
    /// <param name="e">The event data.</param>
    internal void RaiseErrorNotifyEvent(BamlLocalizerErrorNotifyEventArgs e) => OnErrorNotify(e);

    /// <summary>Raises the <see cref="ErrorNotify"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnErrorNotify(BamlLocalizerErrorNotifyEventArgs e) => ErrorNotify?.Invoke(this, e);
}

#nullable restore annotations
